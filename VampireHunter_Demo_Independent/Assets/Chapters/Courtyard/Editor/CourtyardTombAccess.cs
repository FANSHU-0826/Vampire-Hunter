using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class CourtyardTombAccess
{
    const string ScenePath = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string NavPath = "Assets/Chapters/Courtyard/Scenes/Courtyard_TombAccess_NavMesh.asset";

    public static void InspectFront()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var tomb = GameObject.Find("ancient-ruin-c_URP placement");
        var bounds = tomb.GetComponentsInChildren<Renderer>().Select(renderer => renderer.bounds)
            .Aggregate((combined, next) => { combined.Encapsulate(next); return combined; });
        Debug.Log("TOMB BOUNDS " + bounds.min + " .. " + bounds.max);
        var chapter = UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
        var mask = chapter.GetComponent<DemoMovement>().groundMask;
        var path = new NavMeshPath();
        Physics.SyncTransforms();
        for (float x = bounds.min.x + 1; x < bounds.max.x; x += 1.5f)
        {
            var row = new System.Collections.Generic.List<string>();
            for (float z = bounds.min.z - 2; z < bounds.max.z; z += 1f)
            {
                if (!Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out var hit, 6, mask,
                    QueryTriggerInteraction.Ignore)) continue;
                bool walkable = NavMesh.SamplePosition(hit.point, out var target, .3f, NavMesh.AllAreas);
                bool connected = walkable && NavMesh.CalculatePath(chapter.spawn.position, target.position,
                    NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                row.Add(z.ToString("F1") + ":" + hit.point.y.ToString("F2") + (connected ? "+" : walkable ? "!" : "-"));
            }
            Debug.Log("TOMB FRONT x=" + x.ToString("F1") + " " + string.Join(" ", row));
        }
    }

    public static void Bake() => Bake(false);

    public static void BakeFrontSteps() => Bake(true);

    public static void BakeFlushPlinth() => Bake(false, true);

    public static void BakeLeftEdge() => Bake(false, true, true);

    public static void BakeWestApron() => Bake(false, repairApron: true);

    public static void BakeContinuousTerrace() => Bake(false, repairApron: true, continuousTerrace: true);

    static void OpenWestApron()
    {
        var root = GameObject.Find("Mausoleum front access steps").transform;
        var western = root.GetComponentsInChildren<NavMeshModifierVolume>()
            .Single(volume => volume.size.x > 45f && volume.transform.position.x < 0f);
        western.transform.position = new Vector3(-32f, 0f, 52.5f);
        western.size = new Vector3(48f, 70f, 35f);
        var previous = root.Find("West apron north limit");
        if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
        AddBoundary(root, new Vector3(-2.25f, 0f, 58f), new Vector3(11.5f, 70f, 24f));
        root.GetChild(root.childCount - 1).name = "West apron north limit";
    }

    static void FlattenLeftEdge(GameObject tomb)
    {
        int index = 0;
        foreach (var filter in tomb.GetComponentsInChildren<MeshFilter>().Where(item => item.sharedMesh))
        {
            var original = PrefabUtility.GetCorrespondingObjectFromOriginalSource(filter);
            var mesh = UnityEngine.Object.Instantiate(original && original.sharedMesh ? original.sharedMesh : filter.sharedMesh);
            var vertices = mesh.vertices;
            for (int vertex = 0; vertex < vertices.Length; vertex++)
            {
                var point = filter.transform.TransformPoint(vertices[vertex]);
                float north = Mathf.InverseLerp(33.5f, 35f, point.z);
                float flatEnd = Mathf.Lerp(8.2f, 9.5f, north);
                float blendEnd = Mathf.Lerp(9.2f, 11.5f, north);
                if (point.x > blendEnd || point.y < 6.98f || point.y > Mathf.Lerp(8.65f, 8.15f, north)) continue;
                point.y = Mathf.Lerp(7.045f, point.y, Mathf.InverseLerp(flatEnd, blendEnd, point.x));
                vertices[vertex] = filter.transform.InverseTransformPoint(point);
            }
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            var path = "Assets/Chapters/Courtyard/Scenes/Courtyard_TombLeftSurface_" + index++ + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!saved) { AssetDatabase.CreateAsset(mesh, path); saved = mesh; }
            else EditorUtility.CopySerialized(mesh, saved);
            filter.sharedMesh = saved;
            filter.GetComponent<MeshCollider>().sharedMesh = saved;
        }
    }

    public static void InspectLeftEdge()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var mask = UnityEngine.Object.FindObjectOfType<CourtyardChapter>().GetComponent<DemoMovement>().groundMask;
        Physics.SyncTransforms();
        for (float depth = 34f; depth <= 46f; depth += .5f)
        {
            var columns = new System.Collections.Generic.List<string>();
            for (float across = 2.5f; across <= 12f; across += .5f)
            {
                if (!Physics.Raycast(new Vector3(across, 10f, depth), Vector3.down, out var floor, 4f, mask,
                    QueryTriggerInteraction.Ignore)) { columns.Add("-"); continue; }
                bool onMesh = NavMesh.SamplePosition(floor.point, out _, .16f, NavMesh.AllAreas);
                columns.Add(floor.point.y.ToString("F2") + (onMesh ? "+" : "-") + ":" + floor.collider.name);
            }
            Debug.Log("TOMB LEFT " + depth.ToString("F1") + " " + string.Join(" | ", columns));
        }
    }

    static void AddFrontSteps(GameObject tomb, int layer, bool flush)
    {
        const string name = "Mausoleum front access steps";
        var previous = GameObject.Find(name);
        if (previous) UnityEngine.Object.DestroyImmediate(previous);
        var root = new GameObject(name);
        root.transform.SetParent(tomb.transform.parent, true);
        if (!flush)
        {
            AddWalkSurface(root.transform, layer, new Vector3(5.05f, 6.96f, 26.7f), new Vector3(5.05f, 8.10f, 29.95f), 1.85f);
            AddWalkSurface(root.transform, layer, new Vector3(14.55f, 6.96f, 25.9f), new Vector3(14.55f, 9.02f, 30.9f), 2.4f);
            AddWalkSurface(root.transform, layer, new Vector3(21.15f, 6.96f, 26.3f), new Vector3(21.15f, 8.18f, 30.15f), 1.65f);
        }
        else
        {
            var baseY = tomb.GetComponentsInChildren<Renderer>().Min(renderer => renderer.bounds.min.y);
            tomb.transform.position += Vector3.up * (5.58f - baseY);
        }
        var northBoundary = GameObject.Find("North boundary");
        var boundary = northBoundary.GetComponent<NavMeshModifierVolume>();
        boundary.enabled = false;
        AddBoundary(root.transform, new Vector3(-26.25f, 0f, 52.5f), new Vector3(59.5f, 70f, 35f));
        AddBoundary(root.transform, new Vector3(42.25f, 0f, 52.5f), new Vector3(40.5f, 70f, 35f));
        AddBoundary(root.transform, new Vector3(12.75f, -17f, 52.5f), new Vector3(18.5f, flush ? 44f : 49.4f, 35f));
        AddBoundary(root.transform, new Vector3(12.75f, 0f, 60f), new Vector3(18.5f, 70f, 20f));
    }

    static void AddBoundary(Transform parent, Vector3 center, Vector3 size)
    {
        var boundary = new GameObject("Mausoleum perimeter navigation boundary");
        boundary.transform.SetParent(parent, true);
        boundary.transform.position = center;
        var volume = boundary.AddComponent<NavMeshModifierVolume>();
        volume.area = 1;
        volume.size = size;
    }

    static void AddWalkSurface(Transform parent, int layer, Vector3 start, Vector3 end, float width)
    {
        var ramp = new GameObject("Continuous walk surface");
        ramp.layer = layer;
        ramp.transform.SetParent(parent, true);
        ramp.transform.rotation = Quaternion.LookRotation(end - start, Vector3.up);
        ramp.transform.position = (start + end) * .5f - ramp.transform.up * .12f;
        ramp.AddComponent<BoxCollider>().size = new Vector3(width, .24f, Vector3.Distance(start, end));
    }

    static void Bake(bool frontSteps, bool flush = false, bool leftEdge = false, bool repairApron = false,
        bool continuousTerrace = false)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var surface = UnityEngine.Object.FindObjectOfType<NavMeshSurface>();
        var chapter = UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
        var marker = UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>()
            .Single(item => item.kind == CourtyardInteraction.Kind.Inscription);
        var tomb = GameObject.Find("ancient-ruin-c_URP placement");
        int layer = Enumerable.Range(0, 32).First(index => (chapter.GetComponent<DemoMovement>().groundMask.value & (1 << index)) != 0);
        foreach (var filter in tomb.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.sharedMesh) continue;
            filter.gameObject.layer = layer;
            var collider = filter.GetComponent<MeshCollider>();
            if (!collider) collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
        }
        foreach (var stone in UnityEngine.Object.FindObjectsOfType<Transform>().Where(item => item.position.y > 6.8f &&
            (item.name == "Sarcophagus base" || item.name == "Sarcophagus lid")))
        {
            stone.gameObject.layer = layer;
            if (!stone.GetComponent<BoxCollider>()) stone.gameObject.AddComponent<BoxCollider>();
        }

        if (frontSteps || flush) AddFrontSteps(tomb, layer, flush);
        if (leftEdge) FlattenLeftEdge(tomb);
        if (repairApron || leftEdge) OpenWestApron();
        if (continuousTerrace) { surface.overrideTileSize = true; surface.tileSize = 512; }
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        if (repairApron || leftEdge)
        {
            foreach (float across in new[] { -6f, -3f, 0f, 2.5f })
            {
                bool pass = NavMesh.SamplePosition(new Vector3(across, 7f, 34f), out var approach, .22f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(new Vector3(across, 7f, 39f), out var interior, .22f, NavMesh.AllAreas) &&
                    !NavMesh.Raycast(approach.position, interior.position, out _, NavMesh.AllAreas);
                Debug.Log("TOMB WEST APRON x=" + across + " " + (pass ? "PASS" : "FAIL"));
                if (!pass) throw new InvalidOperationException("West apron still blocked at X=" + across);
            }
            if (NavMesh.SamplePosition(new Vector3(0f, 7f, 47f), out _, .22f, NavMesh.AllAreas))
                throw new InvalidOperationException("West apron escaped the north limit.");
        }
        if (leftEdge)
        {
            int northPass = 0;
            for (float depth = 35.5f; depth <= 45f; depth += .5f)
            {
                bool pass = NavMesh.SamplePosition(new Vector3(3f, 7f, depth), out var west, .28f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(new Vector3(9.5f, 7.08f, depth), out var east, .28f, NavMesh.AllAreas) &&
                    !NavMesh.Raycast(west.position, east.position, out _, NavMesh.AllAreas);
                if (pass) northPass++;
                Debug.Log("TOMB NORTH CROSS z=" + depth + " " + (pass ? "PASS" : "FAIL"));
            }
            if (northPass == 0) throw new InvalidOperationException("No northern crossing.");
            int passed = 0;
            for (int sample = 0; sample < 12; sample++)
            {
                float depth = 28.75f + sample * .5f;
                float interiorX = depth >= 29.75f && depth <= 33.25f ? 8f : 6.7f;
                bool pass = NavMesh.SamplePosition(new Vector3(3.1f, 7f, depth), out var entry, .18f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(new Vector3(interiorX, 7.05f, depth), out var stone, .2f, NavMesh.AllAreas) &&
                    !NavMesh.Raycast(entry.position, stone.position, out _, NavMesh.AllAreas);
                if (pass) passed++;
                Debug.Log("TOMB LEFT CROSS " + depth.ToString("F2") + " to X=" + interiorX + " " + (pass ? "PASS" : "FAIL"));
            }
            if (passed != 12) throw new InvalidOperationException("Left edge crossing: " + passed + "/12");
        }
        if (flush && !leftEdge)
        {
            var crossings = new[]
            {
                (new Vector3(5.05f, 7f, 27.4f), new Vector3(5.05f, 7f, 30.5f)),
                (new Vector3(14f, 7f, 27.4f), new Vector3(14f, 7f, 29.4f)),
                (new Vector3(21f, 7f, 27.4f), new Vector3(21f, 7f, 30.5f)),
                (new Vector3(2.8f, 7f, 30.5f), new Vector3(5.05f, 7f, 30.5f)),
                (new Vector3(23f, 7f, 30.5f), new Vector3(21f, 7f, 30.5f))
            };
            int direct = 0;
            foreach (var crossing in crossings)
            {
                var route = new NavMeshPath();
                bool hasEntry = NavMesh.SamplePosition(crossing.Item1, out var entry, .72f, NavMesh.AllAreas);
                bool hasStone = NavMesh.SamplePosition(crossing.Item2, out var stone, .72f, NavMesh.AllAreas);
                bool pass = hasEntry && hasStone &&
                    NavMesh.CalculatePath(entry.position, stone.position, NavMesh.AllAreas, route) &&
                    route.status == NavMeshPathStatus.PathComplete &&
                    route.corners.Zip(route.corners.Skip(1), Vector3.Distance).Sum() <= Vector3.Distance(entry.position, stone.position) + 1f;
                if (pass) direct++;
                Debug.Log("TOMB FLUSH " + (pass ? "PASS " : "FAIL ") + crossing +
                    " entry=" + hasEntry + " " + entry.position + " stone=" + hasStone + " " + stone.position);
            }
            if (direct < 2) throw new InvalidOperationException("Fewer than two direct plinth crossings.");
        }
        if (frontSteps)
        {
            var route = new NavMeshPath();
            if (!NavMesh.SamplePosition(new Vector3(5.05f, 7f, 26.4f), out var approach, .35f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(new Vector3(5.05f, 8.05f, 30.5f), out var plinth, .35f, NavMesh.AllAreas) ||
                plinth.position.y < 7.85f ||
                !NavMesh.CalculatePath(approach.position, plinth.position, NavMesh.AllAreas, route) ||
                route.status != NavMeshPathStatus.PathComplete ||
                route.corners.Zip(route.corners.Skip(1), Vector3.Distance).Sum() > 5.5f)
                throw new InvalidOperationException("No direct route onto the mausoleum plinth.");
            Debug.Log("TOMB PLINTH PASS " + approach.position + " -> " + plinth.position);
        }
        var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
        if (existing)
        {
            surface.RemoveData();
            EditorUtility.CopySerialized(surface.navMeshData, existing);
            EditorUtility.SetDirty(existing);
            surface.navMeshData = existing;
            surface.AddData();
        }
        else AssetDatabase.CreateAsset(surface.navMeshData, NavPath);
        var path = new NavMeshPath();
        var origin = chapter.spawn.position;
        Vector3[] candidates = {new Vector3(2.5f,7,27.4f),new Vector3(2.5f,7,26.3f),new Vector3(2.5f,7,25.4f)};
        foreach (var candidate in candidates)
        {
            if (!NavMesh.SamplePosition(candidate,out var landing,.65f,NavMesh.AllAreas) ||
                landing.position.y < 6.8f || !NavMesh.CalculatePath(origin,landing.position,NavMesh.AllAreas,path) ||
                path.status != NavMeshPathStatus.PathComplete ||
                !Physics.Raycast(landing.position+Vector3.up*.55f,Vector3.down,1.2f,chapter.GetComponent<DemoMovement>().groundMask,
                    QueryTriggerInteraction.Ignore)) continue;
            if (!frontSteps && !flush && !repairApron)
            {
                marker.transform.position = landing.position + Vector3.up*.15f;
                marker.range = 1.8f;
                marker.prompt = "Read the inscription at the mausoleum";
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("TOMB ACCESS PASS start="+origin+" landing="+landing.position+" path="+path.status);
            return;
        }
        throw new InvalidOperationException("No reachable upper mausoleum landing.");
    }
}
