using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class OrbitRoadVerification
{
    const string Marker = "Vampire.OrbitRoad.Probe";
    const string Scene = "Assets/Demo/Scenes/Prologue_CastleVista.unity";
    const string Evidence = "Evidence/orbit-road-20261207";
    static double deadline;
    static int passes;
    static int failures;
    static readonly List<string> report = new List<string>();

    public static void Start()
    {
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(Marker, true);
        EditorApplication.EnterPlaymode();
    }

    public static void ProbeSplat()
    {
        EditorSceneManager.OpenScene(Scene);
        var terrain = Object.FindObjectOfType<Terrain>();
        var data = terrain.terrainData;
        foreach (var probe in new[]
        {
            new Vector3(-44f, 0f, -5.6f), new Vector3(-30f, 0f, -6.2f), new Vector3(-14f, 0f, -6.5f),
            new Vector3(0f, 0f, -7.2f), new Vector3(20f, 0f, -8f), new Vector3(40f, 0f, -9f),
            new Vector3(55f, 0f, -9.8f), new Vector3(57f, 0f, -15f), new Vector3(59f, 0f, -15.7f)
        })
        {
            var local = probe - terrain.transform.position;
            int px = Mathf.Clamp(Mathf.RoundToInt(local.x / data.size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
            int py = Mathf.Clamp(Mathf.RoundToInt(local.z / data.size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
            var weights = data.GetAlphamaps(px, py, 1, 1);
            var parts = data.terrainLayers.Select((layer, i) =>
                layer.name + "=" + weights[0, 0, i].ToString("F2", CultureInfo.InvariantCulture));
            Debug.Log("ORBIT_SPLAT " + probe.ToString("F1") + " " + string.Join(", ", parts));
        }
        EditorApplication.Exit(0);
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
        var player = Object.FindObjectOfType<DemoMovement>();
        if (!player) return;
        started = true;
        player.StartCoroutine(Run(player));
    }

    static void Finish(int code)
    {
        SessionState.EraseBool(Marker);
        Directory.CreateDirectory(Evidence);
        File.WriteAllText(Path.Combine(Evidence, "verification.txt"), string.Join("\n", report) + "\n");
        Debug.Log($"ORBIT_ROAD RESULT passes={passes} failures={failures} exit={code}");
        EditorApplication.Exit(code);
    }

    static void Check(bool pass, string description)
    {
        if (pass) passes++;
        else failures++;
        string line = "ORBIT_ROAD " + (pass ? "PASS " : "FAIL ") + description;
        report.Add(line);
        Debug.Log(line);
    }

    static IEnumerator Run(DemoMovement player)
    {
        yield return new WaitForSeconds(1f);
        Directory.CreateDirectory(Evidence);

        var exit = GameObject.Find("Courtyard entrance at the castle gate");
        var trail = GameObject.Find("Walkable ridge trail");
        var verge = GameObject.Find("Ridge verge ground");
        var vergeRenderer = verge ? verge.GetComponent<MeshRenderer>() : null;
        var vergeMesh = verge ? verge.GetComponent<MeshFilter>().sharedMesh : null;
        Check(exit != null, "castle gate entrance exists");
        Check(trail && trail.GetComponent<MeshCollider>(), "ridge trail keeps its walkable collider");
        Check(vergeRenderer != null && vergeRenderer.enabled, "ridge verge ground is visible");
        Check(vergeRenderer && vergeRenderer.sharedMaterial &&
            vergeRenderer.sharedMaterial.GetTexture("_BaseMap") != null,
            "ridge verge uses a road texture");
        var roadTexture = vergeRenderer && vergeRenderer.sharedMaterial
            ? vergeRenderer.sharedMaterial.GetTexture("_BaseMap") : null;
        Check(roadTexture && roadTexture.name == "Texture_Forest_Ground",
            "ridge verge reuses the village ground texture");
        var masks = vergeMesh ? vergeMesh.uv2 : null;
        Check(masks != null && masks.Length == vergeMesh.vertexCount, "ridge verge carries a road mask");
        Check(masks != null && masks.Max(v => v.x) > .99f && masks.Min(v => v.x) < .01f,
            "road mask spans lit centre and feathered edge");
        Check(vergeRenderer && exit && vergeRenderer.bounds.max.x >= exit.transform.position.x - 1.5f,
            "ridge verge reaches the castle gate");

        var clue = Object.FindObjectOfType<DemoPrologueFlow>();
        var navPath = new NavMeshPath();
        NavMeshHit start = default, end = default;
        bool sampledStart = clue && NavMesh.SamplePosition(clue.mentorClue.transform.position, out start, 2.3f, NavMesh.AllAreas);
        bool sampledEnd = exit && NavMesh.SamplePosition(exit.transform.position, out end, 2f, NavMesh.AllAreas);
        bool complete = sampledStart && sampledEnd &&
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, navPath) &&
            navPath.status == NavMeshPathStatus.PathComplete;
        Check(complete, "hunter mark to castle gate navigation is complete");
        float navLength = 0f;
        if (complete)
            for (int i = 1; i < navPath.corners.Length; i++)
                navLength += Vector3.Distance(navPath.corners[i - 1], navPath.corners[i]);
        Check(navLength > 100f, "ridge route is continuous over its full length");
        report.Add("ORBIT_ROAD INFO navigation_length_m=" + navLength.ToString("F1", CultureInfo.InvariantCulture));

        var terrain = Object.FindObjectOfType<Terrain>();
        if (terrain)
        {
            var data = terrain.terrainData;
            foreach (var probe in new[]
            {
                new Vector3(52f, 0f, -13f), new Vector3(55f, 0f, -14.5f), new Vector3(57f, 0f, -15f),
                new Vector3(59f, 0f, -15.7f), new Vector3(46f, 0f, -7.5f)
            })
            {
                var local = probe - terrain.transform.position;
                int px = Mathf.Clamp(Mathf.RoundToInt(local.x / data.size.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt(local.z / data.size.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
                var weights = data.GetAlphamaps(px, py, 1, 1);
                var parts = data.terrainLayers.Select((layer, i) =>
                    layer.name + "=" + weights[0, 0, i].ToString("F2", CultureInfo.InvariantCulture));
                string line = "ORBIT_ROAD INFO splat " + probe.ToString("F1") + " " + string.Join(", ", parts);
                report.Add(line);
                Debug.Log(line);
            }
        }

        var woodland = GameObject.Find("Village forest replanted along the uphill trail");
        Check(woodland != null, "replanted ridge woodland exists");
        var belts = woodland ? woodland.GetComponentsInChildren<Transform>()
            .Where(t => t.name.StartsWith("Forest belt", StringComparison.Ordinal))
            .OrderBy(t => t.GetSiblingIndex()).ToArray() : Array.Empty<Transform>();
        Check(belts.Length >= 9, "woodland covers the full ridge in belts");
        float lastX = -999f;
        foreach (var belt in belts)
        {
            int count = belt.childCount;
            float minX = float.MaxValue, maxX = float.MinValue;
            int tall = 0;
            foreach (Transform plant in belt)
            {
                minX = Mathf.Min(minX, plant.position.x);
                maxX = Mathf.Max(maxX, plant.position.x);
                if (PlantHeight(plant) >= 5f) tall++;
            }
            float span = Mathf.Max(1f, maxX - minX);
            float density = count * 100f / (span * 34f);
            lastX = Mathf.Max(lastX, maxX);
            string line = string.Format(CultureInfo.InvariantCulture,
                "ORBIT_ROAD INFO {0} count={1} tall={2} x={3:F1}-{4:F1} density={5:F1}/100m2",
                belt.name, count, tall, minX, maxX, density);
            report.Add(line);
            Debug.Log(line);
            Check(count >= 250, belt.name + " keeps the reference plant count");
            Check(density >= 50f, belt.name + " keeps the first-half density");
            Check(tall >= 20, belt.name + " keeps tall trees");
        }
        Check(exit && lastX >= exit.transform.position.x - 6f, "woodland extends to the castle gate");

        var camera = player.viewCamera ? player.viewCamera : Camera.main;
        Check(camera != null, "prologue camera exists");
        if (!camera) { Finish(1); yield break; }
        var follow = camera.GetComponent<DemoCamera>();
        if (follow) follow.enabled = false;
        foreach (var canvas in Object.FindObjectsOfType<Canvas>()) canvas.enabled = false;
        var shotCamera = new GameObject("Orbit road capture camera").AddComponent<Camera>();
        shotCamera.CopyFrom(camera);
        shotCamera.targetTexture = null;
        var mainData = camera.GetUniversalAdditionalCameraData();
        var shotData = shotCamera.GetUniversalAdditionalCameraData();
        shotData.renderPostProcessing = mainData.renderPostProcessing;
        shotData.antialiasing = mainData.antialiasing;
        shotData.renderShadows = mainData.renderShadows;
        var agent = player.GetComponent<NavMeshAgent>();
        var landscapeObject = GameObject.Find("Continuous terrain and layered ridges");
        var landscapeRenderer = landscapeObject ? landscapeObject.GetComponent<MeshRenderer>() : null;
        var corners = navPath.corners.ToList();
        foreach (var station in new[]
        {
            new Station("seam", 58f, 4.6f, 2.35f, 6.5f, 1.15f),
            new Station("seam-close", 60f, 3f, 3.6f, 4f, .2f),
            new Station("mid", 130f, 4.6f, 2.35f, 6.5f, 1.15f),
            new Station("surface", 90f, 0f, 4.5f, 2f, 0f),
            new Station("path-eye", 90f, -1.5f, 1.7f, 8f, 1.3f),
            new Station("approach", 188f, 4.6f, 2.35f, 6.5f, 1.15f),
            new Station("gate", exit ? exit.transform.position.x - 3f : 200f, 4.6f, 2.35f, 6.5f, 1.15f),
            new Station("overview", 130f, 8f, 8.5f, 12f, .5f)
        })
        {
            if (!complete) break;
            var point = PathPointAtX(corners, station.X);
            var direction = PathPointAtX(corners, station.X + 2f) - PathPointAtX(corners, station.X - 2f);
            direction.y = 0f;
            direction.Normalize();
            if (agent && agent.enabled) agent.Warp(point);
            player.transform.position = point + Vector3.up * .05f;
            player.transform.rotation = Quaternion.LookRotation(direction);
            Physics.SyncTransforms();
            yield return null;
            var cameraPosition = point - direction * station.Back + Vector3.up * station.Height;
            var cameraTarget = point + direction * station.Ahead + Vector3.up * station.LookHeight;
            yield return Capture(shotCamera, station.Name, cameraPosition, cameraTarget);
            if (station.Name == "seam-close" && vergeRenderer && landscapeRenderer && terrain)
            {
                vergeRenderer.enabled = false;
                yield return Capture(shotCamera, "debug-no-verge", cameraPosition, cameraTarget);
                vergeRenderer.enabled = true;
                landscapeRenderer.enabled = false;
                yield return Capture(shotCamera, "debug-no-landscape", cameraPosition, cameraTarget);
                landscapeRenderer.enabled = true;
                terrain.drawHeightmap = false;
                yield return Capture(shotCamera, "debug-no-terrain", cameraPosition, cameraTarget);
                terrain.drawHeightmap = true;
            }
        }
        Object.Destroy(shotCamera.gameObject);

        Finish(failures == 0 ? 0 : 1);
    }

    static float PlantHeight(Transform plant)
    {
        var renderers = plant.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 0f;
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds.size.y;
    }

    static Vector3 PathPointAtX(List<Vector3> corners, float x)
    {
        for (int i = 0; i < corners.Count - 1; i++)
        {
            var a = corners[i];
            var b = corners[i + 1];
            if ((a.x - x) * (b.x - x) <= 0f && Mathf.Abs(b.x - a.x) > .001f)
                return Vector3.Lerp(a, b, Mathf.InverseLerp(a.x, b.x, x));
        }
        return corners.OrderBy(c => Mathf.Abs(c.x - x)).First();
    }

    static IEnumerator Capture(Camera camera, string name, Vector3 position, Vector3 lookAt)
    {
        var texture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { name = name };
        texture.Create();
        camera.targetTexture = texture;
        camera.transform.position = position;
        camera.transform.LookAt(lookAt);
        // WaitForEndOfFrame never fires in batch mode; the persistent target texture holds
        // the most recent rendered frame.
        yield return null;
        yield return null;
        RenderTexture.active = texture;
        var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
        image.Apply();
        File.WriteAllBytes(Path.Combine(Evidence, name + ".png"), image.EncodeToPNG());
        Object.Destroy(image);
        RenderTexture.active = null;
        camera.targetTexture = null;
        texture.Release();
        Object.Destroy(texture);
        Debug.Log("ORBIT_ROAD_CAPTURE " + name + " camera=" + position);
    }

    readonly struct Station
    {
        public readonly string Name;
        public readonly float X;
        public readonly float Back;
        public readonly float Height;
        public readonly float Ahead;
        public readonly float LookHeight;
        public Station(string name, float x, float back, float height, float ahead, float lookHeight)
        {
            Name = name; X = x; Back = back; Height = height; Ahead = ahead; LookHeight = lookHeight;
        }
    }
}
