using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static partial class CourtyardCloisterV3
{
    const string BackdropPath=Root+"Scenes/Courtyard_MemorialBackdrop.asset";
    const string GardenBoulders=Root+"ThirdParty/RockPacks20261111/prefabs/rock_moss_set_02_2k.prefab";
    const string GardenTrees="Assets/Polyeler/EssentialNaturePack/Prefabs/";
    const string MemorialNavPath=Root+"Scenes/Courtyard_MemorialNavMesh.asset";

    public static void ClearMemorialSeamAndDressBackdrop()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var garden=GameObject.Find("Mausoleum memorial side garden");
        var old=GameObject.Find("Back arcade footprint");
        var surface=Object.FindObjectOfType<NavMeshSurface>();
        var collider=old ? old.GetComponent<BoxCollider>() : null;
        if(!garden || !surface || !collider || !collider.enabled || File.Exists(BackdropPath) || File.Exists(MemorialNavPath))
            throw new InvalidOperationException("Unexpected seam baseline.");
        var seamLeft=new Vector3(-12.35f,7.08f,30.43f);
        var seamRight=new Vector3(-8.10f,7.08f,30.43f);
        bool oldHit=collider.Raycast(new Ray(new Vector3(-7.3f,7.95f,30.43f),Vector3.left),out var hit,5f);
        Debug.Log($"GARDEN SEAM baseline legacy collider={oldHit} contact={hit.point:F2}; route={ClearSection(seamLeft,seamRight)}");
        if(!oldHit) throw new InvalidOperationException("Legacy footprint did not reproduce the screenshot-side obstruction.");
        collider.enabled=false;

        var forest=new GameObject("Memorial north rock and forest screen").transform;
        forest.SetParent(garden.transform,false);
        var border=GardenBoundary.Concat(new[]{new Vector2(11.5f,46.35f),new Vector2(16.2f,47.1f),new Vector2(23f,47.2f)}).ToArray();
        var ground=new LodgeMesh("Continuous leaf litter above the rear paving",.40f);
        var scratch=new List<Renderer>();
        var random=new System.Random(72831);
        var rocks=BoulderPalette();
        for(int i=0;i<border.Length-1;i++)
        {
            Vector2 a=border[i],b=border[i+1];
            Vector2 Out(int corner)
            {
                Vector2 before=(border[corner]-border[Mathf.Max(0,corner-1)]).normalized;
                Vector2 after=(border[Mathf.Min(border.Length-1,corner+1)]-border[corner]).normalized;
                var tangent=(before+after).normalized;
                return new Vector2(-tangent.y,tangent.x);
            }
            Vector2 na=Out(i),nb=Out(i+1);
            Vector3 At(Vector2 p,Vector2 normal,float offset,float y)
            {
                Vector2 v=p+normal*offset;
                return new Vector3(v.x,y,v.y);
            }
            ground.Prism(At(a,na,.23f,7.025f),At(b,nb,.23f,7.025f),
                At(b,nb,11f,7.12f),At(a,na,11f,7.12f),Vector3.up*.045f);
            float length=Vector2.Distance(a,b);
            int groups=Mathf.CeilToInt(length/2.9f);
            Vector2 outward=(na+nb).normalized;
            for(int j=0;j<groups;j++)
            {
                Vector2 anchor=Vector2.Lerp(a,b,(j+.5f)/groups);
                void Place(string path,string name,float offset,float along,float y,float height,float width)
                {
                    Vector2 p=anchor+outward*offset+(b-a).normalized*along;
                    scratch.Clear();
                    AddAsset(forest,path,name,new Vector3(p.x,y,p.y),height,width,
                        Quaternion.Euler(0,(float)random.NextDouble()*360f,0),scratch);
                }
                Vector2 frontRock=anchor+outward*2.75f;
                PlaceMemorialBoulder(forest,rocks[(i+j*3)%rocks.Length],
                    new Vector3(frontRock.x,6.35f,frontRock.y),3.35f+(float)random.NextDouble()*1.65f,
                    4.65f, random.Next(360));
                if(j%2==0)
                {
                    Vector2 rearRock=anchor+outward*5.4f;
                    PlaceMemorialBoulder(forest,rocks[(i+3)%rocks.Length],
                        new Vector3(rearRock.x,6.35f,rearRock.y),4.4f,5.5f,random.Next(360));
                }
                Place(GardenTrees+"JapaneseCedar.prefab","Near-bank evergreen",
                    4.9f,-.55f,6.9f,4.2f+(float)random.NextDouble()*1.25f,2.8f);
                Place(GardenTrees+"Pine.prefab","Back-bank evergreen",8.25f,.8f,6.6f,
                    7.1f+(float)random.NextDouble()*2.1f,5.3f);
            }
        }
        var mesh=ground.Create();
        var earth=AssetDatabase.LoadAssetAtPath<Material>(Root+"RedesignV1/Moss earth.mat");
        RenderMesh(forest,mesh,earth,scratch);
        MemorialRockMist(forest);

        Physics.SyncTransforms();
        // This resolution retains the narrow original crossings at the north mausoleum.
        surface.overrideVoxelSize=true;
        surface.voxelSize=.073f;
        surface.BuildNavMesh();
        int count=0;
        for(float z=36;z<=41;z+=.5f)
            if(ClearSection(new Vector3(3,7,z),new Vector3(9.5f,7.08f,z))) count++;
        if(!surface.navMeshData || count!=11 || !ClearSection(seamLeft,seamRight))
            throw new InvalidOperationException($"Seam or mausoleum crossing regression: {count}/11.");
        var spawn=Object.FindObjectOfType<CourtyardChapter>().spawn.position;
        var path=new NavMeshPath();
        if(!NavMesh.CalculatePath(spawn,seamRight,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)
            throw new InvalidOperationException("The cleared seam is disconnected.");
        Debug.Log("GARDEN SEAM new direct crossing PASS, existing mausoleum crossings 11/11");
        AssetDatabase.CreateAsset(mesh,BackdropPath);
        AssetDatabase.CreateAsset(surface.navMeshData,MemorialNavPath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the seam repair.");
    }

    static GameObject[] BoulderPalette()
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(GardenBoulders);
        var rocks=source.GetComponentsInChildren<MeshRenderer>().OrderBy(r=>r.name).Select(r=>r.gameObject).ToArray();
        if(rocks.Length!=7) throw new InvalidOperationException("Expected seven volumetric mossy rocks.");
        return rocks;
    }

    static void PlaceMemorialBoulder(Transform parent,GameObject model,Vector3 foot,float height,float width,float yaw)
    {
        var rock=Object.Instantiate(model,parent);
        rock.name="Embedded volumetric moss boulder";
        rock.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,yaw,0)*model.transform.localRotation);
        foreach(var collider in rock.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        var renderers=rock.GetComponentsInChildren<Renderer>();
        var bounds=BoundsOf(renderers);
        float vertical=height/bounds.size.y;
        float horizontal=width/Mathf.Max(bounds.size.x,bounds.size.z);
        rock.transform.localScale=Vector3.Scale(rock.transform.localScale,new Vector3(horizontal,vertical,horizontal));
        bounds=BoundsOf(renderers);
        rock.transform.position+=foot-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
    }

    public static void ReplaceMemorialCliffCards()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var forest=GameObject.Find("Memorial north rock and forest screen").transform;
        var old=forest.Cast<Transform>().Where(t=>t.name=="Continuous wall of mossy rock mount" ||
            t.name=="Stepped rear cliff mass mount").ToArray();
        if(old.Length==0 || forest.Find("Local mausoleum rock mist"))
            throw new InvalidOperationException("Unexpected rear cliff baseline.");
        var rocks=BoulderPalette();
        for(int i=0;i<old.Length;i++)
        {
            var item=old[i];
            var bounds=BoundsOf(item.GetComponentsInChildren<Renderer>());
            bool forward=item.name.StartsWith("Continuous");
            Vector3 foot=new(bounds.center.x,6.36f,bounds.center.z);
            PlaceMemorialBoulder(forest,rocks[(i*3)%rocks.Length],foot,
                Mathf.Clamp(bounds.size.y*.92f,3.05f,4.75f),forward ? 4.72f : 5.45f,i*137.5f);
            Object.DestroyImmediate(item.gameObject);
        }
        MemorialRockMist(forest);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the rear rock repair.");
        Debug.Log($"MEMORIAL ROCK {old.Length} cliff cards replaced, {forest.Find("Local mausoleum rock mist").childCount} fog patches");
    }

    static void MemorialRockMist(Transform forest)
    {
        const string path=Root+"Scenes/Courtyard_MemorialRearMist.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material)
        {
            var original=AssetDatabase.LoadAssetAtPath<Material>(Root+"RedesignV1/FogPatch.mat");
            material=Tint(original,"Low blue-grey mausoleum mist",new Color(.58f,.65f,.72f,.32f));
            material.SetShaderPassEnabled("ShadowCaster",false);
            AssetDatabase.CreateAsset(material,path);
        }
        var fog=new GameObject("Local mausoleum rock mist").transform;
        fog.SetParent(forest,false);
        var points=GardenBoundary.Concat(new[]{new Vector2(11.5f,46.35f),new Vector2(16.2f,47.1f),new Vector2(23f,47.2f)}).ToArray();
        for(int i=0;i<points.Length-1;i++)
        {
            Vector2 direction=(points[i+1]-points[i]).normalized;
            Vector2 outward=new(-direction.y,direction.x);
            Vector2 middle=(points[i]+points[i+1])*.5f;
            float yaw=-Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
            void Patch(float offset,float y,float width,float height,Quaternion rotation)
            {
                Vector2 p=middle+outward*offset;
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name="Soft rear ground fog";
                quad.transform.SetParent(fog,false);
                quad.transform.SetPositionAndRotation(new Vector3(p.x,y,p.y),rotation);
                quad.transform.localScale=new Vector3(width,height,1);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                var renderer=quad.GetComponent<Renderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
            Patch(3.7f,8.30f,5.1f,2.55f,Quaternion.Euler(0,yaw+((i%2)*2-1)*17,0));
            Patch(5.9f,7.88f,5.8f,4.5f,Quaternion.Euler(90,yaw-12,0));
        }
        var drift=fog.gameObject.AddComponent<FogDrift>();
        drift.speed=.11f; drift.distance=.7f; drift.bob=.26f; drift.swayDegrees=4;
    }

    internal static void RefreshMemorialWoodland(Transform forest)
    {
        var trees=forest.Cast<Transform>().Where(t=>t.name=="Near-bank evergreen mount" ||
            t.name=="Back-bank evergreen mount").ToArray();
        var renderers=new List<Renderer>();
        for(int i=0;i<trees.Length;i++)
        {
            var tree=trees[i];
            var bounds=BoundsOf(tree.GetComponentsInChildren<Renderer>());
            bool near=tree.name.StartsWith("Near-bank");
            string label=near ? "Near-bank evergreen" : "Back-bank evergreen";
            var foot=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            renderers.Clear();
            AddAsset(forest,GardenTrees+(near ? "JapaneseCedar.prefab" : "Pine.prefab"),
                label,foot,bounds.size.y,near ? 3.3f : 5.5f,Quaternion.Euler(0,i*137.5f,0),renderers);
            Object.DestroyImmediate(tree.gameObject);
        }
    }

    static bool ClearSection(Vector3 start,Vector3 end)
    {
        return NavMesh.SamplePosition(start,out var a,.21f,NavMesh.AllAreas) &&
            NavMesh.SamplePosition(end,out var b,.21f,NavMesh.AllAreas) &&
            !NavMesh.Raycast(a.position,b.position,out _,NavMesh.AllAreas);
    }
}
