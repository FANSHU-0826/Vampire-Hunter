using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

// Right-hand joints and skin weighting adapted from the teammate's RogueDaggerGripImporter.
public static class FormalHunterGripBake
{
    const string PrefabPath = "Assets/Demo/CombatTest_20261129/Resources/FormalCombat/Hunter.prefab";
    const string MeshPath = "Assets/Demo/CombatTest_20261129/Motion/Hunter Skeletal Grip.asset";
    const string StancePath = "Assets/Demo/CombatTest_20261129/Motion/Finale_Sword_Idle.anim";
    static readonly Vector3 PalmWidth = new Vector3(0.895f, 0f, 0.446f).normalized;
    static readonly Vector3 PalmBack = Vector3.Cross(PalmWidth, Vector3.up);
    static readonly IComparer<BoneWeight1> DescendingWeight =
        Comparer<BoneWeight1>.Create((a, b) => b.weight.CompareTo(a.weight));

    public static void Apply()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var actor = root.GetComponent<VampireCombatTest.CombatFighter>();
            var skin = actor.weapon.skin;
            var stance = AssetDatabase.LoadAssetAtPath<AnimationClip>(StancePath);
            if (!stance || !stance.humanMotion)
                throw new InvalidOperationException("Finale sword stance requires Humanoid motion.");
            if (!actor.weapon.hand.Find("Right Grip Fingers"))
            {
                var bones = skin.bones;
                int handIndex = Array.IndexOf(bones, actor.weapon.hand);
                if (handIndex < 0) throw new InvalidOperationException("The mesh is not bound to the right hand.");
                var hand = actor.weapon.hand;
                var frame = Quaternion.LookRotation(PalmBack, Vector3.up);
                var fingers = AddJoint("Right Grip Fingers", hand, Vector3.up * .116f - PalmWidth * .019f, frame);
                var tips = AddJoint("Right Grip Fingertips", fingers, Vector3.up * .045f, Quaternion.identity);
                var thumb = AddJoint("Right Grip Thumb", hand, PalmWidth * .030f + Vector3.up * .095f, frame);
                int first = bones.Length;
                Array.Resize(ref bones, first + 3);
                bones[first] = fingers;
                bones[first + 1] = tips;
                bones[first + 2] = thumb;
                var mesh = UnityEngine.Object.Instantiate(skin.sharedMesh);
                mesh.name = "Hunter Skeletal Grip";
                BindGrip(mesh, handIndex, bones, first);
                AssetDatabase.CreateAsset(mesh, MeshPath);
                skin.sharedMesh = mesh;
                skin.bones = bones;
                actor.weapon.gripShape = -1;
            }
            actor.motion.Find("Sword Stance").clip = stance;
            if (!PrefabUtility.SaveAsPrefabAsset(root, PrefabPath))
                throw new InvalidOperationException("Could not save the formal hunter prefab.");
            AssetDatabase.SaveAssets();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Transform AddJoint(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.SetLocalPositionAndRotation(position, rotation);
        return joint;
    }

    static void BindGrip(Mesh mesh, int handIndex, Transform[] bones, int firstNewBone)
    {
        var bindposes = mesh.bindposes;
        Matrix4x4 toHand = bindposes[handIndex];
        var hand = bones[handIndex];
        Array.Resize(ref bindposes, bones.Length);
        for (int i = firstNewBone; i < bones.Length; i++)
        {
            Matrix4x4 inHand = hand.worldToLocalMatrix * bones[i].localToWorldMatrix;
            bindposes[i] = inHand.inverse * toHand;
        }
        mesh.bindposes = bindposes;

        var vertices = mesh.vertices;
        var original = mesh.boneWeights;
        var weights = new List<BoneWeight1>(vertices.Length * 2);
        var influences = new BoneWeight1[7];
        var counts = new byte[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var weight = original[i];
            int count = 0;
            if (weight.boneIndex0 == handIndex)
            {
                Vector3 point = toHand.MultiplyPoint3x4(vertices[i]);
                float width = Vector3.Dot(point, PalmWidth);
                float thumb = Ease(0.021f, 0.037f, width) * Ease(0.093f, 0.136f, point.y);
                float fingers = Ease(0.109f, 0.135f, point.y) * (1f - thumb);
                float fingertips = Ease(0.150f, 0.174f, point.y) * fingers;
                AddWeight(influences, ref count, handIndex, weight.weight0 * (1f - thumb - fingers));
                AddWeight(influences, ref count, firstNewBone, weight.weight0 * (fingers - fingertips));
                AddWeight(influences, ref count, firstNewBone + 1, weight.weight0 * fingertips);
                AddWeight(influences, ref count, firstNewBone + 2, weight.weight0 * thumb);
            }
            else AddWeight(influences, ref count, weight.boneIndex0, weight.weight0);

            AddWeight(influences, ref count, weight.boneIndex1, weight.weight1);
            AddWeight(influences, ref count, weight.boneIndex2, weight.weight2);
            AddWeight(influences, ref count, weight.boneIndex3, weight.weight3);
            Array.Sort(influences, 0, count, DescendingWeight);
            counts[i] = (byte)count;
            for (int j = 0; j < count; j++) weights.Add(influences[j]);
        }

        using var packedCounts = new NativeArray<byte>(counts, Allocator.Temp);
        using var packed = new NativeArray<BoneWeight1>(weights.ToArray(), Allocator.Temp);
        mesh.SetBoneWeights(packedCounts, packed);
    }

    static void AddWeight(BoneWeight1[] weights, ref int count, int bone, float amount)
    {
        if (amount <= 0f) return;
        weights[count++] = new BoneWeight1 { boneIndex = bone, weight = amount };
    }

    static float Ease(float start, float end, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
}
