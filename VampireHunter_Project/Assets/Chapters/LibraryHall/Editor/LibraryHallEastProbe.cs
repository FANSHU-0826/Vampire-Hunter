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

public static class LibraryHallEastProbe
{
    const string Marker = "Vampire.Library.EastProbe";
    const string OutDir = "Evidence/library-east-clearance-20261207";
    static double deadline;
    static int passes;
    static int failures;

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
        var cameras = Object.FindObjectsOfType<Camera>().Where(item => item.enabled).ToArray();
        var fillObject = new GameObject("Temporary east fill");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .84f, .7f);
        fill.intensity = 1.15f;
        fill.shadows = LightShadows.Soft;
        fillObject.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
        var cameraObject = new GameObject("Temporary east camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 58f;
            camera.targetTexture = target;
            Shoot("06-e2-column-site-after-fix.png", new Vector3(37.6f, 2.2f, 16.4f), new Vector3(40.15f, 2.6f, 19.2f));
            Shoot("07-blood-seal-nook-after-fix.png", new Vector3(33.0f, 2.6f, 18.4f), new Vector3(39.2f, 1.6f, 22.5f));
            Shoot("08-upper-east-after-fix.png", new Vector3(29.8f, 3.4f, 15.8f), new Vector3(38.0f, 1.8f, 21.5f));
        }
        finally
        {
            foreach (var item in cameras) item.enabled = true;
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(fillObject);
        }

        void Shoot(string name, Vector3 from, Vector3 at)
        {
            camera.transform.position = hall.TransformPoint(from);
            camera.transform.LookAt(hall.TransformPoint(at));
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            var output = Path.GetFullPath(OutDir + "/" + name);
            File.WriteAllBytes(output, pixels.EncodeToPNG());
            Debug.Log("EAST CAPTURE " + output);
        }
    }

    public static void CaptureColumns()
    {
        Directory.CreateDirectory(Path.GetFullPath(OutDir));
        EditorSceneManager.OpenScene("Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity");
        var connection = Object.FindObjectsOfType<CourtyardLibraryConnection>()
            .Single(item => item.continuousHall);
        var hall = connection.continuousHall;
        var cameras = Object.FindObjectsOfType<Camera>().Where(item => item.enabled).ToArray();
        var fillObject = new GameObject("Temporary column fill");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .84f, .7f);
        fill.intensity = 1.2f;
        fill.shadows = LightShadows.Soft;
        fillObject.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
        var cameraObject = new GameObject("Temporary column camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(900, 1200, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 55f;
            camera.targetTexture = target;
            Shoot("perimeter-column-e2.png", new Vector3(37.6f, 2.2f, 16.4f), new Vector3(40.15f, 2.6f, 19.2f));
            Shoot("gallery-corbel-pier.png", new Vector3(30.0f, 2.2f, 17.0f), new Vector3(32.63f, 2.6f, 19.55f));
        }
        finally
        {
            foreach (var item in cameras) item.enabled = true;
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(cameraObject);
            Object.DestroyImmediate(fillObject);
        }

        void Shoot(string name, Vector3 from, Vector3 at)
        {
            camera.transform.position = hall.TransformPoint(from);
            camera.transform.LookAt(hall.TransformPoint(at));
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            var output = Path.GetFullPath(OutDir + "/" + name);
            File.WriteAllBytes(output, pixels.EncodeToPNG());
            Debug.Log("EAST CAPTURE " + output);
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
        Debug.Log($"EAST RESULT passes={passes} failures={failures} exit={code}");
        EditorApplication.Exit(code);
    }

    static void Check(bool pass, string description)
    {
        if (pass) passes++;
        else failures++;
        Debug.Log("EAST " + (pass ? "PASS " : "FAIL ") + description);
    }

    static IEnumerator Run(CourtyardChapter chapter)
    {
        yield return new WaitForSeconds(1f);
        var root = chapter.libraryConnection.continuousHall;
        var agent = chapter.GetComponent<NavMeshAgent>();
        var arrival = chapter.GetComponent<CourtyardLibraryArrival>();
        var puzzle = LibraryHallPuzzle.Instance;
        Log($"chapter={chapter.name} radius={agent.radius}");

        // Open all three shelves: the blood seal sits in the upper east nook, and
        // the archive-drive origin is on the far side of R3.
        foreach (var shelf in new[] { puzzle.r1, puzzle.r2, puzzle.r3 })
            if (!shelf.isOpen) shelf.Toggle();
        yield return new WaitForSeconds(puzzle.r1.duration + 1.2f);

        var seal = GameObject.Find("S_BloodSeal");
        Check(seal != null, "blood seal anchor exists");
        if (seal)
        {
            var local = root.InverseTransformPoint(seal.transform.position);
            Log($"seal local=({local.x:F2},{local.y:F2},{local.z:F2})");
        }

        var origins = new[]
        {
            ("R2 east opening", new Vector3(32.4f, 0f, 17.0f)),
            ("upper central", new Vector3(30.0f, 0f, 19.0f)),
            ("archive drive", new Vector3(35.0f, 0f, 26.4f)),
            ("foyer", new Vector3(21.0f, 0f, 3.5f))
        };
        foreach (var (label, origin) in origins)
        {
            yield return Warp(origin, label);
            var target = FindSealApproach(root, agent, out var targetLocal);
            if (!target.HasValue)
            {
                Check(false, "seal approach sampled from " + label);
                continue;
            }
            var path = new NavMeshPath();
            bool complete = agent.CalculatePath(target.Value, path) && path.status == NavMeshPathStatus.PathComplete;
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            Check(complete, $"seal reachable from {label} target=({targetLocal.x:F2},{targetLocal.z:F2}) length={length:F1}");
            Log($"PATH {label} status={path.status} corners={path.corners.Length} length={length:F1} " +
                string.Join(";", path.corners.Select(point =>
                {
                    var local = root.InverseTransformPoint(point);
                    return $"{local.x:F2},{local.z:F2}";
                })));
        }

        // Is the nook itself an isolated navmesh island?
        var nookWorld = root.TransformPoint(new Vector3(38.5f, 0f, 21.5f));
        if (NavMesh.SamplePosition(nookWorld, out var nookHit, 1f, agent.areaMask))
        {
            yield return Warp(new Vector3(38.5f, 0f, 21.5f), "inside blood-seal nook");
            var outside = root.TransformPoint(new Vector3(21f, 0f, 3.5f));
            NavMesh.SamplePosition(outside, out var outsideHit, 1f, agent.areaMask);
            var nookPath = new NavMeshPath();
            bool connected = agent.CalculatePath(outsideHit.position, nookPath) &&
                nookPath.status == NavMeshPathStatus.PathComplete;
            Check(connected, "blood-seal nook connects to the foyer");
            Log($"NOOK status={nookPath.status} corners={nookPath.corners.Length} " +
                string.Join(";", nookPath.corners.Select(point =>
                {
                    var local = root.InverseTransformPoint(point);
                    return $"{local.x:F2},{local.z:F2}";
                })));
        }
        else
        {
            Check(false, "blood-seal nook has navmesh");
        }

        // Any active collider in the nook's southern approach.
        foreach (var collider in Object.FindObjectsOfType<Collider>()
                     .Where(c => c.enabled && c.gameObject.activeInHierarchy)
                     .Where(c =>
                     {
                         var local = root.InverseTransformPoint(c.bounds.center);
                         return local.x >= 33f && local.x <= 42f && local.z >= 15.5f && local.z <= 20f;
                     })
                     .OrderBy(c => c.bounds.center.z))
        {
            var local = root.InverseTransformPoint(collider.bounds.center);
            Log($"APPROACH {collider.name} parent={collider.transform.parent?.name} " +
                $"pos=({local.x:F2},{local.y:F2},{local.z:F2}) size={collider.bounds.size}");
        }

        // Walk the actual agent from the R2 east opening to the seal.
        yield return Warp(new Vector3(32.4f, 0f, 17.0f), "walk origin");
        var walkTarget = FindSealApproach(root, agent, out var walkLocal);
        if (walkTarget.HasValue)
        {
            var path = new NavMeshPath();
            if (agent.CalculatePath(walkTarget.Value, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                agent.speed = 13;
                agent.stoppingDistance = .1f;
                agent.SetPath(path);
                float limit = Time.realtimeSinceStartup + 12f;
                while (Vector3.Distance(agent.transform.position, walkTarget.Value) > .5f &&
                       Time.realtimeSinceStartup < limit) yield return null;
                agent.ResetPath();
                var final = root.InverseTransformPoint(chapter.transform.position);
                Check(Vector3.Distance(agent.transform.position, walkTarget.Value) <= .6f,
                    $"walk to seal at ({final.x:F2},{final.z:F2})");
            }
        }

        // Occupancy anomalies in the east upper region.
        int holes = 0, walls = 0, red = 0;
        for (float x = 30f; x <= 41.5f; x += .25f)
        {
            for (float z = 15f; z <= 28f; z += .25f)
            {
                var world = root.TransformPoint(new Vector3(x, 0f, z));
                bool onNav = NavMesh.SamplePosition(world, out _, .18f, NavMesh.AllAreas);
                var cols = Physics.OverlapCapsule(world + Vector3.up * .35f, world + Vector3.up * 1.5f, .22f,
                        ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(chapter.transform) && c.name != "Hall floor support" &&
                                c.name != "Seamless library walking surface").ToArray();
                if (!onNav && cols.Length == 0) holes++;
                else if (!onNav) walls++;
                else if (cols.Length > 0) red++;
            }
        }
        Log($"SCAN east upper holes={holes} walls={walls} red={red}");

        // Active candle renderers, including any orphaned wax/flame.
        foreach (var renderer in Object.FindObjectsOfType<Renderer>()
                     .Where(r => r.enabled && (r.name.IndexOf("candle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         r.name.IndexOf("candel", StringComparison.OrdinalIgnoreCase) >= 0))
                     .OrderBy(r => r.transform.position.z))
        {
            var local = root.InverseTransformPoint(renderer.bounds.center);
            if (local.x < 0 || local.x > 42 || local.z < 0 || local.z > 30) continue;
            Log($"CANDLE {renderer.name} pos=({local.x:F2},{local.y:F2},{local.z:F2}) size={renderer.bounds.size}");
        }

        foreach (var pier in Object.FindObjectsOfType<Renderer>()
                     .Where(r => r.enabled && r.name.StartsWith("Gallery stone corbel pier", StringComparison.Ordinal))
                     .OrderBy(r => r.transform.position.z))
        {
            var local = root.InverseTransformPoint(pier.bounds.center);
            Log($"PIER {pier.name} pos=({local.x:F2},{local.y:F2},{local.z:F2}) size={pier.bounds.size}");
        }

        Finish(failures == 0 ? 0 : 1);
    }

    static Vector3? FindSealApproach(Transform root, NavMeshAgent agent, out Vector3 local)
    {
        local = new Vector3(39f, 0f, 22.4f);
        for (int i = 0; i < 16; i++)
        {
            float angle = i * Mathf.PI * 2f / 16f;
            float radius = i == 15 ? 0f : 1.2f;
            var candidate = new Vector3(39f + Mathf.Cos(angle) * radius, 0f, 22.4f + Mathf.Sin(angle) * radius);
            var world = root.TransformPoint(candidate);
            if (!NavMesh.SamplePosition(world, out var hit, .5f, agent.areaMask)) continue;
            local = root.InverseTransformPoint(hit.position);
            return hit.position;
        }
        return null;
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

    static void Log(string text) => Debug.Log("EASTINFO " + text);
}
