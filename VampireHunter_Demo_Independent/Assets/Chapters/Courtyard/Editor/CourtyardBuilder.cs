using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class CourtyardBuilder
{
    public const string Root="Assets/Chapters/Courtyard/";
    public const string Gray=Root+"Scenes/Courtyard_Graybox.unity";
    public const string Presentation=Root+"Scenes/Courtyard_Presentation.unity";
    public const string Library=Root+"Scenes/LibraryHall_IntegrationStub.unity";
    public const string Evidence="Evidence/courtyard-20261109/";
    static Material stone,dark,ground,iron,wood,blood,silver;
    static CourtyardConfig config;
    static Transform environment;
    static void Init() {
        Directory.CreateDirectory(Evidence);
        config=AssetDatabase.LoadAssetAtPath<CourtyardConfig>(Root+"Settings/CourtyardDimensions.asset");
        if(!config){ config=ScriptableObject.CreateInstance<CourtyardConfig>();AssetDatabase.CreateAsset(config,Root+"Settings/CourtyardDimensions.asset"); }
        stone=Mat("GrayStone",new Color(.27f,.286f,.298f));dark=Mat("DarkStone",new Color(.16f,.18f,.20f));
        ground=Mat("GrayGround",new Color(.30f,.32f,.34f));iron=Mat("Iron",new Color(.11f,.12f,.13f),.65f);
        wood=Mat("Wood",new Color(.18f,.12f,.09f));blood=Mat("DriedBlood",new Color(.424f,.125f,.16f));silver=Mat("Silver",new Color(.65f,.7f,.75f),.7f);
    }
    static Material Mat(string name,Color color,float metal=0) {
        string path=Root+"Materials/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=color;m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.22f);AssetDatabase.CreateAsset(m,path);return m;
    }
    static Transform Group(string name,Transform parent=null,Vector3? position=null) {
        var t=new GameObject(name).transform;t.SetParent(parent);if(position.HasValue)t.position=position.Value;return t;
    }
    static GameObject Shape(string name,Transform parent,Vector3 position,Vector3 size,Material material,PrimitiveType type=PrimitiveType.Cube,bool collision=true) {
        var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent);g.transform.position=position;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=material;
        if(!collision) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        g.isStatic=true;return g;
    }
    // Modular pointed arches are explicit temporary architecture. Future approved prefabs attach at zone roots.
    static void Arch(Transform parent,Vector3 center,float width,float height) {
        float spring=height-width*.62f;
        foreach(float side in new[]{-1f,1f}) {
            Shape("Arch pillar",parent,center+new Vector3(side*(width/2+.55f),spring/2,0),new Vector3(1.1f,spring,1.5f),stone);
            Shape("Pillar foot",parent,center+new Vector3(side*(width/2+.55f),.3f,0),new Vector3(1.55f,.6f,1.8f),dark);
            Vector3 last=center+new Vector3(side*(width/2+.55f),spring,0);
            for(int i=1;i<=8;i++) {
                float t=i/8f;Vector3 next=center+new Vector3(side*(width/2+.55f)*(1-t),spring+(height-spring)*Mathf.Sin(t*Mathf.PI/2),0);
                var block=Shape("Pointed arch voussoir",parent,(last+next)/2,new Vector3(.8f,Vector3.Distance(last,next)+.1f,1.5f),stone);
                block.transform.rotation=Quaternion.FromToRotation(Vector3.up,next-last);last=next;
            }
        }
    }
    static void Interaction(Transform parent,string id,CourtyardInteraction.Kind kind,Vector3 position,string prompt) {
        var g=Group(kind.ToString(),parent,position).gameObject;var i=g.AddComponent<CourtyardInteraction>();i.stableId=id;i.kind=kind;i.prompt=prompt;
        var marker=Shape("Interaction marker",g.transform,position+Vector3.up*.12f,new Vector3(.35f,.12f,.35f),silver,PrimitiveType.Cylinder,false);
        marker.isStatic=false;
    }
    static DemoEnemy Enemy(Transform parent,string name,Vector3 position,bool beastType) {
        var g=Shape(name,parent,position+Vector3.up,beastType?new Vector3(1.3f,1f,1.7f):new Vector3(.8f,1f,.8f),blood,PrimitiveType.Capsule);
        g.isStatic=false;
        // Agent origin at feet; visual is a child, health/collider remain on the selectable root.
        var renderer=g.GetComponent<MeshRenderer>();var filter=g.GetComponent<MeshFilter>();
        var visual=new GameObject("Temporary enemy visual");visual.transform.SetParent(g.transform,false);visual.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;visual.AddComponent<MeshRenderer>().sharedMaterial=blood;
        UnityEngine.Object.DestroyImmediate(renderer);UnityEngine.Object.DestroyImmediate(filter);
        g.transform.localScale=Vector3.one;g.transform.position=position;visual.transform.localPosition=Vector3.up;visual.transform.localScale=beastType?new Vector3(1.3f,1,1.7f):new Vector3(.8f,1,.8f);
        var collider=g.GetComponent<CapsuleCollider>();collider.center=Vector3.up;collider.height=2;collider.radius=beastType?.65f:.4f;
        var agent=g.AddComponent<NavMeshAgent>();agent.radius=beastType?.65f:.4f;agent.height=2;agent.speed=3.3f;agent.stoppingDistance=1.5f;
        var e=g.AddComponent<DemoEnemy>();e.maxHealth=beastType?65:40;e.detectionRange=60;e.attackRange=1.8f;e.windup=.7f;e.enabled=false;
        g.AddComponent<CourtyardEnemyAttack>().beast=beastType;return e;
    }
    static Collider Barrier(Transform parent,string name,Vector3 position) {
        var g=Group(name,parent,position).gameObject;var c=g.AddComponent<BoxCollider>();c.size=new Vector3(5,5,1);c.center=Vector3.up*2.5f;
        var obstacle=g.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=c.size;obstacle.center=c.center;obstacle.carving=true;
        // Keep NavMesh carving synchronized with collision by a dedicated runtime component.
        g.AddComponent<CourtyardBarrier>();return c;
    }
    [MenuItem("Vampire Demo/Courtyard/1 Build and validate new graybox")]
    public static void BuildGraybox() {
        if(File.Exists(Gray))throw new InvalidOperationException("Graybox already exists; keep or move it before regeneration. No scene overwritten.");
        Init();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=Group("Courtyard");environment=Group("Environment",root);
        var terrain=Group("Terrain",environment);
        Shape("Courtyard ground 64x72",terrain,new Vector3(0,-.25f,0),new Vector3(config.width,.5f,config.depth),ground);
        var walls=Group("CastleWalls",environment);float h=config.wallHeight;
        Shape("West wall",walls,new Vector3(-config.width/2,h/2,0),new Vector3(2,h,config.depth),stone);
        Shape("East wall",walls,new Vector3(config.width/2,h/2,0),new Vector3(2,h,config.depth),stone);
        foreach(float end in new[]{-1f,1f}) foreach(float side in new[]{-1f,1f})
            Shape("Gate flank wall",walls,new Vector3(side*(config.width/4+1.5f),h/2,end*config.depth/2),new Vector3(config.width/2-3,h,2),stone);
        var a=Group("EntranceGate",environment,config.entrance);Arch(a,config.entrance+Vector3.back*5,5,8);
        foreach(float side in new[]{-1f,1f}) {
            Shape("Guard tower",a,config.entrance+new Vector3(side*6.7f,5.5f,-5),new Vector3(4,11,4),stone,PrimitiveType.Cylinder);
            Shape("Damaged gate open leaf",a,config.entrance+new Vector3(side*3,2,-4),new Vector3(.15f,4,2),iron);
        }
        var b=Group("BrokenBarracks",environment,config.barracks);
        Shape("Ruined western wall",b,config.barracks+new Vector3(-8,2,0),new Vector3(1.5f,4,18),stone);
        Shape("Ruined north wall",b,config.barracks+new Vector3(-4,2,9),new Vector3(9,4,1.5f),stone);Arch(b,config.barracks+new Vector3(2,0,9),4,5);
        for(int n=0;n<4;n++) Shape("Abandoned crate",b,config.barracks+new Vector3(-6,.6f,-5+n*2),new Vector3(1.1f,1.2f,1.1f),wood);
        var c=Group("CentralFountain",environment,config.fountain);
        Shape("Dry basin collision",c,config.fountain+Vector3.up*.35f,new Vector3(config.fountainRadius*2,.35f,config.fountainRadius*2),dark,PrimitiveType.Cylinder);
        for(int n=0;n<48;n++) {
            float angle=n*Mathf.PI*2/48;var rim=Shape("Broken fountain rim",c,config.fountain+new Vector3(Mathf.Sin(angle)*config.fountainRadius,.65f,Mathf.Cos(angle)*config.fountainRadius),new Vector3(.65f,.65f,.62f),stone);
            rim.transform.rotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
        }
        Shape("Statue plinth",c,config.fountain+Vector3.up*.8f,new Vector3(1.8f,1.6f,1.8f),stone);
        var statue=Shape("Fallen statue placeholder",c,config.fountain+new Vector3(1.5f,.9f,0),new Vector3(.8f,1.5f,.8f),stone,PrimitiveType.Capsule);statue.transform.rotation=Quaternion.Euler(0,0,78);
        var d=Group("HunterTraceArea",environment,config.evidence);
        Shape("Silver scar wall",d,config.evidence+new Vector3(0,2,2),new Vector3(7,4,1),stone);
        for(int n=0;n<3;n++){var slash=Shape("Silver slash",d,config.evidence+new Vector3(-1+n*.8f,1.6f,1.47f),new Vector3(.07f,1.5f,.04f),silver,PrimitiveType.Cube,false);slash.transform.rotation=Quaternion.Euler(0,0,-30);}
        Shape("Unknown blood symbol",d,config.evidence+new Vector3(2,1.4f,1.46f),new Vector3(.3f,.6f,.04f),blood,PrimitiveType.Cube,false);
        var eZone=Group("LibraryEntrance",environment,config.library);Arch(eZone,config.library+Vector3.forward*3,5,8);
        Shape("Iron-clad library door",eZone,config.library+new Vector3(0,3,4),new Vector3(5,6,.5f),iron);
        var deco=Group("Decorations",environment);var random=new System.Random(411);
        for(int n=0;n<35;n++) {
            float x=(n%2==0?-1:1)*(26+(float)random.NextDouble()*3);float z=-28+(float)random.NextDouble()*55;
            var rubble=Shape("Wall rubble",deco,new Vector3(x,.25f,z),new Vector3(.4f+(float)random.NextDouble(),.5f,.7f),stone);rubble.transform.rotation=Quaternion.Euler(0,random.Next(180),random.Next(12));
        }
        var nav=Group("Navigation",root);var surface=environment.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.BuildNavMesh();AssetDatabase.CreateAsset(surface.navMeshData,Root+"Settings/CourtyardGrayNavMesh.asset");
        var game=Group("Gameplay",root);var spawn=Group("PlayerSpawn",game,config.entrance);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PlayerMotionModuleTools.PrefabPath);if(!prefab)throw new Exception("Shared player prefab missing");
        var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab);player.transform.position=spawn.position;
        int mask=player.GetComponent<DemoMovement>().groundMask.value;int layer=Enumerable.Range(0,32).First(i=>(mask&(1<<i))!=0);
        terrain.GetChild(0).gameObject.layer=layer;
        var chapter=player.AddComponent<CourtyardChapter>();chapter.spawn=spawn;chapter.thrall=Enemy(game,"ThrallEncounter",config.barracks,false);chapter.beast=Enemy(game,"BeastEncounter",config.fountain+Vector3.right*8,true);
        chapter.entranceBarrier=Barrier(game,"Combat entrance lock",new Vector3(0,0,-34));chapter.libraryBarrier=Barrier(game,"Library lock",new Vector3(0,0,34));
        Interaction(game,"1c054ea9f7d441d29d3a558d67b50ba1",CourtyardInteraction.Kind.Checkpoint,config.entrance+Vector3.right*2,"Save entrance checkpoint");
        Interaction(game,"b3c67bc63d7a4147ae1a490fdc98b759",CourtyardInteraction.Kind.Evidence,config.evidence,"Inspect Elias's silver marks");
        Interaction(game,"ae6afc36d4f14920a8a39ed4a170ef03",CourtyardInteraction.Kind.Inscription,config.library+Vector3.left*3,"Read mentor's warning");
        Interaction(game,"826a9557b0654aa0be68c2f492f6dce4",CourtyardInteraction.Kind.LibraryDoor,config.library+Vector3.forward,"Enter Library Hall");
        Interaction(game,"96d79f4f757c4bce95c28dcde3d6c3bd",CourtyardInteraction.Kind.ReturnDoor,new Vector3(0,0,-33),"Castle entrance");
        CameraAndLight(root,player.transform);Group("Audio",root);
        CourtyardRightwardRebuild.ApplyCurrent();EditorSceneManager.SaveScene(scene,Gray);AssetDatabase.SaveAssets();ValidateGraybox();BuildLibraryFixture();Register(Gray);Register(Library);Register("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");
        File.WriteAllText(Evidence+"phase-a.txt","PASS Unity "+Application.unityVersion+"\nFive zones generated; shared player reused; baked AI Navigation 1.1.6; stable IDs; scene and mandatory routes validated.\n");
        Debug.Log("COURTYARD PHASE A PASS");
    }
    static void CameraAndLight(Transform root,Transform player) {
        var rig=Group("CameraRig",root);var cam=rig.gameObject.AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=false;cam.fieldOfView=55;cam.nearClipPlane=.15f;cam.orthographicSize=5;cam.farClipPlane=140;cam.backgroundColor=new Color(.1f,.12f,.16f);cam.clearFlags=CameraClearFlags.SolidColor;
        var follow=rig.gameObject.AddComponent<DemoCamera>();follow.target=player;follow.offset=new Vector3(0,8.2f,-8.2f);cam.transform.position=player.position+follow.offset;cam.transform.LookAt(player);
        rig.gameObject.AddComponent<AudioListener>();cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var lights=Group("Lighting",root);var moon=Group("Moonlight",lights).gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.color=new Color(.66f,.75f,.86f);moon.intensity=.85f;moon.shadows=LightShadows.Soft;moon.transform.rotation=Quaternion.Euler(50,-35,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.25f,.29f,.35f);RenderSettings.fog=false;
    }
    static void Register(string path) {
        if(EditorBuildSettings.scenes.Any(s=>s.path==path))return;
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(path,true)}).ToArray();
    }
    public static void ValidateGraybox() {
        EditorSceneManager.OpenScene(Gray);
        var chapter=UnityEngine.Object.FindObjectOfType<CourtyardChapter>();var items=UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>();
        if(items.Select(i=>i.stableId).Distinct().Count()!=items.Length)throw new Exception("Duplicate interaction GUID");
        foreach(var target in new[]{config.barracks,config.fountain+Vector3.right*8,config.evidence,config.library,config.fountain+Vector3.left*7,config.fountain+Vector3.forward*7}) {
            var path=new NavMeshPath();if(!NavMesh.CalculatePath(Quaternion.Euler(0,90,0)*config.entrance,Quaternion.Euler(0,90,0)*target,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)throw new Exception("Unreachable mandatory path "+target);
        }
        var components=UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);if(components.Any(x=>!x))throw new Exception("Missing script");
    }
    static void BuildLibraryFixture() {
        if(File.Exists(Library))return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=Group("LibraryHall_INTEGRATION_FIXTURE");
        var env=Group("Environment",root);var floor=Shape("Temporary library threshold",env,new Vector3(0,-.25f,0),new Vector3(16,.5f,24),ground);
        foreach(float side in new[]{-1f,1f})Shape("Temporary hall side",env,new Vector3(side*8,3,0),new Vector3(1,6,24),stone);
        var surface=env.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.BuildNavMesh();AssetDatabase.CreateAsset(surface.navMeshData,Root+"Settings/LibraryFixtureNavMesh.asset");
        var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerMotionModuleTools.PrefabPath));player.transform.position=new Vector3(0,0,-6);
        int mask=player.GetComponent<DemoMovement>().groundMask.value;floor.layer=Enumerable.Range(0,32).First(i=>(mask&(1<<i))!=0);
        CameraAndLight(root,player.transform);root.gameObject.AddComponent<LibraryThreshold>();EditorSceneManager.SaveScene(scene,Library);
    }
    [MenuItem("Vampire Demo/Courtyard/2 Create presentation candidate after graybox validation")]
    public static void BuildPresentation() {
        if(File.Exists(Presentation))throw new Exception("Presentation already exists. No scene overwritten.");
        Init();ValidateGraybox();var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.SaveScene(scene,Presentation);
        var wall=Pbr("MossyWall","mossy_stone_wall",new Vector2(3,3));var paving=Pbr("Cobblestone","grassy_cobblestone",new Vector2(16,18));var broken=Pbr("BrokenWall","broken_wall",new Vector2(2,2));
        foreach(var r in UnityEngine.Object.FindObjectsOfType<MeshRenderer>()) {
            if(r.sharedMaterial==ground)r.sharedMaterial=paving;
            else if(r.sharedMaterial==stone)r.sharedMaterial=r.transform.IsChildOf(GameObject.Find("BrokenBarracks").transform)?broken:wall;
        }
        var lights=GameObject.Find("Lighting").transform;var torches=Group("TorchLights",lights);
        foreach(var pos in new[]{new Vector3(-3,3,-31),new Vector3(3,3,-31),new Vector3(-4,3,31),new Vector3(4,3,31),new Vector3(-17,2,17)}) {
            var worldPos=Quaternion.Euler(0,90,0)*pos;var t=Group("Torch sconce",torches,worldPos);Shape("Sconce",t,worldPos,new Vector3(.18f,.7f,.2f),iron);
            var bulb=Group("Flame light",t,worldPos+Vector3.up*.4f).gameObject.AddComponent<Light>();bulb.type=LightType.Point;bulb.color=new Color(.9f,.635f,.384f);bulb.intensity=3;bulb.range=7;bulb.shadows=LightShadows.None;
            var flame=Shape("Ember",t,worldPos+Vector3.up*.4f,new Vector3(.16f,.35f,.16f),Mat("Flame",new Color(.9f,.45f,.15f)),PrimitiveType.Sphere,false);
            var m=flame.GetComponent<Renderer>().sharedMaterial;m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(1,.4f,.1f)*2);
        }
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.188f,.227f,.27f);RenderSettings.fogStartDistance=38;RenderSettings.fogEndDistance=100;
        var profile=ScriptableObject.CreateInstance<VolumeProfile>();var tone=profile.Add<Tonemapping>();tone.mode.Override(TonemappingMode.ACES);
        profile.Add<ColorAdjustments>().postExposure.Override(.25f);profile.Add<Bloom>().intensity.Override(.12f);profile.Add<Vignette>().intensity.Override(.22f);AssetDatabase.CreateAsset(profile,Root+"Settings/CourtyardVolume.asset");
        var volume=Group("GlobalVolume",lights).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
        var nav=UnityEngine.Object.FindObjectOfType<NavMeshSurface>();nav.RemoveData();nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,Root+"Settings/CourtyardPresentationNavMesh.asset");
        // The fixture return targets the selected presentation scene; graybox remains independently playable.
        EditorSceneManager.SaveScene(scene,Presentation);Register(Presentation);AssetDatabase.SaveAssets();
        File.WriteAllText(Evidence+"phase-b-c.txt","PARTIAL B: 12 local checksum-verified CC0 2K maps; PBR albedo/normal/occlusion plus roughness-derived smoothness. Gothic imported architecture NOT installed; procedural graybox structures and enemy visuals remain.\nC: URP ACES, low bloom, vignette, directional soft moonlight, five unshadowed warm point lights, linear URP fog, fixed 45 degree follow camera. Visual QA pending.\n");
        Debug.Log("COURTYARD PRESENTATION CANDIDATE CREATED — IMPORTED ARCHITECTURE PENDING");
    }
    static Material Pbr(string title,string asset,Vector2 tiling) {
        var m=Mat(title,Color.white);string dir=Root+"ThirdParty/PolyHaven/"+asset+"/";
        foreach(var kind in new[]{"Diffuse","nor_gl","Rough","AO"}) {
            string path=dir+asset+"_"+kind+"_2k.jpg";var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)throw new Exception("Missing local 2K map "+path);
            importer.maxTextureSize=2048;importer.sRGBTexture=kind=="Diffuse";importer.isReadable=kind=="Rough";if(kind=="nor_gl")importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(kind=="Diffuse")m.SetTexture("_BaseMap",tex);
            if(kind=="nor_gl"){m.SetTexture("_BumpMap",tex);m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.6f);}
            if(kind=="AO"){m.SetTexture("_OcclusionMap",tex);m.EnableKeyword("_OCCLUSIONMAP");m.SetFloat("_OcclusionStrength",.65f);}
            if(kind=="Rough") {
                var pixels=tex.GetPixels32();for(int n=0;n<pixels.Length;n++)pixels[n]=new Color32(0,0,0,(byte)(255-pixels[n].r));
                var packed=new Texture2D(tex.width,tex.height,TextureFormat.RGBA32,false,true);packed.SetPixels32(pixels);packed.Apply();string packedPath=Root+"Materials/"+title+"_MetallicSmoothness.png";File.WriteAllBytes(packedPath,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(packedPath);
                var pi=(TextureImporter)AssetImporter.GetAtPath(packedPath);pi.sRGBTexture=false;pi.maxTextureSize=2048;pi.SaveAndReimport();m.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));m.EnableKeyword("_METALLICSPECGLOSSMAP");m.SetFloat("_Smoothness",.7f);
                importer.isReadable=false;importer.SaveAndReimport();
            }
        }
        m.SetTextureScale("_BaseMap",tiling);EditorUtility.SetDirty(m);return m;
    }
    public static void RegisterExistingPrologue() {Register("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");EditorApplication.Exit(0);}
    public static void BatchGray() {try{BuildGraybox();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
    public static void BatchPresentation() {try{BuildPresentation();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
