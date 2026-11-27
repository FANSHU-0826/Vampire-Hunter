using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class CourtyardCloisterV3
{
    const string ForestFloorAsset=Root+"Scenes/Courtyard_LowerForestFloor.asset";
    static readonly Vector2[] FountainPaths={
        new(-8,-.8f),new(-5.8f,-6.45f),new(3.7f,-8.15f),
        new(1.3f,8.15f),new(8,1.9f)
    };
    static bool FountainStone(Vector2 p)
    {
        if(p.sqrMagnitude<7.08f*7.08f) return true;
        if(p.sqrMagnitude>=8.97f*8.97f) return false;
        return FountainPaths.Any(arm=>
            Vector2.Dot(arm.normalized,p)>5f &&
            Mathf.Abs(arm.normalized.x*p.y-arm.normalized.y*p.x)<1.36f);
    }

    internal static void TuneLowerForestFinish(GameObject ground,Transform plants)
    {
        var renderer=ground.GetComponent<Renderer>();
        var mats=renderer.sharedMaterials;
        if(mats[0].name=="Prologue-toned courtyard earth") return;
        var soil=new Material(mats[0]){name="Prologue-toned courtyard earth"};
        soil.SetColor("_Color",new Color(.78f,.73f,.62f));
        AssetDatabase.AddObjectToAsset(soil,ForestFloorAsset);
        mats[0]=soil;
        renderer.sharedMaterials=mats;
        foreach(Transform mount in plants)
        {
            float scale=mount.name.Contains("fern") ? 1.48f : 1.36f;
            var parts=mount.GetComponentsInChildren<Renderer>();
            float y=BoundsOf(parts).min.y;
            mount.localScale*=scale;
            mount.position+=Vector3.up*(y-BoundsOf(parts).min.y);
            foreach(var part in parts)
                GameObjectUtility.SetStaticEditorFlags(part.gameObject,StaticEditorFlags.BatchingStatic);
        }
    }

    public static void DressLowerForestFloor()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var ground=GameObject.Find("Playable rock shelf and southern gorge");
        if(!ground || File.Exists(ForestFloorAsset)) throw new InvalidOperationException("Unexpected courtyard floor baseline.");
        var renderMesh=ground.GetComponent<MeshFilter>();
        var collider=ground.GetComponent<MeshCollider>();
        var original=renderMesh.sharedMesh;
        var mesh=Object.Instantiate(original);
        mesh.name="Lower courtyard forest dirt and road blend";
        var vertices=mesh.vertices;
        var colors=mesh.colors;
        for(int i=0;i<vertices.Length;i++)
        {
            Vector3 p=ground.transform.TransformPoint(vertices[i]);
            if(p.y<-.43f || p.y>2.2f || p.z>23.8f || Mathf.Abs(p.x)>44f) continue;
            float noise=Mathf.PerlinNoise(p.x*.31f+22,p.z*.31f+44);
            colors[i].r=.11f+noise*.22f;
            colors[i].b=.83f+noise*.17f;
        }
        mesh.colors=colors;
        AssetDatabase.CreateAsset(mesh,ForestFloorAsset);
        renderMesh.sharedMesh=mesh;

        var ring=GameObject.Find("Sample ring and path stonework").GetComponent<MeshFilter>();
        Mesh stone=Object.Instantiate(ring.sharedMesh);
        stone.name="Narrow fountain walk with connections";
        var ringPoints=stone.vertices.Select(v=>ring.transform.TransformPoint(v)).ToArray();
        int removed=0;
        for(int sub=0;sub<stone.subMeshCount;sub++)
        {
            var tris=stone.GetTriangles(sub);
            var kept=new List<int>();
            for(int i=0;i<tris.Length;i+=3)
            {
                Vector3 p=(ringPoints[tris[i]]+ringPoints[tris[i+1]]+ringPoints[tris[i+2]])/3f;
                var flat=new Vector2(p.x,p.z);
                if(flat.sqrMagnitude<8.97f*8.97f && !FountainStone(flat)) {removed++;continue;}
                kept.Add(tris[i]);kept.Add(tris[i+1]);kept.Add(tris[i+2]);
            }
            stone.SetTriangles(kept,sub);
        }
        AssetDatabase.AddObjectToAsset(stone,ForestFloorAsset);
        ring.sharedMesh=stone;
        foreach(var slab in Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.name=="Inside headland paving"))
            if(!slab.GetComponent<Collider>()) slab.enabled=false;

        var plants=new GameObject("Lower courtyard forest understory").transform;
        plants.SetParent(ground.transform.parent,false);
        const string grassPath="Assets/Fantasy Forest Environment Free Sample/Meshes/Prefabs/grass01.prefab";
        const string fernPath=Root+"ThirdParty/LowerCourtyard20261113/fern_02.fbx";
        var grassMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Demo/Environment/Materials/FantasyGrass.mat");
        var fernMaterial=AssetDatabase.LoadAssetAtPath<Material>(Root+"RedesignV1/Lower courtyard Fern 02.mat");
        var random=new System.Random(28115);
        float Rand()=> (float)random.NextDouble();
        var triangles=collider.sharedMesh.triangles;
        var scratch=new List<Renderer>();
        Vector2[] clearings={new(-22,-.1f), new(-30,-2f),new(0,0),new(2.5f,11)};
        float[] clearRadius={3.3f,2.7f,7.7f,3.6f};
        int count=0;
        const float step=1.30f;
        for(float x=-35;x<39;x+=step)
        for(float z=-26;z<20;z+=step)
        {
            float xx=x+Rand()*step,zz=z+Rand()*step;
            var p=new Vector2(xx,zz);
            if(Enumerable.Range(0,clearings.Length).Any(i=>Vector2.Distance(p,clearings[i])<clearRadius[i]))
                continue;
            if(!collider.Raycast(new Ray(new Vector3(xx,4,zz),Vector3.down),out var hit,4.30f) ||
               hit.normal.y<.81f || hit.point.y>1.06f)
                continue;
            int tri=hit.triangleIndex*3;
            if(tri+2>=triangles.Length) continue;
            Vector3 b=hit.barycentricCoordinate;
            float road=colors[triangles[tri]].g*b.x+colors[triangles[tri+1]].g*b.y+colors[triangles[tri+2]].g*b.z;
            if(road>.12f || Mathf.PerlinNoise(xx*.39f+11,zz*.39f+8)<.42f ||
                Physics.CheckSphere(hit.point+Vector3.up*.42f,.31f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                continue;
            if(zz<-7f && xx>2.8f && xx<36f) continue;
            bool fern=count%3==0;
            scratch.Clear();
            AddAsset(plants,fern?fernPath:grassPath,fern?"Forest floor fern":"Forest floor grass",hit.point-Vector3.up*.022f,
                fern ? .40f+Rand()*.31f : .19f+Rand()*.23f,fern ? .88f : .59f,Quaternion.Euler(0,Rand()*360,0),scratch);
            foreach(var r in scratch)
            {
                r.sharedMaterials=r.sharedMaterials.Select(_=>fern?fernMaterial:grassMaterial).ToArray();
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            count++;
        }
        TuneLowerForestFinish(ground,plants);
        if(count<250 || removed<100 || collider.sharedMesh!=original)
            throw new InvalidOperationException("Forest floor paint, ring or foliage coverage failed.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save forest floor.");
        Debug.Log($"FOREST FLOOR created {count} foliage clusters, trimmed {removed} plaza triangles, original terrain collision retained.");
    }
}
