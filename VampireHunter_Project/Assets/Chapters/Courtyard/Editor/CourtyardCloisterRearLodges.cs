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
    const string LodgeAsset = Root + "Scenes/Courtyard_CloisterV3_RearLodges.asset";
    const float LodgeRadius = 56.50f;
    const float LodgeDepth = 2.65f;
    const float LodgeGround = 7f;

    static (Vector2 center, float radius) CloisterRailCircle()
    {
        var rails=Object.FindObjectsOfType<Transform>().Where(t=>t.name=="balustrade-arch-stone" &&
            t.position.y>7.6f && t.position.y<7.8f && t.position.x>-31 && t.position.x<-12 && t.position.z<25)
            .OrderBy(t=>t.position.x).Select(t=>new Vector2(t.position.x,t.position.z)).ToArray();
        if (rails.Length<8) throw new InvalidOperationException("Missing western cloister railing anchors.");
        var center=Fit(rails);
        return (center, rails.Average(p=>(p-center).magnitude));
    }

    static float ArcDepthAt(Vector2 center, float radius, float x)
    {
        float offset=x-center.x;
        return center.y+Mathf.Sqrt(radius*radius-offset*offset);
    }

    public static void BuildRearLodges()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var cloister = Object.FindObjectOfType<CourtyardCloisterVisibility>();
        var original = Object.FindObjectsOfType<Transform>().Where(t => t.name == "Ruins kit Wall2" &&
            t.position.x > -32 && t.position.x < -11 && t.position.y > 7 &&
            Mathf.Abs(t.position.z - 28.2f) < .1f).ToArray();
        if (!cloister || original.Length != 4 || original.Any(t=>t.GetComponentInChildren<Collider>(true)) ||
            File.Exists(LodgeAsset))
            throw new InvalidOperationException("Expected four collider-free rear wall fragments and an unmodified V3 lodge site.");

        var (center, railRadius)=CloisterRailCircle();
        Debug.Log($"CONCENTRIC center={center:F3} front={railRadius:F3} facade={LodgeRadius:F3} rear={LodgeRadius+LodgeDepth:F3}");
        var wall = original[0].GetComponentInChildren<Renderer>().sharedMaterial;
        var trim = AssetDatabase.LoadAssetAtPath<Material>(Stonework + "materials/Balustrade_stone.mat");
        var timber = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Wood.mat");
        var slate = new Material(wall) { name = "Weathered charcoal slate" };
        slate.SetColor("_BaseColor", new Color(.33f,.37f,.44f));
        slate.SetFloat("_Smoothness", .28f);
        var iron = new Material(timber) {name="Blackened iron"};
        iron.SetColor("_BaseColor", new Color(.12f,.105f,.095f));
        iron.SetFloat("_Metallic", .75f);
        var flame = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Material>().Single(m=>m.name=="Candle flame");
        var root = new GameObject("Courtyard V3 - Rear stone lodges").transform;
        root.SetParent(cloister.transform.parent, false);
        var roofRenderers = new List<Renderer>();
        var assets = new List<Mesh>();

        float[] joins = {-32.15f,-25.9f,-18.35f,-11.5f};
        float[] heights = {5.85f,6.00f,5.74f};
        for(int i=0;i<3;i++)
        {
            var lodge = new GameObject(new[]{"West stores","Central lodge","East sacristy"}[i]).transform;
            lodge.SetParent(root,false);
            lodge.position = new Vector3(joins[i],LodgeGround,0);
            float w=joins[i+1]-joins[i], eave=heights[i];
            float peak=eave+1.74f;
            var masonry = new LodgeMesh("Stone shell", .40f);
            var moulding = new LodgeMesh("Arch stones and lintels");
            var doors = new LodgeMesh("Oak doors and shutters");
            var metal = new LodgeMesh("Iron fittings");
            var tiles = new LodgeMesh("Overlapping slate courses");
            var beams = new LodgeMesh("Roof beams");
            float door=w*(i==1 ? .51f : .27f);
            float half=i==1 ? .83f : .66f;
            const float spring=1.93f;
            const float wallThickness=.40f;
            masonry.Box(0,0,0,door-half,eave,wallThickness);
            masonry.Box(door+half,0,0,w,eave,wallThickness);
            masonry.Box(door-half,spring+half,0,door+half,eave,wallThickness);
            const int slices=12;
            for(int k=0;k<slices;k++)
            {
                float a=Mathf.PI*k/slices, b=Mathf.PI*(k+1)/slices;
                Vector3 P(float theta,float radius,float z)=>new Vector3(door+radius*Mathf.Cos(theta),spring+radius*Mathf.Sin(theta),z);
                var p=P(a,half,0); var q=P(b,half,0);
                masonry.Prism(p,q,new Vector3(q.x,spring+half,0),new Vector3(p.x,spring+half,0),Vector3.forward*wallThickness);
                moulding.Prism(P(a+.008f,half,-.11f),P(b-.008f,half,-.11f),
                    P(b-.008f,half+.24f,-.11f),P(a+.008f,half+.24f,-.11f),Vector3.forward*.22f);
            }
            foreach(int side in new[]{-1,1})
            {
                float post=door+side*(half+.12f);
                moulding.Box(post-.13f,0,-.12f,post+.13f,spring,.16f);
                moulding.Box(post-.16f,spring-.09f,-.15f,post+.16f,spring+.045f,.19f);
            }
            for(int k=0;k<9;k++)
            {
                float x=door-half+2*half*k/9;
                float next=x+2*half/9;
                float Top(float u) => spring+Mathf.Sqrt(Mathf.Max(0,half*half-(u-door)*(u-door)))+.018f;
                doors.Prism(new Vector3(x,.05f,.265f),new Vector3(next-.014f,.05f,.265f),
                    new Vector3(next-.014f,Top(next-.014f),.265f),new Vector3(x,Top(x),.265f),Vector3.forward*.12f);
            }
            foreach(float y in new[]{.62f,1.57f})
                metal.Box(door-half+.08f,y,.235f,door+half-.08f,y+.085f,.274f);
            metal.Box(door+.21f,1.04f,.182f,door+.32f,1.17f,.27f);

            // The remaining shell overlaps the floor, preventing a visible seam along the terrace.
            masonry.Box(0,-.12f,LodgeDepth-wallThickness,w,eave,LodgeDepth);
            foreach(float x in new[]{0f,w-wallThickness})
            {
                masonry.Box(x,-.12f,0,x+wallThickness,eave,LodgeDepth);
                masonry.Prism(new Vector3(x,eave,0),new Vector3(x,peak-.04f,LodgeDepth/2-.06f),
                    new Vector3(x,peak-.04f,LodgeDepth/2+.06f),new Vector3(x,eave,LodgeDepth),Vector3.right*wallThickness);
            }
            // Deep timber shutters, stone sills and upper vents give each frontage a different rhythm.
            foreach(float window in (i==1 ? new[]{w*.19f,w*.81f} : new[]{w*.62f,w*.82f}))
            {
                moulding.Box(window-.43f,2.25f,-.18f,window+.43f,3.48f,.04f);
                doors.Box(window-.32f,2.37f,-.203f,window+.32f,3.34f,-.15f);
                for(int slat=-2;slat<=2;slat++)
                    doors.Box(window+slat*.12f-.018f,2.39f,-.23f,window+slat*.12f+.018f,3.32f,-.19f);
                moulding.Box(window-.49f,2.23f,-.25f,window+.49f,2.35f,.03f);
            }
            foreach(float x in new[]{.10f,w-.30f})
            {
                for(int k=0;k<12;k++)
                {
                    float course=k*.43f;
                    float step=k%2==0 ? .45f : .32f;
                    moulding.Box(x-.055f,course,-.13f,x+step,course+.37f,.04f);
                }
            }
            moulding.Box(0,.04f,-.10f,w,.27f,0);
            beams.Box(-.16f,eave-.13f,-.25f,w+.16f,eave+.03f,.04f);

            // Individual slate profiles overlap on both slopes, with a staggered seam pattern.
            for(int side=0;side<2;side++)
            {
                float outer=side==0 ? -.44f : LodgeDepth+.39f;
                float ridge=LodgeDepth/2;
                for(int row=0;row<9;row++)
                {
                    float t=row/9f, end=Mathf.Min(1,t+.142f);
                    float z0=Mathf.Lerp(outer,ridge,t),z1=Mathf.Lerp(outer,ridge,end);
                    float y0=Mathf.Lerp(eave,peak,t),y1=Mathf.Lerp(eave,peak,end);
                    for(float x=-.15f-(row%2)*.26f;x<w+.15f;x+=.54f)
                    {
                        float a=Mathf.Max(-.15f,x),b=Mathf.Min(w+.15f,x+.525f);
                        if (b-a < .015f) continue;
                        float bump=((row + Mathf.RoundToInt(x*15)+150)%3)*.012f;
                        tiles.Prism(new Vector3(a,y0+bump,z0),new Vector3(b,y0+bump,z0),
                            new Vector3(b,y1+bump,z1),new Vector3(a,y1+bump,z1),Vector3.up*.078f);
                    }
                }
            }
            tiles.Box(-.16f,peak-.01f,LodgeDepth/2-.13f,w+.16f,peak+.135f,LodgeDepth/2+.13f);
            if(i==1)
            {
                masonry.Box(w*.68f,peak-.75f,2.9f,w*.68f+.79f,peak+.93f,3.63f);
                moulding.Box(w*.68f-.11f,peak+.89f,2.80f,w*.68f+.90f,peak+1.07f,3.74f);
            }
            SaveLodgeMesh(lodge,masonry,wall,assets,center);
            SaveLodgeMesh(lodge,moulding,trim,assets,center);
            SaveLodgeMesh(lodge,doors,timber,assets,center);
            SaveLodgeMesh(lodge,metal,iron,assets,center);
            roofRenderers.Add(SaveLodgeMesh(lodge,tiles,slate,assets,center));
            roofRenderers.Add(SaveLodgeMesh(lodge,beams,timber,assets,center));
            var lamp = lodge.position + new Vector3(door+half+.43f,2.13f,-.18f);
            lamp.z = ArcDepthAt(center,LodgeRadius+lamp.z,lamp.x);
            Block(lodge,"Wall lantern - mounting bracket",lamp,new Vector3(.12f,.12f,.29f),Quaternion.identity,iron);
            Block(lodge,"Wall lantern - fire",lamp+new Vector3(0,.14f,-.17f),new Vector3(.14f,.29f,.14f),
                Quaternion.identity,flame,null,PrimitiveType.Sphere);
            LocalLight(lodge,lamp+new Vector3(0,.25f,-.52f),5.4f,i==1 ? 4.8f : 3.3f).name="Lodge lantern";
        }

        var footprints = new GameObject("Closed lodge footprints").transform;
        footprints.SetParent(root,false);
        for(int i=0;i<3;i++)
        for(int section=0;section<4;section++)
        {
            float a=Mathf.Lerp(joins[i],joins[i+1],section/4f);
            float b=Mathf.Lerp(joins[i],joins[i+1],(section+1)/4f);
            Vector2 radialA = new Vector2(a-center.x,ArcDepthAt(center,LodgeRadius,a)-center.y).normalized;
            Vector2 radialB = new Vector2(b-center.x,ArcDepthAt(center,LodgeRadius,b)-center.y).normalized;
            Vector2 direction=(radialA+radialB).normalized;
            Vector2 midpoint=center+direction*(LodgeRadius+LodgeDepth*.5f);
            var footprint = new GameObject("Lodge wall and navigation boundary").transform;
            footprint.SetParent(footprints,false);
            footprint.SetPositionAndRotation(new Vector3(midpoint.x,LodgeGround+2.6f,midpoint.y),
                Quaternion.LookRotation(new Vector3(direction.x,0,direction.y)));
            var shell = footprint.gameObject.AddComponent<BoxCollider>();
            float width=(radialB-radialA).magnitude*(LodgeRadius+LodgeDepth)+.05f;
            shell.size = new Vector3(width,5.2f,LodgeDepth);
            var carve = footprint.gameObject.AddComponent<NavMeshObstacle>();
            carve.shape=NavMeshObstacleShape.Box;
            carve.size=shell.size;
            carve.carving=true;
        }

        // These buildings sit behind the playable strip. Only roof geometry can overhang it.
        Undo.RecordObject(cloister,"Register lodge roof occluders");
        cloister.foreground=cloister.foreground.Concat(roofRenderers).ToArray();

        foreach(var fragment in original)
            Object.DestroyImmediate(fragment.gameObject);
        AssetDatabase.CreateAsset(assets[0],LodgeAsset);
        foreach(var mesh in assets.Skip(1)) AssetDatabase.AddObjectToAsset(mesh,LodgeAsset);
        foreach(var mat in new[]{slate,iron}) AssetDatabase.AddObjectToAsset(mat,LodgeAsset);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the lodge scene.");
        Debug.Log("LODGE PASS saved three textured shells and localized navigation obstacle");
    }

    static Renderer SaveLodgeMesh(Transform lodge,LodgeMesh shape,Material material,List<Mesh> assets,Vector2 center)
    {
        var mesh = shape.Create();
        var geometry = mesh.vertices;
        for(int i=0;i<geometry.Length;i++)
            geometry[i].z=ArcDepthAt(center,LodgeRadius+geometry[i].z,lodge.position.x+geometry[i].x);
        mesh.vertices=geometry;
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        assets.Add(mesh);
        var child = new GameObject(mesh.name);
        child.transform.SetParent(lodge,false);
        child.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        return renderer;
    }

    sealed class LodgeMesh
    {
        readonly string name;
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<int> indices = new();
        readonly float textureScale;
        public LodgeMesh(string name,float textureScale=1f)
        {
            this.name=name;
            this.textureScale=textureScale;
        }
        public void Box(float x,float y,float z,float u,float v,float w)
        {
            int count=textureScale<1f ? Mathf.Max(1,Mathf.CeilToInt((u-x)/1.10f)) : 1;
            for(int section=0;section<count;section++)
            {
                float a=Mathf.Lerp(x,u,section/(float)count), b=Mathf.Lerp(x,u,(section+1f)/count);
                Prism(new Vector3(a,y,z),new Vector3(b,y,z),new Vector3(b,v,z),new Vector3(a,v,z),
                    Vector3.forward*(w-z));
            }
        }
        public void Prism(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 depth)
        {
            CourtyardCloisterV3.Prism(vertices,uv,indices,a,b,c,d,depth);
        }
        public Mesh Create() => MakeMesh(name,vertices,uv.Select(point=>point*textureScale).ToList(),indices);
    }
}
