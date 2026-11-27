using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class CourtyardLowerUnderstoryDressing
{
    const string ScenePath = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string GroundName = "Playable rock shelf and southern gorge";
    const string BaseUnderstory = "Lower courtyard forest understory";
    const string AdditionsName = "Lower courtyard forest understory additions";

    const string FernDir = "Assets/Viking Village/Book of the Dead/Vegetation/Ferns/";
    const string MeadowDir = "Assets/Viking Village/Book of the Dead/Vegetation/MeadowGrass_01/";
    const string PerennialDir = "Assets/Viking Village/Book of the Dead/Vegetation/Plant_Perennials/";
    const string ShrubDir = "Assets/Viking Village/Book of the Dead/Vegetation/BroadleafShrub_01/";
    const string PolyelerDir = "Assets/Polyeler/EssentialNaturePack/Prefabs/";
    const string GreenBushDir = "Assets/Viking Village/Book of the Dead/Vegetation/GreenBush/";

    class Kind
    {
        public string path, label;
        public float minH, maxH, maxWidth, spacing, weight;
    }

    static readonly Kind[] Kinds =
    {
        new Kind { path = FernDir + "Fern_var01_Prefab.prefab", label = "Forest floor fern b1", minH = .7f, maxH = 1.5f, maxWidth = 1.7f, spacing = .55f, weight = 1.6f },
        new Kind { path = FernDir + "Fern_var02_Prefab.prefab", label = "Forest floor fern b2", minH = .7f, maxH = 1.5f, maxWidth = 1.7f, spacing = .55f, weight = 1.6f },
        new Kind { path = FernDir + "Fern_var03_Prefab.prefab", label = "Forest floor fern b3", minH = .7f, maxH = 1.5f, maxWidth = 1.7f, spacing = .55f, weight = 1.6f },
        new Kind { path = PolyelerDir + "JapaneseEurya.prefab", label = "Forest floor bush eurya", minH = .6f, maxH = 1.2f, maxWidth = 1.3f, spacing = .7f, weight = 1f },
        new Kind { path = PolyelerDir + "JapaneseLaurel.prefab", label = "Forest floor bush laurel", minH = .6f, maxH = 1.2f, maxWidth = 1.3f, spacing = .7f, weight = 1f },
        new Kind { path = GreenBushDir + "GreenBush_Var01_Prefab.prefab", label = "Forest floor greenbush", minH = .6f, maxH = 1.3f, maxWidth = 1.4f, spacing = .75f, weight = 1f },
        new Kind { path = ShrubDir + "Broadleaf_Shrub_01_Var4_Prefab.prefab", label = "Forest floor shrub", minH = .7f, maxH = 1.3f, maxWidth = 1.4f, spacing = .7f, weight = .7f },
        new Kind { path = PerennialDir + "PH_Plant_Perennials_a2_1x1x2_A_Prefab.prefab", label = "Forest floor broadleaf a", minH = .35f, maxH = .8f, maxWidth = 1f, spacing = .45f, weight = .6f },
        new Kind { path = PerennialDir + "PH_Plant_Perennials_a4_1x1x0_PF.prefab", label = "Forest floor broadleaf b", minH = .35f, maxH = .8f, maxWidth = 1f, spacing = .45f, weight = .6f },
        new Kind { path = MeadowDir + "Meadow_Grass_01_Var2_Prefab.prefab", label = "Forest floor meadow 2", minH = .4f, maxH = .9f, maxWidth = 1f, spacing = .32f, weight = .7f },
        new Kind { path = MeadowDir + "Meadow_Grass_01_Var4_Prefab.prefab", label = "Forest floor meadow 4", minH = .4f, maxH = .9f, maxWidth = 1f, spacing = .32f, weight = .7f },
        new Kind { path = MeadowDir + "Meadow_Grass_01_Var6_Prefab.prefab", label = "Forest floor meadow 6", minH = .4f, maxH = .9f, maxWidth = 1f, spacing = .32f, weight = .7f },
        new Kind { path = PolyelerDir + "Mugwort.prefab", label = "Forest floor mugwort", minH = .3f, maxH = .7f, maxWidth = .8f, spacing = .4f, weight = .5f },
    };

    const int Target = 4000;

    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            string evidenceDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/courtyard-lower-understory-20261125"));
            Directory.CreateDirectory(evidenceDir);

            var camera = FindCamera();
            if (camera == null) throw new InvalidOperationException("No camera found");

            var camPos = camera.transform.position;
            var camRot = camera.transform.rotation;
            var camOrtho = camera.orthographic;
            var camFov = camera.fieldOfView;
            var follow = camera.GetComponent<DemoCamera>();
            bool followWasEnabled = follow != null && follow.enabled;

            CaptureViewpoints(camera, evidenceDir, "before");

            var ground = GameObject.Find(GroundName);
            if (!ground) throw new InvalidOperationException("Ground not found: " + GroundName);
            var collider = ground.GetComponent<MeshCollider>();
            var filter = ground.GetComponent<MeshFilter>();
            var renderMesh = filter.sharedMesh;
            var colors = renderMesh.colors;
            var triangles = collider.sharedMesh.triangles;
            if (colors == null || colors.Length == 0) throw new InvalidOperationException("No vertex colors on ground render mesh");

            var baseUnderstory = GameObject.Find(BaseUnderstory);
            var existing = new SpatialHash(1f);
            if (baseUnderstory != null)
                foreach (Transform t in baseUnderstory.transform)
                    existing.Add(new Vector2(t.position.x, t.position.z));

            var old = GameObject.Find(AdditionsName);
            if (old != null) Object.DestroyImmediate(old);
            var parent = new GameObject(AdditionsName).transform;
            parent.SetParent(ground.transform.parent, false);

            Vector2[] clearings = { new(-22, -.1f), new(-30, -2f), new(0, 0), new(2.5f, 11) };
            float[] clearRadius = { 3.3f, 2.7f, 7.7f, 3.6f };

            var rng = new System.Random(28116);
            float Rand() => (float)rng.NextDouble();
            float totalWeight = Kinds.Sum(k => k.weight);

            var placed = new SpatialHash(1f);
            var counts = new Dictionary<string, int>();
            int done = 0, attempts = 0;
            const int maxAttempts = Target * 60;

            while (done < Target && attempts++ < maxAttempts)
            {
                float x = -35f + Rand() * 74f;
                float z = -26f + Rand() * 46f;
                if (z < -7f && x > 2.8f && x < 36f) continue;
                var p = new Vector2(x, z);

                bool inClearing = false;
                for (int i = 0; i < clearings.Length; i++)
                    if ((p - clearings[i]).sqrMagnitude < clearRadius[i] * clearRadius[i]) { inClearing = true; break; }
                if (inClearing) continue;
                if (existing.TooClose(p, .32f)) continue;

                float roll = Rand() * totalWeight;
                Kind kind = Kinds[Kinds.Length - 1];
                float acc = 0;
                foreach (var k in Kinds) { acc += k.weight; if (roll <= acc) { kind = k; break; } }

                if (placed.TooClose(p, kind.spacing)) continue;

                if (!collider.Raycast(new Ray(new Vector3(x, 4, z), Vector3.down), out var hit, 4.3f)) continue;
                if (hit.normal.y < .81f || hit.point.y > 1.06f) continue;

                int tri = hit.triangleIndex * 3;
                if (tri + 2 >= triangles.Length) continue;
                var b = hit.barycentricCoordinate;
                float road = colors[triangles[tri]].g * b.x + colors[triangles[tri + 1]].g * b.y + colors[triangles[tri + 2]].g * b.z;
                if (road > .12f) continue;

                if (Physics.CheckSphere(hit.point + Vector3.up * .42f, .31f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

                var rig = Place(kind, hit.point - Vector3.up * .02f, parent);
                if (rig == null) continue;

                placed.Add(p);
                counts[kind.label] = counts.TryGetValue(kind.label, out var c) ? c + 1 : 1;
                done++;
            }

            string summary = "UNDERSTORY placed " + done + "/" + Target + " in " + attempts + " attempts\n";
            foreach (var kv in counts.OrderByDescending(kv => kv.Value)) summary += "  " + kv.Key + " = " + kv.Value + "\n";

            if (done < 2000) throw new InvalidOperationException("Understory coverage too low: " + done + " (threshold 2000).\n" + summary);

            CaptureViewpoints(camera, evidenceDir, "after");
            RestoreCamera(camera, camPos, camRot, camOrtho, camFov, followWasEnabled);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save scene");
            Debug.Log(summary);
            Debug.Log("UNDERSTORY DONE: " + evidenceDir);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static Transform Place(Kind kind, Vector3 foot, Transform parent)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(kind.path);
        if (src == null) { Debug.LogWarning("Missing prefab " + kind.path); return null; }
        var go = Object.Instantiate(src);
        go.name = kind.label;
        var rig = new GameObject(kind.label + " mount").transform;
        rig.SetParent(parent, false);
        go.transform.SetParent(rig, false);
        rig.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);

        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { Object.DestroyImmediate(rig.gameObject); return null; }
        Bounds bounds = rs[0].bounds;
        foreach (var r in rs) bounds.Encapsulate(r.bounds);
        if (bounds.size.y < 1e-3f) { Object.DestroyImmediate(rig.gameObject); return null; }

        float h = Mathf.Lerp(kind.minH, kind.maxH, UnityEngine.Random.value);
        float scale = h / bounds.size.y;
        scale = Mathf.Min(scale, kind.maxWidth / Mathf.Max(bounds.size.x, bounds.size.z));
        rig.localScale = new Vector3(scale, scale, scale);

        bounds = rs[0].bounds;
        foreach (var r in rs) bounds.Encapsulate(r.bounds);
        rig.position += foot - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        foreach (var r in rs)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
        }
        return rig;
    }

    static void RestoreCamera(Camera camera, Vector3 pos, Quaternion rot, bool ortho, float fov, bool followEnabled)
    {
        var follow = camera.GetComponent<DemoCamera>();
        if (follow != null) follow.enabled = followEnabled;
        camera.orthographic = ortho;
        camera.fieldOfView = fov;
        camera.transform.position = pos;
        camera.transform.rotation = rot;
    }

    static Camera FindCamera()
    {
        var rig = GameObject.Find("CameraRig");
        if (rig != null) { var c = rig.GetComponent<Camera>(); if (c != null) return c; }
        if (Camera.main != null) return Camera.main;
        return Object.FindObjectOfType<Camera>();
    }

    static void CaptureViewpoints(Camera camera, string dir, string prefix)
    {
        var follow = camera.GetComponent<DemoCamera>();
        if (follow != null) follow.enabled = false;
        camera.orthographic = false;
        camera.fieldOfView = 55;

        var shots = new (Vector3 pos, Vector3 look, string name)[]
        {
            (new Vector3(-24, 1.7f, -6), new Vector3(-20, .2f, -1), "camp-forest"),
            (new Vector3(-16, 1.7f, 4), new Vector3(-10, .2f, 8), "west-forest"),
            (new Vector3(-6, 1.7f, 12), new Vector3(0, .2f, 16), "north-wall"),
            (new Vector3(20, 1.7f, 4), new Vector3(24, .2f, 8), "east-forest"),
            (new Vector3(10, 1.7f, -12), new Vector3(14, .2f, -8), "south-forest"),
        };
        foreach (var s in shots)
        {
            camera.transform.position = s.pos;
            camera.transform.LookAt(s.look);
            Physics.SyncTransforms();
            Capture(camera, Path.Combine(dir, prefix + "-" + s.name + ".png"), 1280, 900);
        }

        camera.orthographic = true;
        camera.orthographicSize = 38;
        camera.transform.position = new Vector3(0, 90, 0);
        camera.transform.rotation = Quaternion.Euler(90, 0, 0);
        Physics.SyncTransforms();
        Capture(camera, Path.Combine(dir, prefix + "-overview.png"), 1600, 1400);
        camera.orthographic = false;
    }

    static void Capture(Camera camera, string file, int width, int height)
    {
        var rt = new RenderTexture(width, height, 24);
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }

    class SpatialHash
    {
        readonly Dictionary<long, List<Vector2>> cells = new Dictionary<long, List<Vector2>>();
        readonly float cell;
        public SpatialHash(float cell) { this.cell = cell; }
        long Key(int cx, int cz) => ((long)cx << 32) | (uint)cz;
        public bool TooClose(Vector2 p, float r)
        {
            int cx = Mathf.FloorToInt((p.x + 200f) / cell);
            int cz = Mathf.FloorToInt((p.y + 200f) / cell);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (!cells.TryGetValue(Key(cx + dx, cz + dz), out var list)) continue;
                    foreach (var o in list)
                        if ((o - p).sqrMagnitude < r * r) return true;
                }
            return false;
        }
        public void Add(Vector2 p)
        {
            int cx = Mathf.FloorToInt((p.x + 200f) / cell);
            int cz = Mathf.FloorToInt((p.y + 200f) / cell);
            var key = Key(cx, cz);
            if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Vector2>();
            list.Add(p);
        }
    }
}
