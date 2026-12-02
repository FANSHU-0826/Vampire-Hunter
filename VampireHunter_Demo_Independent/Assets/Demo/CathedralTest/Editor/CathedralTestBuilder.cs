using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public sealed class CathedralTestBuilder
{
    public const string ScenePath = "Assets/Demo/CathedralTest/Cathedral_Assembly_Test.unity";
    const string Folder = "Assets/Demo/CathedralTest/";
    const string Source = Folder + "Source/";
    const string Generated = Folder + "Generated/";
    const float DoorScale = 1.28f;
    const float WallHeight = 8f;

    Material stone, glass, iron, timber;
    Transform floor, structure, fittings, lights;

    [MenuItem("Vampire Hunter/Testing/Open Cathedral Assembly")]
    public static void Open()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode &&
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("Vampire Hunter/Testing/Rebuild Cathedral Assembly")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        new CathedralTestBuilder().BuildScene();
    }

    [MenuItem("Vampire Hunter/Testing/Build Courtyard Library Front")]
    public static void BuildCourtyardLibraryFront()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Room01PlayEntry.OrbitCourtyard);
        var exit = Object.FindObjectsOfType<CourtyardInteraction>()
            .Single(item => item.kind == CourtyardInteraction.Kind.LibraryDoor);
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponent<CourtyardLibraryFacade>()) Object.DestroyImmediate(root);

        var builder = new CathedralTestBuilder
        {
            stone = Load<Material>(Generated + "Cathedral stone.mat"),
            glass = Load<Material>(Generated + "Stained glass.mat"),
            timber = Load<Material>(Generated + "DoorEntrance oak and iron.mat")
        };
        builder.BuildLibraryFront(exit.transform.position);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the Courtyard library front.");
    }

    void BuildLibraryFront(Vector3 oldExit)
    {
        var front = Group("East-bank library vestibule");
        var facade = front.gameObject.AddComponent<CourtyardLibraryFacade>();
        facade.doorLamps = new Light[2];

        MeshObject("Fitted stone doorway", front, Load<Mesh>(Generated + "Stone portal.asset"), stone, true);
        Piece("wall_rose_window_01", "West-facing rose window", front, new Vector3(0, 4.9f, 0),
            new Vector3(.50f, .21f, .52f));
        Piece("rooftop_02", "Central gable and roof", front, new Vector3(0, 8.22f, 1.65f),
            new Vector3(.52f, .40f, .53f), 180f);
        Piece("vault_large_01", "Entrance vault", front, new Vector3(0, 8.2f, 2.35f),
            new Vector3(.5f, .37f, .37f));
        Piece("wall_01", "Recessed inner masonry", front, new Vector3(0, -.4f, 3.75f),
            new Vector3(.48f, .54f, .52f), 0, true);
        Piece("floor_02", "Stone threshold and recess paving", front, new Vector3(0, -.43f, 1.69f),
            new Vector3(.38f, .40f, .44f), collision: true);
        var backWall = Group("Inner boundary", front);
        Boundary(backWall, new Vector3(0, 1.9f, 3.60f), new Vector3(3.8f, 4.5f, .6f));

        for (int side = -1; side <= 1; side += 2)
        {
            string direction = side < 0 ? "Left" : "Right";
            var leaf = MeshObject("DoorEntrance " + direction, front, Load<Mesh>(Generated + "DoorEntrance " + direction + ".asset"), timber, false);
            leaf.transform.localPosition = new Vector3(side * 1.30f, 0, -.03f);
            if (side < 0) facade.leftLeaf = leaf.transform;
            else facade.rightLeaf = leaf.transform;

            Piece("wall_01", direction + " central wall", front, new Vector3(side * 4, -.22f, 0),
                new Vector3(.5f, .528f, .57f));
            Piece("tower_small_01", direction + " entrance tower", front, new Vector3(side * 5.65f, -.60f, -.45f),
                new Vector3(.46f, .258f, .52f), side < 0 ? 0f : 90f);
            Piece("wall_01", direction + " tower foundation", front, new Vector3(side * 5.65f, -4.9f, -.20f),
                new Vector3(.34f, .27f, 2.35f));
            int bays = side < 0 ? 3 : 2;
            for (int bay = 0; bay < bays; bay++)
            {
                float x = side * (7.95f + bay * 3.25f);
                Piece(bay % 2 == 0 ? "wall_window_01" : "wall_01", direction + " curtain wall " + (bay + 1),
                    front, new Vector3(x, -1.25f, .46f), new Vector3(.409f, .465f, .69f), 180f);
                float foundationBottom = side < 0 ? -5.45f : -9.0f;
                Piece("wall_01", direction + " retaining masonry " + (bay + 1), front,
                    new Vector3(x, foundationBottom, .59f),
                    new Vector3(.409f, (-1.20f - foundationBottom) / 16f, 1.21f));
                Piece("wall_trim_01", direction + " upper stone course " + (bay + 1),
                    front, new Vector3(x, 6.05f, .44f), new Vector3(.41f, .23f, 1.13f), 180f);
                Piece("column_small_01", direction + " attached pier " + (bay + 1),
                    front, new Vector3(x + side * 1.6f, -1.28f, -.02f), new Vector3(.37f, .86f, .48f));
            }

            float wingEnd = 6.32f + bays * 3.25f;
            Piece("flying_buttress_01", direction + " outer buttress", front,
                new Vector3(side * (wingEnd - 1.7f), -1.3f, 1.95f),
                new Vector3(.30f, .24f, .35f), 90f);
            Piece("wall_corner_01", direction + " returned end wall", front, new Vector3(side * (wingEnd - .35f), -1.35f, 2.3f),
                new Vector3(.32f, .39f, .38f), side < 0 ? 0f : 180f);
            var boundary = Group(direction + " wall collision", front);
            Boundary(boundary, new Vector3(side * ((wingEnd + 1.37f) / 2), 2.05f, .27f),
                new Vector3(wingEnd - 1.37f, 7.1f, 1.08f));
            Boundary(boundary, new Vector3(side * (wingEnd - .25f), 1.8f, 2.15f),
                new Vector3(.85f, 6.8f, 4f));
            Boundary(boundary, new Vector3(side * 1.75f, 1.85f, 1.98f),
                new Vector3(.55f, 4.4f, 3.45f));

            var lamp = Group("Library door lantern", front).gameObject.AddComponent<Light>();
            lamp.transform.localPosition = new Vector3(side * 1.78f, 2.13f, -.69f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .64f, .34f);
            lamp.range = 5f;
            lamp.intensity = 3.2f;
            lamp.enabled = false;
            facade.doorLamps[(side + 1) / 2] = lamp;
        }

        var door = Group("Cathedral double door lock", front);
        facade.lockedBarrier = Boundary(door, new Vector3(0, 2.25f, 0), new Vector3(2.83f, 4.5f, .44f));
        facade.lockedBarrier.gameObject.AddComponent<CourtyardBarrier>();
        Vector3 approach = new Vector3(33.2f, oldExit.y, -16.5f);
        front.SetPositionAndRotation(oldExit, Quaternion.LookRotation(oldExit - approach));
    }

    static BoxCollider Boundary(Transform parent, Vector3 center, Vector3 size)
    {
        // A child per box lets the matching obstacle share the same origin and extent.
        var volume = Group("Masonry volume", parent);
        volume.localPosition = Vector3.zero;
        var collider = volume.gameObject.AddComponent<BoxCollider>();
        collider.center = center;
        collider.size = size;
        var obstacle = volume.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = center;
        obstacle.size = size;
        obstacle.carving = true;
        return collider;
    }

    void BuildScene()
    {
        if (!AssetDatabase.IsValidFolder(Generated.TrimEnd('/')))
            AssetDatabase.CreateFolder(Folder.TrimEnd('/'), "Generated");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrepareMaterials();
        floor = Group("Stone paving and approach");
        structure = Group("Cathedral shell");
        fittings = Group("Doors and furnishings");
        lights = Group("Cathedral lighting");
        BuildPaving();
        BuildWalls();
        BuildRoof();
        BuildEntrance();
        BuildSanctuary();
        BuildLighting();

        var navigation = Group("Cathedral walkable surface").gameObject.AddComponent<NavMeshSurface>();
        navigation.collectObjects = CollectObjects.Volume;
        navigation.center = new Vector3(0, 2, 6);
        navigation.size = new Vector3(22, 6, 34);
        navigation.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navigation.overrideVoxelSize = true;
        navigation.voxelSize = .085f;
        navigation.BuildNavMesh();
        if (!navigation.navMeshData)
            throw new InvalidOperationException("The cathedral has no walkable surface.");

        navigation.RemoveData();
        navigation.navMeshData = Store(navigation.navMeshData, "Cathedral Navigation.asset");
        navigation.AddData();
        AddPlayer();
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save the cathedral test scene.");
        Debug.Log("Cathedral assembly scene saved: " + ScenePath);
    }

    void PrepareMaterials()
    {
        stone = Lit("Cathedral stone", "trim_sheet_1024x1024.png", new Color(.83f, .86f, .91f), .14f);
        glass = Lit("Stained glass", "window_diffuse_1024x1024.png", new Color(.73f, .88f, 1f), .23f);
        glass.EnableKeyword("_EMISSION");
        glass.SetTexture("_EmissionMap", Load<Texture2D>(Source + "window_emission_1024x1024.png"));
        glass.SetColor("_EmissionColor", new Color(.36f, .57f, .88f));
        iron = Lit("Chandelier iron", "chandelier_diffuse_1024x1024.png", Color.white, .25f);
        timber = Lit("DoorEntrance oak and iron", "SM_DoorEntranceCastle_Albedo.png", Color.white, .24f);
        string normalPath = Source + "SM_DoorEntranceCastle_Normal.png";
        var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }
        timber.SetTexture("_BumpMap", Load<Texture2D>(normalPath));
        timber.SetTexture("_OcclusionMap", Load<Texture2D>(Source + "SM_DoorEntranceCastle_AO.png"));
        timber.EnableKeyword("_NORMALMAP");
        timber.EnableKeyword("_OCCLUSIONMAP");
    }

    void BuildPaving()
    {
        for (int bay = -2; bay < 5; bay++)
        for (int lane = -1; lane <= 1; lane++)
        {
            float x = lane * 4;
            float z = bay * 4 + 2;
            Piece(lane == 0 ? "floor_02" : "floor_01", "Paving " + lane + "." + bay,
                floor, new Vector3(x, -.5f, z), Vector3.one * .5f, collision: true);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Piece("floor_01", "Apron shoulder", floor, new Vector3(side * 8, -.5f, -2),
                Vector3.one * .5f, collision: true);
            Piece("floor_01", "Apron shoulder", floor, new Vector3(side * 8, -.5f, -6),
                Vector3.one * .5f, collision: true);
        }
    }

    void BuildWalls()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int bay = 0; bay < 5; bay++)
                Piece("wall_window_large_01", "Nave window " + side + "." + (bay + 1), structure,
                    new Vector3(side * 6, 0, bay * 4 + 2), Vector3.one * .5f, -side * 90f, true);

            Piece("wall_01", "Entrance wing", structure, new Vector3(side * 4, 0, 0),
                Vector3.one * .5f, 180, true);
            Piece("wall_window_large_01", "Sanctuary side window", structure, new Vector3(side * 4, 0, 20),
                Vector3.one * .5f, 180, true);
            Piece("tower_small_01", "Entrance spire " + side, structure,
                new Vector3(side * 5.65f, 0, -.39f), new Vector3(.51f, .30f, .48f),
                side == -1 ? 0 : 90, true);

            for (int rib = 0; rib <= 5; rib++)
                Piece("column_small_01", "Vault pier " + side + "." + rib, structure,
                    new Vector3(side * 5.77f, 0, rib * 4), new Vector3(.67f, .887f, .67f), collision: true);
        }
        Piece("wall_rose_window_01", "Sanctuary rose window", structure,
            new Vector3(0, 0, 20), Vector3.one * .5f, collision: true);
        Piece("wall_rose_window_01", "Entrance rose window", structure,
            new Vector3(0, 4.90f, 0), new Vector3(.5f, (WallHeight - 4.90f) / 16f, .52f), 0, true);
    }

    void BuildRoof()
    {
        for (int bay = 0; bay < 5; bay++)
        {
            float z = bay * 4 + 2;
            Piece("vault_large_01", "Ribbed vault " + (bay + 1), structure,
                new Vector3(0, WallHeight, z), Vector3.one * .5f);
            float yaw = bay == 0 ? 180f : 0;
            float offset = bay == 0 ? -.425f : bay == 4 ? .425f : 0;
            Piece(bay == 0 || bay == 4 ? "rooftop_02" : "rooftop_01", "Roof bay " + (bay + 1),
                structure, new Vector3(0, WallHeight, z + offset), new Vector3(.535f, .51f, .5f), yaw);
        }
    }

    void BuildEntrance()
    {
        // The stone surround follows the leaf silhouette from the original FBX.
        float[] halfWidths = { 1.40f, 1.40f, 1.40f, 1.35f, 1.29f, 1.19f, 1.06f, .89f, .74f, .56f, .30f, 0 };
        float[] heights = { 0, 2.45f, 3.78f, 4.03f, 4.16f, 4.32f, 4.45f, 4.55f, 4.64f, 4.71f, 4.76f, 4.78f };
        var vertices = new List<Vector3>();
        var faces = new List<int>();
        var uv = new List<Vector2>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int index = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            uv.AddRange(new[] { ua, ub, uc, ud });
            faces.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
        }
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < heights.Length; i++)
            {
                float bottom = heights[i];
                float top = i + 1 == heights.Length ? 4.905f : heights[i + 1];
                float innerBottom = side * halfWidths[i];
                float innerTop = side * halfWidths[Mathf.Min(i + 1, halfWidths.Length - 1)];
                float outer = side * 2;
                float tileBase = bottom < 2.45f ? 0 : 2.45f;
                Vector2 Masonry(Vector3 point) =>
                    new Vector2(.5f + point.x * .247f, .081f + (point.y - tileBase) * .125f);
                foreach (float z in new[] { -.28f, .28f })
                {
                    Vector3 a = new Vector3(innerBottom, bottom, z);
                    Vector3 b = new Vector3(outer, bottom, z);
                    Vector3 c = new Vector3(outer, top, z);
                    Vector3 d = new Vector3(innerTop, top, z);
                    if (side * z < 0) Quad(d, c, b, a, Masonry(d), Masonry(c), Masonry(b), Masonry(a));
                    else Quad(a, b, c, d, Masonry(a), Masonry(b), Masonry(c), Masonry(d));
                }
                if (i + 1 == heights.Length) continue;
                Vector3 frontBottom = new Vector3(innerBottom, bottom, -.28f);
                Vector3 rearBottom = new Vector3(innerBottom, bottom, .28f);
                Vector3 rearTop = new Vector3(innerTop, top, .28f);
                Vector3 frontTop = new Vector3(innerTop, top, -.28f);
                Vector2 u0 = new Vector2(.42f, Masonry(frontBottom).y);
                Vector2 u1 = new Vector2(.56f, u0.y);
                Vector2 u2 = new Vector2(.56f, Masonry(frontTop).y);
                Vector2 u3 = new Vector2(.42f, u2.y);
                if (side > 0) Quad(frontBottom, rearBottom, rearTop, frontTop, u0, u1, u2, u3);
                else Quad(frontTop, rearTop, rearBottom, frontBottom, u3, u2, u1, u0);
            }
        }
        var portal = new Mesh { name = "Fitted cathedral portal" };
        portal.SetVertices(vertices);
        portal.SetUVs(0, uv);
        portal.SetTriangles(faces, 0);
        portal.RecalculateNormals();
        portal.RecalculateBounds();
        MeshObject("Fitted stone doorway", structure, Store(portal, "Stone portal.asset"), stone, true);

        var original = Load<GameObject>(Source + "DoorMedieval.fbx");
        var largest = original.GetComponentsInChildren<MeshFilter>().OrderByDescending(mesh =>
            mesh.GetComponent<Renderer>().bounds.size.y).First();
        if (largest.name != "DoorEntrance")
            throw new InvalidOperationException("Unexpected main door model: " + largest.name);

        for (int side = -1; side <= 1; side += 2)
        {
            string leafName = side < 0 ? "Left" : "Right";
            Vector3 hinge = new Vector3(side * 1.30f, 0, -.03f);
            var mesh = SplitLeaf(largest, side, hinge);
            var leaf = MeshObject("DoorEntrance - " + leafName + " leaf", fittings,
                Store(mesh, "DoorEntrance " + leafName + ".asset"), timber, true);
            leaf.transform.localPosition = hinge;
            leaf.transform.localRotation = Quaternion.Euler(0, -side * 69f, 0);
        }
    }

    static Mesh SplitLeaf(MeshFilter original, int side, Vector3 hinge)
    {
        Mesh source = original.sharedMesh;
        var matrix = original.transform.localToWorldMatrix;
        var positions = source.vertices.Select(v => matrix.MultiplyPoint3x4(v)).ToArray();
        var sourceNormals = source.normals;
        var sourceUv = source.uv;
        var sourceIndices = source.triangles;
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        var remap = new Dictionary<int, int>();
        for (int i = 0; i < sourceIndices.Length; i += 3)
        {
            float a = positions[sourceIndices[i]].x;
            float b = positions[sourceIndices[i + 1]].x;
            float c = positions[sourceIndices[i + 2]].x;
            if (Mathf.Min(a, b, c) < -.001f && Mathf.Max(a, b, c) > .001f)
                throw new InvalidOperationException("A door triangle crosses the two leaves.");
            if (side * (a + b + c) <= 0f) continue;
            for (int j = i; j < i + 3; j++)
            {
                int index = sourceIndices[j];
                if (!remap.TryGetValue(index, out int mapped))
                {
                    mapped = vertices.Count;
                    remap.Add(index, mapped);
                    vertices.Add(positions[index] * DoorScale - new Vector3(hinge.x, hinge.y, 0));
                    normals.Add(matrix.MultiplyVector(sourceNormals[index]).normalized);
                    uv.Add(sourceUv[index]);
                }
                indices.Add(mapped);
            }
        }
        if (indices.Count == 0) throw new InvalidOperationException("Empty door leaf.");
        var mesh = new Mesh { name = "DoorEntrance " + (side < 0 ? "left" : "right") };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    void BuildSanctuary()
    {
        Piece("platform_01", "Altar dais", fittings, new Vector3(0, 0, 17.8f),
            new Vector3(.55f, .06f, .49f), collision: true);
        Piece("altar_01", "Stone altar", fittings, new Vector3(0, .18f, 18.35f),
            new Vector3(.97f, 1f, 1f), collision: true);
        for (int bay = 0; bay < 3; bay++)
            Piece("chandelier_01", "Nave chandelier " + (bay + 1), fittings,
                new Vector3(0, 5.95f, 4 + bay * 5.25f), new Vector3(.51f, .63f, .51f));
    }

    void BuildLighting()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.32f, .38f, .51f);
        RenderSettings.ambientEquatorColor = new Color(.30f, .30f, .35f);
        RenderSettings.ambientGroundColor = new Color(.17f, .16f, .18f);
        var key = Group("Cool exterior key", lights).gameObject.AddComponent<Light>();
        key.type = LightType.Directional;
        key.transform.rotation = Quaternion.Euler(35, -32, 0);
        key.color = new Color(.79f, .86f, 1f);
        key.intensity = 1.23f;
        key.shadows = LightShadows.Soft;

        Point("Warm doorway fill", new Vector3(0, 3.8f, -3), new Color(1f, .73f, .47f), 9f, 5.8f);
        for (int bay = 0; bay < 3; bay++)
            Point("Warm chandelier light " + (bay + 1), new Vector3(0, 5.72f, 4 + bay * 5.25f),
                new Color(1f, .67f, .37f), 9f, 8f);
        Point("West window spill", new Vector3(-4.55f, 4.1f, 7.2f), new Color(.48f, .67f, 1f), 7.1f, 3.2f);
        Point("East window spill", new Vector3(4.55f, 4.1f, 11.4f), new Color(.48f, .67f, 1f), 7.1f, 3.2f);
        Point("Rose window fill", new Vector3(0, 5.55f, 18f), new Color(.46f, .68f, 1f), 11f, 8f);
        Point("Altar fill", new Vector3(0, 2.5f, 16.65f), new Color(1f, .74f, .49f), 6f, 3.8f);
    }

    void AddPlayer()
    {
        const string playerPath = "Assets/Demo/Characters/Hunter/Hunter_SettlementPlayer.prefab";
        var player = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(playerPath));
        player.name = "Hunter - assembly test";
        player.transform.SetPositionAndRotation(new Vector3(0, .04f, -4.4f), Quaternion.identity);
        Object.DestroyImmediate(player.GetComponent<DemoPrologueFlow>());
        Object.DestroyImmediate(player.GetComponent<DemoInvestigation>());
        foreach (var listener in player.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
        foreach (var embedded in player.GetComponentsInChildren<Camera>(true))
        {
            embedded.enabled = false;
            embedded.tag = "Untagged";
        }

        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.105f, .144f, .218f);
        camera.fieldOfView = 67;
        camera.nearClipPlane = .075f;
        camera.farClipPlane = 130;
        camera.gameObject.AddComponent<AudioListener>();

        var follow = camera.gameObject.AddComponent<DemoCamera>();
        follow.target = player.transform;
        follow.orbit = true;
        follow.startYaw = 0;
        follow.startPitch = -6f;
        follow.startDistance = 4.2f;
        follow.maxDistance = 6f;
        player.GetComponent<DemoMovement>().viewCamera = camera;
        player.GetComponent<DemoMovement>().speed = 2.2f;
        follow.GetOrbitPose(out Vector3 position, out Quaternion rotation);
        camera.transform.SetPositionAndRotation(position, rotation);
    }

    void Point(string name, Vector3 position, Color color, float range, float intensity)
    {
        var light = Group(name, lights).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.transform.localPosition = position;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
    }

    GameObject Piece(string sourceName, string name, Transform parent, Vector3 centerAtBase,
        Vector3 scale, float yaw = 0, bool collision = false)
    {
        var wrapper = Group(name, parent);
        wrapper.localRotation = Quaternion.Euler(0, yaw, 0);
        wrapper.localScale = scale;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Source + sourceName + ".fbx"), wrapper);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                material && material.name == "window atlas" ? glass :
                sourceName == "chandelier_01" ? iron : stone).ToArray();
            if (collision)
                renderer.gameObject.AddComponent<MeshCollider>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
        }
        wrapper.position += centerAtBase - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return wrapper.gameObject;
    }

    static Transform Group(string name, Transform parent = null)
    {
        var transform = new GameObject(name).transform;
        transform.SetParent(parent, false);
        return transform;
    }

    static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, bool collision)
    {
        var gameObject = Group(name, parent).gameObject;
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (collision) gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        return gameObject;
    }

    static Material Lit(string name, string texture, Color tint, float smoothness)
    {
        string filename = name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(Generated + filename);
        if (!material)
            material = Store(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }, filename);
        material.SetTexture("_BaseMap", Load<Texture2D>(Source + texture));
        material.SetColor("_BaseColor", tint);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset) throw new InvalidOperationException("Missing cathedral asset: " + path);
        return asset;
    }

    static T Store<T>(T value, string filename) where T : Object
    {
        string path = Generated + filename;
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(value, path);
            return value;
        }
        EditorUtility.CopySerialized(value, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(value);
        return existing;
    }
}
