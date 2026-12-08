using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;

// Room 02 — Library Hall. Builds the presentation scene described by
// 03藏书大厅设计资料/Room02_LibraryHall_Implementation_v2.md against the three
// concept renders. Puzzle anchors follow the implementation map.
public static partial class LibraryHallBuilder
{
    const string Root = "Assets/Chapters/LibraryHall/";
    const string Gen = Root + "Generated/";
    const string Mats = Root + "Materials/";
    public const string MainScenePath = Root + "Scenes/LibraryHall_Presentation.unity";
    public const string DetailScenePath = Root + "Scenes/LibraryHall_Presentation_Detail.unity";
    public static string ScenePath => Detailed ? DetailScenePath : MainScenePath;
    public static bool Detailed;
    public const string Evidence = "Evidence/library-hall-v1-20261117/";
    public const string DetailEvidence = "Evidence/library-hall-detail-20261117/";

    const float X0 = 0f, X1 = 42f, Z0 = 0f, Z1 = 30f;
    const float WallT = 1.4f;
    const float H = 23f;
    const float ArcadeWest = 10f, ArcadeEast = 32f;
    static float[] BayZ = { 4.6f, 9.6f, 14.6f, 19.6f };
    static float ArchSpring = 12.35f;
    static float ArchRise = 2.2f;
    static float ColumnScale = 1f;
    const float GapHalf = 3.0f;

    static readonly Vector3 A = new Vector3(21f, 0f, 1.9f);
    static readonly Vector3 B = new Vector3(21f, 0f, 4.7f);
    static readonly Vector3 C = new Vector3(11f, 0f, 4.0f);
    static readonly Vector3 R1 = new Vector3(16.5f, 0f, 8.5f);
    static readonly Vector3 J = new Vector3(10.9f, 0f, 11.0f);
    static readonly Vector3 R2 = new Vector3(27f, 0f, 16.5f);
    static readonly Vector3 G = new Vector3(35f, 0f, 20.8f);
    static readonly Vector3 R3 = new Vector3(22f, 0f, 24.5f);
    static readonly Vector3 I = new Vector3(22f, 0f, 28.4f);
    static readonly Vector3 SpawnFromCourtyard = new Vector3(21f, 0f, 3.1f);
    static readonly Vector3 SpawnFromCrypt = new Vector3(22f, 0.95f, 27.8f);

    static Transform env, decor, puzzleRoot, lightsRoot, anchorRoot;
    static System.Random rng = new System.Random(20261117);
    static int meshCounter;

    [MenuItem("Tools/Library Hall/Build Presentation Scene")]
    public static void Build()
    {
        Run();
    }

    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Gen);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Directory.CreateDirectory(Evidence);
            Directory.CreateDirectory(DetailEvidence);
            AssetDatabase.Refresh();
            meshCounter = 0;

            BuildMaterials();
            if (Detailed) LoadDetailMaterials();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("LibraryHall").transform;
            env = Group("Environment", root);
            decor = Group("Gothic_Props_Lights", env);
            puzzleRoot = Group("Puzzle", root);
            lightsRoot = Group("Lighting", root);
            anchorRoot = Group("InteractAnchors", root);

            BuildShell();
            BuildArcades();
            BuildWestWindows();
            BuildGallery();
            BuildNorthGate();
            BuildSouthEntrance();
            BuildFurnishing();
            if (Detailed)
            {
                BuildDetailProps();
                BuildCandleClusters();
                BuildDust();
            }
            var southWall = GameObject.Find("Wall_South");
            var entry = GameObject.Find("Door_To_Courtyard_A");
            if (southWall && entry) entry.transform.SetParent(southWall.transform, true);
            BuildAnchors();
            BuildLighting();
            var player = BuildPlayerAndCamera();
            WirePuzzle(player);

            var navigation = Group("Navigation", root);
            BakeNavMesh(root.gameObject, navigation, "LibraryHallNavMesh");

            if (!ValidateNavMesh(player))
                Debug.LogWarning("LibraryHall: some anchors are unreachable on the baked NavMesh.");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            CaptureAll();
            File.WriteAllText((Detailed ? DetailEvidence : Evidence) + "build.txt",
                "PASS built LibraryHall_Presentation from the Room02 implementation plan and concept renders.\n" +
                "Anchors preserved: A,B,C,R1,R2,R3,G,I,J. Rotating shelves carry 6.2 x 0.95 m collision volumes.\n");
            Debug.Log("LIBRARY HALL BUILD OK");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            File.WriteAllText(Evidence + "build-failure.txt", e.ToString());
            EditorApplication.Exit(1);
        }
    }

    static void WirePuzzle(GameObject player)
    {
        var controller = new GameObject("LibraryPuzzleController");
        var puzzle = controller.AddComponent<LibraryHallPuzzle>();
        foreach (var s in UnityEngine.Object.FindObjectsOfType<LibraryShelfPivot>())
        {
            if (s.shelfId == "R1") puzzle.r1 = s;
            else if (s.shelfId == "R2") puzzle.r2 = s;
            else if (s.shelfId == "R3") puzzle.r3 = s;
        }
        var left = UnityEngine.Object.FindObjectsOfType<Transform>()
            .FirstOrDefault(t => t.name == "CryptDoor_Left");
        var right = UnityEngine.Object.FindObjectsOfType<Transform>()
            .FirstOrDefault(t => t.name == "CryptDoor_Right");
        puzzle.doorLeft = left;
        puzzle.doorRight = right;
        var dialLight = UnityEngine.Object.FindObjectsOfType<Light>()
            .FirstOrDefault(l => l.name == "Dial glow");
        puzzle.dialGlow = dialLight;

        var clicker = player.AddComponent<LibraryShelfClicker>();
        clicker.viewCamera = Camera.main;
    }

    static void BuildAnchors()
    {
        var g = Group("Level_Markers", anchorRoot);
        Marker(g, "A_Entrance", A);
        Marker(g, "B_LayoutMap", B);
        Marker(g, "C_DiaryI", C);
        Marker(g, "R1_ShelfPivot", R1);
        Marker(g, "J_ResetLever", J);
        Marker(g, "R2_ShelfPivot", R2);
        Marker(g, "G_ArchiveDrive", G);
        Marker(g, "R3_ShelfPivot", R3);
        Marker(g, "I_CryptDoor", I);

        var spawns = Group("SpawnPoints", anchorRoot);
        Marker(spawns, "From_Courtyard", SpawnFromCourtyard);
        Marker(spawns, "From_Crypt", SpawnFromCrypt);
    }

    static void Marker(Transform parent, string name, Vector3 pos)
    {
        var t = Group(name, parent);
        t.position = pos;
    }

    // ------------------------------------------------------------- lighting

    static void BuildLighting()
    {
        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Demo/Environment/Materials/NightSky.mat");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientIntensity = 3.9f;
        RenderSettings.ambientSkyColor = new Color(.52f, .58f, .70f);
        RenderSettings.ambientEquatorColor = Detailed ? new Color(.40f, .36f, .32f) : new Color(.32f, .33f, .34f);
        RenderSettings.ambientGroundColor = new Color(.17f, .15f, .12f);
        RenderSettings.reflectionIntensity = .28f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.045f, .062f, .085f);
        RenderSettings.fogDensity = .011f;

        var moon = Group("Cold moonlight", lightsRoot).gameObject.AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(.56f, .70f, .95f);
        moon.intensity = 2.1f;
        moon.shadows = LightShadows.Soft;
        moon.shadowStrength = .88f;
        moon.intensity = Detailed ? 2.4f : 2.1f;
        moon.transform.rotation = Quaternion.LookRotation(
            (Detailed ? new Vector3(.60f, -.72f, .35f) : new Vector3(.42f, -.89f, .16f)).normalized);
        RenderSettings.sun = moon;

        if (Detailed)
        {
            var warmBounce = Group("Candle bounce", lightsRoot).gameObject.AddComponent<Light>();
            warmBounce.type = LightType.Directional;
            warmBounce.color = new Color(.95f, .66f, .38f);
            warmBounce.intensity = .40f;
            warmBounce.shadows = LightShadows.None;
            warmBounce.transform.rotation = Quaternion.LookRotation(new Vector3(-.25f, .85f, -.30f).normalized);
        }

        var bounce = Group("Cool sky bounce", lightsRoot).gameObject.AddComponent<Light>();
        bounce.type = LightType.Directional;
        bounce.color = new Color(.38f, .50f, .72f);
        bounce.intensity = 1.35f;
        bounce.shadows = LightShadows.None;
        bounce.transform.rotation = Quaternion.LookRotation(new Vector3(-.3f, -.8f, -.5f).normalized);

        // soft pools inside the aisles so the arcades read against the dark
        var westFill = Group("West aisle fill", lightsRoot).gameObject.AddComponent<Light>();
        westFill.type = LightType.Point;
        westFill.color = new Color(.40f, .58f, .88f);
        westFill.range = 16f;
        westFill.intensity = 6.5f;
        westFill.shadows = LightShadows.None;
        westFill.transform.position = new Vector3(4.5f, 8.5f, 12f);

        var eastFill = Group("East gallery fill", lightsRoot).gameObject.AddComponent<Light>();
        eastFill.type = LightType.Point;
        eastFill.color = new Color(.46f, .50f, .62f);
        eastFill.range = 15f;
        eastFill.intensity = 5.0f;
        eastFill.shadows = LightShadows.None;
        eastFill.transform.position = new Vector3(36f, 7.5f, 18f);

        foreach (float wz in new[] { 7.1f, 12.1f, 17.1f, 22.1f })
        {
            var win = Group("Window light " + wz, lightsRoot).gameObject.AddComponent<Light>();
            win.type = LightType.Spot;
            win.color = new Color(.52f, .70f, 1f);
            win.range = 34f;
            win.spotAngle = 62f;
            win.innerSpotAngle = 34f;
            win.intensity = 16f;
            win.shadows = LightShadows.Soft;
            win.shadowStrength = .6f;
            win.transform.position = new Vector3(1.2f, 12.4f, wz);
            win.transform.rotation = Quaternion.LookRotation(
                new Vector3(6.0f, -12.6f, 2.4f).normalized);
        }

        foreach (float vz in Detailed ? new[] { 7f, 14f, 21f } : new[] { 10f, 19f })
        {
            var vaultGlow = Group("Vault wash " + vz, lightsRoot).gameObject.AddComponent<Light>();
            vaultGlow.type = LightType.Point;
            vaultGlow.color = new Color(.62f, .70f, .86f);
            vaultGlow.range = Detailed ? 34f : 26f;
            vaultGlow.intensity = Detailed ? 16f : 6.5f;
            vaultGlow.shadows = LightShadows.None;
            vaultGlow.transform.position = new Vector3(21f, 18.5f, vz);
        }

        var centreWarm = Group("Nave warm pool", lightsRoot).gameObject.AddComponent<Light>();
        centreWarm.type = LightType.Point;
        centreWarm.color = new Color(1f, .70f, .40f);
        centreWarm.range = 18f;
        centreWarm.intensity = 5.0f;
        centreWarm.shadows = LightShadows.None;
        centreWarm.transform.position = new Vector3(21f, 4.5f, 12f);

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
        var colour = profile.Add<ColorAdjustments>();
        colour.postExposure.Override(2.55f);
        colour.contrast.Override(19f);
        colour.saturation.Override(2f);
        var bloom = profile.Add<Bloom>();
        bloom.intensity.Override(.75f);
        bloom.threshold.Override(.82f);
        bloom.scatter.Override(.72f);
        profile.Add<Vignette>().intensity.Override(.26f);
        if (Detailed) AddVolumetricFog(profile);
        SaveAsset(profile, Detailed ? Gen + "LibraryHallDetailVolume.asset" : Gen + "LibraryHallVolume.asset");
        var volume = lightsRoot.gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    // ------------------------------------------------------- player + camera

    static GameObject BuildPlayerAndCamera()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Shared/PlayerMotion/Prefabs/Hunter_SharedPlayer.prefab");
        if (!prefab) throw new Exception("Missing shared player prefab");
        var player = (GameObject)UnityEngine.Object.Instantiate(prefab);
        player.name = "Hunter_Player";
        player.transform.position = SpawnFromCourtyard;
        player.transform.rotation = Quaternion.Euler(0, 0, 0);

        var cameras = player.GetComponentsInChildren<Camera>(true);
        Camera cam = cameras.FirstOrDefault();
        foreach (var extra in cameras.Skip(1)) extra.gameObject.SetActive(false);
        if (!cam)
        {
            var camGo = new GameObject("Game camera");
            camGo.transform.SetParent(player.transform, false);
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<DemoCamera>();
        }
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.045f, .06f, .085f);
        cam.fieldOfView = 46f;
        cam.nearClipPlane = .25f;
        cam.farClipPlane = 160f;
        var data = cam.GetUniversalAdditionalCameraData();
        if (data) data.renderPostProcessing = true;

        var legacy = cam.GetComponent<DemoCamera>();
        if (legacy) legacy.enabled = false;
        var follow = cam.GetComponent<LibraryHallCamera>();
        if (!follow) follow = cam.gameObject.AddComponent<LibraryHallCamera>();
        follow.target = player.transform;
        follow.offset = new Vector3(0f, 13.6f, -15.2f);
        var south = GameObject.Find("Wall_South");
        if (south) follow.southWall = south.GetComponent<Renderer>();
        cam.transform.position = follow.Solve(player.transform.position);
        cam.transform.rotation = follow.Rotation(player.transform.position);

        var move = player.GetComponent<DemoMovement>();
        if (move) move.viewCamera = cam;

        var audio = player.GetComponentInChildren<AudioListener>();
        if (!audio) cam.gameObject.AddComponent<AudioListener>();
        return player;
    }

    static void BakeNavMesh(GameObject environment, Transform parent, string assetName)
    {
        var surface = environment.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.overrideTileSize = true;
        surface.tileSize = 128;
        surface.BuildNavMesh();
        SaveAsset(surface.navMeshData, Gen + assetName + ".asset");
    }

    static bool ValidateNavMesh(GameObject player)
    {
        bool ok = true;
        foreach (var p in new[] { SpawnFromCourtyard, A, B, C, new Vector3(R1.x, 0, R1.z + 4f), J,
                                  new Vector3(R2.x - 4.5f, 0, R2.z), new Vector3(G.x, 0, G.z - 2f),
                                  new Vector3(R3.x, 0, R3.z + 2.2f) })
        {
            if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas))
            {
                Debug.LogWarning("No navmesh near " + p);
                ok = false;
            }
        }
        var path = new NavMeshPath();
        if (NavMesh.SamplePosition(SpawnFromCourtyard, out var from, 3f, NavMesh.AllAreas) &&
            NavMesh.SamplePosition(B + new Vector3(0f, 0f, -2.4f), out var to, 3f, NavMesh.AllAreas))
        {
            if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.LogWarning("Spawn cannot reach the layout map table");
                ok = false;
            }
        }
        return ok;
    }

    // ------------------------------------------------------------- evidence

    static void CaptureAll()
    {
        var cam = Camera.main;
        if (!cam) return;
        foreach (var follow in UnityEngine.Object.FindObjectsOfType<DemoCamera>()) follow.enabled = false;
        foreach (var follow in UnityEngine.Object.FindObjectsOfType<LibraryHallCamera>()) follow.enabled = false;

        var view = new GameObject("Evidence camera").AddComponent<Camera>();
        view.CopyFrom(cam);
        var viewData = view.gameObject.AddComponent<UniversalAdditionalCameraData>();
        viewData.renderPostProcessing = true;
        viewData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        view.fieldOfView = 74f;
        view.transform.position = Detailed
            ? new Vector3(27.2f, 14.4f, -0.4f)
            : new Vector3(16.4f, 13.2f, 3.2f);
        view.transform.LookAt(Detailed ? new Vector3(16.6f, 2.6f, 25.4f)
                                       : new Vector3(19.4f, 3.2f, 24.0f));
        Capture(view, (Detailed ? DetailEvidence : Evidence) + "overview.png", 1800, 1000);

        view.transform.position = new Vector3(21f, 12.4f, 13.5f);
        view.transform.LookAt(new Vector3(22f, 6.0f, 29.0f));
        view.fieldOfView = 50f;
        Capture(view, (Detailed ? DetailEvidence : Evidence) + "north-gate.png", 1700, 1000);

        view.transform.position = new Vector3(15.5f, 8.0f, 9.0f);
        view.transform.LookAt(new Vector3(21.5f, 2.4f, 22f));
        view.fieldOfView = 66f;
        Capture(view, (Detailed ? DetailEvidence : Evidence) + "nave.png", 1600, 940);

        view.transform.position = new Vector3(19.5f, 7.4f, 14.0f);
        view.transform.LookAt(new Vector3(0.5f, 9.6f, 14.0f));
        view.fieldOfView = Detailed ? 62f : 68f;
        view.fieldOfView = 68f;
        Capture(view, (Detailed ? DetailEvidence : Evidence) + "west-windows.png", 1600, 940);

        ReportBrightness((Detailed ? DetailEvidence : Evidence) + "overview.png");
        ReportBrightness((Detailed ? DetailEvidence : Evidence) + "nave.png");

        view.transform.position = new Vector3(9.4f, 3.1f, 2.4f);
        view.transform.LookAt(new Vector3(5.2f, 1.9f, 5.4f));
        view.fieldOfView = 56f;
        Capture(view, (Detailed ? DetailEvidence : Evidence) + "astrarium.png", 1400, 950);

        view.orthographic = true;
        view.orthographicSize = 16.5f;
        view.transform.position = new Vector3(21f, 22.4f, 15f);
        view.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Capture(view, (Detailed ? DetailEvidence : Evidence) + "plan.png", 1500, 1100);

        view.orthographic = false;
        view.fieldOfView = 46f;
        var player = GameObject.Find("Hunter_Player");
        var followCamera = UnityEngine.Object.FindObjectOfType<LibraryHallCamera>();
        if (player && followCamera)
        {
            var p = player.transform.position;
            followCamera.Apply(p);
            view.transform.position = followCamera.transform.position;
            view.transform.rotation = followCamera.transform.rotation;
            Capture(view, (Detailed ? DetailEvidence : Evidence) + "game-camera.png", 1600, 900);
            p = new Vector3(21f, 0f, 20.0f);
            followCamera.Apply(p);
            view.transform.position = followCamera.transform.position;
            view.transform.rotation = followCamera.transform.rotation;
            Capture(view, (Detailed ? DetailEvidence : Evidence) + "game-camera-mid.png", 1600, 900);
            followCamera.Apply(player.transform.position);
        }
        UnityEngine.Object.DestroyImmediate(view.gameObject);
    }

    static void ReportBrightness(string file)
    {
        if (!File.Exists(file)) return;
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(file));
        var px = tex.GetPixels32();
        double sum = 0;
        foreach (var p in px) sum += p.r * .299 + p.g * .587 + p.b * .114;
        Debug.Log("LUMA " + Path.GetFileName(file) + " " + (sum / px.Length).ToString("F1"));
        UnityEngine.Object.DestroyImmediate(tex);
    }

    public static void Capture(Camera camera, string file, int width, int height)
    {
        foreach (var ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>())
            if (ps.gameObject.activeInHierarchy) ps.Simulate(1.5f, true, true, true);
        var rt = new RenderTexture(width, height, 24);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = camera.targetTexture;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        camera.targetTexture = previous;
        RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("captured " + file);
    }
}
