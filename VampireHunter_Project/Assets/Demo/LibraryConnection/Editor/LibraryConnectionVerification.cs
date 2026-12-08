using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class LibraryConnectionVerification
{
    const string Evidence = "Evidence/library-connection-direct-20261202/";

    [MenuItem("Vampire Demo/Verify Courtyard to Library Connection Test", true)]
    static bool CanVerify() => EditorApplication.isPlaying &&
        (SceneManager.GetActiveScene().path == CourtyardLibraryConnection.CourtyardPath ||
         SceneManager.GetActiveScene().path == CourtyardLibraryConnection.FormalPath) &&
        Object.FindObjectOfType<CourtyardChapter>() is CourtyardChapter chapter &&
        chapter.LibraryOpen && chapter.RequiresLibraryDoorInteraction;

    [MenuItem("Vampire Demo/Verify Courtyard to Library Connection Test")]
    public static async void Verify()
    {
        var report = new List<string> { Application.unityVersion + " / " + SystemInfo.graphicsDeviceType };
        void Check(bool passed, string title)
        {
            report.Add((passed ? "PASS " : "FAIL ") + title);
            if (!passed) throw new InvalidOperationException(title);
        }

        try
        {
            var startScene = SceneManager.GetActiveScene();
            var link = Object.FindObjectOfType<CourtyardLibraryConnection>();
            var station = Object.FindObjectOfType<CourtyardLibraryArrival>();
            var player = Object.FindObjectOfType<DemoMovement>();
            var camera = Camera.main;
            var orbit = camera.GetComponent<DemoCamera>();
            var chapter = player.GetComponent<CourtyardChapter>();
            var facade = Object.FindObjectOfType<CourtyardLibraryFacade>();
            var agent = player.GetComponent<NavMeshAgent>();
            Vector3 entrance = link.transform.TransformPoint(new Vector3(0, 0, -.85f));
            Vector3 threshold = link.continuousHall.TransformPoint(new Vector3(21, 0, .40f));
            Vector3 mapApproach = station.Anchor(CourtyardLibraryArrival.Station.Map).position -
                                  link.continuousHall.forward * 1.8f;

            Check(link.IsContinuous && SceneManager.sceneCount == 1, "Courtyard and hall are in one scene");
            Check(Object.FindObjectsOfType<DemoMovement>().Length == 1 &&
                Object.FindObjectsOfType<Camera>().Count(item => item.isActiveAndEnabled) == 1, "One player and gameplay camera");
            Check(agent.isOnNavMesh, "Player is on the NavMesh");
            Check(chapter.RequiresLibraryDoorInteraction && facade.lockedBarrier.enabled &&
                Quaternion.Angle(facade.leftLeaf.localRotation, Quaternion.identity) < .1f,
                "Library doors start closed and block the entrance");
            var door = Object.FindObjectsOfType<CourtyardInteraction>()
                .Single(item => item.kind == CourtyardInteraction.Kind.LibraryDoor);
            if (Vector3.Distance(agent.transform.position, door.transform.position) < door.range)
                agent.Warp(chapter.spawn.position);
            Check(!chapter.Interact(CourtyardInteraction.Kind.LibraryDoor), "Door cannot be opened remotely");
            await Move(agent, entrance);
            Check(chapter.Interact(CourtyardInteraction.Kind.LibraryDoor) && !facade.lockedBarrier.enabled &&
                Quaternion.Angle(facade.leftLeaf.localRotation, Quaternion.identity) > 90f,
                "Nearby E action opens both door leaves and clears the blocker");
            await Task.Delay(350);
            Check(!NavMesh.Raycast(agent.transform.position, threshold, out _, agent.areaMask),
                "The door centerline has no navigation break");
            agent.ResetPath();
            await WalkStraight(agent, threshold);
            Check(link.ContainsHallPosition(agent.transform.position), "Player walks through the original courtyard doorway");
            await Move(agent, mapApproach);
            await Task.Delay(650);
            Check(orbit.LibraryPullback > 2.1f, "Orbit camera eases back inside the hall");
            float entryDepth = link.transform.InverseTransformPoint(link.continuousHall.TransformPoint(new Vector3(21,0,0))).z;
            Check(entryDepth >= 4.85f, "Hall is recessed from the gate");
            var renderers = link.continuousHall.GetComponentsInChildren<MeshRenderer>();
            var runner = renderers.Single(r => r.name == "Nave_runner");
            var rug = renderers.Single(r => r.name == "Layout_map_rug");
            float MinDepth(MeshRenderer renderer) => renderer.GetComponent<MeshFilter>().sharedMesh.vertices
                .Min(v => link.continuousHall.InverseTransformPoint(renderer.transform.TransformPoint(v)).z);
            float MaxDepth(MeshRenderer renderer) => renderer.GetComponent<MeshFilter>().sharedMesh.vertices
                .Max(v => link.continuousHall.InverseTransformPoint(renderer.transform.TransformPoint(v)).z);
            Check(MinDepth(runner) > MaxDepth(rug), "Entry rug and nave runner have no overlapping surface");
            Check(SceneManager.GetActiveScene() == startScene && Camera.main == camera &&
                Object.FindObjectOfType<DemoMovement>() == player, "Scene, player and camera stay live throughout entry");
            Check(station.Inspect(CourtyardLibraryArrival.Station.Map), "Merged library map remains usable");
            station.ClosePage();
            await Move(agent, entrance);
            Check(!link.ContainsHallPosition(agent.transform.position) && SceneManager.GetActiveScene() == startScene &&
                Camera.main == camera, "Player walks back out with the same camera and scene");
        }
        catch (Exception error)
        {
            report.Add(error.ToString());
        }
        Directory.CreateDirectory(Evidence);
        File.WriteAllLines(Evidence + "play-mode.txt", report);
        Debug.Log(string.Join("\n", report));
    }

    static async Task WalkStraight(NavMeshAgent agent, Vector3 target)
    {
        var deadline = EditorApplication.timeSinceStartup + 4;
        while (agent && EditorApplication.isPlaying && EditorApplication.timeSinceStartup < deadline)
        {
            Vector3 step = Vector3.ProjectOnPlane(target - agent.transform.position, Vector3.up);
            if (step.sqrMagnitude < .035f) return;
            agent.Move(Vector3.ClampMagnitude(step, .12f));
            await Task.Delay(30);
        }
        throw new TimeoutException("Direct movement stalled before the hall threshold.");
    }

    static async Task Move(NavMeshAgent agent, Vector3 target)
    {
        var path = new NavMeshPath();
        if (!agent || !agent.isOnNavMesh ||
            !NavMesh.SamplePosition(target, out var point, .5f, agent.areaMask) ||
            !agent.CalculatePath(point.position, path) || path.status != NavMeshPathStatus.PathComplete ||
            !agent.SetPath(path)) throw new InvalidOperationException("No continuous path to " + target);
        var deadline = EditorApplication.timeSinceStartup + 12;
        while (agent && (agent.pathPending || Vector3.Distance(agent.transform.position, point.position) > .19f))
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > deadline)
                throw new TimeoutException("No arrival at " + target);
            await Task.Delay(40);
        }
    }
}
