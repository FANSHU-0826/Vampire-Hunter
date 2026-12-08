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
    const string GardenAsset=Root+"Scenes/Courtyard_MemorialGarden_Dressing.asset";
    const float GardenFloor=7f;
    static readonly Vector2[] GardenBoundary={
        new(-12.1f,32.8f),new(-9.3f,34.6f),new(-7.1f,37.05f),new(-5.05f,39.95f),
        new(-2.8f,42.3f),new(.05f,43.85f),new(3.1f,44.48f),new(6.8f,44.45f)
    };

    public static void BuildMemorialGarden()
    {
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var cloister=Object.FindObjectOfType<CourtyardCloisterVisibility>();
        var previous=GameObject.Find("Mausoleum memorial side garden");
        if(!cloister || File.Exists(GardenAsset) ||
            (previous && previous.GetComponentsInChildren<NavMeshObstacle>().Length!=14))
            throw new InvalidOperationException("Unexpected memorial garden baseline.");
        var root=new GameObject("Mausoleum memorial side garden").transform;
        root.SetParent(cloister.transform.parent,false);
        Material Existing(string path) => AssetDatabase.LoadAssetAtPath<Material>(Root+"RedesignV1/"+path+".mat");
        var stone=Existing("Wall mossy stone A");
        var mould=Existing("Sample damp grey limestone");
        var pier=Existing("StoneStairsWeathered");
        var coffin=Existing("PolyHaven mossy wall");
        var brick=Tint(Existing("PolyHaven broken wall"),"Muted brick infill",new Color(.76f,.65f,.59f));
        var soil=Tint(Existing("PolyHaven grassy cobble"),"Mulched garden bed",new Color(.48f,.52f,.38f));
        var shade=Tint(Existing("PolyHaven broken wall"),"Recessed niche stone",new Color(.39f,.33f,.29f));
        var fern=Existing("Lower courtyard Fern 02");
        var grass=AssetDatabase.LoadAssetAtPath<Material>("Assets/Demo/Environment/Materials/FantasyGrass.mat");
        var flame=AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Material>().Single(m=>m.name=="Candle flame");
        var wax=AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Material>().Single(m=>m.name=="Beeswax");
        const float bed=1.62f;
        var assets=new List<Mesh>();
        var random=new System.Random(421);
        var trim=new LodgeMesh("Continuous curved garden retaining curb");
        var earth=new LodgeMesh("Raised grave bed");
        var rail=new LodgeMesh("Openwork stone garden railing");
        for(int i=0;i<GardenBoundary.Length-1;i++)
        {
            Vector2 a=GardenBoundary[i], b=GardenBoundary[i+1];
            Vector2 direction=(b-a).normalized;
            Vector3 right=new Vector3(direction.x,0,direction.y);
            Vector3 front=Vector3.Cross(Vector3.up,right);
            Vector3 start=new Vector3(a.x,GardenFloor,a.y);
            float length=(b-a).magnitude;
            var bay=new GameObject($"Masonry boundary span {i+1}").transform;
            bay.SetParent(root,false);
            bay.SetPositionAndRotation(start,Quaternion.LookRotation(-front));
            var wall=new LodgeMesh("Hand-cut wall blocks",.41f);
            var cap=new LodgeMesh("Dressed limestone wall coping");
            var buttress=new LodgeMesh("Weathered wall buttress");
            float wallTop=2.1f+.09f*Mathf.Sin(i*.9f);
            const int courses=6;
            for(int row=0;row<courses;row++)
            {
                float y=row*wallTop/courses-.13f;
                float height=wallTop/courses;
                for (float x=-.34f-(row%2)*.31f;x<length+.08f;)
                {
                    float width=.59f+(float)random.NextDouble()*.21f;
                    float left=Mathf.Max(-.13f,x), end=Mathf.Min(length+.14f,x+width);
                    x+=width;
                    if(end-left<.025f) continue;
                    float frontFace=-.25f-(float)random.NextDouble()*.045f;
                    wall.Box(left,y,frontFace,end-.009f,y+height-.009f,.22f);
                }
            }
            cap.Box(-.106f,wallTop-.18f,-.36f,length+.11f,wallTop-.035f,.34f);
            cap.Box(-.08f,wallTop-.035f,-.28f,length+.08f,wallTop+.055f,.25f);
            if(i%2==0)
            {
                buttress.Box(-.26f,-.12f,-.48f,.32f,.37f,.36f);
                buttress.Box(-.20f,.37f,-.42f,.24f,wallTop+.10f,.28f);
                buttress.Box(-.27f,wallTop+.10f,-.48f,.31f,wallTop+.21f,.38f);
            }
            SaveGardenMesh(bay,wall,stone,assets);
            SaveGardenMesh(bay,cap,mould,assets);
            if(i%2==0) SaveGardenMesh(bay,buttress,pier,assets);
            GardenCollision(bay,"Solid wall and matching carve",new Vector3(length*.5f,.99f,0),
                new Vector3(length+.26f,2.34f,.57f));
            GardenCollision(bay,"Raised grave plot navigation edge",new Vector3(length*.5f,.145f,-bed*.51f),
                new Vector3(length+.21f,.38f,bed));

            Vector3 G(Vector2 v,float y,float offset)
            {
                var p=GardenOffset(v,offset);
                return new Vector3(p.x,GardenFloor+y,p.y);
            }
            Vector3 from=G(a,-.10f,bed), to=G(b,-.10f,bed);
            Vector3 fromInner=G(a,-.10f,bed-.18f),toInner=G(b,-.10f,bed-.18f);
            trim.Prism(from,to,toInner,fromInner,Vector3.up*.46f);
            trim.Prism(G(a,.35f,bed+.04f),G(b,.35f,bed+.04f),G(b,.35f,bed-.25f),G(a,.35f,bed-.25f),Vector3.up*.09f);
            Railing(rail,G(a,.42f,bed-.10f),G(b,.42f,bed-.10f),i==GardenBoundary.Length-2);
            earth.Prism(G(a,.02f,.20f),G(b,.02f,.20f),G(b,.02f,bed-.12f),G(a,.02f,bed-.12f),Vector3.up*.29f);

            if(i==3) GardenArch(bay,length*.51f,false,mould,brick,assets);
            if(i==5)
            {
                float x=length*.52f;
                GardenArch(bay,x,true,mould,shade,assets);
                for(int j=-1;j<=1;j++)
                {
                    Vector3 candle=bay.TransformPoint(new Vector3(x+j*.16f,.74f,-.61f));
                    Block(root,"Memorial candle",candle,new Vector3(.059f,.061f+Mathf.Abs(j)*.018f,.059f),
                        Quaternion.identity,wax,null,PrimitiveType.Cylinder);
                    Block(root,"Votive flame",candle+Vector3.up*.13f,new Vector3(.038f,.087f,.038f),
                        Quaternion.identity,flame,null,PrimitiveType.Sphere);
                }
                LocalLight(root,bay.TransformPoint(new Vector3(x,1.13f,-.91f)),4.5f,4.2f).name="Single memorial warm light";
            }
            if(i==1 || i==4 || i==6)
                GraveMarker(bay,length*.54f,.76f+(i%3)*.11f,mould,shade,assets);
            if(i==2) StoneCoffin(bay,length*.46f,mould,coffin,assets);
            DressGardenBay(bay,length,i,fern,grass,random);
        }
        SaveGardenMesh(root,rail,mould,assets);
        SaveGardenMesh(root,trim,mould,assets);
        SaveGardenMesh(root,earth,soil,assets);
        AssetDatabase.CreateAsset(assets[0],GardenAsset);
        foreach(var mesh in assets.Skip(1)) AssetDatabase.AddObjectToAsset(mesh,GardenAsset);
        foreach(var mat in new[]{brick,soil,shade}) AssetDatabase.AddObjectToAsset(mat,GardenAsset);
        AssetDatabase.SaveAssets();
        if(previous) Object.DestroyImmediate(previous);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save garden.");
        Debug.Log($"GARDEN modelled {assets.Count} meshes with solid boundary and matching runtime carve.");
    }

    static Vector2 GardenOffset(Vector2 point,float offset)
    {
        int i=Array.IndexOf(GardenBoundary,point);
        Vector2 prev=(point-GardenBoundary[Mathf.Max(0,i-1)]).normalized;
        Vector2 next=(GardenBoundary[Mathf.Min(GardenBoundary.Length-1,i+1)]-point).normalized;
        Vector2 tangent=(prev+next).normalized;
        Vector2 normal=new Vector2(tangent.y,-tangent.x);
        if(next==Vector2.zero) next=prev;
        float alignment=Vector2.Dot(normal,new Vector2(next.y,-next.x));
        return point+normal*(offset/Mathf.Max(.75f,alignment));
    }

    static void GardenCollision(Transform bay,string name,Vector3 center,Vector3 size)
    {
        var barrier=new GameObject(name);
        barrier.transform.SetParent(bay,false);
        barrier.transform.localPosition=center;
        barrier.AddComponent<BoxCollider>().size=size;
        var carve=barrier.AddComponent<NavMeshObstacle>();
        carve.shape=NavMeshObstacleShape.Box;
        carve.size=size;
        carve.carving=true;
    }

    static void SaveGardenMesh(Transform parent,LodgeMesh shape,Material mat,List<Mesh> assets)
    {
        var mesh=shape.Create();
        assets.Add(mesh);
        RenderMesh(parent,mesh,mat,new List<Renderer>());
    }

    static void GardenArch(Transform bay,float x,bool niche,Material trim,Material fill,List<Mesh> assets)
    {
        var arch=new LodgeMesh(niche ? "Gothic votive niche" : "Sealed pointed service arch");
        var backing=new LodgeMesh(niche ? "Recess behind candles" : "Running bond brick infill");
        float width=niche ? .39f : .66f, baseY=niche ? .71f : .24f;
        float spring=niche ? 1.22f : 1.32f;
        float height=niche ? .52f : .55f;
        float outer=niche ? .48f : .77f;
        arch.Box(x-outer,baseY,-.53f,x-width,spring+.03f,-.19f);
        arch.Box(x+width,baseY,-.53f,x+outer,spring+.03f,-.19f);
        for(int side=-1;side<=1;side+=2)
        for(int j=0;j<12;j++)
        {
            Vector3 P(float step,float span,float rise,float z) =>
                new(x+side*span*(1-step*step),spring+step*rise,z);
            float a=j/12f,b=(j+1)/12f;
            arch.Prism(P(a,width,height,-.54f),P(b,width,height,-.54f),
                P(b,outer,height+.13f,-.54f),P(a,outer,height+.13f,-.54f),Vector3.forward*.34f);
        }
        for(float y=baseY;y<spring+height;y+=.102f)
        {
            float step=Mathf.Clamp01((y+.09f-spring)/height);
            float half=width*(1-step*step)+.008f;
            float stagger=Mathf.RoundToInt(y/.102f)%2==0 ? 0 : .115f;
            for(float t=-width-.22f+stagger;t<half;t+=.22f)
            {
                float min=Mathf.Max(-half,t),max=Mathf.Min(half,t+.21f);
                if(max-min<.014f) continue;
                backing.Box(x+min,y,-.306f,x+max,y+.09f,-.225f);
            }
        }
        if(niche) arch.Box(x-.46f,.59f,-.78f,x+.46f,.67f,-.20f);
        SaveGardenMesh(bay,arch,trim,assets);
        SaveGardenMesh(bay,backing,fill,assets);
    }

    static void GraveMarker(Transform bay,float x,float height,Material stone,Material dark,List<Mesh> assets)
    {
        var marker=new LodgeMesh("Rounded hand-cut grave marker");
        var carving=new LodgeMesh("Incised grave cross");
        const float z=-1.13f;
        marker.Box(x-.31f,.30f,z-.14f,x+.31f,.43f,z+.12f);
        marker.Box(x-.205f,.43f,z-.105f,x+.205f,.65f+height*.54f,z+.069f);
        float center=.65f+height*.54f;
        for(int j=0;j<10;j++)
        {
            float a=j*Mathf.PI/10,b=(j+1)*Mathf.PI/10;
            marker.Prism(new Vector3(x+.205f*Mathf.Cos(a),center,z-.105f),
                new Vector3(x+.205f*Mathf.Cos(b),center,z-.105f),
                new Vector3(x+.205f*Mathf.Cos(b),center+.23f*Mathf.Sin(b),z-.105f),
                new Vector3(x+.205f*Mathf.Cos(a),center+.23f*Mathf.Sin(a),z-.105f),Vector3.forward*.174f);
        }
        carving.Box(x-.017f,.56f,z-.11f,x+.017f,center-.02f,z-.099f);
        carving.Box(x-.091f,center-.15f,z-.11f,x+.091f,center-.128f,z-.099f);
        SaveGardenMesh(bay,marker,stone,assets);
        SaveGardenMesh(bay,carving,dark,assets);
    }

    static void StoneCoffin(Transform bay,float x,Material trim,Material stone,List<Mesh> assets)
    {
        var coffin=new LodgeMesh("Tapered memorial sarcophagus");
        coffin.Box(x-.79f,.30f,-1.47f,x+.79f,.47f,-.59f);
        coffin.Box(x-.71f,.47f,-1.40f,x+.71f,.85f,-.64f);
        coffin.Box(x-.77f,.85f,-1.45f,x+.77f,.95f,-.60f);
        coffin.Prism(new Vector3(x-.73f,.95f,-1.41f),new Vector3(x-.64f,1.13f,-1.28f),
            new Vector3(x+.64f,1.13f,-1.28f),new Vector3(x+.73f,.95f,-1.41f),Vector3.forward*.52f);
        SaveGardenMesh(bay,coffin,stone,assets);
        var detail=new LodgeMesh("Sarcophagus panels");
        for(int i=-2;i<=2;i++)
            detail.Box(x+i*.26f-.092f,.54f,-1.425f,x+i*.26f+.092f,.79f,-1.396f);
        SaveGardenMesh(bay,detail,trim,assets);
    }

    static void Railing(LodgeMesh rail,Vector3 a,Vector3 b,bool last)
    {
        Vector3 axis=(b-a).normalized;
        Vector3 cross=Vector3.Cross(Vector3.up,axis);
        Vector3 Handrail(float f,float y,float d)=>Vector3.Lerp(a,b,f)+Vector3.up*y+cross*d;
        rail.Prism(Handrail(0,.43f,-.096f),Handrail(1,.43f,-.096f),Handrail(1,.43f,.096f),
            Handrail(0,.43f,.096f),Vector3.up*.095f);
        int count=Mathf.CeilToInt(Vector3.Distance(a,b)/.43f);
        for(int i=0;i<=count;i++)
        {
            if(i==count && !last) continue;
            var p=Vector3.Lerp(a,b,i/(float)count);
            float foot=(i==0 || i==count) ? .12f : .064f;
            float neck=foot*.69f;
            rail.Prism(p-axis*foot-cross*foot,p+axis*foot-cross*foot,p+axis*foot+cross*foot,
                p-axis*foot+cross*foot,Vector3.up*.06f);
            rail.Prism(p-axis*neck-cross*neck,p+axis*neck-cross*neck,p+axis*neck+cross*neck,
                p-axis*neck+cross*neck,Vector3.up*.435f);
        }
    }

    static void DressGardenBay(Transform bay,float length,int index,Material fern,Material grass,System.Random random)
    {
        const string fernPath=Root+"ThirdParty/LowerCourtyard20261113/fern_02.fbx";
        const string grassPath="Assets/Fantasy Forest Environment Free Sample/Meshes/Prefabs/grass01.prefab";
        const string ivyPath=Root+"ThirdParty/Ivy20261111/low-poly-ivy.prefab";
        var renderers=new List<Renderer>();
        void Plant(string path,string label,Vector3 local,float height,float width,Material material)
        {
            renderers.Clear();
            var rotation=bay.rotation * Quaternion.Euler(0,(float)random.NextDouble()*360,0);
            AddAsset(bay,path,label,bay.TransformPoint(local),height,width,rotation,renderers);
            if(material)
                foreach(var renderer in renderers)
                    renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>material).ToArray();
        }

        for(int i=0;i<8;i++)
        {
            float x=length*((i+.35f)/8f);
            float depth=i%2==0 ? -1.33f : -.64f;
            Plant(grassPath,"Asset garden grass",new Vector3(x,.29f,depth),.21f+(float)random.NextDouble()*.18f,.44f,grass);
        }
        for(int i=0;i<3;i++)
            Plant(fernPath,"Asset garden fern",new Vector3(length*(.21f+i*.29f),.28f,i%2==0 ? -.86f : -1.24f),
                .37f+(float)random.NextDouble()*.20f,.69f,fern);

        if(index==0 || index==2 || index==4 || index==6)
        {
            renderers.Clear();
            AddAsset(bay,ivyPath,"Asset ivy attached to boundary wall",bay.TransformPoint(new Vector3(length*.21f,.56f,-.34f)),
                .94f,.78f,bay.rotation,renderers);
        }
    }
}
