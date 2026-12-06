using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class BuildThroneRoom
{
    const string ScenePath = "Assets/Scenes/ThroneRoom.unity";
    const string MaterialPath = "Assets/Generated/Materials";
    const string HunterAnimatorPath = "Assets/Demo/Characters/Hunter/Hunter_Animator.controller";
    const string TorchPrefabPath = "Assets/Viking Village/Prefabs/Props/pf_torch_fire_01.prefab";
    const string PillarPrefabPath = "Assets/Viking Village/Prefabs/Props/pf_pillar_03.prefab";
    const string MenhirPrefabPath = "Assets/Viking Village/Prefabs/Props/pf_menhir_01.prefab";
    const string RunePrefabPath = "Assets/Viking Village/Prefabs/Props/pf_rune_01.prefab";

    [MenuItem("Vampire Hunter/Build Throne Room Prototype")]
    public static void Create()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory(MaterialPath);
        AssetDatabase.Refresh();

        Material stone = MakeMaterial("M_Stone", new Color(0.31f, 0.30f, 0.31f), 0.08f, 0.22f);
        Material floor = MakeMaterial("M_Floor", new Color(0.24f, 0.23f, 0.23f), 0.10f, 0.20f);
        Material blackCloth = MakeMaterial("M_BlackCloth", new Color(0.035f, 0.035f, 0.047f), 0.05f, 0.2f);
        Material steelDark = MakeMaterial("M_DarkSteel", new Color(0.24f, 0.29f, 0.35f), 0.6f, 0.5f);
        Material wood = MakeMaterial("M_Wood", new Color(0.17f, 0.075f, 0.04f), 0.03f, 0.25f);
        Material brass = MakeMaterial("M_AgedBrass", new Color(0.22f, 0.18f, 0.115f), 0.65f, 0.31f);
        Material red = MakeMaterial("M_BloodRed", new Color(0.24f, 0.008f, 0.022f), 0.12f, 0.24f);
        Material clottedBlood = MakeMaterial("M_ClottedBlood", new Color(0.12f, 0.012f, 0.022f), 0.02f, 0.14f);
        Material redGlow = MakeMaterial("M_BloodGlow", new Color(0.38f, 0.008f, 0.025f), 0.08f, 0.18f, new Color(0.24f, 0.004f, 0.018f));
        Material torch = MakeMaterial("M_TorchFlame", new Color(1f, 0.42f, 0.08f), 0f, 0.1f, new Color(1f, 0.25f, 0.035f));
        Material warning = MakeMaterial("M_AttackWarning", new Color(0.75f, 0.025f, 0.03f), 0.05f, 0.15f, new Color(0.75f, 0.01f, 0.02f));
        Material lockMaterial = MakeMaterial("M_BloodLock", new Color(0.26f, 0.015f, 0.035f), 0.22f, 0.32f, new Color(0.8f, 0.01f, 0.04f));
        Material tileAlt = MakeMaterial("M_FloorTileAlt", new Color(0.33f, 0.31f, 0.28f), 0.16f, 0.3f);
        Material windowBlue = MakeMaterial("M_StainedGlassBlue", new Color(0.065f, 0.12f, 0.17f), 0.02f, 0.38f, new Color(0.025f, 0.07f, 0.11f));
        Material windowRed = MakeMaterial("M_StainedGlassRed", new Color(0.16f, 0.025f, 0.045f), 0.02f, 0.33f, new Color(0.09f, 0.006f, 0.012f));
        Material bannerCloth = MakeMaterial("M_BannerCloth", new Color(0.085f, 0.018f, 0.035f), 0.02f, 0.22f);

        Texture2D rockTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Demo/Environment/TerracedVillage/Texture_Rock.png");
        Texture2D rockNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Demo/Environment/TerracedVillage/Texture_Rock_N.png");
        foreach (Material m in new[] { stone, floor, tileAlt })
        {
            m.mainTexture = rockTexture;
            m.mainTextureScale = new Vector2(0.9f, 0.9f);
            m.SetTexture("_BumpMap", rockNormal);
            if (rockNormal != null) m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 0.55f);
            m.SetFloat("_Glossiness", 0.16f);
        }
        Material[] pavingTiles = BuildPavingMaterials(rockTexture, rockNormal);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.25f, 0.27f, 0.32f);
        // In Flat ambient mode this color is the serialized ambient-light color.
        // Keep it cool, but bright enough to preserve detail in the shadows.
        RenderSettings.ambientSkyColor = new Color(0.25f, 0.27f, 0.32f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.12f, 0.18f);
        RenderSettings.ambientGroundColor = new Color(0.055f, 0.05f, 0.075f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.075f, 0.065f, 0.10f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.006f;
        RenderSettings.skybox = null;

        BuildArena(stone, floor, tileAlt, pavingTiles, brass, red, redGlow, torch, windowBlue, windowRed, bannerCloth);
        ThroneRoomEntryGate entryGate = BuildReturnGate(stone);
        GameObject altar = BuildPreparationAltar(stone, brass, clottedBlood, blackCloth);
        altar.transform.position = new Vector3(-3.1f, 0f, -8.4f);
        altar.transform.localScale = Vector3.one * 0.65f;
        GameObject throne = BuildRefinedThrone(stone, brass, steelDark, redGlow);
        GameObject player = BuildHunter("Player Hunter", new Vector3(0f, 0f, -8f), false);
        GameObject mentor = BuildHunter("Elias Voss", new Vector3(0f, 0f, 5.3f), true);
        mentor.transform.localScale = Vector3.one * 1.08f;

        GameObject cameraObject = new GameObject("Isometric Camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.fieldOfView = 58f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 90f;
        cameraObject.AddComponent<AudioListener>();
        ThroneRoomCamera follow = cameraObject.AddComponent<ThroneRoomCamera>();
        follow.offset = new Vector3(0.85f, 2.65f, -4.8f);
        follow.lookAhead = new Vector3(0f, 1.25f, 0.55f);
        follow.minimumHorizontalDistance = 3.8f;
        follow.maximumHeight = 6f;
        follow.target = player.transform;
        camera.backgroundColor = new Color(0.075f, 0.06f, 0.05f);
        cameraObject.transform.position = player.transform.position + follow.offset;
        cameraObject.transform.LookAt(player.transform.position + follow.lookAhead);

        GameObject directorObject = new GameObject("Throne Room Director");
        ThroneRoomDirector director = directorObject.AddComponent<ThroneRoomDirector>();
        director.player = player.GetComponent<ThroneRoomPlayer>();
        director.boss = mentor.GetComponent<ThroneRoomBoss>();
        director.preparationAltar = altar.transform;
        director.entryGate = entryGate;
        director.fragmentsCollected = 3;
        director.startingCorruption = 22f;
        director.fallenThreshold = 80f;
        director.preBossPermanentFallen = false;

        ThroneRoomBoss boss = mentor.GetComponent<ThroneRoomBoss>();
        boss.director = director;
        boss.player = director.player;
        boss.bloodLockMaterial = lockMaterial;
        boss.warningMaterial = warning;
        boss.bloodLight = CreatePointLight("Blood Source Light", new Vector3(0f, 3f, 5.4f), new Color(0.88f, 0.015f, 0.035f), 2.8f, 12f);
        boss.bloodLight.intensity = 0.25f;

        GameObject bloodCache = BuildBloodVial(new Vector3(7.2f, 0f, 2.7f));
        SphereCollider trigger = bloodCache.AddComponent<SphereCollider>();
        trigger.center = new Vector3(0f, 0.55f, 0f);
        trigger.radius = 0.72f;
        trigger.isTrigger = true;
        ThroneRoomBloodReserve reserveLogic = bloodCache.AddComponent<ThroneRoomBloodReserve>();
        reserveLogic.player = director.player;
        reserveLogic.visualRoot = bloodCache.transform.Find("Blood Rune Visual");

        BuildStoryMarkers(redGlow, brass, clottedBlood);
        BuildAgeAndAtmosphere(stone, floor, brass, torch);
        ApplyDetailPass(stone, brass);
        FinishInteriorLighting();
        ApplyImportedArt();
        ApplySanctuaryFinish();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Throne room prototype created at " + ScenePath);
    }

    [MenuItem("Vampire Hunter/Render Throne Room Preview")]
    public static void RenderPreview()
    {
        Camera source = Camera.main;
        if (source == null)
        {
            Debug.LogError("No MainCamera exists in the throne room scene.");
            return;
        }

        const int width = 1600;
        const int height = 900;
        GameObject cameraObject = new GameObject("Temporary Throne Room Preview Camera");
        Camera previewCamera = cameraObject.AddComponent<Camera>();
        previewCamera.CopyFrom(source);
        previewCamera.enabled = false;
        cameraObject.transform.position = source.transform.position;
        cameraObject.transform.rotation = source.transform.rotation;
        previewCamera.aspect = (float)width / height;

        RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        target.antiAliasing = 2;
        target.Create();
        RenderTexture previous = RenderTexture.active;
        previewCamera.targetTexture = target;
        previewCamera.Render();
        RenderTexture.active = target;

        Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        image.Apply();

        string outputDirectory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Previews");
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory, "ThroneRoom.png");
        File.WriteAllBytes(outputPath, image.EncodeToPNG());

        cameraObject.transform.position = new Vector3(3.1f, 3.5f, 6.8f);
        cameraObject.transform.LookAt(new Vector3(0f, 2.3f, 11.5f));
        previewCamera.fieldOfView = 49f;
        previewCamera.Render();
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(outputDirectory, "ThroneDetail.png"), image.EncodeToPNG());

        RenderTexture.active = previous;
        previewCamera.targetTexture = null;
        Object.DestroyImmediate(image);
        target.Release();
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(cameraObject);
        Debug.Log("Throne room preview rendered to " + outputPath);
    }

    static Material MakeMaterial(string name, Color color, float metallic, float smoothness, Color emission = default(Color))
    {
        string path = MaterialPath + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Standard");
        if (material == null) material = new Material(shader);
        material.name = name;
        material.color = color;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        if (emission.maxColorComponent > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) AssetDatabase.CreateAsset(material, path);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material[] BuildPavingMaterials(Texture2D rockTexture, Texture2D rockNormal)
    {
        Material[] variants = new Material[9];
        for (int i = 0; i < variants.Length; i++)
        {
            float tint = 0.94f + i * 0.012f;
            Color color = new Color(0.43f * tint, 0.445f * tint, 0.46f * tint);
            Material material = MakeMaterial("M_Paving_Natural_" + i, color, 0.02f, 0.23f);
            material.mainTexture = rockTexture;
            material.mainTextureScale = new Vector2(0.65f, 1.1f);
            material.mainTextureOffset = new Vector2(i * 0.137f, i * 0.193f);
            material.SetTexture("_BumpMap", rockNormal);
            material.SetFloat("_BumpScale", 0.28f);
            if (rockNormal != null) material.EnableKeyword("_NORMALMAP");
            variants[i] = material;
        }
        return variants;
    }

    static void BuildArena(Material stone, Material floor, Material tileAlt, Material[] pavingTiles, Material brass, Material blood, Material bloodGlow, Material flame, Material windowBlue, Material windowRed, Material bannerCloth)
    {
        Material interiorStone = MakeInteriorStone(stone);
        CreatePrimitive("ArenaFloor", PrimitiveType.Cube, new Vector3(0f, -0.3f, 0f), new Vector3(36f, 0.6f, 36f), floor);
        CreatePrimitive("WestWall", PrimitiveType.Cube, new Vector3(-18f, 6.6f, 0f), new Vector3(0.8f, 13.8f, 36f), stone);
        CreatePrimitive("EastWall", PrimitiveType.Cube, new Vector3(18f, 6.6f, 0f), new Vector3(0.8f, 13.8f, 36f), stone);
        CreatePrimitive("NorthWall", PrimitiveType.Cube, new Vector3(0f, 6.6f, 17.6f), new Vector3(36f, 13.8f, 0.8f), stone);
        CreatePrimitive("EntryWallLeft", PrimitiveType.Cube, new Vector3(-10.75f, 6.6f, -17.6f), new Vector3(14.5f, 13.8f, 0.8f), stone);
        CreatePrimitive("EntryWallRight", PrimitiveType.Cube, new Vector3(10.75f, 6.6f, -17.6f), new Vector3(14.5f, 13.8f, 0.8f), stone);
        CreatePrimitive("EntryLintel", PrimitiveType.Cube, new Vector3(0f, 10.15f, -17.6f), new Vector3(7f, 6.7f, 0.8f), stone);

        // Interior-facing stone skins make the room read as an enclosed space from the in-room camera.
        CreateInteriorPlane("WestWall Interior", new Vector3(-17.59f, 6.6f, 0f), new Vector3(1.38f, 1f, 3.6f), Quaternion.Euler(0f, 0f, -90f), interiorStone);
        CreateInteriorPlane("EastWall Interior", new Vector3(17.59f, 6.6f, 0f), new Vector3(1.38f, 1f, 3.6f), Quaternion.Euler(0f, 0f, 90f), interiorStone);
        CreateInteriorPlane("NorthWall Interior", new Vector3(0f, 6.6f, 17.19f), new Vector3(3.6f, 1f, 1.38f), Quaternion.Euler(-90f, 0f, 0f), interiorStone);
        CreateInteriorPlane("Entry Left Interior", new Vector3(-10.75f, 6.6f, -17.19f), new Vector3(1.45f, 1f, 1.38f), Quaternion.Euler(90f, 0f, 0f), interiorStone);
        CreateInteriorPlane("Entry Right Interior", new Vector3(10.75f, 6.6f, -17.19f), new Vector3(1.45f, 1f, 1.38f), Quaternion.Euler(90f, 0f, 0f), interiorStone);
        CreateInteriorPlane("Entry Lintel Interior", new Vector3(0f, 10.15f, -17.19f), new Vector3(0.7f, 1f, 0.67f), Quaternion.Euler(90f, 0f, 0f), interiorStone);

        GameObject ceiling = CreatePrimitive("Vault Ceiling Mass", PrimitiveType.Cube, new Vector3(0f, 13.8f, 0f), new Vector3(36f, 0.6f, 36f), stone);
        ceiling.GetComponent<Renderer>().enabled = false;
        CreateInteriorPlane("Vault Ceiling Interior", new Vector3(0f, 13.49f, 0f), new Vector3(3.6f, 1f, 3.6f), Quaternion.Euler(180f, 0f, 0f), interiorStone);
        CreatePrimitive("Entry Approach", PrimitiveType.Cube, new Vector3(0f, -0.3f, -19.9f), new Vector3(8f, 0.6f, 4.6f), floor);

        BuildCloseJointPaving(pavingTiles);
        BuildWornCarpet();

        for (int i = 0; i < 6; i++)
        {
            float z = -12.5f + i * 5.0f;
            CreateTorchStand("Wall Torch W" + i, new Vector3(-17.59f, 0f, z), stone, brass, flame, true);
            CreateTorchStand("Wall Torch E" + i, new Vector3(17.59f, 0f, z), stone, brass, flame, false);
            if (i > 0 && i < 5)
            {
                float bannerZ = -7.875f + (i - 1) * 5.25f;
                CreateBanner("West Vow Banner " + i, new Vector3(-17.36f, 5.05f, bannerZ), bannerCloth, brass, bloodGlow, true);
                CreateBanner("East Vow Banner " + i, new Vector3(17.36f, 5.05f, bannerZ), bannerCloth, brass, bloodGlow, false);
            }
        }

        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 5; i++)
            BuildLancetWindow("Lancet " + side + " " + i, side, -10.5f + i * 5.25f, stone, windowBlue, windowRed);

        BuildRefinedRose(new Vector3(0f, 7.1f, 17.02f), stone, brass, windowBlue, windowRed);
        CreatePointLight("Cold Moonlight", new Vector3(-3.8f, 8.5f, 3f), new Color(0.34f, 0.43f, 0.75f), 0.92f, 34f);
        CreatePointLight("Rose Window Glow", new Vector3(0f, 4.9f, 15.8f), new Color(0.45f, 0.015f, 0.06f), 0.72f, 12f);
        CreatePointLight("Vault Fill Light", new Vector3(0f, 5.5f, -0.5f), new Color(0.38f, 0.29f, 0.24f), 0.48f, 34f);
        CreatePointLight("Throne Blood Backlight", new Vector3(0f, 6.2f, 15.2f), new Color(0.72f, 0.012f, 0.045f), 0.82f, 15f);
        GameObject directional = new GameObject("Cold Directional Light");
        Light sun = directional.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(0.58f, 0.67f, 0.9f);
        sun.intensity = 0.42f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.62f;
        directional.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
    }

    static Material MakeInteriorStone(Material source)
    {
        const string path = MaterialPath + "/M_InteriorStone.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            material.name = "M_InteriorStone";
            AssetDatabase.CreateAsset(material, path);
        }
        else material.CopyPropertiesFromMaterial(source);
        ApplyDressedMasonry(material);
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject CreateInteriorPlane(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = name;
        plane.transform.SetPositionAndRotation(position, rotation);
        plane.transform.localScale = scale;
        plane.GetComponent<Renderer>().sharedMaterial = material;
        Mesh mesh = Object.Instantiate(plane.GetComponent<MeshFilter>().sharedMesh);
        Vector3[] vertices = mesh.vertices;
        Vector2[] uv = new Vector2[vertices.Length];
        bool sideWall = name.StartsWith("West") || name.StartsWith("East") || name.StartsWith("Entry Left") || name.StartsWith("Entry Right");
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 world = plane.transform.TransformPoint(vertices[i]);
            uv[i] = name.Contains("Ceiling") ? new Vector2(world.x / 6f, world.z / 4f) :
                new Vector2((sideWall && !name.StartsWith("Entry") ? world.z : world.x) / 6f, world.y / 4f);
        }
        mesh.uv = uv;
        plane.GetComponent<MeshFilter>().sharedMesh = StoreRoomMesh(name.Replace(' ', '_'), mesh);
        Collider collider = plane.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return plane;
    }

    static void BuildGothicSideWindow(string name, int side, float z, Material stone, Material brass, Material blueGlass, Material redGlass)
    {
        float x = side * 17.09f;
        CreatePrimitive(name + " Glass", PrimitiveType.Cube, new Vector3(x, 3.65f, z), new Vector3(0.06f, 3.95f, 1.9f), blueGlass);
        CreatePrimitive(name + " Ruby Pane", PrimitiveType.Cube, new Vector3(x - side * 0.035f, 3.55f, z), new Vector3(0.025f, 2.6f, 0.42f), redGlass);
        CreatePrimitive(name + " Left Mullion", PrimitiveType.Cube, new Vector3(x - side * 0.08f, 3.65f, z - 1.02f), new Vector3(0.16f, 4.45f, 0.16f), brass);
        CreatePrimitive(name + " Right Mullion", PrimitiveType.Cube, new Vector3(x - side * 0.08f, 3.65f, z + 1.02f), new Vector3(0.16f, 4.45f, 0.16f), brass);
        CreatePrimitive(name + " Center Mullion", PrimitiveType.Cube, new Vector3(x - side * 0.09f, 3.55f, z), new Vector3(0.13f, 3.8f, 0.11f), brass);
        CreatePrimitive(name + " Sill", PrimitiveType.Cube, new Vector3(x - side * 0.1f, 1.38f, z), new Vector3(0.34f, 0.2f, 2.25f), stone);
        CreatePrimitive(name + " Crossbar", PrimitiveType.Cube, new Vector3(x - side * 0.1f, 3.4f, z), new Vector3(0.16f, 0.13f, 1.95f), brass);
        GameObject leftArch = CreatePrimitive(name + " Pointed Arch L", PrimitiveType.Cube, new Vector3(x - side * 0.09f, 5.85f, z - 0.53f), new Vector3(0.18f, 1.5f, 0.18f), brass);
        GameObject rightArch = CreatePrimitive(name + " Pointed Arch R", PrimitiveType.Cube, new Vector3(x - side * 0.09f, 5.85f, z + 0.53f), new Vector3(0.18f, 1.5f, 0.18f), brass);
        leftArch.transform.rotation = Quaternion.Euler(side * 38f, 0f, 0f);
        rightArch.transform.rotation = Quaternion.Euler(-side * 38f, 0f, 0f);
    }

    static void BuildRoseWindow(Vector3 center, Material brass, Material blueGlass, Material redGlass)
    {
        const int segments = 12;
        const float radius = 2.55f;
        for (int i = 0; i < segments; i++)
        {
            float a0 = i * Mathf.PI * 2f / segments;
            float a1 = (i + 1) * Mathf.PI * 2f / segments;
            CreateTriangleSector("Rose Glass " + i, center, radius, a0, a1, (i & 1) == 0 ? blueGlass : redGlass);
            float angle = (a0 + a1) * 0.5f;
            Vector3 spokePosition = center + new Vector3(Mathf.Cos(angle) * radius * 0.52f, Mathf.Sin(angle) * radius * 0.52f, -0.035f);
            GameObject spoke = CreatePrimitive("Rose Tracery " + i, PrimitiveType.Cube, spokePosition, new Vector3(0.07f, radius * 0.51f, 0.08f), brass);
            spoke.transform.rotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);
        }

        for (int i = 0; i < 24; i++)
        {
            float angle = i * Mathf.PI * 2f / 24f;
            Vector3 beadPosition = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, -0.09f);
            CreatePrimitive("Rose Rim Jewel " + i, PrimitiveType.Sphere, beadPosition, Vector3.one * 0.17f, brass);
        }
        CreatePrimitive("Rose Heart", PrimitiveType.Sphere, center + Vector3.back * 0.1f, Vector3.one * 0.46f, redGlass);
    }

    static void CreateTriangleSector(string name, Vector3 center, float radius, float startAngle, float endAngle, Material material)
    {
        GameObject go = new GameObject(name);
        go.transform.position = center;
        Mesh mesh = new Mesh();
        mesh.vertices = new[]
        {
            Vector3.zero,
            new Vector3(Mathf.Cos(startAngle) * radius, Mathf.Sin(startAngle) * radius, 0f),
            new Vector3(Mathf.Cos(endAngle) * radius, Mathf.Sin(endAngle) * radius, 0f)
        };
        // The room camera faces the inside surface of the north wall (the -Z side).
        mesh.triangles = new[] { 0, 2, 1 };
        mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    static void CreateBanner(string name, Vector3 position, Material cloth, Material trim, Material sigil, bool westWall)
    {
        GameObject banner = CreatePrimitive(name, PrimitiveType.Cube, position, new Vector3(0.08f, 2.6f, 0.78f), cloth);
        CreatePrimitive(name + " Top Bar", PrimitiveType.Cylinder, position + Vector3.up * 1.34f, new Vector3(0.06f, 0.47f, 0.06f), trim).transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        CreatePrimitive(name + " Hem", PrimitiveType.Cube, position + Vector3.down * 1.32f, new Vector3(0.09f, 0.06f, 0.8f), trim);
        float faceX = position.x + (westWall ? 0.075f : -0.075f);
        cloth.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MaterialPath + "/CarpetWeave.asset");
        cloth.color = new Color(0.7f, 0.7f, 0.7f);
        banner.transform.rotation = Quaternion.Euler(0f, westWall ? 0f : 180f, 0f);
    }

    static void BuildRoofRibs(Material stone, Material brass)
    {
        for (int i = 0; i < 6; i++)
        {
            float z = -15f + i * 6f;
            GameObject left = CreatePrimitive("Vault Rib L " + i, PrimitiveType.Cube, new Vector3(-6.3f, 12.72f, z), new Vector3(12.7f, 0.34f, 0.42f), stone);
            GameObject right = CreatePrimitive("Vault Rib R " + i, PrimitiveType.Cube, new Vector3(6.3f, 12.72f, z), new Vector3(12.7f, 0.34f, 0.42f), stone);
            left.transform.rotation = Quaternion.Euler(0f, 0f, 8f);
            right.transform.rotation = Quaternion.Euler(0f, 0f, -8f);
            CreatePrimitive("Rib Keystone " + i, PrimitiveType.Sphere, new Vector3(0f, 13.0f, z), new Vector3(0.48f, 0.36f, 0.52f), brass);
        }
    }

    static GameObject BuildBloodVial(Vector3 position)
    {
        GameObject root = new GameObject("Blood Reserve - Rune Fragment");
        root.transform.position = position;
        Transform visual = new GameObject("Blood Rune Visual").transform;
        visual.SetParent(root.transform, false);
        GameObject rune = InstantiateUnityProp("Blood Reserve Rune - Viking Village", RunePrefabPath,
            position + Vector3.up * 0.15f, Vector3.one * 0.38f);
        if (rune != null)
        {
            rune.transform.SetParent(visual, false);
            rune.transform.localPosition = Vector3.up * 0.15f;
            foreach (Renderer renderer in rune.GetComponentsInChildren<Renderer>())
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = BloodRelicMaterial(materials[i]);
                renderer.sharedMaterials = materials;
            }
            rune.transform.localRotation = Quaternion.Euler(0f, 27f, 0f);
        }
        Light glow = CreatePointLight("Blood rune ember", position + new Vector3(0f, 0.9f, 0f), new Color(0.72f, 0.045f, 0.09f), 1.3f, 4f);
        glow.transform.SetParent(visual, false);
        glow.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        return root;
    }

    static GameObject CreateBeam(string name, Vector3 start, Vector3 end, float radius, Material material, Transform parent)
    {
        Vector3 axis = end - start;
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = name;
        beam.transform.position = (start + end) * 0.5f;
        beam.transform.up = axis.normalized;
        beam.transform.localScale = new Vector3(radius * 2f, axis.magnitude * 0.5f, radius * 2f);
        beam.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = beam.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        if (parent != null) beam.transform.SetParent(parent, true);
        return beam;
    }

    static void CreateHorizontalRing(string name, Vector3 position, float radius, float width, Material material, Transform parent)
    {
        const int segments = 48;
        Vector3[] vertices = new Vector3[segments * 2];
        int[] triangles = new int[segments * 6];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(angle), z = Mathf.Sin(angle);
            vertices[i * 2] = new Vector3(x * radius, 0f, z * radius);
            vertices[i * 2 + 1] = new Vector3(x * (radius - width), 0f, z * (radius - width));
            int next = (i + 1) % segments;
            int t = i * 6;
            triangles[t] = i * 2;
            triangles[t + 1] = i * 2 + 1;
            triangles[t + 2] = next * 2;
            triangles[t + 3] = next * 2;
            triangles[t + 4] = i * 2 + 1;
            triangles[t + 5] = next * 2 + 1;
        }
        Mesh mesh = new Mesh { name = name + " Mesh", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        GameObject ring = new GameObject(name);
        ring.transform.position = position;
        ring.transform.SetParent(parent, true);
        ring.AddComponent<MeshFilter>().sharedMesh = mesh;
        ring.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    static void BuildBloodSourceRelic(Transform parent, Material darkSteel)
    {
        // Use the included Viking Village rune mesh as one readable, sculpted focal object.
        // The former custom heart mesh and front-facing cage bars overlapped into a cluttered silhouette.
        Vector3 center = new Vector3(0f, 3.45f, 8.55f);
        GameObject relic = InstantiateUnityProp("Blood Source Rune Relic", RunePrefabPath, center, Vector3.one * 1.25f);
        if (relic != null)
        {
            // Keep the authored orientation and texture of the included Unity mesh.
            foreach (Renderer renderer in relic.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = BloodRelicMaterial(materials[i]);
                renderer.sharedMaterials = materials;
            }
        }

        // Two fine chains suspend the single relic from the throne arch without crossing its face.
        CreateBeam("Relic Suspension Chain L", new Vector3(-0.34f, 5.65f, 11.55f), new Vector3(-0.34f, 4.45f, 8.95f), 0.024f, darkSteel, parent);
        CreateBeam("Relic Suspension Chain R", new Vector3(0.34f, 5.65f, 11.55f), new Vector3(0.34f, 4.45f, 8.95f), 0.024f, darkSteel, parent);

        Light bloodGlow = CreatePointLight("Blood Source Relic Glow", new Vector3(0f, 3.45f, 7.55f), new Color(0.62f, 0.025f, 0.055f), 0.55f, 4.8f);
        bloodGlow.shadows = LightShadows.None;
        bloodGlow.transform.SetParent(parent, true);
    }

    static Material BloodRelicMaterial(Material source)
    {
        if (source == null) return null;
        string safeName = source.name.Replace('/', '_').Replace(' ', '_');
        string path = MaterialPath + "/M_BloodRelic_" + safeName + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(source);
            material.name = "M_BloodRelic_" + safeName;
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = new Color(0.58f, 0.34f, 0.36f, 1f);
        material.SetFloat("_Metallic", 0.08f);
        material.SetFloat("_Glossiness", 0.28f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(0.045f, 0.0015f, 0.006f));
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject BuildPreparationAltar(Material stone, Material brass, Material blood, Material velvet)
    {
        GameObject root = new GameObject("Final Preparation Altar");
        root.transform.position = new Vector3(0f, 0f, -7.1f);
        CreatePrimitive("Altar stepped foot", PrimitiveType.Cube, new Vector3(0f, 0.16f, -7.1f), new Vector3(3.0f, 0.32f, 2.0f), stone, root.transform);
        CreatePrimitive("Altar lower molding", PrimitiveType.Cube, new Vector3(0f, 0.36f, -7.1f), new Vector3(2.75f, 0.1f, 1.76f), brass, root.transform);
        CreatePrimitive("Altar central support", PrimitiveType.Cube, new Vector3(0f, 0.69f, -7.1f), new Vector3(1.62f, 0.62f, 1.22f), stone, root.transform);
        CreatePrimitive("Altar front relief", PrimitiveType.Cube, new Vector3(0f, 0.68f, -6.475f), new Vector3(0.72f, 0.35f, 0.045f), brass, root.transform);
        CreatePrimitive("Altar front relief inset", PrimitiveType.Cube, new Vector3(0f, 0.68f, -6.445f), new Vector3(0.36f, 0.18f, 0.025f), blood, root.transform);
        CreatePrimitive("Altar capital", PrimitiveType.Cube, new Vector3(0f, 1.0f, -7.1f), new Vector3(2.92f, 0.22f, 1.88f), brass, root.transform);
        CreatePrimitive("Altar stone slab", PrimitiveType.Cube, new Vector3(0f, 1.16f, -7.1f), new Vector3(2.72f, 0.24f, 1.68f), stone, root.transform);
        CreatePrimitive("Altar dark work surface", PrimitiveType.Cube, new Vector3(0f, 1.29f, -7.1f), new Vector3(2.30f, 0.025f, 1.24f), velvet, root.transform);

        for (int side = -1; side <= 1; side += 2)
        {
            CreatePrimitive("Altar side pier", PrimitiveType.Cube, new Vector3(side * 0.78f, 0.70f, -7.1f), new Vector3(0.24f, 0.68f, 1.4f), stone, root.transform);
            CreatePrimitive("Altar brass corner", PrimitiveType.Sphere, new Vector3(side * 1.16f, 1.31f, -7.65f), Vector3.one * 0.075f, brass, root.transform);
            CreatePrimitive("Altar brass corner", PrimitiveType.Sphere, new Vector3(side * 1.16f, 1.31f, -6.55f), Vector3.one * 0.075f, brass, root.transform);
        }

        CreateHorizontalRing("Altar outer blood engraving", new Vector3(0f, 1.312f, -7.1f), 0.42f, 0.025f, blood, root.transform);
        CreateHorizontalRing("Altar inner blood engraving", new Vector3(0f, 1.313f, -7.1f), 0.17f, 0.018f, blood, root.transform);
        for (int i = 0; i < 4; i++)
        {
            GameObject ray = CreatePrimitive("Altar engraved ray", PrimitiveType.Cube, new Vector3(0f, 1.314f, -7.1f), new Vector3(0.018f, 0.006f, 0.72f), blood, root.transform);
            ray.transform.rotation = Quaternion.Euler(0f, i * 45f, 0f);
        }
        return root;
    }

    static GameObject BuildThrone(Material stone, Material brass, Material darkSteel, Material glow, Material velvet, Material blood)
    {
        GameObject root = new GameObject("Throne and Blood Source");
        CreatePrimitive("Throne Dais I", PrimitiveType.Cube, new Vector3(0f, 0.18f, 9.35f), new Vector3(9.3f, 0.36f, 6.4f), stone, root.transform);
        CreatePrimitive("Throne Dais Shadow Reveal", PrimitiveType.Cube, new Vector3(0f, 0.42f, 9.35f), new Vector3(8.65f, 0.12f, 5.85f), darkSteel, root.transform);
        CreatePrimitive("Throne Dais II", PrimitiveType.Cube, new Vector3(0f, 0.57f, 9.35f), new Vector3(7.9f, 0.28f, 5.15f), stone, root.transform);
        CreatePrimitive("Throne Dais III", PrimitiveType.Cube, new Vector3(0f, 0.83f, 9.45f), new Vector3(6.3f, 0.26f, 4.15f), stone, root.transform);
        for (int i = 0; i < 3; i++)
            CreatePrimitive("Dais Step " + i, PrimitiveType.Cube, new Vector3(0f, 0.15f + i * 0.18f, 6.06f + i * 0.48f), new Vector3(5.7f - i * 0.5f, 0.28f, 0.62f), stone, root.transform);

        CreatePrimitive("Throne Velvet Seat", PrimitiveType.Cube, new Vector3(0f, 1.72f, 10.28f), new Vector3(2.65f, 0.36f, 1.55f), velvet, root.transform);
        CreatePrimitive("Throne Seat Gold Rim", PrimitiveType.Cube, new Vector3(0f, 1.48f, 10.22f), new Vector3(2.95f, 0.16f, 1.7f), brass, root.transform);
        CreatePrimitive("Throne Back Frame", PrimitiveType.Cube, new Vector3(0f, 3.65f, 11.14f), new Vector3(3.2f, 4.1f, 0.38f), brass, root.transform);
        CreatePrimitive("Throne Back Velvet", PrimitiveType.Cube, new Vector3(0f, 3.65f, 10.91f), new Vector3(2.72f, 3.65f, 0.2f), velvet, root.transform);
        CreatePrimitive("Throne Arm L", PrimitiveType.Cube, new Vector3(-1.55f, 2.12f, 10.18f), new Vector3(0.38f, 0.42f, 1.55f), brass, root.transform);
        CreatePrimitive("Throne Arm R", PrimitiveType.Cube, new Vector3(1.55f, 2.12f, 10.18f), new Vector3(0.38f, 0.42f, 1.55f), brass, root.transform);
        CreatePrimitive("Throne Arm Velvet L", PrimitiveType.Cube, new Vector3(-1.55f, 2.36f, 10.18f), new Vector3(0.42f, 0.12f, 1.55f), velvet, root.transform);
        CreatePrimitive("Throne Arm Velvet R", PrimitiveType.Cube, new Vector3(1.55f, 2.36f, 10.18f), new Vector3(0.42f, 0.12f, 1.55f), velvet, root.transform);
        CreatePrimitive("Throne Finial L", PrimitiveType.Sphere, new Vector3(-1.55f, 2.76f, 10.18f), Vector3.one * 0.34f, glow, root.transform);
        CreatePrimitive("Throne Finial R", PrimitiveType.Sphere, new Vector3(1.55f, 2.76f, 10.18f), Vector3.one * 0.34f, glow, root.transform);

        GameObject archL = CreatePrimitive("Throne Gothic Arch L", PrimitiveType.Cube, new Vector3(-1.48f, 5.55f, 11.38f), new Vector3(0.28f, 3.35f, 0.28f), brass, root.transform);
        GameObject archR = CreatePrimitive("Throne Gothic Arch R", PrimitiveType.Cube, new Vector3(1.48f, 5.55f, 11.38f), new Vector3(0.28f, 3.35f, 0.28f), brass, root.transform);
        archL.transform.rotation = Quaternion.Euler(0f, 0f, -28f);
        archR.transform.rotation = Quaternion.Euler(0f, 0f, 28f);
        CreatePrimitive("Throne Crown Beam", PrimitiveType.Cube, new Vector3(0f, 7.0f, 11.38f), new Vector3(3.25f, 0.2f, 0.3f), brass, root.transform);
        BuildBloodSourceRelic(root.transform, darkSteel);

        for (int i = -2; i <= 2; i++)
        {
            GameObject spike = CreatePrimitive("Throne Crown Spire " + i, PrimitiveType.Cylinder, new Vector3(i * 0.78f, 7.38f + (2 - Mathf.Abs(i)) * 0.2f, 11.38f), new Vector3(0.13f, 0.42f, 0.13f), brass, root.transform);
            spike.transform.rotation = Quaternion.Euler(0f, 0f, (i & 1) == 0 ? 0f : 8f);
        }
        for (int i = -2; i <= 2; i++)
        {
            GameObject rune = CreatePrimitive("Blood Rune " + i, PrimitiveType.Cube, new Vector3(i * 2.1f, 0.06f, 7.1f), new Vector3(0.1f, 0.07f, 3.8f), glow, root.transform);
            rune.transform.rotation = Quaternion.Euler(0f, i * 7f, 0f);
        }
        return root;
    }

    static GameObject BuildHunter(string name, Vector3 position, bool mentor)
    {
        GameObject root = new GameObject(name);
        root.transform.position = position;
        CharacterController controller = root.AddComponent<CharacterController>();
        controller.height = 1.9f;
        controller.radius = 0.38f;
        controller.center = new Vector3(0f, 0.95f, 0f);
        controller.stepOffset = 0.3f;

        var controllerAsset = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HunterAnimatorPath);
        root.AddComponent<ThroneRoomVisualAnimator>().animator = mentor
            ? AddMentorModel(root.transform, controllerAsset)
            : AddPlayerModel(root.transform, controllerAsset);

        Light rim = CreatePointLight(name + " Torch Rim Light", position + new Vector3(0.8f, 2.3f, -1f), new Color(1f, 0.48f, 0.2f), 2.1f, 8f);
        rim.shadows = LightShadows.Soft;
        rim.transform.SetParent(root.transform, false);
        rim.transform.localPosition = new Vector3(0.8f, 2.3f, -1f);

        if (mentor)
        {
            root.AddComponent<ThroneRoomBoss>();
        }
        else
        {
            GameObject handTorch = CreateGitHubTorch("Hunter Handheld Torch");
            if (handTorch != null)
            {
                handTorch.transform.SetParent(root.transform, false);
                handTorch.transform.localPosition = new Vector3(-0.38f, 0.98f, 0.16f);
                handTorch.transform.localScale = Vector3.one;
                handTorch.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                PrepareHeldTorch(handTorch);
            }
            ThroneRoomPlayer player = root.AddComponent<ThroneRoomPlayer>();
            player.enabled = true;
        }
        return root;
    }


    static void BuildAgeAndAtmosphere(Material stone, Material floor, Material brass, Material flame)
    {
        foreach (string name in new[] { "WestWall", "EastWall", "NorthWall" })
        {
            GameObject sideWall = GameObject.Find(name);
            Renderer wallRenderer = sideWall != null ? sideWall.GetComponent<Renderer>() : null;
            if (wallRenderer != null)
            {
                wallRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (name == "WestWall" || name == "EastWall" || name == "NorthWall") wallRenderer.enabled = false;
            }
        }
        BuildInteriorColonnade(stone, brass);
    }

    static GameObject AddPart(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        return part;
    }

    static void CreateCape(Transform parent, Material material)
    {
        GameObject cape = new GameObject("Hooded Hunter Cape");
        cape.transform.SetParent(parent, false);
        Mesh mesh = new Mesh();
        mesh.vertices = new[]
        {
            new Vector3(-0.34f, 1.62f, -0.28f), new Vector3(0.34f, 1.62f, -0.28f),
            new Vector3(0.46f, 1.02f, -0.48f), new Vector3(0.61f, 0.16f, -0.72f),
            new Vector3(0f, 0.02f, -0.78f), new Vector3(-0.61f, 0.16f, -0.72f),
            new Vector3(-0.46f, 1.02f, -0.48f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5, 0, 5, 6 };
        mesh.RecalculateNormals();
        cape.AddComponent<MeshFilter>().sharedMesh = mesh;
        cape.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    static void CreateConePart(Transform parent, string name, Vector3 localPosition, float radius, float height, Material material)
    {
        const int sides = 8;
        GameObject cone = new GameObject(name);
        cone.transform.SetParent(parent, false);
        cone.transform.localPosition = localPosition;
        Mesh mesh = new Mesh();
        Vector3[] vertices = new Vector3[sides + 1];
        for (int i = 0; i < sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            vertices[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }
        vertices[sides] = Vector3.up * height;
        int[] triangles = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            triangles[i * 3] = i;
            triangles[i * 3 + 1] = next;
            triangles[i * 3 + 2] = sides;
        }
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        cone.AddComponent<MeshFilter>().sharedMesh = mesh;
        cone.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    static GameObject CreatePrimitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent = null)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.position = position;
        item.transform.localScale = scale;
        if (parent != null) item.transform.SetParent(parent, true);
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null && material != null) renderer.sharedMaterial = material;
        return item;
    }

    static void BuildColumn(string name, Vector3 position, Material stone, Material brass)
    {
        InstantiateUnityProp(name + " Unity Stone Pillar", PillarPrefabPath, position, Vector3.one * 1.8f);
    }

    static GameObject InstantiateUnityProp(string name, string prefabPath, Vector3 position, Vector3 scale)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (source == null)
        {
            Debug.LogError("Unity environment prefab is missing at " + prefabPath);
            return null;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (instance == null)
        {
            Debug.LogError("Could not instantiate Unity environment prefab at " + prefabPath);
            return null;
        }

        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = name;
        instance.transform.position = position;
        instance.transform.localScale = scale;
        ConvertImportedPrefab(instance);
        return instance;
    }

    static void CreateTorchStand(string name, Vector3 position, Material stone, Material brass, Material flame, bool faceRight)
    {
        GameObject torch = CreateGitHubTorch(name + " Viking Village Torch");
        if (torch == null) return;
        float inward = faceRight ? 1f : -1f;
        Vector3 wallPlatePosition = new Vector3(position.x + inward * 0.07f, 3.0f, position.z);
        CreatePrimitive(name + " Iron Wall Plate", PrimitiveType.Cube, wallPlatePosition, new Vector3(0.14f, 0.78f, 0.5f), brass);
        GameObject bracket = CreatePrimitive(name + " Iron Bracket", PrimitiveType.Cube,
            new Vector3(position.x + inward * 0.4f, 3.32f, position.z), new Vector3(0.78f, 0.14f, 0.18f), brass);
        bracket.transform.rotation = Quaternion.Euler(0f, 0f, faceRight ? -16f : 16f);
        Vector3 torchPosition = new Vector3(position.x + inward * 0.72f, 3.5f, position.z);
        CreatePrimitive(name + " Torch Socket", PrimitiveType.Cylinder, torchPosition + Vector3.down * 0.13f,
            new Vector3(0.19f, 0.12f, 0.19f), brass);
        torch.transform.position = torchPosition;
        torch.transform.localScale = Vector3.one * 0.92f;
        torch.transform.rotation = Quaternion.Euler(0f, faceRight ? 270f : 90f, 0f);

        Light firelight = CreatePointLight(name + " Firelight", torch.transform.position, new Color(1f, 0.35f, 0.11f), 2.7f, 11f);
        firelight.transform.SetParent(torch.transform, true);
        firelight.transform.localPosition = new Vector3(0f, 1.15f, 0f);
        firelight.shadows = LightShadows.None;
    }

    static GameObject CreateGitHubTorch(string name)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(TorchPrefabPath);
        if (source == null)
        {
            Debug.LogError("Unity torch prefab is missing at " + TorchPrefabPath);
            return null;
        }

        GameObject torch = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (torch == null)
        {
            Debug.LogError("Could not instantiate Unity torch prefab at " + TorchPrefabPath);
            return null;
        }

        PrefabUtility.UnpackPrefabInstance(torch, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        torch.name = name;
        RemoveTorchSmoke(torch);
        ConvertImportedPrefab(torch);
        return torch;
    }

    static void RemoveTorchSmoke(GameObject torch)
    {
        Transform[] children = torch.GetComponentsInChildren<Transform>(true);
        foreach (Transform child in children)
        {
            if (child.name.ToLowerInvariant().Contains("smoke"))
                Object.DestroyImmediate(child.gameObject);
        }
    }

    static void PrepareHeldTorch(GameObject torch)
    {
        foreach (ParticleSystem particles in torch.GetComponentsInChildren<ParticleSystem>(true))
        {
            string effectName = particles.gameObject.name.ToLowerInvariant();
            if (effectName.Contains("smoke") || effectName.Contains("spark"))
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.gameObject.SetActive(false);
                continue;
            }

            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.prewarm = false;
            main.startDelay = 0f;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    static void ConvertImportedPrefab(GameObject instance)
    {
        foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
        {
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
            foreach (Collider collider in child.GetComponents<Collider>()) Object.DestroyImmediate(collider);
        }
        foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            bool particle = renderer.GetComponent<ParticleSystem>() != null;
            if (particle)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            Material[] mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = ImportedMaterial(mats[i], particle);
            renderer.sharedMaterials = mats;
        }
        foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(child.gameObject, (StaticEditorFlags)0);
    }

    static Material ImportedMaterial(Material source, bool particle)
    {
        if (source == null) return null;
        string key = "Imported_" + source.name.Replace('/', '_') + (particle ? "_Particle" : "_Surface");
        string path = MaterialPath + "/" + key + ".mat";
        Material converted = AssetDatabase.LoadAssetAtPath<Material>(path);

        Shader shader = Shader.Find(particle ? "Vampire Hunter/Particle Additive" : "Standard");
        if (particle && shader == null) shader = Shader.Find("Legacy Shaders/Particles/Additive");
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (converted == null) converted = new Material(shader);
        else converted.shader = shader;
        converted.name = key;
        string sourcePath = AssetDatabase.GetAssetPath(source);
        string data = File.Exists(sourcePath) ? File.ReadAllText(sourcePath) : string.Empty;
        var textureMatch = System.Text.RegularExpressions.Regex.Match(data,
            @"- _(?:BaseMap|MainTex):\s+m_Texture: \{fileID: [^,]+, guid: ([a-f0-9]{32})", System.Text.RegularExpressions.RegexOptions.Singleline);
        Texture2D texture = textureMatch.Success ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(textureMatch.Groups[1].Value)) : null;
        if (texture != null && converted.HasProperty("_MainTex")) converted.mainTexture = texture;
        if (!particle && converted.HasProperty("_BumpMap"))
        {
            var normalMatch = System.Text.RegularExpressions.Regex.Match(data,
                @"- _BumpMap:\s+m_Texture: \{fileID: [^,]+, guid: ([a-f0-9]{32})", System.Text.RegularExpressions.RegexOptions.Singleline);
            if (normalMatch.Success)
            {
                Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(normalMatch.Groups[1].Value));
                if (normal != null)
                {
                    converted.SetTexture("_BumpMap", normal);
                    converted.EnableKeyword("_NORMALMAP");
                    converted.SetFloat("_BumpScale", 0.5f);
                }
            }
        }
        if (particle)
        {
            converted.color = Color.white;
            converted.SetOverrideTag("RenderType", "Transparent");
            converted.renderQueue = 3000;
        }
        else
        {
            string n = source.name.ToLowerInvariant();
            converted.color = n.Contains("torch") ? new Color(0.31f, 0.17f, 0.075f) :
                n.Contains("sword") || n.Contains("steel") ? new Color(0.24f, 0.25f, 0.27f) : Color.white;
            converted.SetFloat("_Metallic", n.Contains("sword") || n.Contains("steel") ? 0.68f : 0.02f);
            converted.SetFloat("_Glossiness", n.Contains("sword") || n.Contains("steel") ? 0.42f : 0.2f);
        }
        if (string.IsNullOrEmpty(AssetDatabase.GetAssetPath(converted))) AssetDatabase.CreateAsset(converted, path);
        else EditorUtility.SetDirty(converted);
        return converted;
    }

    static Light CreatePointLight(string name, Vector3 position, Color color, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.position = position;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        return light;
    }

    static GameObject CreateFlatStain(string name, Vector3 position, Vector2 size, Material material, float rotation)
    {
        const int points = 14;
        Vector3[] vertices = new Vector3[points + 1];
        int[] triangles = new int[points * 3];
        vertices[0] = Vector3.zero;
        for (int i = 0; i < points; i++)
        {
            float angle = i * Mathf.PI * 2f / points;
            float wobble = 0.72f + 0.28f * Mathf.Sin(i * 7.1f + rotation * 0.13f);
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * size.x * wobble, 0f, Mathf.Sin(angle) * size.y * wobble);
            int next = (i + 1) % points;
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = next + 1;
            triangles[i * 3 + 2] = i + 1;
        }
        Mesh mesh = new Mesh { name = name + " Mesh", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        GameObject stain = new GameObject(name);
        stain.transform.position = position;
        stain.transform.rotation = Quaternion.Euler(0f, rotation, 0f);
        stain.AddComponent<MeshFilter>().sharedMesh = mesh;
        stain.AddComponent<MeshRenderer>().sharedMaterial = material;
        return stain;
    }

    static void BuildStoryMarkers(Material glow, Material brass, Material clottedBlood)
    {
        GameObject emblem = CreatePrimitive("Broken Hunter Emblem", PrimitiveType.Cylinder, new Vector3(-5.6f, 0.09f, -1.4f), new Vector3(0.5f, 0.06f, 0.5f), brass);
        emblem.transform.rotation = Quaternion.Euler(90f, 0f, 20f);
        AddLore(emblem, "broken-emblem", "Broken Hunter Emblem", "The Voss crest has been cut from the badge. Someone wanted the old order forgotten.");

        Vector3[] drops =
        {
            new Vector3(-5.1f, 0.026f, -1.0f), new Vector3(-4.9f, 0.027f, -0.1f),
            new Vector3(-4.45f, 0.028f, 0.72f), new Vector3(-3.85f, 0.029f, 1.38f),
            new Vector3(-3.12f, 0.03f, 2.05f), new Vector3(-2.62f, 0.031f, 2.92f)
        };
        GameObject trail = null;
        for (int i = 0; i < drops.Length; i++)
        {
            GameObject stain = CreateFlatStain("Blood trail pool " + i, drops[i], new Vector2(0.25f + (i % 3) * 0.06f, 0.16f + (i % 2) * 0.05f), clottedBlood, -24f + i * 11f);
            if (i == 2) trail = stain;
        }
        if (trail == null) trail = CreateFlatStain("Blood trail clue", new Vector3(-3.7f, 0.03f, 0.4f), new Vector2(0.3f, 0.2f), clottedBlood, 0f);
        AddLore(trail, "blood-trail", "Blood Trail", "The red veins lead from the throne toward the ritual rooms. The source is still controlling the infected.");

        GameObject shackles = new GameObject("Empty Ritual Shackles");
        shackles.transform.position = new Vector3(16.6f, 1.2f, 5.1f);
        AddLore(shackles, "empty-shackles", "Empty Shackles", "The restraints are sized for villagers. Elias's notes called this a necessary sacrifice; the marks show three cure fragments were hidden across the castle.");
        // The combat blood lock supplies its own telegraph when it is active.
    }

    static void AddLore(GameObject target, string id, string title, string text)
    {
        ThroneRoomLoreMarker marker = target.AddComponent<ThroneRoomLoreMarker>();
        marker.markerId = id;
        marker.title = title;
        marker.text = text;
    }
}
