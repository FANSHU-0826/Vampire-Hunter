using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using System.Linq;

public static class LibraryHallVerify
{
    const string ScenePath = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_Presentation.unity";
    const string DetailScenePath = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_Presentation_Detail.unity";
    static string Target => System.Environment.GetCommandLineArgs().Contains("-detail") ? DetailScenePath : ScenePath;
    static string Report => System.Environment.GetCommandLineArgs().Contains("-detail")
        ? "Evidence/library-hall-detail-20261117/verify.txt"
        : "Evidence/library-hall-v1-20261117/verify.txt";

    [MenuItem("Tools/Library Hall/Verify Scene")]
    public static void Run()
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Report));
        var lines = new List<string>();
        bool pass = true;

        EditorSceneManager.OpenScene(Target);

        void Check(string label, bool ok, string detail = "")
        {
            if (!ok) pass = false;
            lines.Add((ok ? "PASS  " : "FAIL  ") + label + (detail.Length > 0 ? "  — " + detail : ""));
        }

        var root = GameObject.Find("LibraryHall");
        Check("LibraryHall root present", root != null);
        var player = GameObject.Find("Hunter_Player");
        Check("Player instance present", player != null);
        var cam = Camera.main;
        Check("Main camera present", cam != null);
        var follow = Object.FindObjectOfType<LibraryHallCamera>();
        Check("Clamped follow camera present", follow != null);
        Check("Follow camera targets the player", follow != null && player != null && follow.target == player.transform);

        var surface = Object.FindObjectOfType<Unity.AI.Navigation.NavMeshSurface>();
        Check("NavMesh surface present", surface != null);
        Check("NavMesh data baked", surface != null && surface.navMeshData != null,
              surface != null && surface.navMeshData != null ? surface.navMeshData.name : "missing");

        if (player != null)
        {
            var hit = NavMesh.SamplePosition(player.transform.position, out var sample, 2f, NavMesh.AllAreas);
            Check("Player stands on the NavMesh", hit, player.transform.position.ToString());
        }

        // puzzle anchors
        var anchors = new[] { "A_Entrance", "B_LayoutMap", "C_DiaryI", "R1_ShelfPivot",
                              "J_ResetLever", "R2_ShelfPivot", "G_ArchiveDrive", "R3_ShelfPivot", "I_CryptDoor" };
        foreach (var a in anchors)
        {
            var t = FindDeep("LibraryHall", a);
            Check("Anchor " + a, t != null, t != null ? t.position.ToString("F1") : "missing");
        }
        foreach (var s in new[] { "Shelf_R1_Pivot", "Shelf_R2_Pivot", "Shelf_R3_Pivot" })
            Check("Rotating shelf " + s, FindDeep("LibraryHall", s) != null);

        // every renderer has a material and every filter a mesh
        var renderers = Object.FindObjectsOfType<MeshRenderer>();
        int nullMat = renderers.Count(r => r.sharedMaterial == null);
        int nullMesh = Object.FindObjectsOfType<MeshFilter>().Count(f => f.sharedMesh == null);
        int missingScripts = Object.FindObjectsOfType<Transform>()
            .Sum(t => t.GetComponents<MonoBehaviour>().Count(m => m == null));
        Check("All renderers have materials", nullMat == 0, nullMat + " without material");
        Check("All mesh filters have meshes", nullMesh == 0, nullMesh + " without mesh");
        Check("No missing scripts", missingScripts == 0, missingScripts + " missing");

        // walkable route validation on the baked mesh
        var route = new[]
        {
            new Vector3(21f, 0f, 7.6f), new Vector3(16.5f, 0f, 12.5f),
            new Vector3(23f, 0f, 16.5f), new Vector3(29.5f, 0f, 16.5f),
            new Vector3(35f, 0f, 19.6f), new Vector3(23f, 0f, 21.5f),
            new Vector3(22f, 0f, 25.5f), new Vector3(22f, 0.95f, 27.4f)
        };
        for (int i = 1; i < route.Length; i++)
        {
            var path = new NavMeshPath();
            bool a = NavMesh.SamplePosition(route[i - 1], out var from, 2.5f, NavMesh.AllAreas);
            bool b = NavMesh.SamplePosition(route[i], out var to, 2.5f, NavMesh.AllAreas);
            bool complete = a && b && NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
                            && path.status == NavMeshPathStatus.PathComplete;
            lines.Add("      route " + i + " " + (complete ? "complete" : "BROKEN") + "  " + route[i - 1] + " -> " + route[i]);
        }

        // solve the puzzle geometrically: turn all three shelves, re-bake and
        // prove the crypt door is reachable, then restore the closed state.
        if (surface != null)
        {
            var shelves = Object.FindObjectsOfType<LibraryShelfPivot>();
            var rotations = shelves.Select(x => x.transform.rotation).ToArray();
            foreach (var sh in shelves)
                sh.transform.rotation = Quaternion.Euler(0f, sh.closedYaw + 90f, 0f);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            bool reachable = RouteComplete(new Vector3(21f, 0f, 2.6f), new Vector3(22f, 0.95f, 27.4f));
            Check("All three shelves open makes the crypt door reachable", reachable);
            var openRoute = new[]
            {
                new Vector3(21f, 0f, 2.6f), new Vector3(21f, 0f, 7.6f), new Vector3(16.5f, 0f, 12.5f),
                new Vector3(23f, 0f, 16.5f), new Vector3(29.5f, 0f, 16.5f), new Vector3(35f, 0f, 19.6f),
                new Vector3(23f, 0f, 21.5f), new Vector3(22f, 0f, 25.5f), new Vector3(22f, 0.95f, 27.4f)
            };
            for (int i = 1; i < openRoute.Length; i++)
                lines.Add("      open leg " + i + " " + (RouteComplete(openRoute[i - 1], openRoute[i]) ? "complete" : "BROKEN")
                          + "  " + openRoute[i - 1] + " -> " + openRoute[i]);
            for (float z = 28f; z >= 20f; z -= 1f)
            {
                var row = new System.Text.StringBuilder("      z=" + z.ToString("00") + " ");
                for (float x = 14f; x <= 30f; x += 1f)
                    row.Append(NavMesh.SamplePosition(new Vector3(x, z >= 24.6f ? 1.0f : 0f, z), out _, 1.1f, NavMesh.AllAreas) ? '#' : '.');
                lines.Add(row.ToString());
            }
            for (int i = 0; i < shelves.Length; i++)
                shelves[i].transform.rotation = rotations[i];
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            bool stillBlocked = !RouteComplete(new Vector3(21f, 0f, 2.6f), new Vector3(22f, 0.95f, 27.4f));
            Check("Closed shelves block the route to the crypt door", stillBlocked);
        }

        lines.Add("renderers=" + renderers.Length + " lights=" + Object.FindObjectsOfType<Light>().Length +
                  " meshes=" + Object.FindObjectsOfType<MeshFilter>().Length);
        File.WriteAllLines(Report, lines);
        Debug.Log(string.Join("\n", lines));
        Debug.Log(pass ? "LIBRARY HALL VERIFY PASS" : "LIBRARY HALL VERIFY FAIL");
        EditorApplication.Exit(pass ? 0 : 1);
    }

    static bool RouteComplete(Vector3 fromPoint, Vector3 toPoint)
    {
        if (!NavMesh.SamplePosition(fromPoint, out var from, 3f, NavMesh.AllAreas)) return false;
        if (!NavMesh.SamplePosition(toPoint, out var to, 3f, NavMesh.AllAreas)) return false;
        var path = new NavMeshPath();
        return NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
               && path.status == NavMeshPathStatus.PathComplete;
    }

    static Transform FindDeep(string rootName, string name)
    {
        var root = GameObject.Find(rootName);
        if (!root) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    [MenuItem("Tools/Library Hall/Register Scene In Build Settings")]
    public static void RegisterScene()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        foreach (var path in new[] { ScenePath, DetailScenePath })
            if (!scenes.Any(s => s.path == path))
                scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Library Hall scene registered in build settings");
        EditorApplication.Exit(0);
    }
}
