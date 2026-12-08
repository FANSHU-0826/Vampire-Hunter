using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class UprightFlowerWorkshop
{
    const string Source="Assets/Chapters/Courtyard/ThirdParty/Flowers20261125/";
    const string Output=Source+"prefabs/Upright/";
    const string MeshAsset=Output+"UprightFlowerStems.asset";
    const string Evidence="Evidence/flower-upright-20261125/";
    static readonly string[] Names={"Pink_flower_A","Pink_flower_B","Pink_flower_patch","Lake_grass_A","Lake_grass_B","Lake_grass_C","Geranium"};
    static Material Mat(string name)=>AssetDatabase.LoadAssetAtPath<Material>(Source+"materials/"+name+".mat");

    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!AssetDatabase.IsValidFolder(Output.TrimEnd('/'))) AssetDatabase.CreateFolder(Source+"prefabs","Upright");
        if(File.Exists(MeshAsset)) throw new InvalidOperationException("Upright assets already exist.");
        var saved=new List<Mesh>();
        for(int i=0;i<Names.Length;i++)
        {
            var flower=new GameObject(Names[i]);
            if(i==6) Geranium(flower.transform);
            else
            {
                var green=new Geometry();
                switch(i)
                {
                    case 0: Stem(flower.transform,green,Vector3.zero,new(.026f,.28f,.016f),.115f,false,"Flower pale",12); break;
                    case 1: Stem(flower.transform,green,Vector3.zero,new(-.022f,.35f,.015f),.132f,true,"Flower pink",-24); break;
                    case 2:
                        Stem(flower.transform,green,new(-.125f,0,0),new(-.16f,.23f,-.014f),.102f,true,"Flower blue",9);
                        Stem(flower.transform,green,new(.01f,0,.03f),new(0,.34f,.032f),.106f,true,"Flower blue",31);
                        Stem(flower.transform,green,new(.105f,0,.018f),new(.153f,.25f,.02f),.117f,true,"Flower blue",-9);
                        Stem(flower.transform,green,new(.012f,0,-.055f),new(.033f,.188f,-.101f),.087f,false,"Flower pale",22);
                        break;
                    case 3:
                        Stem(flower.transform,green,Vector3.zero,new(-.047f,.36f,.014f),.09f,false,"Flower pale",19);
                        Blade(green,new(.01f,0,.018f),new(.16f,.28f,.012f),.023f);
                        Blade(green,new(.01f,0,-.018f),new(.086f,.23f,-.13f),.019f);
                        break;
                    case 4:
                        Stem(flower.transform,green,new(-.022f,0,0),new(-.105f,.27f,.009f),.09f,true,"Flower pink",-14);
                        Stem(flower.transform,green,new(.022f,0,.03f),new(.079f,.43f,.037f),.115f,false,"Flower pale",10);
                        Blade(green,new(0,0,-.03f),new(.12f,.22f,-.115f),.028f);
                        break;
                    case 5:
                        Stem(flower.transform,green,new(-.05f,0,0),new(-.13f,.29f,.012f),.094f,true,"Flower pink",-12);
                        Stem(flower.transform,green,new(.02f,0,.016f),new(.018f,.42f,.052f),.105f,true,"Flower blue",26);
                        Stem(flower.transform,green,new(.06f,0,-.012f),new(.155f,.31f,-.063f),.093f,true,"Flower pink",8);
                        Blade(green,new(.05f,0,-.014f),new(.19f,.23f,-.09f),.024f);
                        Blade(green,new(-.04f,0,.014f),new(-.17f,.23f,-.075f),.019f);
                        break;
                }
                Mesh mesh=green.Create(Names[i]+" rooted stems and foliage");
                if(saved.Count==0) AssetDatabase.CreateAsset(mesh,MeshAsset); else AssetDatabase.AddObjectToAsset(mesh,MeshAsset);
                saved.Add(mesh);
                var stalks=new GameObject("Rooted stems");
                stalks.transform.SetParent(flower.transform,false);
                stalks.AddComponent<MeshFilter>().sharedMesh=mesh;
                stalks.AddComponent<MeshRenderer>().sharedMaterial=Mat("Flower leaf");
            }
            var bounds=BoundsOf(flower);
            if(Mathf.Abs(bounds.min.y)>.003f || bounds.size.y<.20f || bounds.size.y>1.2f ||
                Quaternion.Angle(flower.transform.rotation,Quaternion.identity)>.001f)
                throw new InvalidOperationException("Flower must be upright and grounded: "+Names[i]+" "+bounds);
            PrefabUtility.SaveAsPrefabAsset(flower,Output+Names[i]+".prefab");
            Object.DestroyImmediate(flower);
            Debug.Log($"UPRIGHT FLOWER {Names[i]} root=identity ground={bounds.min.y:F4} height={bounds.size.y:F3}");
        }
        AssetDatabase.SaveAssets();
        Preview();
    }

    static void Geranium(Transform parent)
    {
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source+"fbx/Geranium.fbx"),parent);
        model.name="Original upright Geranium";
        foreach(var r in model.GetComponentsInChildren<Renderer>())
            r.sharedMaterials=r.sharedMaterials.Select(_=>Mat("Geranium URP")).ToArray();
        Bounds b=BoundsOf(model);
        model.transform.localScale*=.55f/b.size.y;
        b=BoundsOf(model);
        model.transform.localPosition-=new Vector3(b.center.x,b.min.y,b.center.z);
    }

    static void Stem(Transform parent,Geometry mesh,Vector3 root,Vector3 crown,float diameter,bool pink,string material,float twist)
    {
        Vector3 Along(float t)=>Vector3.Lerp(root,crown,t)+new Vector3(.023f,0,-.014f)*Mathf.Sin(t*Mathf.PI);
        for(int idx=0;idx<9;idx++)
        {
            float a=idx/9f,b=(idx+1)/9f;
            mesh.Tube(Along(a),Along(b),Mathf.Lerp(.006f,.0027f,a),Mathf.Lerp(.006f,.0027f,b));
        }
        Blade(mesh,Along(.32f),Along(.32f)+new Vector3(-.093f,.051f,.034f),.027f);
        Blade(mesh,Along(.51f),Along(.51f)+new Vector3(.084f,.062f,.014f),.024f);
        Blade(mesh,Along(.63f),Along(.63f)+new Vector3(.017f,.049f,-.066f),.018f);
        var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"fbx/flowpink_"+(pink?"002":"001")+".fbx");
        var head=Object.Instantiate(fbx,parent);
        head.name="Original petal mesh and calyx";
        head.transform.localRotation=Quaternion.Euler(0,twist,0)*Quaternion.Euler(180,0,0);
        foreach(var r in head.GetComponentsInChildren<Renderer>())
            r.sharedMaterials=r.sharedMaterials.Select(m=>m && (m.name.Contains("004")||m.name.Contains("lakegrass"))
                ? Mat("Flower leaf") : Mat(material)).ToArray();
        var bnd=BoundsOf(head);
        head.transform.localScale*=diameter/Mathf.Max(bnd.size.x,bnd.size.z);
        bnd=BoundsOf(head);
        head.transform.position+=crown-Vector3.up*.004f-new Vector3(bnd.center.x,bnd.min.y,bnd.center.z);
    }

    static void Blade(Geometry mesh,Vector3 root,Vector3 tip,float width)
    {
        Vector3 d=tip-root;
        Vector3 side=Vector3.Cross(Vector3.up,d).normalized;
        var center=Vector3.Lerp(root,tip,.51f)+Vector3.up*.007f;
        Vector3 l=center-side*width, r=center+side*width;
        foreach(var (a,b,c) in new[]{(root,center,l),(root,r,center),(center,tip,l),(center,r,tip)})
        {
            mesh.Triangle(a,b,c);
            mesh.Triangle(c,b,a);
        }
    }

    static Bounds BoundsOf(GameObject go)
    {
        var parts=go.GetComponentsInChildren<Renderer>();
        var bounds=parts[0].bounds;
        foreach(var part in parts) bounds.Encapsulate(part.bounds);
        return bounds;
    }

    sealed class Geometry
    {
        readonly List<Vector3> vertices=new();
        readonly List<int> indices=new();
        public void Triangle(Vector3 a,Vector3 b,Vector3 c) {
            int n=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);
            indices.Add(n);indices.Add(n+1);indices.Add(n+2);
        }
        public void Tube(Vector3 a,Vector3 b,float r0,float r1)
        {
            Vector3 u=Vector3.Cross((b-a).normalized,Vector3.forward).normalized;
            Vector3 v=Vector3.Cross((b-a).normalized,u);
            Vector3 Point(float t)=>u*Mathf.Cos(t)+v*Mathf.Sin(t);
            for(int i=0;i<8;i++)
            {
                Vector3 p=Point(i*Mathf.PI*.25f),q=Point((i+1)*Mathf.PI*.25f);
                Triangle(a+p*r0,a+q*r0,b+q*r1);
                Triangle(a+p*r0,b+q*r1,b+p*r1);
            }
        }
        public Mesh Create(string name)
        {
            var mesh=new Mesh{name=name};
            for(int i=0;i<vertices.Count;i++)
            {
                var p=vertices[i];
                vertices[i]=new Vector3(p.x,Mathf.Max(0,p.y),p.z);
            }
            mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();return mesh;
        }
    }

    public static void Preview()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        Directory.CreateDirectory(Evidence);
        var sun=new GameObject("Preview sun").AddComponent<Light>();
        sun.type=LightType.Directional;sun.intensity=1.45f;sun.transform.rotation=Quaternion.Euler(52,-20,0);
        var fill=new GameObject("Preview fill").AddComponent<Light>();
        fill.type=LightType.Directional;fill.intensity=.42f;fill.transform.rotation=Quaternion.Euler(24,142,0);
        var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.transform.localScale=new Vector3(3,1,3);
        var surface=new Material(Shader.Find("Universal Render Pipeline/Lit"));surface.color=new Color(.29f,.32f,.31f);
        floor.GetComponent<Renderer>().sharedMaterial=surface;
        var cam=new GameObject("Preview camera").AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.15f,.20f,.23f);
        cam.orthographic=true;
        var line=new List<GameObject>();
        for(int i=0;i<Names.Length;i++)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Output+Names[i]+".prefab");
            var plant=Object.Instantiate(prefab);
            plant.transform.position=new Vector3((i-3)*.65f,0,0);
            plant.transform.rotation=Quaternion.Euler(0,i*31,0);
            line.Add(plant);
        }
        cam.transform.position=new Vector3(0,1.04f,-3.5f);
        cam.transform.LookAt(new Vector3(0,.25f,0));
        Render(cam,"row",1680,475,.69f);
        foreach(var plant in line) Object.DestroyImmediate(plant);
        for(int i=0;i<Names.Length;i++)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Output+Names[i]+".prefab");
            var plant=Object.Instantiate(prefab);
            var bounds=BoundsOf(plant);
            Vector3 target=Vector3.up*(bounds.size.y*.49f);
            cam.transform.position=target+new Vector3(.72f,.19f,-1.23f);
            cam.transform.LookAt(target);
            Render(cam,Names[i]+"-single",620,620,Mathf.Max(bounds.size.y,bounds.size.x)*.66f);
            Object.DestroyImmediate(plant);
            var cluster=new List<GameObject>();
            for(int j=0;j<4;j++)
            {
                var instance=Object.Instantiate(prefab);
                instance.transform.position=new Vector3((j%2-.5f)*.24f,0,(j/2-.5f)*.21f);
                instance.transform.rotation=Quaternion.Euler(0,j*71f,0);
                instance.transform.localScale*=.81f+j*.05f;
                cluster.Add(instance);
            }
            cam.transform.position=target+new Vector3(.9f,.46f,-1.34f);
            cam.transform.LookAt(target*.84f);
            Render(cam,Names[i]+"-cluster",620,620,Mathf.Max(.43f,bounds.size.y*.8f));
            foreach(var instance in cluster)Object.DestroyImmediate(instance);
        }
    }

    static void Render(Camera camera,string name,int width,int height,float size)
    {
        camera.orthographicSize=size;
        var rt=new RenderTexture(width,height,24);
        var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        camera.targetTexture=rt;
        camera.Render();
        RenderTexture.active=rt;
        tex.ReadPixels(new Rect(0,0,width,height),0,0);
        File.WriteAllBytes(Evidence+name+".png",tex.EncodeToPNG());
        camera.targetTexture=null;RenderTexture.active=null;
        Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);
    }
}
