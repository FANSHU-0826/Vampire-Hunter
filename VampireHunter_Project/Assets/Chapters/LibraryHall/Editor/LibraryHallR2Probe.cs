using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class LibraryHallR2Probe
{
    const string Marker = "Vampire.Library.R2Probe";
    const string OutDir = "Evidence/library-r2-clearance-20261207";
    static double deadline;
    static int passes;
    static int failures;
    static readonly Vector3 R2Front = new Vector3(30.3f, 0f, 13.1f);
    static readonly Vector3 R2Clear = new Vector3(30.3f, 0f, 11.6f);
    static readonly Vector3 R2West = new Vector3(28.2f, 0f, 13.4f);
    static readonly Vector3 R2East = new Vector3(32.4f, 0f, 13.4f);

    public static void Diagnose()
    {
        Directory.CreateDirectory(Path.GetFullPath(OutDir));
        EditorSceneManager.OpenScene("Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity");
        SessionState.SetBool(Marker, true);
        EditorApplication.EnterPlaymode();
    }

    public static void CaptureAfter()
    {
        Directory.CreateDirectory(Path.GetFullPath(OutDir));
        EditorSceneManager.OpenScene("Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity");
        var connection = Object.FindObjectsOfType<CourtyardLibraryConnection>()
            .Single(item => item.continuousHall);
        var hall = connection.continuousHall;
        var puzzle = Object.FindObjectsOfType<LibraryHallPuzzle>().Single();
        var r2 = puzzle.r2.transform;
        var r2Rotation = r2.rotation;
        r2.rotation = r2Rotation * Quaternion.Euler(0f, 90f, 0f);
        var cameras = Object.FindObjectsOfType<Camera>().Where(item => item.enabled).ToArray();
        var fillObject = new GameObject("Temporary R2 clearance fill");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .82f, .66f);
        fill.intensity = 1.15f;
        fill.shadows = LightShadows.Soft;
        fillObject.transform.rotation = Quaternion.Euler(52f, 24f, 0f);
        var cameraObject = new GameObject("Temporary R2 clearance camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 58f;
            camera.transform.position = hall.TransformPoint(new Vector3(31.4f, 7.4f, 7.2f));
            camera.transform.LookAt(hall.TransformPoint(new Vector3(31.6f, .9f, 15.9f)));
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            var output = Path.GetFullPath(OutDir + "/05-east-opening-after-fix.png");
            File.WriteAllBytes(output, pixels.EncodeToPNG());
            Debug.Log("R2 CAPTURE " + output);
        }
        finally
        {
            r2.rotation = r2Rotation;
            foreach (var item in cameras) item.enabled = true;
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(fillObject);
        }
    }

    [InitializeOnLoadMethod]
    static void Arm()
    {
        if (!SessionState.GetBool(Marker, false)) return;
        deadline = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
    }

    static bool started;
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline) Finish(2);
        if (started || !EditorApplication.isPlaying) return;
        var chapter = Object.FindObjectOfType<CourtyardChapter>();
        if (!chapter || chapter.State == null) return;
        started = true;
        chapter.StartCoroutine(Run(chapter));
    }

    static void Finish(int code)
    {
        SessionState.EraseBool(Marker);
        Debug.Log($"R2 RESULT passes={passes} failures={failures} exit={code}");
        EditorApplication.Exit(code);
    }

    static void Check(bool pass, string description)
    {
        if (pass) passes++;
        else failures++;
        Debug.Log("R2 " + (pass ? "PASS " : "FAIL ") + description);
    }

    static IEnumerator Run(CourtyardChapter chapter)
    {
        yield return new WaitForSeconds(1f);
        var root = chapter.libraryConnection.continuousHall;
        var agent = chapter.GetComponent<NavMeshAgent>();
        var arrival = chapter.GetComponent<CourtyardLibraryArrival>();
        var clicker = chapter.GetComponent<LibraryShelfClicker>();
        var puzzle = LibraryHallPuzzle.Instance;
        var combat = chapter.GetComponent<VampireCombatTest.FormalCombat>();
        var shelf = puzzle.r2;
        Log("chapter=" + chapter.name + " agentRadius=" + agent.radius + " reach=" + clicker.reach);

        if (shelf.isOpen)
        {
            shelf.Toggle();
            yield return new WaitForSeconds(shelf.duration + .6f);
        }
        yield return Warp(R2Front, "front closed");
        Report("front closed", root, chapter, agent, clicker, shelf);
        Capture("01-front-closed.png");

        bool rotated = arrival.TryRotateNearby();
        Check(rotated, "Q rotates R2 from the front point");
        yield return new WaitForSeconds(shelf.duration + .8f);
        Report("front after rotate", root, chapter, agent, clicker, shelf);
        Capture("02-front-after-rotate.png");
        yield return TestMove(root, chapter, agent, combat, Vector3.forward, 1.2f, "center guarded by open rotor", false);

        // Walking south should still be possible if the player is not sealed in.
        yield return TestMove(root, chapter, agent, combat, Vector3.back, 1.2f, "south after rotate");
        Capture("03-after-backout.png");

        // Close, step back beyond the swept radius, rotate, then walk through the west opening.
        yield return Warp(R2Front, "reset front");
        yield return new WaitForSeconds(.5f);
        if (shelf.isOpen)
        {
            shelf.Toggle();
            yield return new WaitForSeconds(shelf.duration + .6f);
        }
        yield return Warp(R2Clear, "clear point");
        Report("clear point closed", root, chapter, agent, clicker, shelf);
        Check(arrival.TryRotateNearby(), "Q rotates R2 from the clear point");
        yield return new WaitForSeconds(shelf.duration + .8f);
        Report("clear point after rotate", root, chapter, agent, clicker, shelf);
        yield return TestMove(root, chapter, agent, combat, Vector3.forward, 1.6f, "center blocked at rotor tip", false);
        Capture("04-clear-north.png");

        var pier = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(item =>
        {
            var local = root.InverseTransformPoint(item.position);
            return item.name.StartsWith("Gallery stone corbel pier", StringComparison.Ordinal) &&
                Mathf.Abs(local.x - 32.63f) < .8f && Mathf.Abs(local.z - 14.55f) < .8f;
        });
        Check(pier != null && !pier.gameObject.activeInHierarchy, "R2 east gallery pier disabled");

        yield return Warp(R2West, "west opening");
        yield return TestMove(root, chapter, agent, combat, Vector3.forward, 1.6f, "north west opening");
        yield return Warp(R2East, "east opening");
        yield return TestMove(root, chapter, agent, combat, Vector3.forward, 1.6f, "north east opening");

        // Sweep-point test: is a point inside the opening arc reported as swept?
        int swept = 0, total = 0;
        for (int i = 0; i < 16; i++)
        {
            float angle = i * Mathf.PI * 2f / 16f;
            var point = root.TransformPoint(new Vector3(30.3f + Mathf.Cos(angle) * 2.6f, 0f,
                13.4f + Mathf.Sin(angle) * 2.6f));
            total++;
            if (InsideSweep(point)) swept++;
        }
        Log($"sweep ring samples swept={swept}/{total}");

        Finish(failures == 0 ? 0 : 1);
    }

    static IEnumerator Warp(Vector3 local, string label)
    {
        var chapter = Object.FindObjectOfType<CourtyardChapter>();
        var agent = chapter.GetComponent<NavMeshAgent>();
        var root = chapter.libraryConnection.continuousHall;
        var world = root.TransformPoint(local);
        var ok = NavMesh.SamplePosition(world, out var hit, 1.2f, agent.areaMask) && agent.Warp(hit.position);
        agent.ResetPath();
        yield return new WaitForSeconds(.35f);
        Check(ok, "warp " + label);
    }

    static IEnumerator TestMove(Transform root, CourtyardChapter chapter, NavMeshAgent agent,
        VampireCombatTest.FormalCombat combat, Vector3 direction, float seconds, string label,
        bool expectMove = true)
    {
        var start = root.InverseTransformPoint(chapter.transform.position);
        bool wasEnabled = combat && combat.enabled;
        if (combat)
        {
            combat.enabled = false;
            combat.Hunter.moveInput = root.TransformDirection(direction).normalized;
        }
        yield return new WaitForSeconds(seconds);
        if (combat)
        {
            combat.Hunter.moveInput = Vector3.zero;
            combat.enabled = wasEnabled;
        }
        yield return new WaitForSeconds(.1f);
        var end = root.InverseTransformPoint(chapter.transform.position);
        var delta = end - start;
        Check(expectMove ? delta.magnitude > .6f : delta.magnitude < .5f,
            $"move {label} delta=({delta.x:F2},{delta.z:F2}) onNav={agent.isOnNavMesh} expectedMove={expectMove}");
        Log($"MOVE {label} start=({start.x:F2},{start.z:F2}) end=({end.x:F2},{end.z:F2}) onNav={agent.isOnNavMesh}");
    }

    static void Report(string label, Transform root, CourtyardChapter chapter, NavMeshAgent agent,
        LibraryShelfClicker clicker, LibraryShelfPivot shelf)
    {
        var local = root.InverseTransformPoint(chapter.transform.position);
        bool sampled = NavMesh.SamplePosition(chapter.transform.position + Vector3.up * .3f, out var nav, .6f,
            agent.areaMask);
        var delta = shelf.transform.position - chapter.transform.position;
        delta.y = 0;
        var eye = chapter.transform.position + Vector3.up * 1.3f;
        var pivot = shelf.transform.position + Vector3.up * 1.3f;
        var ray = pivot - eye;
        bool hit = Physics.Raycast(eye, ray.normalized, out var rh, ray.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        var overlap = Physics.OverlapCapsule(chapter.transform.position + Vector3.up * .35f,
            chapter.transform.position + Vector3.up * 1.5f, .32f, ~0, QueryTriggerInteraction.Ignore)
            .Where(c => !c.transform.IsChildOf(chapter.transform)).ToArray();
        Log($"REPORT {label} pos=({local.x:F2},{local.z:F2}) onNav={agent.isOnNavMesh} sample={sampled} " +
            $"dist={delta.magnitude:F2} canTurn={clicker.CanTurn(shelf)} nearby={clicker.NearbyShelf()?.shelfId} " +
            $"rayHit={(hit ? rh.collider.name : "none")} overlaps=[{string.Join(",", overlap.Select(c => c.name))}]");
    }

    static bool InsideSweep(Vector3 world)
    {
        var shelf = LibraryHallPuzzle.Instance.r2;
        var pivot = shelf.transform.position;
        var local = Quaternion.Inverse(shelf.transform.rotation) * (world - pivot);
        for (int step = 0; step <= 90; step += 3)
        {
            var point = Quaternion.Euler(0, step, 0) * local;
            if (Mathf.Abs(point.x) <= 3.1f + .4f && Mathf.Abs(point.z) <= .475f + .4f) return true;
        }
        return false;
    }

    static void Capture(string name)
    {
        var path = Path.GetFullPath(OutDir + "/" + name);
        ScreenCapture.CaptureScreenshot(path);
        Log("SHOT " + path);
    }

    static void Log(string text) => Debug.Log("R2INFO " + text);
}
