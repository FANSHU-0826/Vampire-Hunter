using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

static class LibraryCathedralPreviewVerify
{
    const string SceneName = "LibraryHall_Cathedral_Preview";
    const string Evidence = "Evidence/library-cathedral-20261201/";

    [MenuItem("Tools/Library Hall/Verify Cathedral Preview", true)]
    static bool CanVerify() => EditorApplication.isPlaying && SceneManager.GetActiveScene().name == SceneName;

    [MenuItem("Tools/Library Hall/Verify Cathedral Preview")]
    static async void Verify()
    {
        var report = new List<string> { Application.unityVersion + " / " + SystemInfo.graphicsDeviceType };
        void Check(bool result, string label) => report.Add((result ? "PASS " : "FAIL ") + label);

        var agent = Object.FindObjectOfType<DemoMovement>().GetComponent<NavMeshAgent>();
        Check(agent.isOnNavMesh, "Player is bound to the rebuilt navigation surface");
        var parts = Object.FindObjectsOfType<MeshFilter>()
            .Where(part => AssetDatabase.GetAssetPath(part.sharedMesh).Contains("/Generated/CathedralLibrary/")).ToArray();
        Check(parts.Length == 246 && parts.Select(part => part.sharedMesh).Distinct().Count() == 48,
            $"Cathedral Kit coverage ({parts.Length} present modules)");
        Check(parts.All(part => part.TryGetComponent(out MeshRenderer renderer) && renderer.enabled &&
            renderer.sharedMaterials.Length == part.sharedMesh.subMeshCount &&
            renderer.sharedMaterials.All(mat => mat && mat.shader.isSupported)),
            "All modular meshes are visible and have supported materials for each submesh");

        Physics.SyncTransforms();
        foreach (var point in new[] { new Vector3(21, 3, 3), new Vector3(5, 3, 12),
                                     new Vector3(37, 3, 16), new Vector3(22, 3, 27.2f) })
            Check(Physics.Raycast(point, Vector3.down, out var hit, 3.1f) && hit.point.y >= -.04f,
                "Physical floor at " + point);
        var start = new Vector3(21, 0, 3.1f);
        foreach (var target in new[] {
            ("Layout map", new Vector3(21, 0, 3.4f)), ("Diary alcove", new Vector3(11, 0, 3.4f)),
            ("R1 pivot", new Vector3(16.5f, 0, 7.2f)),
        })
            Check(NavMeshCheck(start, target.Item2), "Entrance path to " + target.Item1);
        var puzzle = Object.FindObjectOfType<LibraryHallPuzzle>();
        var station = Object.FindObjectOfType<CourtyardLibraryArrival>();
        Check(puzzle && puzzle.r1 && puzzle.r2 && puzzle.r3 && puzzle.doorLeft && puzzle.doorRight,
            "All three shelf pivots and both animated door pivots are wired");
        Check(station.Anchor(CourtyardLibraryArrival.Station.Seal), "Blood-seal interaction spawned");

        bool Inspect(CourtyardLibraryArrival.Station target)
        {
            bool accepted = station.Inspect(target);
            station.ClosePage();
            return accepted;
        }

        async Task Turn(LibraryShelfPivot shelf)
        {
            if (!shelf.isOpen) shelf.Toggle();
            await Task.Delay(1750);
        }

        Check(Inspect(CourtyardLibraryArrival.Station.Map) && Inspect(CourtyardLibraryArrival.Station.Diary),
            "Map and diary investigations complete");
        Check(!Inspect(CourtyardLibraryArrival.Station.Drive), "Drive stays locked before the shelves turn");
        await Turn(puzzle.r1);
        if (!CanVerify()) return;
        foreach (var target in new[] {
            ("reset lever", new Vector3(10.9f, 0, 10.3f)),
            ("R2 pivot", new Vector3(25.3f, 0, 16.5f)),
        })
            Check(NavMeshCheck(start, target.Item2), "Open R1 connects the entrance to the " + target.Item1);
        var westAisle = new[] { new Vector3(6, 0, 10.2f), new Vector3(5, 0, 15),
            new Vector3(6, 0, 16.0f), new Vector3(8, 0, 17.2f), new Vector3(5, 0, 20) };
        report.Add("West approach samples (reachable +, isolated o, off surface .), x=2..18");
        for (int z = 9; z <= 22; z++)
        {
            var row = new string(Enumerable.Range(2, 17).Select(x => {
                var point = new Vector3(x, 0, z);
                return NavMeshCheck(start, point) ? '+' :
                    NavMesh.SamplePosition(point, out _, .75f, NavMesh.AllAreas) ? 'o' : '.';
            }).ToArray());
            report.Add($"{z:00} {row}");
        }
        var reachableWest = westAisle.Where(point => NavMeshCheck(start, point)).ToArray();
        Check(reachableWest.Length == westAisle.Length,
            "Open R1 connects to all five west aisle checkpoints: " + string.Join(", ", reachableWest));
        await Turn(puzzle.r2);
        if (!CanVerify()) return;
        Check(NavMeshCheck(start, new Vector3(34.7f, 0, 19.4f)),
            "Open R2 connects the entrance to the archive drive");
        await Turn(puzzle.r3);
        if (!CanVerify()) return;
        Check(NavMeshCheck(start, new Vector3(19.65f, .9f, 27.15f)) ||
            NavMeshCheck(start, new Vector3(24.35f, .9f, 27.15f)),
            "Open R3 and the archive stair connect the entrance to the raised landing");
        Check(puzzle.ShelvesInPosition, "All shelf animations settle into their intended state");
        var gateApproach = new Vector3(20.65f, .9f, 28.06f);
        var pastGate = new Vector3(20.65f, .9f, 31.5f);
        Check(!NavMeshCheck(gateApproach, pastGate), "Closed fitted doors block the archive threshold");
        CaptureView("archive", new Vector3(19.65f, 3.95f, 27.45f), new Vector3(22.0f, 5.25f, 29.25f), 83);
        Check(Inspect(CourtyardLibraryArrival.Station.Drive) && puzzle.solved, "Archive drive unlocks the gate after the three shelves turn");
        await Task.Delay(1750);
        if (!CanVerify()) return;
        Check(Quaternion.Angle(puzzle.doorLeft.localRotation, Quaternion.Euler(0, -78, 0)) < 1f &&
              Quaternion.Angle(puzzle.doorRight.localRotation, Quaternion.Euler(0, 78, 0)) < 1f,
              "Both fitted archive doors complete their animated swing");
        Check(NavMeshCheck(gateApproach, pastGate), "Opened archive threshold is traversable");
        Check(Inspect(CourtyardLibraryArrival.Station.Crypt), "Archive passage interaction completes");

        CaptureView("nave", new Vector3(21, 6.8f, 7.10f), new Vector3(21, 9, 22), 67);
        CaptureView("entrance", new Vector3(12, 7.8f, -33f), new Vector3(21, 12.0f, -1), 60);
        CaptureView("reading-aisle", new Vector3(4, 3.3f, 18.25f), new Vector3(6, 5, 9), 67);
        File.WriteAllLines(Evidence + "play-mode-check.txt", report);
        Debug.Log(string.Join("\n", report));

    }

    static void CaptureView(string name, Vector3 from, Vector3 look, float angle)
    {
        Directory.CreateDirectory(Evidence);
        var camera = Camera.main;
        var oldPosition = camera.transform.position;
        var oldRotation = camera.transform.rotation;
        var oldFov = camera.fieldOfView;
        try
        {
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(look - from));
            camera.fieldOfView = angle;
            LibraryHallBuilder.Capture(camera, Evidence + name + ".png", 1600, 900);
        }
        finally
        {
            camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
            camera.fieldOfView = oldFov;
        }
    }

    static bool NavMeshCheck(Vector3 from, Vector3 to)
    {
        var path = new NavMeshPath();
        return NavMesh.SamplePosition(from, out var source, .75f, NavMesh.AllAreas) &&
               NavMesh.SamplePosition(to, out var destination, .75f, NavMesh.AllAreas) &&
               NavMesh.CalculatePath(source.position, destination.position, NavMesh.AllAreas, path) &&
               path.status == NavMeshPathStatus.PathComplete;
    }
}
