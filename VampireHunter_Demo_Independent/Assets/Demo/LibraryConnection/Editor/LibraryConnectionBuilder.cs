using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class LibraryConnectionBuilder
{
    const string Folder = "Assets/Demo/LibraryConnection/";
    const string HallSource = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_Cathedral_Preview.unity";
    const string Generated = "Assets/Demo/CathedralTest/Generated/";
    const float Length = CourtyardLibraryConnection.HallEnd;

    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var template = BuildPassagePrefab();
        BuildHall(template);
        BuildCourtyard(template);
        AssetDatabase.SaveAssets();
        Debug.Log("LIBRARY CONNECTION TEST BUILT");
    }

    public static void OpenPreparedTest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.OpenScene(CourtyardLibraryConnection.CourtyardPath, OpenSceneMode.Single);
        var passage = Object.FindObjectOfType<CourtyardLibraryConnection>();
        if (passage.IsContinuous)
            EnsureNavigation(scene, "LibraryConnectionContinuous");
        else
        {
            EnsureNavigation(EditorSceneManager.OpenScene(CourtyardLibraryConnection.HallPath), "LibraryConnectionInside");
            EnsureNavigation(EditorSceneManager.OpenScene(CourtyardLibraryConnection.CourtyardPath), "LibraryConnectionOutside");
        }
        AssetDatabase.SaveAssets();
    }

    static void EnsureNavigation(Scene scene, string assetName)
    {
        var passage = Object.FindObjectOfType<CourtyardLibraryConnection>();
        var surface = passage.GetComponentInParent<NavMeshSurface>();
        if (!passage.needsBake && surface.navMeshData) return;
        var puzzle = Object.FindObjectOfType<LibraryHallPuzzle>();
        Bake(surface, assetName, puzzle ? MovingColliders(puzzle) : null);
        passage.needsBake = false;
        Save(scene);
    }

    static GameObject BuildPassagePrefab()
    {
        var source = EditorSceneManager.OpenScene(CathedralTestBuilder.ScenePath, OpenSceneMode.Single);
        var root = new GameObject("Cathedral passage");
        var stone = AssetDatabase.LoadAssetAtPath<Material>(Generated + "Cathedral stone.mat");
        var portal = Find(source, "Fitted stone doorway");
        var paving = Find(source, "Paving 0.0");
        var vault = Find(source, "Ribbed vault 1");
        for (int bay = 0; bay < 3; bay++)
        {
            float z = (bay + .5f) * Length / 3;
            Fit(paving, root.transform, new Vector3(0, -.48f, z), new Vector3(5.55f, .48f, Length / 3 + .08f));
            Fit(vault, root.transform, new Vector3(0, 3.22f, z), new Vector3(5.6f, 2.0f, Length / 3 + .05f));
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Box(root.transform, "Stone side wall", new Vector3(side * 2.64f, 1.85f, Length / 2),
                new Vector3(.5f, 3.70f, Length), stone);
            var light = new GameObject("Amber wall lamp").AddComponent<Light>();
            light.transform.SetParent(root.transform, false);
            light.transform.localPosition = new Vector3(side * 2.23f, 2.3f, side < 0 ? 2.75f : 8.45f);
            light.type = LightType.Point;
            light.color = new Color(1f, .69f, .40f);
            light.range = 6.7f;
            light.intensity = 4.1f;
        }
        Box(root.transform, "Continuous walking surface", new Vector3(0, -.21f, Length / 2), new Vector3(5.55f, .42f, Length + .16f), null);
        // Alternating offset portals break the line of sight through the passage.
        for (int side = -1; side <= 1; side += 2)
        {
            float z = side < 0 ? 3.3f : 7.9f;
            Fit(portal, root.transform, new Vector3(side * .83f, 0, z), new Vector3(3.94f, 3.75f, .65f));
            Box(root.transform, "Offset portal masonry", new Vector3(-side * 1.71f, 1.63f, z), new Vector3(1.63f, 3.26f, .68f), stone);
            Box(root.transform, "Portal lintel", new Vector3(0, 3.70f, z), new Vector3(5.55f, .70f, .70f), stone);
        }
        var result = PrefabUtility.SaveAsPrefabAsset(root, Folder + "CathedralPassage.prefab");
        Object.DestroyImmediate(root);
        return result;
    }

    static void BuildHall(GameObject prefab)
    {
        var scene = CopyScene(HallSource, CourtyardLibraryConnection.HallPath);
        var surface = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<NavMeshSurface>()).Single();
        foreach (string name in new[] {
            "South outer masonry", "South oak entrance [door_01]", "Interior archivist's arch [doorway_inner_01]",
            "Deep archivist's portico [doorway_01]", "Portico plinth [platform_01]", "Outer court stair [platform_stairs_01]"
        })
            Find(scene, name).SetActive(false);
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, surface.transform);
        root.transform.position = new Vector3(21, 0, -Length + .10f);
        Box(root.transform, "West library end wall", new Vector3(-11.9f, 3.3f, Length - .1f), new Vector3(19, 6.6f, .3f), null);
        Box(root.transform, "East library end wall", new Vector3(11.9f, 3.3f, Length - .1f), new Vector3(19, 6.6f, .3f), null);
        Box(root.transform, "Exterior end cap", new Vector3(0, 1.65f, -.1f), new Vector3(5.44f, 3.3f, .25f),
            AssetDatabase.LoadAssetAtPath<Material>(Generated + "Cathedral stone.mat"));
        var link = root.AddComponent<CourtyardLibraryConnection>();
        link.inside = true;
        var station = Object.FindObjectOfType<CourtyardLibraryArrival>();
        station.connection = link;
        var agent = station.GetComponent<NavMeshAgent>();
        station.transform.SetPositionAndRotation(root.transform.TransformPoint(new Vector3(0, 0, 6.05f)), Quaternion.identity);
        agent.enabled = true;
        var camera = Find(scene, "Demo camera").GetComponent<DemoCamera>();
        camera.startPitch = 5;
        camera.startDistance = 3.4f;
        var puzzle = Object.FindObjectOfType<LibraryHallPuzzle>();
        Bake(surface, "LibraryConnectionInside", MovingColliders(puzzle));
        Save(scene);
    }

    static void BuildCourtyard(GameObject prefab)
    {
        var scene = CopyScene(Room01PlayEntry.OrbitCourtyard, CourtyardLibraryConnection.CourtyardPath);
        var surface = Object.FindObjectOfType<NavMeshSurface>();
        var facade = Object.FindObjectOfType<CourtyardLibraryFacade>();
        foreach (string name in new[] {"Inner boundary", "Recessed inner masonry", "Entrance vault", "Stone threshold and recess paving"})
            facade.GetComponentsInChildren<Transform>(true).Single(part => part.name == name).gameObject.SetActive(false);
        var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, surface.transform);
        root.transform.SetPositionAndRotation(facade.transform.position, facade.transform.rotation);
        Box(root.transform, "Interior end cap", new Vector3(0, 1.65f, Length), new Vector3(5.44f, 3.3f, .25f),
            AssetDatabase.LoadAssetAtPath<Material>(Generated + "Cathedral stone.mat"));
        var chapter = Object.FindObjectOfType<CourtyardChapter>();
        chapter.libraryConnection = root.AddComponent<CourtyardLibraryConnection>();
        facade.lockedBarrier.enabled = false;
        var gateObstacle = facade.lockedBarrier.GetComponent<NavMeshObstacle>();
        if (gateObstacle) gateObstacle.enabled = false;
        Bake(surface, "LibraryConnectionOutside");
        surface.AddData();
        var gateApproach = root.transform.TransformPoint(new Vector3(0, 0, -4.7f));
        if (!NavMesh.SamplePosition(gateApproach, out var ground, 2.0f, NavMesh.AllAreas))
            throw new InvalidOperationException("No bridge approach on the duplicated courtyard navigation.");
        chapter.transform.SetPositionAndRotation(ground.position, root.transform.rotation);
        var camera = scene.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<DemoCamera>())
            .First(cam => cam.GetComponent<Camera>() && cam.CompareTag("MainCamera"));
        camera.startYaw = root.transform.eulerAngles.y;
        camera.startPitch = 5;
        camera.startDistance = 3.4f;
        Save(scene);
    }

    static void Fit(GameObject source, Transform parent, Vector3 bottom, Vector3 size)
    {
        var item = Object.Instantiate(source, parent);
        item.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        item.transform.localScale = Vector3.one;
        var renderers = item.GetComponentsInChildren<MeshRenderer>();
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        var scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        item.transform.localScale = scale;
        item.transform.localPosition = bottom - Vector3.Scale(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), scale);
        foreach (var collision in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collision);
    }

    static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material material)
    {
        var obj = material ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject();
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = center;
        obj.transform.localScale = size;
        if (material) obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        else obj.AddComponent<BoxCollider>();
    }

    static GameObject Find(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
        .First(item => item.name == name).gameObject;

    static Collider[] MovingColliders(LibraryHallPuzzle puzzle) =>
        new[] { puzzle.r1.transform, puzzle.r2.transform, puzzle.r3.transform, puzzle.doorLeft, puzzle.doorRight }
            .SelectMany(part => part.GetComponentsInChildren<Collider>()).Where(collider => collider.enabled).ToArray();

    static Scene CopyScene(string source, string output)
    {
        var scene = EditorSceneManager.OpenScene(source, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, output, true)) throw new IOException("Could not copy " + source);
        return EditorSceneManager.OpenScene(output, OpenSceneMode.Single);
    }

    static void Bake(NavMeshSurface surface, string name, Collider[] exclude = null)
    {
        if (exclude != null) foreach (var collider in exclude) collider.enabled = false;
        try
        {
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            var data = surface.navMeshData;
            if (!data) throw new InvalidOperationException("Missing baked navigation for " + name);
            string path = Folder + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
            if (!saved) AssetDatabase.CreateAsset(data, path);
            else
            {
                surface.RemoveData();
                EditorUtility.CopySerialized(data, saved);
                surface.navMeshData = saved;
                surface.AddData();
                Object.DestroyImmediate(data);
            }
        }
        finally
        {
            if (exclude != null) foreach (var collider in exclude) collider.enabled = true;
        }
    }

    static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + scene.path);
    }
}
