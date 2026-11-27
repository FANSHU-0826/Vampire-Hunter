using System.Collections.Generic;
using UnityEngine;

public sealed class CourtyardBeastRig : MonoBehaviour
{
    readonly List<Mesh> meshes = new List<Mesh>();
    readonly Transform[] joints = new Transform[6];
    public bool Ready => meshes.Count != 0;
    public float StrideDegrees => Ready ? Quaternion.Angle(Quaternion.identity, joints[1].localRotation) : 0;

    public void Bind(Transform model)
    {
        var filters = model.GetComponentsInChildren<MeshFilter>();
        var bounds = new Bounds();
        bool initialized = false;
        foreach (var filter in filters)
        {
            if (!filter.sharedMesh || !filter.sharedMesh.isReadable) continue;
            Bounds local = filter.sharedMesh.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x,
                    (corner & 2) == 0 ? local.min.y : local.max.y,
                    (corner & 4) == 0 ? local.min.z : local.max.z);
                point = model.InverseTransformPoint(filter.transform.TransformPoint(point));
                if (!initialized) { bounds = new Bounds(point, Vector3.zero); initialized = true; }
                else bounds.Encapsulate(point);
            }
        }
        if (!initialized || bounds.size.x < .001f || bounds.size.y < .001f || bounds.size.z < .001f) return;

        joints[0] = Joint(model, "Spine", new Vector3(.5f,.66f,.5f), bounds);
        joints[1] = Joint(model, "Left foreleg", new Vector3(.28f,.55f,.69f), bounds);
        joints[2] = Joint(model, "Right foreleg", new Vector3(.72f,.55f,.69f), bounds);
        joints[3] = Joint(model, "Left hindleg", new Vector3(.28f,.51f,.29f), bounds);
        joints[4] = Joint(model, "Right hindleg", new Vector3(.72f,.51f,.29f), bounds);
        joints[5] = Joint(model, "Neck", new Vector3(.5f,.72f,.77f), bounds);

        foreach (var filter in filters)
        {
            var original = filter.GetComponent<MeshRenderer>();
            if (!original || !filter.sharedMesh || !filter.sharedMesh.isReadable) continue;
            var mesh = Instantiate(filter.sharedMesh);
            mesh.name += " / courtyard skin";
            var vertices = mesh.vertices;
            var weights = new BoneWeight[vertices.Length];
            for (int index=0; index<vertices.Length; index++)
            {
                Vector3 point = model.InverseTransformPoint(filter.transform.TransformPoint(vertices[index]));
                float x = Mathf.InverseLerp(bounds.min.x,bounds.max.x,point.x);
                float y = Mathf.InverseLerp(bounds.min.y,bounds.max.y,point.y);
                float z = Mathf.InverseLerp(bounds.min.z,bounds.max.z,point.z);
                bool head = z > .78f && y > .50f;
                int bone = head ? 5 : (z >= .50f ? 1 : 3) + (x >= .50f ? 1 : 0);
                float amount = head ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,.93f,z)) :
                    Mathf.SmoothStep(1,0,Mathf.InverseLerp(.30f,.62f,y));
                weights[index] = new BoneWeight {boneIndex0 = bone, weight0 = amount, boneIndex1 = 0, weight1 = 1-amount};
            }
            mesh.boneWeights = weights;
            var matrices = new Matrix4x4[joints.Length];
            for (int index=0; index<joints.Length; index++)
                matrices[index] = joints[index].worldToLocalMatrix * filter.transform.localToWorldMatrix;
            mesh.bindposes = matrices;
            var layer = new GameObject("Weighted skin");
            layer.layer = filter.gameObject.layer;
            layer.transform.SetParent(filter.transform,false);
            var skin = layer.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.sharedMaterials = original.sharedMaterials;
            skin.bones = joints;
            skin.rootBone = model;
            skin.localBounds = new Bounds(mesh.bounds.center,mesh.bounds.size*1.7f);
            skin.shadowCastingMode = original.shadowCastingMode;
            original.enabled = false;
            meshes.Add(mesh);
        }
    }

    Transform Joint(Transform root, string name, Vector3 normalized, Bounds bounds)
    {
        var bone = new GameObject(name).transform;
        bone.SetParent(root,false);
        bone.localPosition = bounds.min + Vector3.Scale(normalized,bounds.size);
        return bone;
    }

    public void Pose(float gait, float speed, float crouch, float pounce, float impact)
    {
        if (!Ready) return;
        float stride = Mathf.Sin(gait) * Mathf.Clamp01(speed/3f) * 23f * (1-Mathf.Max(crouch,pounce));
        joints[0].localRotation = Quaternion.Euler(crouch*7-pounce*8,0,impact*9);
        joints[1].localRotation = Quaternion.Euler(stride+crouch*23-pounce*37,0,impact*-8);
        joints[2].localRotation = Quaternion.Euler(-stride+crouch*23-pounce*37,0,impact*8);
        joints[3].localRotation = Quaternion.Euler(-stride-crouch*29+pounce*30,0,0);
        joints[4].localRotation = Quaternion.Euler(stride-crouch*29+pounce*30,0,0);
        joints[5].localRotation = Quaternion.Euler(crouch*-12+pounce*18-impact*24,0,0);
    }

    void OnDestroy()
    {
        foreach(var mesh in meshes)Destroy(mesh);
    }
}
