using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static partial class CourtyardCloisterV3
{
    internal const string ScenePath = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string Root = "Assets/Chapters/Courtyard/";
    const string Stonework = Root + "ThirdParty/Stonework20261111/";
    const string MeshPath = Root + "Scenes/Courtyard_CloisterV3_Meshes.asset";

    public static void Apply()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var all = Object.FindObjectsOfType<Transform>();
        var arcade = all.Where(t => t.name == "gothic-arch-bay" && Upper(t, 23.4f)).ToArray();
        var banners = all.Where(t => t.name == "Crimson cross banner" && Upper(t, 23f)).ToArray();
        var rails = all.Where(t => t.name == "balustrade-arch-stone" && t.position.y > 7.6f &&
            t.position.y < 7.8f && t.position.x > -31 && t.position.x < -12 && t.position.z < 25)
            .OrderBy(t => t.position.x).Select(t => new Vector2(t.position.x,t.position.z)).ToArray();
        if (arcade.Length != 7 || banners.Length != 4 || rails.Length < 8 || File.Exists(MeshPath))
            throw new InvalidOperationException($"Unexpected V3 baseline: arcade={arcade.Length}, banners={banners.Length}, rails={rails.Length}");

        var stone = AssetDatabase.LoadAssetAtPath<Material>(Stonework + "materials/Gothic_arch.mat");
        var trim = AssetDatabase.LoadAssetAtPath<Material>(Stonework + "materials/Gothic_column.mat");
        var roof = all.Single(t => t.name == "Loggia roof back slope").GetComponent<Renderer>().sharedMaterial;
        var wood = all.First(t => t.name == "Loggia ridge beam").GetComponent<Renderer>().sharedMaterial;
        var fittings = AssetDatabase.LoadAssetAtPath<Material>(Stonework + "materials/Balustrade_stone.mat");
        var root = new GameObject("Courtyard V3 - Curved Gothic Cloister");
        root.transform.SetParent(arcade[0].parent,false);
        var foreground = new List<Renderer>();
        var meshes = new List<Mesh>();
        Vector2 center = Fit(rails);
        float radius = rails.Average(p => (p-center).magnitude);
        float start = Angle(rails[0] - center);
        float end = Angle(rails[rails.Length - 1] - center);
        Debug.Log($"V3 FIT center={center:F3} radius={radius:F3} degrees={start*Mathf.Rad2Deg:F2}..{end*Mathf.Rad2Deg:F2} residual={rails.Max(p=>Mathf.Abs((p-center).magnitude-radius)):F3}");

        Vector3 OnArc(float step, float inset = 0)
        {
            float theta = Mathf.Lerp(start,end,step / 6f);
            return new Vector3(center.x + (radius-inset)*Mathf.Cos(theta),7,
                center.y + (radius-inset)*Mathf.Sin(theta));
        }

        for (int i=0; i<=6; i++)
        {
            Vector3 foot = OnArc(i);
            Vector3 inward = (OnArc(i,.5f)-foot).normalized;
            var yaw = Quaternion.LookRotation(inward);
            var plinth = Block(root.transform,$"Pier {i+1} - plinth",foot+Vector3.up*.23f,
                new Vector3(.96f,.46f,.75f),yaw,fittings);
            foreground.Add(plinth);
            AddAsset(root.transform,Stonework+"prefabs/stone-pillar.prefab",$"Pier {i+1} - carved stone", 
                foot+Vector3.up*.4f,2.75f,.72f,yaw,foreground);
            foreach (int side in new[]{-1,1})
            {
                Vector3 shaft=foot+yaw*new Vector3(side*.225f,0,-.13f);
                Block(root.transform,"Clustered stone shaft",shaft+Vector3.up*1.77f,
                    new Vector3(.28f,1.18f,.28f),yaw,trim,foreground,PrimitiveType.Cylinder);
                foreach(float y in new[]{.52f,.63f,2.93f,3.04f})
                    Block(root.transform,"Carved shaft collar",shaft+Vector3.up*y,
                        new Vector3(.38f,.056f,.38f),yaw,trim,foreground,PrimitiveType.Cylinder);
            }
            Block(root.transform,$"Pier {i+1} - impost",foot+Vector3.up*3.12f,
                new Vector3(.85f,.24f,.67f),yaw,trim,foreground);
        }

        for(int i=0; i<6; i++)
        {
            Vector3 a = OnArc(i);
            Vector3 b = OnArc(i+1);
            var bay = new GameObject($"Bay {i+1} - pointed arch").transform;
            bay.SetParent(root.transform);
            bay.SetPositionAndRotation((a+b)*.5f+Vector3.up*3.15f,
                Quaternion.LookRotation(Vector3.Cross(b-a,Vector3.up)));
            float span = Vector3.Distance(a,b);
            var arch = Arch(span, false);
            var molding = Arch(span,true);
            meshes.Add(arch);
            meshes.Add(molding);
            RenderMesh(bay,arch,stone,foreground);
            RenderMesh(bay,molding,trim,foreground);
            var tracery = Rosette();
            meshes.Add(tracery);
            for (int side=-1;side<=1;side+=2)
            {
                var socket=new GameObject("Carved quatrefoil").transform;
                socket.SetParent(bay,false);
                socket.localPosition=new Vector3(side*span*.388f,1.72f,.06f);
                RenderMesh(socket,tracery,trim,foreground);
                Beam(root.transform,"Carved spandrel support",
                    socket.position-Vector3.up*.31f,socket.position+Vector3.up*.39f,
                    new Vector2(.40f,.15f),stone,foreground);
            }
            Beam(root.transform, "Segmented eave",a+Vector3.up*5.22f,b+Vector3.up*5.22f,new Vector2(.30f,.21f),stone,foreground);
            if (i!=0 && i!=4 && i!=5) continue;
            // Leave the central three bays entirely open. Roof runs to the retained rear wall.
            Vector3 backA = new Vector3(a.x,12.78f,28.1f);
            Vector3 backB = new Vector3(b.x,12.78f,28.1f);
            Vector3 frontA = a + Vector3.up*5.29f;
            Vector3 frontB = b + Vector3.up*5.29f;
            Beam(root.transform,"Radial rafter",frontA,backA,new Vector2(.18f,.23f),wood,foreground);
            Beam(root.transform,"Radial rafter",frontB,backB,new Vector2(.18f,.23f),wood,foreground);
            Beam(root.transform,"Rear roof bearer",backA,backB,new Vector2(.24f,.31f),wood,foreground);
            Beam(root.transform,"Purlin",Vector3.Lerp(frontA,backA,.33f),Vector3.Lerp(frontB,backB,.33f),
                new Vector2(.20f,.21f),wood,foreground);
            Beam(root.transform,"Purlin",Vector3.Lerp(frontA,backA,.66f),Vector3.Lerp(frontB,backB,.66f),
                new Vector2(.20f,.21f),wood,foreground);
            for(int j=0;j<7;j++)
            {
                if(i==0 && (j==2 || j==4 || j==5)) continue;
                // Narrow wedge-shaped roof boards, with an irregular breach on the west end.
                float u=j/7f, v=(j+.97f)/7f;
                var plank=Panel(Vector3.Lerp(frontA,frontB,u),Vector3.Lerp(frontA,frontB,v),
                    Vector3.Lerp(backA,backB,u),Vector3.Lerp(backA,backB,v));
                meshes.Add(plank);
                RenderMesh(new GameObject("Weathered roof board"){transform={parent=root.transform}}.transform,plank,roof,foreground);
            }
        }

        var memorial = new Vector3(-16.8f,7,27.35f);
        Block(root.transform,"Memorial - stone dais",memorial+Vector3.up*.13f,
            new Vector3(1.34f,.26f,.92f),Quaternion.identity,stone);
        AddAsset(root.transform,Root+"ThirdParty/NewAssets20261111/prefabs/hooded-figure-statue.prefab",
            "Memorial - hooded hunter",memorial+Vector3.up*.26f,2f,1.05f,Quaternion.Euler(0,180,0),foreground);

        var left = OnArc(1,.20f);
        AddAsset(root.transform,Root+"ThirdParty/Ivy20261111/low-poly-ivy.prefab",
            "Ivy trailing from broken eave",left+Vector3.up*3.42f,1.7f,1.75f,Quaternion.identity,foreground);
        var right = OnArc(5,.27f);
        AddAsset(root.transform,Root+"ThirdParty/Ivy20261111/low-poly-ivy.prefab",
            "Ivy around eastern pier",right+Vector3.up*.15f,1.12f,.86f,Quaternion.identity,foreground);

        PlaceBanner(banners[0],root.transform,OnArc(0,-.44f)+Vector3.up*2.75f,.66f,foreground);
        PlaceBanner(banners[1],root.transform,OnArc(5,-.46f)+Vector3.up*2.57f,.78f,foreground);

        var brass = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Aged brass", color = new Color(.19f,.105f,.046f) };
        brass.SetFloat("_Metallic",.64f);
        brass.SetFloat("_Smoothness",.34f);
        var wax = new Material(brass) { name = "Beeswax", color = new Color(.68f,.48f,.25f) };
        wax.SetFloat("_Metallic",0);
        var flame = new Material(wax) { name = "Candle flame", color = new Color(1f,.55f,.18f) };
        flame.EnableKeyword("_EMISSION");
        flame.SetColor("_EmissionColor",new Color(4.5f,1.7f,.35f));
        foreach(int i in new[]{1,3,5})
        {
            Vector3 p=OnArc(i,.75f)+Vector3.up*2.36f;
            Block(root.transform,"Sconce - wrought iron",p,new Vector3(.105f,.44f,.105f),
                Quaternion.Euler(14,0,0),brass,foreground,PrimitiveType.Cylinder);
            Block(root.transform,"Sconce - fire",p+Vector3.up*.50f,new Vector3(.115f,.24f,.115f),
                Quaternion.identity,flame,foreground,PrimitiveType.Sphere);
            var light=LocalLight(root.transform,p+Vector3.up*.57f,7f,5.5f);
            light.name="Sconce - amber light";
        }
        Candle(root.transform,new Vector3(-27.2f,7,27.53f),brass,wax,flame);
        Candle(root.transform,new Vector3(-17.7f,7,27.43f),brass,wax,flame);
        Candle(root.transform,new Vector3(-13.1f,7,27.40f),brass,wax,flame);
        for(int i=0;i<5;i++)
        {
            Vector3 p=OnArc(.22f+i*.13f,.23f+Mathf.Sin(i*2f)*.1f);
            Block(root.transform,"Fallen masonry",p+Vector3.up*.09f,new Vector3(.29f,.18f,.23f),
                Quaternion.Euler(i*13,23*i,9*i),stone);
        }

        foreach (var old in arcade.Concat(banners).Concat(all.Where(t => t.name.StartsWith("Loggia ") ||
                 t.name == "Low-poly ivy - Loggia architrave")).ToArray())
        {
            if (old.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Unexpected collider on " + old.name);
            Object.DestroyImmediate(old.gameObject);
        }

        var visibility=root.AddComponent<CourtyardCloisterVisibility>();
        visibility.follow=Object.FindObjectsOfType<Camera>().Single(c=>c.name=="CameraRig" && c.CompareTag("MainCamera")).GetComponent<DemoCamera>();
        visibility.foreground=foreground.ToArray();
        AssetDatabase.CreateAsset(meshes[0],MeshPath);
        foreach(var mesh in meshes.Skip(1)) AssetDatabase.AddObjectToAsset(mesh,MeshPath);
        foreach(var mat in new[]{brass,wax,flame}) AssetDatabase.AddObjectToAsset(mat,MeshPath);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("V3 scene save failed.");
    }

    static void PlaceBanner(Transform source,Transform parent,Vector3 position,float scale,List<Renderer> foreground)
    {
        var banner=Object.Instantiate(source,parent);
        banner.name="Crimson sword pennant";
        banner.position=position;
        banner.localScale*=scale;
        foreground.AddRange(banner.GetComponentsInChildren<Renderer>());
    }

    static bool Upper(Transform t,float z) => t.position.x > -32 && t.position.x < -11 &&
        t.position.y >= 7 && Mathf.Abs(t.position.z-z)<.02f;

    static float Angle(Vector2 v) => Mathf.Atan2(v.y,v.x);

    static Vector2 Fit(Vector2[] points)
    {
        // Centered least squares on x²+z² = 2 cx*x + 2 cz*z + k.
        Vector2 mean=points.Aggregate(Vector2.zero,(sum,p)=>sum+p)/points.Length;
        double xx=0,xz=0,zz=0,xb=0,zb=0;
        foreach(Vector2 point in points)
        {
            Vector2 p=point-mean;
            double b=p.sqrMagnitude*.5;
            xx+=p.x*p.x; xz+=p.x*p.y; zz+=p.y*p.y;
            xb+=p.x*b; zb+=p.y*b;
        }
        double determinant=xx*zz-xz*xz;
        if(determinant<.00001) throw new InvalidOperationException("Rail anchors are collinear.");
        return mean+new Vector2((float)((xb*zz-zb*xz)/determinant),(float)((zb*xx-xb*xz)/determinant));
    }

    static void AddAsset(Transform parent,string path,string label,Vector3 foot,float height,float maxWidth,
        Quaternion rotation,List<Renderer> visibility)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!source) throw new FileNotFoundException(path);
        var item=Object.Instantiate(source,parent);
        item.name=label;
        item.transform.rotation=rotation*item.transform.rotation;
        var parts=item.GetComponentsInChildren<Renderer>();
        var b=BoundsOf(parts);
        float scale=height/b.size.y;
        float widthScale=Mathf.Min(scale,maxWidth/Mathf.Max(b.size.x,b.size.z));
        var rig = new GameObject(label+" mount").transform;
        rig.SetParent(parent,false);
        item.transform.SetParent(rig,true);
        rig.localScale=new Vector3(widthScale,scale,widthScale);
        b=BoundsOf(parts);
        rig.position+=foot-new Vector3(b.center.x,b.min.y,b.center.z);
        foreach(var collider in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
        visibility.AddRange(parts);
    }

    static Bounds BoundsOf(Renderer[] parts)
    {
        var bounds=parts[0].bounds;
        foreach(var part in parts) bounds.Encapsulate(part.bounds);
        return bounds;
    }

    static Renderer Block(Transform parent,string name,Vector3 center,Vector3 size,
        Quaternion yaw,Material material,List<Renderer> foreground=null,PrimitiveType type=PrimitiveType.Cube)
    {
        var item=GameObject.CreatePrimitive(type);
        item.name=name;
        item.transform.SetParent(parent);
        item.transform.SetPositionAndRotation(center,yaw);
        item.transform.localScale=size;
        Object.DestroyImmediate(item.GetComponent<Collider>());
        var renderer=item.GetComponent<Renderer>();
        renderer.sharedMaterial=material;
        foreground?.Add(renderer);
        return renderer;
    }

    static void Beam(Transform parent,string name,Vector3 a,Vector3 b,Vector2 section,
        Material material,List<Renderer> foreground)
    {
        Vector3 d=b-a;
        Block(parent,name,(a+b)*.5f,new Vector3(section.x,section.y,d.magnitude),
            Quaternion.LookRotation(d),material,foreground);
    }

    static void Candle(Transform parent,Vector3 foot,Material brass,Material wax,Material flame)
    {
        var upright=Quaternion.identity;
        Block(parent,"Candelabrum - foot",foot+Vector3.up*.07f,new Vector3(.33f,.07f,.33f),
            upright,brass,null,PrimitiveType.Cylinder);
        Block(parent,"Candelabrum - stem",foot+Vector3.up*.47f,new Vector3(.064f,.43f,.064f),
            upright,brass,null,PrimitiveType.Cylinder);
        for (int i=-1;i<=1;i++)
        {
            float y=.86f+(.12f*(1-Mathf.Abs(i)));
            Vector3 p=foot+new Vector3(i*.17f,y,0);
            Block(parent,"Candelabrum - branch",p+new Vector3(-i*.085f,-.05f,0),
                new Vector3(.24f,.035f,.06f),Quaternion.Euler(0,0,i*19),brass);
            Block(parent,"Beeswax candle",p+Vector3.up*.065f,new Vector3(.065f,.067f,.065f),
                upright,wax,null,PrimitiveType.Cylinder);
            Block(parent,"Candle flame",p+Vector3.up*.19f,new Vector3(.049f,.10f,.049f),
                upright,flame,null,PrimitiveType.Sphere);
        }
        LocalLight(parent,foot+new Vector3(0,1.65f,-.42f),6,6);
    }

    static Light LocalLight(Transform parent,Vector3 position,float range,float intensity)
    {
        var fixture=new GameObject("Votive warm light");
        fixture.transform.SetParent(parent);
        fixture.transform.position=position;
        var light=fixture.AddComponent<Light>();
        light.type=LightType.Point;
        light.color=new Color(1,.53f,.22f);
        light.range=range;
        light.intensity=intensity;
        return light;
    }

    static void RenderMesh(Transform parent,Mesh mesh,Material material,List<Renderer> foreground)
    {
        var item=new GameObject(mesh.name);
        item.transform.SetParent(parent,false);
        item.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=item.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        foreground.Add(renderer);
    }

    static Mesh Arch(float span,bool molding)
    {
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var indices=new List<int>();
        // Two equal circles spring from opposite imposts. Their meeting point makes the cusp.
        float half=span*.5f-.21f;
        float r=half*1.65f;
        float apex=Mathf.Acos(1f-half/r);
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<11;i++)
        {
            float start=apex*(i+(molding ? 0f : .023f))/11f;
            float end=apex*(i+1-(molding ? 0f : .023f))/11f;
            float width=molding ? .073f : .245f;
            float offset=molding ? -.045f : .012f;
            float depth=molding ? .245f : .194f;
            Vector2 Point(float t,float outward) =>
                new Vector2(side*(half-r+(r+outward)*Mathf.Cos(t)), (r+outward)*Mathf.Sin(t));
            var a=Point(start,offset);
            var b=Point(end,offset);
            var c=Point(end,offset+width);
            var d=Point(start,offset+width);
            if(i==10) { b.x=0; c.x=0; }
            Prism(vertices,uv,indices,new Vector3(a.x,a.y,-depth),new Vector3(b.x,b.y,-depth),
                new Vector3(c.x,c.y,-depth),new Vector3(d.x,d.y,-depth),Vector3.forward*depth*2);
        }
        return MakeMesh(molding ? "Raised archivolt" : "Pointed stone voussoirs",vertices,uv,indices);
    }

    static Mesh Rosette()
    {
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var indices=new List<int>();
        for (int i=0;i<40;i++)
        {
            Vector3 P(int sample,float inset)
            {
                float a=sample*Mathf.PI*2/40;
                float r=.217f+.043f*Mathf.Cos(4*a)-inset;
                return new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),-.08f);
            }
            Prism(vertices,uv,indices,P(i,0),P(i+1,0),P(i+1,.052f),P(i,.052f),Vector3.forward*.16f);
        }
        return MakeMesh("Carved stone quatrefoil",vertices,uv,indices);
    }

    static Mesh Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var indices=new List<int>();
        Prism(vertices,uv,indices,a,b,d,c,Vector3.up*.12f);
        return MakeMesh("Curved roof - wedge board",vertices,uv,indices);
    }

    static void Prism(List<Vector3> v,List<Vector2> uv,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 depth)
    {
        Vector3[] p={a,b,c,d,a+depth,b+depth,c+depth,d+depth};
        var center=p.Aggregate(Vector3.zero,(sum,value)=>sum+value)/8;
        foreach(var face in new[]{new[]{0,1,2,3},new[]{4,5,6,7},new[]{0,1,5,4},
                 new[]{1,2,6,5},new[]{2,3,7,6},new[]{3,0,4,7}})
        {
            Vector3 p0=p[face[0]],p1=p[face[1]],p2=p[face[2]],p3=p[face[3]];
            if(Vector3.Dot(Vector3.Cross(p1-p0,p2-p0),(p0+p1+p2+p3)*.25f-center)<0)
                (p1,p3)=(p3,p1);
            int n=v.Count;
            v.AddRange(new[]{p0,p1,p2,p3});
            float u=Vector3.Distance(p0,p1),w=Vector3.Distance(p0,p3);
            uv.AddRange(new[]{Vector2.zero,new Vector2(u,0),new Vector2(u,w),new Vector2(0,w)});
            t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
    }

    static Mesh MakeMesh(string name,List<Vector3> vertices,List<Vector2> uv,List<int> indices)
    {
        var mesh=new Mesh { name=name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        return mesh;
    }
}
