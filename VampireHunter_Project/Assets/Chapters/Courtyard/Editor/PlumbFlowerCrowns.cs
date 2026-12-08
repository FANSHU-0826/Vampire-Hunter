using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class PlumbFlowerCrowns
{
    const string Folder="Assets/Chapters/Courtyard/ThirdParty/Flowers20261125/prefabs/Upright/";
    const string Materials="Assets/Chapters/Courtyard/ThirdParty/Flowers20261125/materials/";
    const string AssetPath=Folder+"SymmetricCrowns.asset";
    const string Evidence="Evidence/flower-crown-plumb-20261125/";
    static readonly string[] Names={"Pink_flower_A","Pink_flower_B","Pink_flower_patch","Lake_grass_A","Lake_grass_B","Lake_grass_C"};
    static readonly string[] Suffix={"","_Left","_Right"};

    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(File.Exists(AssetPath)) throw new InvalidOperationException("Crown asset already exists.");
        var crown=Shape(false);
        var calyx=Shape(true);
        AssetDatabase.CreateAsset(crown,AssetPath);
        AssetDatabase.AddObjectToAsset(calyx,AssetPath);
        var green=AssetDatabase.LoadAssetAtPath<Material>(Materials+"Flower leaf.mat");
        var skins=new Dictionary<Material,Material>();
        foreach(var name in Names)
        {
            var flower=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+name+".prefab"));
            var originals=flower.transform.Cast<Transform>().Where(t=>t.name=="Original petal mesh and calyx").ToArray();
            var rebuilt=new List<Transform>();
            foreach(var original in originals)
            {
                var renderers=original.GetComponentsInChildren<Renderer>();
                var bounds=renderers.Select(r=>r.bounds).Aggregate((a,b)=>{a.Encapsulate(b);return a;});
                var source=renderers.SelectMany(r=>r.sharedMaterials).First(m=>m && m!=green);
                if(!skins.TryGetValue(source,out var petals))
                {
                    petals=new Material(source){name=source.name+" symmetric petals"};
                    petals.SetFloat("_Cull",0);
                    AssetDatabase.AddObjectToAsset(petals,AssetPath);
                    skins.Add(source,petals);
                }
                Vector3 StemTip()
                {
                    // The authored stalk tips are the upper center of the nearest stem, not the crown bounds center.
                    var stem=flower.transform.Find("Rooted stems");
                    var points=stem.GetComponent<MeshFilter>().sharedMesh.vertices;
                    var basePoint=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    var next=points.Where(v=>Mathf.Abs(v.y-basePoint.y)<.035f &&
                            (new Vector2(v.x-basePoint.x,v.z-basePoint.z)).sqrMagnitude<.0018f).ToArray();
                    if(next.Length==0) return basePoint;
                    float top=next.Max(v=>v.y);
                    var rim=next.Where(v=>v.y>top-.003f).ToArray();
                    return rim.Aggregate(Vector3.zero,(sum,v)=>sum+v)/rim.Length;
                }
                var head=new GameObject("Symmetric upright crown").transform;
                head.SetParent(flower.transform,false);
                head.position=StemTip()-Vector3.up*.004f;
                float scale=Mathf.Clamp(Mathf.Max(bounds.size.x,bounds.size.z)*.94f,.065f,.129f);
                head.localScale=new Vector3(scale,scale*Mathf.Lerp(.91f,1.13f,scale/.129f),scale);
                Part(head,"Symmetric petal cup",crown,petals);
                Part(head,"Connected green calyx",calyx,green);
                rebuilt.Add(head);
                Object.DestroyImmediate(original.gameObject);
            }
            if(rebuilt.Count==0) throw new InvalidOperationException("No crown to repair: "+name);
            for(int i=0;i<3;i++)
            {
                float angle=i==0?0:i==1?12:-12;
                foreach(var head in rebuilt)
                {
                    head.localRotation=Quaternion.AngleAxis(angle,Vector3.forward);
                    float measured=Vector3.SignedAngle(Vector3.up,head.up,Vector3.forward);
                    if(Mathf.Abs(measured-angle)>.01f)throw new InvalidOperationException("Crown axis mismatch.");
                }
                flower.name=name+Suffix[i];
                if(!PrefabUtility.SaveAsPrefabAsset(flower,Folder+flower.name+".prefab"))
                    throw new IOException("Unable to save "+flower.name);
            }
            Debug.Log($"PLUMB {name}: {rebuilt.Count} symmetric crowns, axes 0,+12,-12.");
            Object.DestroyImmediate(flower);
        }
        AssetDatabase.SaveAssets();
        Preview();
    }

    static void Part(Transform parent,string name,Mesh mesh,Material material)
    {
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    static Mesh Shape(bool calyx)
    {
        var v=new List<Vector3>();
        var tris=new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int start=v.Count;
            v.AddRange(new[]{a,b,c,d});
            tris.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
        }
        for(int petal=0;petal<8;petal++)
        {
            float angle=petal*Mathf.PI/4;
            Vector3 outward=new(Mathf.Cos(angle),0,Mathf.Sin(angle));
            Vector3 sideways=new(-outward.z,0,outward.x);
            if(calyx)
            {
                var p=outward*.080f+Vector3.up*.016f;
                var tip=outward*.30f+Vector3.up*.34f;
                Quad(p,p+sideways*.031f,tip,p-sideways*.031f);
                Quad(p,p-sideways*.031f,tip,p+sideways*.031f);
                Quad(outward*.07f,outward*.095f+sideways*.055f,outward*.13f+sideways*.055f+Vector3.up*.14f,outward*.145f+Vector3.up*.14f);
                continue;
            }
            float[] height={.088f,.24f,.47f,.68f,.82f,.889f};
            float[] radius={.053f,.14f,.25f,.357f,.432f,.46f};
            float[] width={.029f,.093f,.145f,.166f,.117f,.006f};
            Vector3 P(int row, int col)
            {
                float t=col*.5f;
                return outward*(radius[row]+width[row]*.23f*t*t) + sideways*(width[row]*t) +
                    Vector3.up*(height[row]-.055f*t*t*(row/5f));
            }
            int first=v.Count;
            for(int row=0;row<height.Length;row++)
            for(int col=-2;col<=2;col++) v.Add(P(row,col));
            for(int row=0;row<height.Length-1;row++)
            for(int col=0;col<4;col++)
            {
                int a=first+row*5+col;
                tris.AddRange(new[]{a,a+1,a+6,a,a+6,a+5});
            }
        }
        var mesh=new Mesh{name=calyx?"Radial green calyx":"Eight-way symmetric petal cup"};
        mesh.SetVertices(v);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        return mesh;
    }

    public static void SmoothAndPreview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath);
        var smooth=Shape(false);
        EditorUtility.CopySerialized(smooth,existing);
        Object.DestroyImmediate(smooth);
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssets();
        Preview();
    }

    static void Preview()
    {
        Directory.CreateDirectory(Evidence);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.48f,.49f,.50f);
        var light=new GameObject("Neutral key light").AddComponent<Light>();
        light.type=LightType.Directional;
        light.intensity=1.6f;
        light.transform.rotation=Quaternion.Euler(49,-21,0);
        var camera=new GameObject("Orthographic preview").AddComponent<Camera>();
        camera.orthographic=true;
        camera.orthographicSize=.356f;
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.18f,.23f,.24f);
        var line=GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.transform.position=new Vector3(0,-.008f,0);
        line.transform.localScale=new Vector3(3,.012f,.025f);
        var ground=new Material(Shader.Find("Universal Render Pipeline/Unlit"));ground.color=new Color(.42f,.49f,.47f);
        line.GetComponent<Renderer>().sharedMaterial=ground;
        foreach(string name in Names)
        {
            var plants=new List<GameObject>();
            foreach(bool side in new[]{false,true})
            {
                camera.transform.position=side ? new Vector3(2,.27f,0) : new Vector3(0,.27f,-2);
                camera.transform.LookAt(Vector3.up*.27f);
                var right=camera.transform.right;
                line.transform.rotation=Quaternion.Euler(0,side?90:0,0);
                for(int i=0;i<3;i++)
                {
                    var plant=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+name+Suffix[i==0?1:i==1?0:2]+".prefab"));
                    plant.transform.position=right*((i-1)*.62f);
                    plants.Add(plant);
                }
                Capture(camera,name+(side?"-side":"-front"));
                foreach(var plant in plants)Object.DestroyImmediate(plant);
                plants.Clear();
            }
        }
    }

    static void Capture(Camera camera,string name)
    {
        const int w=1350,h=510;
        var rt=new RenderTexture(w,h,24);
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        camera.targetTexture=rt; camera.Render();
        RenderTexture.active=rt; tex.ReadPixels(new Rect(0,0,w,h),0,0);
        File.WriteAllBytes(Evidence+name+".png",tex.EncodeToPNG());
        camera.targetTexture=null; RenderTexture.active=null;
        Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);
    }
}
