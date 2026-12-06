using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class BuildThroneRoom
{
    static Mesh RibMesh(string name, float halfSpan, float rise, float width, float depth)
    {
        const int segments = 48, section = 8;
        List<Vector3> points = new List<Vector3>();
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            bool right = t > 0.5f;
            float u = right ? (t - 0.5f) * 2f : t * 2f;
            Vector3 a = right ? new Vector3(0, rise, 0) : new Vector3(-halfSpan, 0, 0);
            Vector3 b = right ? new Vector3(halfSpan * 0.86f, rise * 0.82f, 0) : new Vector3(-halfSpan * 0.86f, rise * 0.82f, 0);
            Vector3 c = right ? new Vector3(halfSpan, 0, 0) : new Vector3(0, rise, 0);
            points.Add((1-u)*(1-u)*a + 2*(1-u)*u*b + u*u*c);
        }
        Vector2[] profile = {
            new Vector2(-0.36f,-0.5f), new Vector2(0.36f,-0.5f), new Vector2(0.5f,-0.34f), new Vector2(0.5f,0.34f),
            new Vector2(0.36f,0.5f), new Vector2(-0.36f,0.5f), new Vector2(-0.5f,0.34f), new Vector2(-0.5f,-0.34f)
        };
        List<Vector3> vertices = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> triangles = new List<int>();
        float distance = 0;
        for (int i = 0; i <= segments; i++)
        {
            Vector3 tangent = (points[Mathf.Min(i+1,segments)] - points[Mathf.Max(i-1,0)]).normalized;
            Vector3 across = Vector3.Cross(Vector3.forward, tangent).normalized;
            if (i > 0) distance += Vector3.Distance(points[i], points[i-1]);
            for (int j = 0; j < section; j++)
            {
                vertices.Add(points[i] + across * profile[j].x * width + Vector3.forward * profile[j].y * depth);
                uv.Add(new Vector2(j / (float)section, distance * 0.5f));
                if (i == segments) continue;
                int a = i*section+j, b = i*section+(j+1)%section;
                triangles.AddRange(new[]{a,b,a+section,b,b+section,a+section});
            }
        }
        Mesh mesh = new Mesh(); mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return StoreRoomMesh(name, mesh);
    }

    static Mesh MouldingMesh(string name, float radius, float height)
    {
        const int sides = 12;
        Vector2[] rings = {new Vector2(1,0),new Vector2(1,0.12f),new Vector2(0.84f,0.20f),new Vector2(0.84f,0.32f),new Vector2(0.68f,0.45f),new Vector2(0.63f,0.85f),new Vector2(0.58f,1)};
        List<Vector3> v = new List<Vector3>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
        for (int row = 0; row < rings.Length; row++)
        for (int i = 0; i <= sides; i++)
        {
            float a = i * Mathf.PI*2/sides;
            v.Add(new Vector3(Mathf.Cos(a)*radius*rings[row].x,rings[row].y*height,Mathf.Sin(a)*radius*rings[row].x));
            uv.Add(new Vector2(i/(float)sides,rings[row].y));
            if(row==rings.Length-1||i==sides)continue;
            int n=row*(sides+1)+i;
            t.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});
        }
        Mesh mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        return StoreRoomMesh(name,mesh);
    }

    static Mesh BevelledLancet(string name, float width, float height, float thickness)
    {
        List<Vector2> outline=LancetOutline(width,height);
        int n=outline.Count;
        List<Vector3> v=new List<Vector3>();List<Vector2> uv=new List<Vector2>();List<int> t=new List<int>();
        for(int ring=0;ring<4;ring++)
        foreach(Vector2 p in outline)
        {
            float inset=ring==0||ring==3?0.94f:1f;
            float z=ring==0?-thickness/2:ring==1?-thickness*0.25f:ring==2?thickness*0.25f:thickness/2;
            Vector3 point=new Vector3(p.x*inset,(p.y-height*0.5f)*inset+height*0.5f,z);
            v.Add(point);uv.Add(new Vector2(p.x/(width*2)+0.5f,p.y/height));
        }
        for(int ring=0;ring<3;ring++)for(int i=0;i<n;i++)
        {
            int a=ring*n+i,b=ring*n+(i+1)%n;
            t.AddRange(new[]{a,a+n,b,b,a+n,b+n});
        }
        int front=v.Count;v.Add(new Vector3(0,height*0.5f,-thickness/2));uv.Add(new Vector2(0.5f,0.5f));
        int back=v.Count;v.Add(new Vector3(0,height*0.5f,thickness/2));uv.Add(new Vector2(0.5f,0.5f));
        for(int i=0;i<n;i++){int next=(i+1)%n;t.AddRange(new[]{front,next,i,back,3*n+i,3*n+next});}
        Mesh mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        return StoreRoomMesh(name,mesh);
    }

    static void ApplyDetailPass(Material stone, Material brass)
    {
        Material dressed=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath+"/M_InteriorStone.mat");
        Mesh baseMesh=MouldingMesh("ColumnFootMoulding",0.82f,0.52f);
        Mesh capMesh=MouldingMesh("ColumnCapitalMoulding",0.71f,0.45f);
        Mesh arcade=RibMesh("AislePointedArcade",3.25f,2.3f,0.28f,0.40f);
        Mesh nave=RibMesh("NavePointedRib",11.5f,5.5f,0.34f,0.46f);
        foreach(GameObject column in Object.FindObjectsOfType<GameObject>())
        {
            if(!column.name.StartsWith("Aisle Carved Stone Column ")||column.name.Contains("Mesh"))continue;
            int side=column.transform.position.x<0?-1:1;
            column.transform.position=new Vector3(side*11.5f,0,column.transform.position.z);
            column.transform.localScale=new Vector3(1f,7.6f/8.7f,1f);
            Vector3 foot=column.transform.position;
            RoomSurface(column.name+" Plinth",baseMesh,dressed,foot,Quaternion.identity);
            RoomSurface(column.name+" Capital",capMesh,dressed,foot+Vector3.up*7.6f,Quaternion.Euler(180,0,0));
        }
        for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++)
            RoomSurface("Aisle Stone Arcade "+side+" "+i,arcade,dressed,new Vector3(side*11.5f,7.25f,-9.75f+i*6.5f),Quaternion.Euler(0,90,0));
        for(int i=0;i<3;i++)
            RoomSurface("Nave Vault Rib "+i,nave,dressed,new Vector3(0,7.4f,i*6.5f),Quaternion.identity);
        Mesh apse=RibMesh("SanctuaryPointedArch",5.3f,3.8f,0.38f,0.50f);
        RoomSurface("Throne Sanctuary Arch",apse,dressed,new Vector3(0,7.35f,12.6f),Quaternion.identity);
        Mesh rearArch=RibMesh("RearApsePointedArch",8.8f,3.0f,0.32f,0.42f);
        RoomSurface("Rear Apse Connecting Arch",rearArch,dressed,new Vector3(0,10.1f,16.6f),Quaternion.identity);
        foreach(GameObject column in Object.FindObjectsOfType<GameObject>())
        {
            if(column.name.StartsWith("Apse Column ")&&!column.name.Contains("Mesh"))
            {
                RoomSurface(column.name+" Plinth",baseMesh,dressed,column.transform.position,Quaternion.identity);
                RoomSurface(column.name+" Capital",capMesh,dressed,column.transform.position+Vector3.up*10.3f,Quaternion.Euler(180,0,0));
            }
            if(!column.name.StartsWith("Throne Sanctuary Column ")||column.name.Contains("Mesh"))continue;
            RoomSurface(column.name+" Plinth",baseMesh,dressed,column.transform.position,Quaternion.identity);
            RoomSurface(column.name+" Capital",capMesh,dressed,column.transform.position+Vector3.up*6.8f,Quaternion.Euler(180,0,0));
        }
        RefineExistingChair(brass);
        ConfigureCharacterPresentation();
        RefineClothMaterial();
    }

    static void RefineExistingChair(Material brass)
    {
        GameObject root=GameObject.Find("Throne and Blood Source");
        if(root==null)return;
        foreach(string name in new[]{"Throne Carved Back","Throne Recessed Leather","Throne Back Crest Rail","Throne Fine Inlay -1","Throne Fine Inlay 1"})
        {GameObject go=GameObject.Find(name);if(go!=null)Object.DestroyImmediate(go);}
        Material wood=EbonyWood();
        Material leather=MakeMaterial("M_ThroneOxbloodLeather",new Color(0.21f,0.052f,0.064f),0,0.36f);
        RoomSurface("Throne Pointed Carved Back",BevelledLancet("ThronePointedBack",1.28f,3.42f,0.28f),wood,new Vector3(0,1.08f,12.24f),Quaternion.identity,root.transform);
        RoomSurface("Throne Pointed Leather Inset",BevelledLancet("ThronePointedCushion",1.02f,2.82f,0.15f),leather,new Vector3(0,1.3f,12.065f),Quaternion.identity,root.transform);
        foreach(int side in new[]{-1,1})
        {
            GameObject post=GameObject.Find("Throne Carved Upright "+side);
            if(post!=null){post.transform.position=new Vector3(side*1.3f,0.72f,12.2f);post.transform.localScale=Vector3.one*0.76f;}
            GameObject arm=GameObject.Find("Throne Armrest "+side);
            if(arm!=null)arm.transform.position=new Vector3(side*0.70f,1.78f,11.4f);
            GameObject support=GameObject.Find("Throne Arm Support "+side);
            if(support!=null){support.transform.localScale=Vector3.one*0.73f;support.transform.position=new Vector3(side*0.70f,0.72f,10.96f);}
        }
        GameObject seat=GameObject.Find("Throne Oxblood Seat");if(seat!=null)seat.transform.position=new Vector3(0,1.32f,11.45f);
        GameObject frame=GameObject.Find("Throne Seat Frame");if(frame!=null)frame.transform.position=new Vector3(0,1.13f,11.6f);
        GameObject relic=GameObject.Find("Blood Source Rune Relic");if(relic!=null){relic.transform.position+=new Vector3(0,-0.15f,0);relic.transform.localScale*=0.75f;}
    }

    static void ConfigureCharacterPresentation()
    {
        GameObject mentor=GameObject.Find("Elias Voss");
        GameObject player=GameObject.Find("Player Hunter");
        if(mentor!=null){ThroneRoomPresentation p=mentor.AddComponent<ThroneRoomPresentation>();p.mentor=true;}
        if(player!=null)player.AddComponent<ThroneRoomPresentation>();
    }

    static void RefineClothMaterial()
    {
        const string path=MaterialPath+"/FineBurgundyWeave.asset";
        Texture2D fabric=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(fabric==null)
        {
            const int w=512,h=2048;
            fabric=new Texture2D(w,h,TextureFormat.RGBA32,true);fabric.name="FineBurgundyWeave";
            Color[] pixels=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float u=x/(float)(w-1),v=y/(float)(h-1),edge=Mathf.Min(u,1-u);
                float grain=Mathf.PerlinNoise(x*0.65f,y*0.65f),wear=Mathf.PerlinNoise(u*8+7,v*23+1);
                float thread=(x+y)%2==0?0.97f:1.03f;
                Color c=new Color(0.235f,0.061f,0.074f)*(0.86f+grain*0.17f+wear*0.09f)*thread;
                bool border=edge>0.035f&&edge<0.043f||edge>0.073f&&edge<0.079f;
                float knot=Mathf.Abs(Mathf.Sin(v*220f+u*20f));
                if(border||(edge>0.047f&&edge<0.067f&&knot>0.8f))c=Color.Lerp(c,new Color(0.35f,0.27f,0.15f),0.65f);
                c.a=edge<0.008f+Mathf.PerlinNoise(v*100,3)*0.008f?0:1;
                pixels[y*w+x]=c;
            }
            fabric.SetPixels(pixels);fabric.Apply();fabric.wrapMode=TextureWrapMode.Clamp;fabric.anisoLevel=8;AssetDatabase.CreateAsset(fabric,path);
        }
        Material runner=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath+"/M_WornBurgundyRunner.mat");
        if(runner!=null){runner.mainTexture=fabric;runner.SetFloat("_Glossiness",0.10f);EditorUtility.SetDirty(runner);}
    }

    static void BuildGothicRose(Vector3 center, Material stone, Material brass)
    {
        const string path=MaterialPath+"/RoseMosaicGlassV2.asset";
        Texture2D glass=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(glass==null)
        {
            const int size=512;
            glass=new Texture2D(size,size,TextureFormat.RGBA32,true);glass.name="RoseMosaicGlass";
            Color[] pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=x/(float)(size-1)*2-1,v=y/(float)(size-1)*2-1;
                float radius=Mathf.Sqrt(u*u+v*v),angle=Mathf.Atan2(v,u);
                Vector2 p=new Vector2(u,v)*13f;
                int gx=Mathf.FloorToInt(p.x),gy=Mathf.FloorToInt(p.y);
                float first=100,second=100,cell=0;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++)
                {
                    int a=gx+dx,b=gy+dy;
                    float hash=Mathf.Repeat(Mathf.Sin(a*127.1f+b*311.7f)*43758.54f,1f);
                    float hash2=Mathf.Repeat(Mathf.Sin(a*269.5f+b*183.3f)*14375.51f,1f);
                    float d=(p-new Vector2(a+0.22f+hash*0.56f,b+0.22f+hash2*0.56f)).sqrMagnitude;
                    if(d<first){second=first;first=d;cell=hash;}else if(d<second)second=d;
                }
                float petal=Mathf.Cos(angle*6f)*0.5f+0.5f;
                Color ruby=new Color(0.34f,0.042f,0.07f),blue=new Color(0.035f,0.15f,0.23f),amber=new Color(0.35f,0.23f,0.095f);
                Color c=Color.Lerp(blue,ruby,Mathf.SmoothStep(0.15f,0.85f,petal));
                if(radius<0.22f||radius>0.84f)c=Color.Lerp(amber,ruby,cell*0.5f);
                c*=0.7f+cell*0.45f;
                float lead=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.012f,0.075f,second-first));
                pixels[y*size+x]=Color.Lerp(new Color(0.025f,0.026f,0.03f),c,lead);
            }
            glass.SetPixels(pixels);glass.Apply();glass.wrapMode=TextureWrapMode.Clamp;glass.anisoLevel=4;AssetDatabase.CreateAsset(glass,path);
        }
        Material glazing=MakeMaterial("M_RoseMosaicGlass",Color.white,0.05f,0.52f,new Color(0.9f,0.9f,0.9f));
        glazing.mainTexture=glass;glazing.SetTexture("_EmissionMap",glass);
        const int segments=128;
        Vector3[] vtx=new Vector3[segments+1];Vector2[] uv=new Vector2[segments+1];int[] triangles=new int[segments*3];
        uv[0]=new Vector2(0.5f,0.5f);
        for(int i=0;i<segments;i++)
        {
            float a=i*Mathf.PI*2/segments;
            vtx[i+1]=new Vector3(Mathf.Cos(a)*2.55f,Mathf.Sin(a)*2.55f,0);
            uv[i+1]=new Vector2(Mathf.Cos(a)*0.5f+0.5f,Mathf.Sin(a)*0.5f+0.5f);
            triangles[i*3]=0;triangles[i*3+1]=(i+1)%segments+1;triangles[i*3+2]=i+1;
        }
        Mesh disk=new Mesh{vertices=vtx,uv=uv,triangles=triangles};disk.RecalculateNormals();
        RoomSurface("Rose Mosaic Glazing",StoreRoomMesh("RoseGlazingDisk",disk),glazing,center,Quaternion.identity);
        Material leadMaterial=MakeMaterial("M_RoseLead",new Color(0.13f,0.11f,0.085f),0.65f,0.29f);
        RoomSurface("Rose Carved Stone Surround",VerticalRing("RoseStoneRing",2.88f,2.55f),stone,center+Vector3.back*0.04f,Quaternion.identity);
        RoomSurface("Rose Central Oculus",VerticalRing("RoseCentralOculus",0.53f,0.47f),leadMaterial,center+Vector3.back*0.12f,Quaternion.identity);
        RoomSurface("Rose Outer Lead Ring",VerticalRing("RoseOuterLeadRing",2.47f,2.41f),leadMaterial,center+Vector3.back*0.12f,Quaternion.identity);
        Mesh petalMesh=VerticalRing("RosePetalTracery",1f,0.945f);
        for(int i=0;i<6;i++)
        {
            float a=i*Mathf.PI/3;
            Vector3 point=center+new Vector3(Mathf.Cos(a)*1.34f,Mathf.Sin(a)*1.34f,-0.12f);
            GameObject petal=RoomSurface("Rose Petal Tracery "+i,petalMesh,leadMaterial,point,Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90f));
            petal.transform.localScale=new Vector3(0.62f,1.11f,1f);
        }
    }
}
