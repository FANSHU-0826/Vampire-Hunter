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
    const string RefitAsset = Root + "Scenes/Courtyard_CloisterV3_ContinuousRoof.asset";

    public static void Refit()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var cloister=Object.FindObjectOfType<CourtyardCloisterVisibility>();
        var lodges=GameObject.Find("Courtyard V3 - Rear stone lodges");
        if(!cloister || !lodges || File.Exists(RefitAsset))
            throw new InvalidOperationException("Expected the original courtyard cloister and rear lodges.");
        var arches=cloister.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Bay ")).OrderBy(t=>t.name).ToArray();
        var piers=cloister.transform.Cast<Transform>().Where(t=>t.name.EndsWith(" - plinth")).OrderBy(t=>t.position.x).ToArray();
        if(arches.Length!=6 || piers.Length!=7) throw new InvalidOperationException("Unexpected cloister structure.");
        var oldRoofNames=new HashSet<string> {
            "Radial rafter","Rear roof bearer","Purlin","Weathered roof board","Segmented eave","Overlapping slate courses","Roof beams",
            "Crimson sword pennant","Carved spandrel support"
        };
        var replacements=cloister.GetComponentsInChildren<Transform>().Concat(lodges.GetComponentsInChildren<Transform>())
            .Where(t=>oldRoofNames.Contains(t.name)).ToArray();
        foreach(var item in replacements)
            if(item) Object.DestroyImmediate(item.gameObject);

        var stone=lodges.GetComponentsInChildren<MeshRenderer>().First(r=>r.name=="Stone shell").sharedMaterial;
        var roof=Tint(stone,"Charcoal roof slate",new Color(.29f,.31f,.37f));
        var ashlar=Tint(stone,"Carved ashlar",new Color(.55f,.49f,.43f));
        var border=Tint(stone,"Worn fluted stone",new Color(.69f,.61f,.50f));
        var timber=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Wood.mat");
        var fabric=Tint(timber,"Deep red dyed cloth",new Color(.31f,.041f,.049f));
        var thread=Tint(timber,"Ivory embroidery",new Color(.79f,.76f,.63f));
        var gold=Tint(timber,"Muted brass braid",new Color(.49f,.30f,.11f));
        foreach(var mat in new[]{fabric,thread,gold}) mat.SetFloat("_Smoothness",.17f);
        var foreground=cloister.foreground.Where(r=>r).ToList();
        var assetMeshes=new List<Mesh>();

        // The lodging walls are the back of the cloister. Trim away the former pitched gables and chimney.
        foreach(var filter in lodges.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Stone shell" || f.name=="Arch stones and lintels"))
        {
            var old=filter.sharedMesh;
            var flat=Object.Instantiate(old);
            flat.name=filter.name+" under continuous canopy";
            float ceiling=filter.transform.parent.name=="Central lodge" ? 6f :
                filter.transform.parent.name=="West stores" ? 5.85f : 5.74f;
            var original=flat.vertices;
            var indices=flat.triangles;
            var kept=new List<int>();
            for(int i=0;i<indices.Length;i+=3)
            {
                if(original[indices[i]].y>ceiling+.015f || original[indices[i+1]].y>ceiling+.015f ||
                   original[indices[i+2]].y>ceiling+.015f) continue;
                kept.Add(indices[i]); kept.Add(indices[i+1]); kept.Add(indices[i+2]);
            }
            for(int i=0;i<original.Length;i++) original[i].y=Mathf.Min(original[i].y,5.71f);
            flat.vertices=original;
            flat.SetTriangles(kept,0);
            flat.RecalculateBounds();
            flat.RecalculateNormals();
            flat.RecalculateTangents();
            filter.sharedMesh=flat;
            assetMeshes.Add(flat);
        }

        for(int i=0;i<arches.Length;i++)
        {
            var bay=arches[i];
            foreach(var mesh in bay.GetComponentsInChildren<MeshFilter>())
            {
                var r=mesh.GetComponent<MeshRenderer>();
                r.sharedMaterial=mesh.name=="Pointed stone voussoirs" ? ashlar : border;
                if(mesh.name=="Carved stone quatrefoil")
                {
                    var socket=mesh.transform.parent;
                    var p=socket.localPosition;
                    socket.localPosition=new Vector3(p.x,p.y,-.247f);
                }
            }
            Vector3 a=piers[i].position, b=piers[i+1].position;
            a.y=b.y=12.14f;
            float span=Vector3.Distance(a,b);
            Beam(cloister.transform,"Continuous carved cornice",(a+b)*.5f-(b-a)*(.5f+.018f/span),
                (a+b)*.5f+(b-a)*(.5f+.018f/span),new Vector2(.58f,.29f),ashlar,foreground);
            Beam(cloister.transform,"Moulded upper lip",a+Vector3.up*.186f,b+Vector3.up*.186f,
                new Vector2(.71f,.10f),border,foreground);
            Mesh spandrel=CurvedSpandrel(span);
            assetMeshes.Add(spandrel);
            RenderMesh(bay,spandrel,ashlar,foreground);
        }

        foreach(var r in cloister.GetComponentsInChildren<MeshRenderer>().Where(r=>
            r.name.StartsWith("Clustered ") || r.name.StartsWith("Carved shaft ") ||
            r.name.StartsWith("Carved spandrel") || r.name.EndsWith(" - impost")))
            r.sharedMaterial=r.name.StartsWith("Carved shaft") ? border : ashlar;

        var cover=new GameObject("Continuous curved slate canopy").transform;
        cover.SetParent(cloister.transform,false);
        float[] xs={-32.47f,piers[0].position.x,piers[1].position.x,piers[2].position.x,piers[3].position.x,
            piers[4].position.x,piers[5].position.x,piers[6].position.x,-11.18f};
        var (center,radius)=CloisterRailCircle();
        float eaveRadius=radius-.43f;
        float backRadius=LodgeRadius+LodgeDepth+.30f;
        Vector3 RoofPoint(float x,float t)
        {
            float bandRadius=Mathf.Lerp(eaveRadius,backRadius,t);
            return new Vector3(x,Mathf.Lerp(12.39f,13.03f,t),ArcDepthAt(center,bandRadius,x));
        }

        // Independently culled roof bands preserve the surrounding silhouette during gameplay.
        for(int bay=0;bay<xs.Length-1;bay++)
        for(int strip=0;strip<3;strip++)
        {
            var piece=new LodgeMesh($"Slate span {bay+1} band {strip+1}");
            float start=xs[bay], end=xs[bay+1];
            float depthStart=strip/3f,depthEnd=(strip+1)/3f;
            const int rows=7;
            for(int row=0;row<rows;row++)
            {
                float t=Mathf.Lerp(depthStart,depthEnd,row/(float)rows);
                float q=Mathf.Lerp(depthStart,depthEnd,(row+1.24f)/rows);
                q=Mathf.Min(1,q);
                int columns=Mathf.CeilToInt((end-start)/.56f);
                for(int col=0;col<columns;col++)
                {
                    float a=Mathf.Lerp(start,end,col/(float)columns);
                    float b=Mathf.Lerp(start,end,(col+.979f)/columns);
                    float bump=((row+col*7+bay)%4)*.007f;
                    Vector3 lift=Vector3.up*bump;
                    piece.Prism(RoofPoint(a,t)+lift,RoofPoint(b,t)+lift,RoofPoint(b,q)+lift,
                        RoofPoint(a,q)+lift,Vector3.up*.115f);
                }
            }
            var mesh=piece.Create();
            assetMeshes.Add(mesh);
            RenderMesh(cover,mesh,roof,foreground);
        }
        for(int i=0;i<xs.Length-1;i++)
        {
            Vector3 a=RoofPoint(xs[i],0)-Vector3.up*.14f;
            Vector3 b=RoofPoint(xs[i+1],0)-Vector3.up*.14f;
            Beam(cover,"Curved timber fascia",a,b,new Vector2(.34f,.23f),timber,foreground);
        }
        foreach(float x in new[]{-32.47f,-11.18f})
            Beam(cover,"Canopy end bargeboard",RoofPoint(x,0)-Vector3.up*.069f,
                RoofPoint(x,1)-Vector3.up*.069f,new Vector2(.22f,.25f),timber,foreground);

        foreach(int i in new[]{0,2,4,6})
        {
            var foot=piers[i].position;
            var banner=new GameObject("Crimson sword standard").transform;
            banner.SetParent(cloister.transform,false);
            banner.SetPositionAndRotation(new Vector3(foot.x,12.09f,foot.z-.41f),Quaternion.LookRotation(-piers[i].forward));
            var cloth=new LodgeMesh("Tapered crimson cloth");
            cloth.Prism(new Vector3(-.42f,0,0),new Vector3(.42f,0,0),new Vector3(.375f,-1.82f,-.025f),
                new Vector3(-.375f,-1.82f,-.025f),Vector3.forward*.038f);
            cloth.Prism(new Vector3(-.375f,-1.82f,-.025f),new Vector3(.375f,-1.82f,-.025f),
                new Vector3(.012f,-2.43f,-.06f),new Vector3(-.012f,-2.43f,-.06f),Vector3.forward*.038f);
            var mesh=cloth.Create();
            assetMeshes.Add(mesh);
            RenderMesh(banner,mesh,fabric,foreground);
            Block(banner,"Sword blade",banner.TransformPoint(new Vector3(0,-.91f,-.054f)),
                new Vector3(.073f,1.22f,.031f),banner.rotation,thread,foreground);
            Block(banner,"Sword guard",banner.TransformPoint(new Vector3(0,-.63f,-.055f)),
                new Vector3(.31f,.065f,.033f),banner.rotation,thread,foreground);
            Block(banner,"Sword pommel",banner.TransformPoint(new Vector3(0,-.28f,-.046f)),
                new Vector3(.113f,.087f,.035f),banner.rotation,thread,foreground);
            Beam(banner,"Standard suspension",banner.TransformPoint(new Vector3(-.48f,.027f,0)),
                banner.TransformPoint(new Vector3(.48f,.027f,0)),new Vector2(.077f,.077f),gold,foreground);
        }

        foreach(var light in lodges.GetComponentsInChildren<Light>().Concat(cloister.GetComponentsInChildren<Light>())
                     .Where(l=>l.name=="Lodge lantern" || l.name=="Sconce - amber light"))
        {
            light.intensity *= 1.72f;
            light.range += 1.5f;
            light.color=new Color(1,.57f,.29f);
        }
        ClearCanopyBackdrop();
        cloister.foreground=foreground.ToArray();
        AssetDatabase.CreateAsset(assetMeshes[0],RefitAsset);
        foreach(var mesh in assetMeshes.Skip(1)) AssetDatabase.AddObjectToAsset(mesh,RefitAsset);
        foreach(var mat in new[]{roof,ashlar,border,fabric,thread,gold}) AssetDatabase.AddObjectToAsset(mat,RefitAsset);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save the refitted cloister.");
        Debug.Log($"REFIT PASS: continuous roof and {cloister.foreground.Length} camera-controlled renderers.");
    }

    static Mesh CurvedSpandrel(float span)
    {
        var shape=new LodgeMesh("Curved spandrel masonry");
        float half=span*.5f-.21f;
        float radius=half*1.65f;
        float shoulder=radius+.239f;
        const float top=1.872f;
        float angle=Mathf.Asin(Mathf.Min(.985f,top/shoulder));
        const int segments=14;
        for(int side=-1;side<=1;side+=2)
        for(int i=0;i<segments;i++)
        {
            Vector3 Edge(int sample)
            {
                float a=angle*sample/segments;
                return new Vector3(side*(half-radius+shoulder*Mathf.Cos(a)),
                    shoulder*Mathf.Sin(a),-.172f);
            }
            Vector3 a=Edge(i), b=Edge(i+1);
            shape.Prism(a,b,new Vector3(b.x,top,b.z),new Vector3(a.x,top,a.z),Vector3.forward*.34f);
        }
        return shape.Create();
    }

    internal static void ReplaceBlockySpandrels(CourtyardCloisterVisibility cloister)
    {
        var old=cloister.transform.Cast<Transform>()
            .Where(t=>t.name=="Arch crown infill" || t.name=="Carved spandrel support").ToArray();
        if(old.Length==0) return;
        var bays=cloister.transform.Cast<Transform>().Where(t=>t.name.StartsWith("Bay ")).OrderBy(t=>t.name).ToArray();
        var piers=cloister.transform.Cast<Transform>().Where(t=>t.name.EndsWith(" - plinth")).OrderBy(t=>t.position.x).ToArray();
        if(old.Length!=18 || bays.Length!=6 || piers.Length!=7 ||
            old.Any(item=>item.GetComponentInChildren<Collider>(true)))
            throw new InvalidOperationException("Unexpected cloister infill baseline.");
        var foreground=cloister.foreground.Where(r=>r && !old.Contains(r.transform)).ToList();
        for(int index=0;index<bays.Length;index++)
        {
            var bay=bays[index];
            var voussoirs=bay.Find("Pointed stone voussoirs").GetComponent<Renderer>();
            float span=Vector3.Distance(piers[index].position,piers[index+1].position);
            var mesh=CurvedSpandrel(span);
            AssetDatabase.AddObjectToAsset(mesh,RefitAsset);
            RenderMesh(bay,mesh,voussoirs.sharedMaterial,foreground);
        }
        foreach(var item in old) Object.DestroyImmediate(item.gameObject);
        cloister.foreground=foreground.ToArray();
        AssetDatabase.SaveAssets();
    }

    internal static void ClearCanopyBackdrop()
    {
        var backdrop=GameObject.Find("ruined-aqueduct-arches-segment");
        if(!backdrop || backdrop.GetComponentsInChildren<Collider>(true).Length!=0) return;
        Vector3 position=backdrop.transform.position;
        position.z=Mathf.Max(position.z,37.5f);
        backdrop.transform.position=position;
    }

    static Material Tint(Material source,string name,Color color)
    {
        var material=new Material(source){name=name};
        material.SetColor("_BaseColor",color);
        return material;
    }
}
