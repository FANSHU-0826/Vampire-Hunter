using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class LibraryHallBuilder
{
    const string MazeScene = "Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity";
    const string MazeMeshFolder = Gen + "FormalMaze/";
    const string MazeRootName = "Formal shelf maze";

    [MenuItem("Vampire Demo/Rebuild formal library maze")]
    public static void RebuildFormalMaze()
    {
        var scene = EditorSceneManager.OpenScene(MazeScene);
        var connection = Object.FindObjectsOfType<CourtyardLibraryConnection>()
            .Single(item => item.continuousHall);
        var hall = connection.continuousHall;
        var puzzle = Object.FindObjectsOfType<LibraryHallPuzzle>().Single();
        var environment = hall.Find("Environment");
        var oldMaze = hall.Find(MazeRootName);
        if (oldMaze) Object.DestroyImmediate(oldMaze.gameObject);
        Disable(environment, "Static_Bookshelves");
        foreach (var child in environment.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Raised archive landing [sanctum_floor_02]" ||
                child.name == "Archive approach stair [sanctum_stairs_01]" ||
                child.name == "Archive terrace guard [railing_01]" ||
                child.name == "Gate guardian's plinth [pedestal_01]")
                child.gameObject.SetActive(false);
        }
        var props = environment.Find("Gothic_Props_Lights");
        Disable(props, "Nave_runner");
        Disable(props, "Archive_rug");
        foreach (var fixture in environment.GetComponentsInChildren<Transform>(true))
            if (fixture.name.StartsWith("Shelf candle", StringComparison.Ordinal)) fixture.gameObject.SetActive(false);
        Disable(environment, "Moonlight_Shafts");
        Disable(environment, "Dust motes");
        Disable(environment, "Arcade_Gothic_Piers");
        Disable(environment, "Wall_Pilasters");
        foreach (var piece in environment.GetComponentsInChildren<Transform>(true))
        {
            string name = piece.name;
            if (name.StartsWith("Clustered nave pier", StringComparison.Ordinal) ||
                name.StartsWith("Reading aisle engaged pier", StringComparison.Ordinal) ||
                (name.StartsWith("Pier ", StringComparison.Ordinal) && name.EndsWith(" collision", StringComparison.Ordinal)) ||
                name.StartsWith("Paving ", StringComparison.Ordinal) ||
                name.StartsWith("West guardian pedestal", StringComparison.Ordinal) ||
                (name.StartsWith("hooded-figure-statue placement", StringComparison.Ordinal) &&
                    hall.InverseTransformPoint(piece.position).x < 10))
                piece.gameObject.SetActive(false);

            if (name.EndsWith(" collision", StringComparison.OrdinalIgnoreCase))
                foreach (var renderer in piece.GetComponents<Renderer>()) renderer.enabled = false;
            if (name == "Reading desk collision" || name == "Table collision" ||
                name == "Guardian collision" || name == "Astrarium collision" ||
                name == "Loose candles wax" || name == "Loose candles flames" ||
                name == "Astrarium plinth" || name == "Astrarium plinth collision" ||
                name.StartsWith("NoctuaAstrarium", StringComparison.Ordinal))
                piece.gameObject.SetActive(false);
            // This floor-standing gallery pier sits inside R2's east opening and
            // its mesh collider seals the side passage even when the shelf is open.
            var local = hall.InverseTransformPoint(piece.position);
            if (name.StartsWith("Gallery stone corbel pier", StringComparison.Ordinal) &&
                Mathf.Abs(local.x - 32.63f) < .8f && Mathf.Abs(local.z - 14.55f) < .8f)
                piece.gameObject.SetActive(false);
        }
        // The former reading-room furniture was dressed against shelves and columns
        // which no longer exist. Keep supported station props and remove that set.
        foreach (var fixture in props.Cast<Transform>())
        {
            string name = fixture.name;
            if (name.StartsWith("Reading ladder", StringComparison.Ordinal) ||
                name.StartsWith("Reading table", StringComparison.Ordinal) ||
                name.StartsWith("Chair", StringComparison.Ordinal) ||
                name.StartsWith("Collapsed masonry", StringComparison.Ordinal) ||
                name.StartsWith("Candelabra", StringComparison.Ordinal) ||
                name.StartsWith("Globe", StringComparison.Ordinal) ||
                name.StartsWith("Stacked volumes", StringComparison.Ordinal) ||
                name.StartsWith("Ivy on arcade", StringComparison.Ordinal) ||
                name.StartsWith("Wall sconce", StringComparison.Ordinal) ||
                name.StartsWith("MedievalWritingDesk", StringComparison.Ordinal) ||
                name.StartsWith("Writing desk collision", StringComparison.Ordinal) ||
                name.StartsWith("Reading desk collision", StringComparison.Ordinal) ||
                name.StartsWith("OpenBook placement", StringComparison.Ordinal) ||
                name.StartsWith("Astrarium plinth east", StringComparison.Ordinal) ||
                (name.StartsWith("NoctuaAstrarium", StringComparison.Ordinal) && fixture.localPosition.x > 20))
                fixture.gameObject.SetActive(false);
        }
        foreach (var child in environment.Cast<Transform>().Where(t => t.name.StartsWith("Pivot_Scratch_")))
            child.gameObject.SetActive(false);

        Directory.CreateDirectory(MazeMeshFolder);
        rng = new System.Random(20261207);
        var maze = Group(MazeRootName, hall);
        var floors = new MB();
        floors.Box(new Vector3(21f, -.122f, 15f), new Vector3(42f, .25f, 30f),
            Quaternion.identity, 1.65f);
        MazeMesh("Single hall flagstone surface", maze, floors, MazeMaterial("Hall_Floor_Flagstone"));
        // The same zero-height walk plane supports the visible stone tiles.
        Solid(maze, "Hall floor support", new Vector3(21, -.125f, 15), new Vector3(42, .25f, 30));
        foreach (var rug in props.Cast<Transform>().Where(item => item.name.EndsWith("_rug")))
        {
            if (rug.name == "Platform_rug")
                rug.localPosition = new Vector3(0f, -.905f, 0f);
            else if (rug.localPosition.y < .015f)
                rug.localPosition = new Vector3(rug.localPosition.x, .015f, rug.localPosition.z);
        }

        var shelves = new[] { puzzle.r1, puzzle.r2, puzzle.r3 };
        var gates = new[] { new Vector2(10.6f, 7.6f), new Vector2(30.3f, 15.6f), new Vector2(14.1f, 23.1f) };
        var frames = new MB();
        var volumes = new MB();
        var brass = new MB();
        var masonry = new MB();
        var flames = new MB();
        var craftedWood = new MB();
        var craftedBrass = new MB();
        const float wallDepth = 1.08f;
        const float wallHeight = 3.55f;

        for (int i = 0; i < shelves.Length; i++)
        {
            var gate = gates[i];
            var shelf = shelves[i];
            shelf.transform.SetPositionAndRotation(hall.TransformPoint(new Vector3(gate.x, 0, gate.y)), hall.rotation);
            shelf.transform.localScale = new Vector3(1, .78f, 1);
            var marker = FindDeep(hall, shelf.shelfId + "_ShelfPivot");
            if (marker) marker.position = shelf.transform.position;
            Rank(new Vector2(.35f, gate.y), new Vector2(gate.x - 3.05f, gate.y));
            Rank(new Vector2(gate.x + 3.05f, gate.y), new Vector2(41.65f, gate.y));

            var ring = new MB();
            RingDisc(ring, new Vector3(gate.x, .03f, gate.y), 2.93f, 3.09f, .035f, Vector3.up, 48, 1f);
            MazeMesh("Pivot track " + shelf.shelfId, maze, ring, MazeMaterial("Hall_Aged_Brass"));
            foreach (var child in shelf.transform.Cast<Transform>().ToArray())
            {
                if (child.name.StartsWith("Rotating_", StringComparison.Ordinal)) child.gameObject.SetActive(false);
                if (child.name.StartsWith("Maze rotor ", StringComparison.Ordinal) ||
                    child.name.StartsWith("Pivot cap ", StringComparison.Ordinal)) Object.DestroyImmediate(child.gameObject);
            }

            var rotor = new MB();
            var rotorBooks = new MB();
            var rotorBrass = new MB();
            BookcaseLocal(rotor, rotorBooks, 6.2f, .95f, 4.4f, 7, true);
            var crown = new Vector3(0, 4.42f, 0);
            rotor.Cylinder(crown, .66f, .76f, .24f, 24, 1.4f, true, true);
            Gear(rotorBrass, crown + Vector3.up * .14f, .66f, Vector3.up, 20, 1f);
            rotorBrass.Box(crown + new Vector3(1.4f, .14f, 0), new Vector3(2.75f,.14f,.28f), Quaternion.identity, 1f);
            for (int segment = 0; segment < 12; segment++)
            {
                float angle = -87f + segment * 16f;
                var turn = Quaternion.Euler(0, angle, 0);
                var rim = crown + turn * Vector3.forward * 2.93f;
                rotor.Box(rim, new Vector3(.9f,.22f,.32f), turn, 1.2f);
                rotorBrass.Box(rim + Vector3.up * .13f, new Vector3(.87f,.055f,.055f), turn, 1f);
                if (segment % 3 == 0)
                    rotor.Box(rim - Vector3.up * .54f, new Vector3(.16f,.98f,.20f), turn, 1.1f);
            }
            MazeMesh("Maze rotor oak " + shelf.shelfId, shelf.transform, rotor, MazeMaterial("Hall_Door_Oak"));
            MazeMesh("Maze rotor volumes " + shelf.shelfId, shelf.transform, rotorBooks, MazeMaterial("Hall_Book_Rows"));
            MazeMesh("Maze rotor brass " + shelf.shelfId, shelf.transform, rotorBrass, MazeMaterial("Hall_Aged_Brass"));
        }

        // Lower bank: a long switchback and a short loop around the low central shelf.
        Rank(new Vector2(4.2f, 7.6f), new Vector2(4.2f, 12.8f));
        Rank(new Vector2(4.2f, 12.8f), new Vector2(8.1f, 12.8f));
        Rank(new Vector2(17.8f, 10.1f), new Vector2(23.3f, 10.1f), 2.55f);
        Rank(new Vector2(14.7f, 15.6f), new Vector2(14.7f, 12.65f));
        Rank(new Vector2(14.7f, 12.65f), new Vector2(25.6f, 12.65f));
        Rank(new Vector2(36.3f, 7.6f), new Vector2(36.3f, 11.8f));
        Rank(new Vector2(36.3f, 11.8f), new Vector2(39.2f, 11.8f));

        // Upper bank: the route folds around alternating spurs and an east reading nook.
        // Leave the north 2.1m of this wall open as the blood-seal alcove doorway.
        Rank(new Vector2(34.7f, 21.0f), new Vector2(34.7f, 18.65f));
        Rank(new Vector2(34.7f, 18.65f), new Vector2(39.1f, 18.65f));
        Rank(new Vector2(22.5f, 15.6f), new Vector2(22.5f, 18.2f));
        Rank(new Vector2(22.5f, 18.2f), new Vector2(26.8f, 18.2f));
        Rank(new Vector2(20.1f, 23.1f), new Vector2(20.1f, 20.4f));
        Rank(new Vector2(11f, 15.6f), new Vector2(11f, 19.4f));
        Rank(new Vector2(5.3f, 23.1f), new Vector2(5.3f, 19.6f));
        Rank(new Vector2(5.3f, 19.6f), new Vector2(8.1f, 19.6f));

        // Perimeter dressing leaves the bridge, crypt opening and puzzle circulation clear.
        Rank(new Vector2(1.2f, 1.35f), new Vector2(16.5f, 1.35f), 3.1f);
        Rank(new Vector2(25.5f, 1.35f), new Vector2(40.8f, 1.35f), 3.1f);
        Rank(new Vector2(.9f, 2.8f), new Vector2(.9f, 27.7f), 3.1f);
        Rank(new Vector2(41.1f, 2.8f), new Vector2(41.1f, 27.7f), 3.1f);
        Rank(new Vector2(1.5f, 28.8f), new Vector2(15.5f, 28.8f), 3.1f);
        Rank(new Vector2(28.5f, 28.8f), new Vector2(40.5f, 28.8f), 3.1f);

        foreach (float x in new[] { 9f, 33f })
        {
            masonry.Box(new Vector3(x, -.3f, -.25f), new Vector3(18f, 1.23f, 1.12f), Quaternion.identity, 1.65f);
            masonry.Box(new Vector3(x, .36f, -.25f), new Vector3(18.1f, .22f, 1.36f), Quaternion.identity, 1.65f);
        }
        foreach (float x in new[] { -.42f, 42.42f })
        {
            masonry.Box(new Vector3(x, -.05f, 15f), new Vector3(1.05f, 1.7f, 31.2f), Quaternion.identity, 1.65f);
            masonry.Box(new Vector3(x, 3.22f, 15f), new Vector3(1.10f, .28f, 31.2f), Quaternion.identity, 1.65f);
        }
        foreach (float x in new[] { 8f, 34f })
            masonry.Box(new Vector3(x, 3.31f, 30.3f), new Vector3(17.1f, .45f, 1.42f), Quaternion.identity, 1.65f);
        var bridge = new MB();
        for (int i = 0; i < 8; i++)
        {
            float z = -.63f - i * 1.28f;
            bridge.Box(new Vector3(21f, -.22f, z), new Vector3(5.4f,.42f,1.28f), Quaternion.identity, 1.25f);
        }
        foreach (float x in new[] { 18.12f, 23.88f })
        {
            masonry.Box(new Vector3(x, .13f, -5.2f), new Vector3(.37f, .58f, 10.3f), Quaternion.identity, 1.4f);
            masonry.Box(new Vector3(x, .48f, -5.2f), new Vector3(.52f, .15f, 10.3f), Quaternion.identity, 1.4f);
            masonry.Box(new Vector3(x, .55f, -1.38f), new Vector3(.74f, 1.29f, .74f), Quaternion.identity, 1.4f);
        }
        MazeMesh("Recessed bridge approach", maze, bridge, MazeMaterial("Hall_Floor_Flagstone"));
        MazeMesh("Bridge side masonry", maze, masonry, MazeMaterial("Hall_Floor_Flagstone"));
        MazeMesh("Joined oak cabinetry", maze, frames, MazeMaterial("Hall_Door_Oak"));
        MazeMesh("Book spines", maze, volumes, MazeMaterial("Hall_Book_Rows"));

        MoveWithAnchor(hall, "G_ArchiveDrive", "ArchiveDrive_G", new Vector3(33.8f, 0, 26.4f));
        Disable(props, "ArchiveDrive_G");
        Solid(maze, "Archive mechanism body", new Vector3(33.8f, .75f, 26.4f), new Vector3(1.45f,1.5f,1.45f));
        var instrument = new Vector3(33.8f, 1.55f, 26.4f);
        craftedWood.Cylinder(instrument - Vector3.up * .91f, .81f, .54f, 1.25f, 14, 1f, true, true);
        craftedBrass.Cylinder(instrument - Vector3.up * .27f, .72f, .70f, .17f, 24, 1f, true, true);
        RingDisc(craftedBrass, instrument + Vector3.up * .51f, .65f, .75f, .10f, Vector3.forward, 40, 1f);
        RingDisc(craftedBrass, instrument + Vector3.up * .51f, .49f, .57f, .08f, new Vector3(.8f, .32f, .42f), 36, 1f);
        Gear(craftedBrass, instrument + Vector3.up * .51f, .30f, Vector3.forward, 14, 1f);
        var portal = new MB();
        var archLeft = new Vector3(17.45f, 4.65f, 28.96f);
        var archRight = new Vector3(26.55f, 4.65f, 28.96f);
        ArchRing(portal, archLeft, archRight, 3.15f, -.04f, .38f, .25f, 1.25f, 24);
        ArchRing(craftedBrass, archLeft, archRight, 3.15f, -.14f, .065f, .29f, 1.25f, 26);
        foreach (float x in new[] { 17.25f, 26.75f })
        {
            portal.Box(new Vector3(x, 2.35f, 28.96f), new Vector3(.49f,4.7f,.42f), Quaternion.identity, 1.4f);
            portal.Box(new Vector3(x, .27f, 28.94f), new Vector3(.79f,.52f,.61f), Quaternion.identity, 1.4f);
        }
        // Seat the entire north tomb gate, braziers, and guardian statues on the flat y=0 floor.
        var cryptGate = FindDeep(environment, "Door_To_Crypt_I");
        if (cryptGate)
        {
            foreach (Transform item in cryptGate)
            {
                if (item.name == "Crypt platform" || item.name.StartsWith("Crypt step ", StringComparison.Ordinal))
                    item.gameObject.SetActive(false);
                else if (item.name == "CryptDoor_Left" || item.name == "CryptDoor_Right")
                    item.localPosition = new Vector3(item.localPosition.x, 0f, item.localPosition.z);
                else if (item.name == "Crypt lock dial" || item.name.StartsWith("Brazier stand", StringComparison.Ordinal) ||
                         item.name.StartsWith("Brazier coals", StringComparison.Ordinal) ||
                         item.name.StartsWith("Brazier fire", StringComparison.Ordinal))
                    item.localPosition = new Vector3(0f, -.9f, 0f);
                else if (item.name == "Brazier collision")
                    item.localPosition = new Vector3(item.localPosition.x, .6f, item.localPosition.z);
                else if (item.name == "Statue pedestal collision")
                    item.localPosition = new Vector3(item.localPosition.x, .5f, item.localPosition.z);
                else if (item.name == "Crypt guardian statue")
                    item.localPosition = new Vector3(item.localPosition.x, 0f, item.localPosition.z);
            }
        }
        foreach (var item in environment.GetComponentsInChildren<Transform>(true))
        {
            if (item.name == "Carved archive door casing [sanctum_doorway_01]")
                item.localPosition = new Vector3(item.localPosition.x, 0f, item.localPosition.z);
        }
        var fromCrypt = FindDeep(hall, "From_Crypt");
        if (fromCrypt) fromCrypt.localPosition = new Vector3(fromCrypt.localPosition.x, .05f, fromCrypt.localPosition.z);
        MazeMesh("Pointed tomb gate surround", maze, portal, MazeMaterial("Hall_Door_Oak"));
        MazeMesh("Archive instrument pedestal", maze, craftedWood, MazeMaterial("Hall_Door_Oak"));
        MazeMesh("Archive armillary mechanism", maze, craftedBrass, MazeMaterial("Hall_Aged_Brass"));
        MoveWithAnchor(hall, "J_ResetLever", "Reset lever J", new Vector3(5.3f, 0, 4.15f));
        var resetCollider = FindDeep(environment, "Reset lever collision");
        if (resetCollider) resetCollider.position = hall.TransformPoint(new Vector3(5.3f, .5f, 4.15f));
        var lighting = hall.Find("Lighting");
        foreach (var light in lighting.GetComponentsInChildren<Light>())
            if (light.name.StartsWith("Shelf candle") || light.name.StartsWith("Moon shaft")) light.enabled = false;
        foreach (var position in new[] {
            new Vector2(6, 4), new Vector2(16, 4), new Vector2(26, 4), new Vector2(36, 4),
            new Vector2(8, 10), new Vector2(19, 11), new Vector2(28, 11), new Vector2(37, 10),
            new Vector2(7, 21), new Vector2(16, 19), new Vector2(25, 21), new Vector2(36, 20),
            new Vector2(8, 26), new Vector2(19, 26), new Vector2(25, 26), new Vector2(35, 26) })
        {
            var lamp = Group("Amber cabinet light", maze);
            lamp.localPosition = new Vector3(position.x, 2.8f, position.y);
            var light = lamp.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1, .54f, .24f);
            light.intensity = 12f;
            light.range = 7.2f;
            var basePosition = new Vector3(position.x, 1.18f, position.y);
            Solid(maze, "Standing torch body", basePosition, new Vector3(.31f,2.36f,.31f));
            SpawnStandingTorch(maze, new Vector3(position.x, 0f, position.y));
        }

        MazeMesh("Shelf brass inlays and torch stands", maze, brass, MazeMaterial("Hall_Aged_Brass"));
        var obsoleteFlames = AssetDatabase.LoadAssetAtPath<Mesh>(MazeMeshFolder + "Amber flames.asset");
        if (obsoleteFlames) AssetDatabase.DeleteAsset(MazeMeshFolder + "Amber flames.asset");
        var obsoleteBrass = AssetDatabase.LoadAssetAtPath<Mesh>(MazeMeshFolder + "Shelf brass inlays.asset");
        if (obsoleteBrass) AssetDatabase.DeleteAsset(MazeMeshFolder + "Shelf brass inlays.asset");

        var architecture = FindDeep(environment, "Continuous architecture collision");
        if (architecture)
            foreach (var renderer in architecture.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;

        var map = FindDeep(hall, "B_LayoutMap");
        if (map)
        {
            var position = hall.InverseTransformPoint(map.position);
            Solid(maze, "Layout desk body", new Vector3(position.x, .47f, position.z), new Vector3(2.25f,.94f,.92f));
        }
        foreach (var landmark in environment.GetComponentsInChildren<Transform>()
            .Where(item => item.name.StartsWith("Carved reading plinth", StringComparison.Ordinal) ||
                item.name.StartsWith("Stone manuscript credenza", StringComparison.Ordinal) ||
                item.name.StartsWith("hooded-figure-statue placement", StringComparison.Ordinal)))
        {
            var bounds = Measure(landmark.gameObject);
            if (bounds.size.sqrMagnitude < .001f) continue;
            var center = hall.InverseTransformPoint(bounds.center);
            // Keep a tight solid footprint at player height, without filling overhead ornaments.
            var size = new Vector3(bounds.size.x, Mathf.Min(bounds.size.y, 2f), bounds.size.z);
            center.y = hall.InverseTransformPoint(bounds.min).y + size.y * .5f;
            Solid(maze, "Solid " + landmark.name, center, size);
        }

        // The imported gallery pier is an open shell; fill its interior so the
        // gaps in the flutes no longer read as a hollow column.
        var pierCore = new MB();
        foreach (float z in new[] { 9.55f, 19.55f, 23.2f })
            pierCore.Cylinder(new Vector3(32.63f, 2.6f, z), .66f, .70f, 5.0f, 20, 1f, true, true);
        MazeMesh("Solid gallery pier core", maze, pierCore, MazeMaterial("Hall_Pale_Stone"));

        BuildFormalDecor(hall, maze, environment, props);
        PlaceStudyProps(hall, maze);

        var surface = connection.GetComponentInParent<NavMeshSurface>();
        if (!surface) surface = Object.FindObjectsOfType<NavMeshSurface>().Single(item => item.navMeshData && item.navMeshData.name == "LibraryConnectionContinuous");
        var dynamicColliders = shelves.Select(item => item.transform).Append(puzzle.doorLeft).Append(puzzle.doorRight)
            .SelectMany(item => item.GetComponentsInChildren<Collider>()).Where(item => item.enabled).ToList();
        var facade = Object.FindObjectsOfType<CourtyardLibraryFacade>().Single(item => item.lockedBarrier);
        if (facade.lockedBarrier.enabled) dynamicColliders.Add(facade.lockedBarrier);
        var saved = surface.navMeshData;
        try
        {
            foreach (var collider in dynamicColliders) collider.enabled = false;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (!surface.navMeshData) throw new InvalidOperationException("Formal maze NavMesh bake produced no data.");
            var baked = surface.navMeshData;
            surface.RemoveData();
            EditorUtility.CopySerialized(baked, saved);
            EditorUtility.SetDirty(saved);
            surface.navMeshData = saved;
            surface.AddData();
            Object.DestroyImmediate(baked);
        }
        finally
        {
            foreach (var collider in dynamicColliders) collider.enabled = true;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save formal maze.");
        AssetDatabase.SaveAssets();
        Debug.Log("FORMAL MAZE BUILD SAVED");
        CaptureFormalMaze();

        void Rank(Vector2 from, Vector2 to, float height = wallHeight)
        {
            var delta = to - from;
            float length = delta.magnitude;
            var center = (from + to) * .5f;
            var rotation = Quaternion.Euler(0, Mathf.Abs(delta.y) > Mathf.Abs(delta.x) ? 90 : 0, 0);
            int sections = Mathf.CeilToInt(length / 2.45f);
            float width = length / sections;
            for (int i = 0; i < sections; i++)
            {
                var frame = new MB();
                var books = new MB();
                BookcaseLocal(frame, books, width, wallDepth, height, 6);
                var origin = new Vector3(center.x, 0, center.y) + rotation * Vector3.right * ((i + .5f) * width - length * .5f);
                AppendMesh(frames, frame, origin, rotation);
                AppendMesh(volumes, books, origin, rotation);
                foreach (float side in new[] { -1f, 1f })
                {
                    var pilaster = origin + rotation * new Vector3(-width * .5f + .055f, height * .5f,
                        side * (wallDepth * .5f + .035f));
                    frames.Box(pilaster, new Vector3(.16f, height, .14f), rotation, 1.5f);
                    frames.Box(pilaster + Vector3.up * (height * .5f - .18f),
                        new Vector3(.32f,.16f,.24f), rotation, 1.3f);
                    brass.Box(pilaster + Vector3.up * (height * .5f - .29f),
                        new Vector3(.18f,.045f,.16f), rotation, 1.2f);
                }
            }

            var midpoint = new Vector3(center.x, height * .5f, center.y);
            var collision = Group("Solid shelf rank", maze);
            collision.localPosition = midpoint;
            collision.localRotation = rotation;
            collision.gameObject.AddComponent<BoxCollider>().size = new Vector3(length, height, wallDepth);
            frames.Box(midpoint + Vector3.up * (height * .5f + .015f), new Vector3(length + .11f, .12f, 1.25f), rotation, 1.6f);
            foreach (float edge in new[] { -.48f, .48f })
            {
                var moulding = midpoint + Vector3.up * (height * .5f + .08f) + rotation * Vector3.forward * edge;
                frames.Box(moulding, new Vector3(length + .15f, .09f, .16f), rotation, 1.4f);
                brass.Box(moulding + Vector3.up * .044f, new Vector3(length, .014f, .024f), rotation, 2f);
            }
        }
    }

    static void Solid(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var body = Group(name, parent);
        body.localPosition = position;
        body.gameObject.AddComponent<BoxCollider>().size = size;
    }

    static void Disable(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child) child.gameObject.SetActive(false);
    }

    static Transform FindDeep(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name == name);

    static void MoveWithAnchor(Transform hall, string anchorName, string propName, Vector3 position)
    {
        var anchor = FindDeep(hall, anchorName);
        var prop = FindDeep(hall, propName);
        if (!anchor || !prop) throw new InvalidOperationException("Missing station " + anchorName);
        var destination = hall.TransformPoint(position);
        prop.position += destination - anchor.position;
        anchor.position = destination;
    }

    static Material MazeMaterial(string name) =>
        AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + name + ".mat");

    static void AppendMesh(MB target, MB source, Vector3 origin, Quaternion rotation)
    {
        int offset = target.v.Count;
        target.v.AddRange(source.v.Select(item => origin + rotation * item));
        target.n.AddRange(source.n.Select(item => rotation * item));
        target.uv.AddRange(source.uv);
        target.t.AddRange(source.t.Select(item => offset + item));
    }

    static void MazeMesh(string name, Transform parent, MB source, Material material)
    {
        var mesh = new Mesh { name = name };
        if (source.v.Count > 60000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(source.v);
        mesh.SetNormals(source.n);
        mesh.SetUVs(0, source.uv);
        mesh.SetTriangles(source.t, 0);
        mesh.RecalculateBounds();
        string path = MazeMeshFolder + name + ".asset";
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved)
        {
            EditorUtility.CopySerialized(mesh, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(mesh);
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, path);
            saved = mesh;
        }
        var node = Group(name, parent).gameObject;
        node.AddComponent<MeshFilter>().sharedMesh = saved;
        node.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    [MenuItem("Vampire Demo/Capture formal library maze overview")]
    public static void CaptureFormalMaze()
    {
        if (EditorSceneManager.GetActiveScene().path != MazeScene) EditorSceneManager.OpenScene(MazeScene);
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            Debug.LogWarning("FORMAL MAZE CAPTURE requires a graphics device.");
            return;
        }
        var connection = Object.FindObjectsOfType<CourtyardLibraryConnection>().Single(item => item.continuousHall);
        var hall = connection.continuousHall;
        var puzzle = Object.FindObjectsOfType<LibraryHallPuzzle>().Single();
        var cameras = Object.FindObjectsOfType<Camera>().Where(item => item.enabled).ToArray();
        var temporarilyHidden = Object.FindObjectsOfType<Renderer>().Where(item => item.enabled &&
            (!item.transform.IsChildOf(hall) || HideForMazeMap(item.transform, hall))).ToArray();
        var pivots = new[] { puzzle.r1.transform, puzzle.r2.transform, puzzle.r3.transform };
        var rotations = pivots.Select(item => item.rotation).ToArray();
        var sun = RenderSettings.sun;
        var ambientMode = RenderSettings.ambientMode;
        var ambientLight = RenderSettings.ambientLight;
        var fog = RenderSettings.fog;
        var oldDirectionals = Object.FindObjectsOfType<Light>()
            .Where(item => item.enabled && item.type == LightType.Directional).ToArray();
        var fillObject = new GameObject("Temporary maze cutaway fill");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .78f, .60f);
        fill.intensity = 1.65f;
        fill.shadows = LightShadows.Soft;
        fill.shadowStrength = .68f;
        fillObject.transform.rotation = hall.rotation * Quaternion.Euler(48f, -28f, 0f);
        var cameraObject = new GameObject("Temporary formal maze map camera");
        var mapCamera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1920, 1235, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var camera in cameras) camera.enabled = false;
            foreach (var light in oldDirectionals) light.enabled = false;
            RenderSettings.sun = fill;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.30f,.25f,.23f);
            RenderSettings.fog = false;
            foreach (var renderer in temporarilyHidden) renderer.enabled = false;
            for (int i = 0; i < pivots.Length; i++) pivots[i].rotation = rotations[i] * Quaternion.Euler(0, 83, 0);
            mapCamera.orthographic = true;
            mapCamera.orthographicSize = 19.4f;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(.16f, .155f, .18f);
            mapCamera.transform.position = hall.TransformPoint(new Vector3(21f, 47f, -17.5f));
            mapCamera.transform.LookAt(hall.TransformPoint(new Vector3(21f, 0, 13.3f)));
            mapCamera.targetTexture = target;
            mapCamera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            string output = Path.GetFullPath("Evidence/library-maze-20261207/library-maze-overview.png");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllBytes(output, pixels.EncodeToPNG());
            Debug.Log("FORMAL MAZE CAPTURE SAVED " + output);
        }
        finally
        {
            foreach (var camera in cameras) camera.enabled = true;
            foreach (var light in oldDirectionals) light.enabled = true;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.fog = fog;
            foreach (var renderer in temporarilyHidden) renderer.enabled = true;
            for (int i = 0; i < pivots.Length; i++) pivots[i].rotation = rotations[i];
            RenderTexture.active = previous;
            mapCamera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(fillObject);
        }
    }

    static bool HideForMazeMap(Transform item, Transform hall)
    {
        for (var cursor = item; cursor && cursor != hall; cursor = cursor.parent)
        {
            var name = cursor.name.ToLowerInvariant();
            if (name.Contains("vault") || name.Contains("roof") || name.Contains("ceiling") ||
                name.Contains("clerestory") || name.Contains("triforium") || name.Contains("gallery") ||
                name.Contains("chandelier") || name.Contains("capital") || name.Contains("pilaster") ||
                name.Contains("moonlight") || name.Contains("arcade") || name.Contains("continuous aisle") ||
                name.Contains("continuous nave") || name.StartsWith("wall_south") ||
                name.Contains("south return ashlar") || name.Contains("south traceried") ||
                name.Contains("south oak entrance") || name.Contains("outer tower") ||
                name.Contains("portal stair turret") || name.Contains("spire finial") ||
                name.Contains("archivist's arch") || name.Contains("archivist's portico") ||
                name.Contains("exterior cornice") || name.Contains("flying buttress") ||
                name.Contains("entrance court paving") || name.Contains("courtyard apron") ||
                name.Contains("approach parapet") || name.Contains("parapet turn") ||
                name.Contains("outer court stair") || name.Contains("portico plinth") ||
                name.Contains("dust motes") || name.Contains("wall sconce") || name.StartsWith("banner") ||
                name.Contains("bay 1 [wall") || name.Contains("apse foundation") ||
                name.Contains("apse clerestory") || name.Contains("rose above") ||
                (name.Contains("bound masonry corner") && hall.InverseTransformPoint(cursor.position).z < 0)) return true;
        }
        return false;
    }
}
