using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LibraryHallIntrusionAudit
{
    const string Scene = "Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity";
    public static void Run()
    {
        EditorSceneManager.OpenScene(Scene);
        var hall = UnityEngine.Object.FindObjectsOfType<CourtyardLibraryConnection>()
            .Single(item => item.continuousHall).continuousHall;
        Debug.Log("HALL AUDIT root " + PathOf(hall) + " position=" + hall.position + " yaw=" + hall.eulerAngles);
        var interior = new Bounds(new Vector3(21, 2, 15), new Vector3(40.8f, 4.7f, 29.3f));
        foreach (var renderer in UnityEngine.Object.FindObjectsOfType<Renderer>().Where(r => r.enabled))
        {
            var localBounds = LocalBounds(hall, renderer.bounds);
            if (!interior.Intersects(localBounds)) continue;
            bool external = !renderer.transform.IsChildOf(hall);
            if (!external && localBounds.size.x < 6 && localBounds.size.z < 6) continue;
            var mesh = renderer.GetComponent<MeshFilter>();
            string material = string.Join(",", renderer.sharedMaterials.Select(m => m ? m.name : "null"));
            int inside = -1;
            if (mesh && mesh.sharedMesh)
            {
                var toHall = hall.worldToLocalMatrix * renderer.localToWorldMatrix;
                try
                {
                    inside = mesh.sharedMesh.vertices.Count(v => interior.Contains(toHall.MultiplyPoint3x4(v)));
                }
                catch (Exception) { }
            }
            Debug.Log($"HALL AUDIT {(external ? "OUTSIDE" : "INSIDE")} {PathOf(renderer.transform)} " +
                $"min={localBounds.min} max={localBounds.max} verticesInside={inside} material={material}");
        }
    }

    const string AuditFlag = "Vampire.LibraryHallIntrusionAudit.RunPlay";
    static double expires;

    public static void RunPlay()
    {
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(AuditFlag, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Arm()
    {
        if (!SessionState.GetBool(AuditFlag, false)) return;
        expires = EditorApplication.timeSinceStartup + 35;
        EditorApplication.update += InspectRuntime;
    }

    static void InspectRuntime()
    {
        if (EditorApplication.timeSinceStartup > expires)
        {
            SessionState.EraseBool(AuditFlag);
            EditorApplication.Exit(2);
            return;
        }
        if (!EditorApplication.isPlaying) return;
        var chapter = UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
        if (!chapter || chapter.State == null || !GameObject.Find("Fractured ravine buttress")) return;
        EditorApplication.update -= InspectRuntime;
        SessionState.EraseBool(AuditFlag);
        var hall = chapter.libraryConnection.continuousHall;
        int intersections = 0;
        var focus = new Vector3(30.3f, 1.1f, 15.6f);
        foreach (var renderer in UnityEngine.Object.FindObjectsOfType<MeshRenderer>())
        {
            if (renderer.transform.IsChildOf(hall) || !renderer.enabled) continue;
            var bounds = LocalBounds(hall, renderer.bounds);
            if (!new Bounds(new Vector3(21, 6, 15), new Vector3(42.1f, 12, 30)).Intersects(bounds)) continue;
            var filter = renderer.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;
            var clipped = LibraryHallBuilder.CutHallVolume(filter.sharedMesh,
                hall.worldToLocalMatrix * renderer.localToWorldMatrix, out int affected, out var center);
            UnityEngine.Object.Destroy(clipped);
            if (affected == 0) continue;
            intersections += affected;
            Debug.Log($"HALL RUNTIME overlap {PathOf(renderer.transform)} triangles={affected} center={center}");
            if (renderer.name == "Fractured ravine buttress") focus = center;
        }

        bool baseline = Environment.GetCommandLineArgs().Contains("-hallAuditBaseline");
        LibraryHallBuilder.CaptureHallClearance(hall, focus, baseline ? "play-before" : "play-after");
        Debug.Log($"HALL RUNTIME result triangles={intersections}");
        EditorApplication.Exit(intersections != 0 && !baseline ? 1 : 0);
    }

    static Bounds LocalBounds(Transform hall, Bounds world)
    {
        var local = new Bounds(hall.InverseTransformPoint(world.min), Vector3.zero);
        for (int i = 0; i < 8; i++)
            local.Encapsulate(hall.InverseTransformPoint(new Vector3(
                (i & 1) == 0 ? world.min.x : world.max.x,
                (i & 2) == 0 ? world.min.y : world.max.y,
                (i & 4) == 0 ? world.min.z : world.max.z)));
        return local;
    }

    static string PathOf(Transform t) => t.parent ? PathOf(t.parent) + "/" + t.name : t.name;
}
