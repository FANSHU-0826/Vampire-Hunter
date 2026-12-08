using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class CourtyardWestEndRockfall
{
    const string ScenePath = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string RootName = "Courtyard west end rockfall";
    const string Boulder1 = "Assets/Viking Village/Prefabs/Props/pf_boulder_01.prefab";
    const string Boulder2 = "Assets/Viking Village/Prefabs/Props/pf_boulder_02_025.prefab";
    const string Boulder3 = "Assets/Viking Village/Prefabs/Props/pf_boulder_02_015.prefab";
    const string ConiferTall = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Tall BOTD URP.prefab";
    const string ConiferMed = "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/URP/Prefabs/PF Conifer Medium BOTD URP.prefab";
    const string Cedar = "Assets/Polyeler/EssentialNaturePack/Prefabs/JapaneseCedar.prefab";
    const string GreenBush = "Assets/Viking Village/Book of the Dead/Vegetation/GreenBush/GreenBush_Var01_Prefab.prefab";
    const string BroadShrub = "Assets/Viking Village/Book of the Dead/Vegetation/BroadleafShrub_01/Broadleaf_Shrub_01_Var4_Prefab.prefab";
    const string PlaneTree = "Assets/Polyeler/EssentialNaturePack/Prefabs/PlaneTree.prefab";
    const string SawtoothOak = "Assets/Polyeler/EssentialNaturePack/Prefabs/SawtoothOak.prefab";
    const string DawnRedwood = "Assets/Polyeler/EssentialNaturePack/Prefabs/DawnRedwood.prefab";

    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/courtyard-west-end-rockfall-20261125"));
            Directory.CreateDirectory(dir);

            var camera = GameObject.Find("CameraRig").GetComponent<Camera>();
            var follow = camera.GetComponent<DemoCamera>();
            var camPos = camera.transform.position;
            var camRot = camera.transform.rotation;
            bool followWasEnabled = follow != null && follow.enabled;

            CaptureSet(camera, dir, "before");

            var old = GameObject.Find(RootName);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            var rng = new System.Random(97713);
            float Rnd() => (float)rng.NextDouble();

            int count = 0;

            // --- Second floor: two dense boulder rows on the terrace edge ---
            foreach (var rowX in new[] { -33.35f, -32.55f })
                for (float z = 16.6f; z <= 27.5f; z += 1.05f)
                {
                    float x = rowX + (Rnd() - .5f) * .4f;
                    float h = 3.4f + Rnd() * 1.2f;
                    float w = 2.5f + Rnd() * .6f;
                    string p = Pick(rng, Boulder1, Boulder2, Boulder3);
                    if (PlaceBoulder(p, x, z, h, w, Rnd() * 360f, true, root)) count++;
                }

            // --- Second floor bushes on the terrace lip ---
            for (float z = 16.8f; z <= 27.2f; z += .9f)
            {
                float h = 1.3f + Rnd() * .6f;
                string p = Pick(rng, GreenBush, BroadShrub);
                if (PlaceBush(p, -32.95f, z, h, Rnd() * 360f, true, root)) count++;
            }

            // --- Ground floor: three dense boulder rows ---
            foreach (var rowX in new[] { -34.7f, -36.0f, -37.3f })
                for (float z = 15.8f; z <= 28.0f; z += 1.2f)
                {
                    float x = rowX + (Rnd() - .5f) * .5f;
                    float h = 3.2f + Rnd() * 1.8f;
                    float w = 2.6f + Rnd() * .7f;
                    string p = Pick(rng, Boulder1, Boulder2, Boulder3);
                    if (PlaceBoulder(p, x, z, h, w, Rnd() * 360f, false, root)) count++;
                }

            // --- Ground bushes ---
            foreach (var rowX in new[] { -34.2f, -36.6f })
                for (float z = 16f; z <= 28f; z += 1.0f)
                {
                    float h = 1.4f + Rnd() * .8f;
                    string p = Pick(rng, GreenBush, BroadShrub);
                    if (PlaceBush(p, rowX + (Rnd() - .5f) * .5f, z, h, Rnd() * 360f, false, root)) count++;
                }

            // --- Dense 5-row forest wall (tall conifers + broadleaf) ---
            string[] broad = { PlaneTree, SawtoothOak, DawnRedwood };
            for (int row = 0; row < 5; row++)
            {
                float x = -34.2f - row * 1.0f;
                for (float z = 16.5f; z <= 27.5f; z += 1.25f)
                {
                    string p; float h; float roll = Rnd();
                    if (roll < 0.45f) { p = ConiferTall; h = 15f + Rnd() * 5f; }
                    else if (roll < 0.75f) { p = broad[rng.Next(3)]; h = 12f + Rnd() * 5f; }
                    else { p = ConiferMed; h = 11f + Rnd() * 3f; }
                    if (PlaceTree(p, x + (Rnd() - .5f) * .4f, z, h, Rnd() * 360f, root)) count++;
                }
            }

            Physics.SyncTransforms();

            // --- Nav obstacles (keep carving, but the mass is mostly outside walkable) ---
            var nav = new GameObject("Rockfall nav blocker").AddComponent<NavMeshObstacle>();
            nav.transform.SetParent(root, false);
            nav.transform.position = new Vector3(-32.70f, 9.5f, 21.80f);
            nav.shape = NavMeshObstacleShape.Box;
            nav.size = new Vector3(1.7f, 5f, 10.8f);
            nav.carving = true;
            nav.carveOnlyStationary = true;

            var groundNav = new GameObject("Ground rockfall nav blocker").AddComponent<NavMeshObstacle>();
            groundNav.transform.SetParent(root, false);
            groundNav.transform.position = new Vector3(-35.6f, 3f, 22.2f);
            groundNav.shape = NavMeshObstacleShape.Box;
            groundNav.size = new Vector3(4f, 6f, 13f);
            groundNav.carving = true;
            groundNav.carveOnlyStationary = true;

            // --- Occlusion self-check from both floors ---
            var cam2F = new Vector3(-30.8f, 16f, 11.6f);
            var cam1F = new Vector3(-30.5f, 4.5f, 24.5f);
            float occ2 = Occlusion(cam2F);
            float occ1 = Occlusion(cam1F);

            CaptureSet(camera, dir, "after");

            if (follow != null) follow.enabled = followWasEnabled;
            camera.transform.position = camPos;
            camera.transform.rotation = camRot;
            camera.orthographic = false;
            camera.fieldOfView = 55;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene save failed.");
            Debug.Log("WEST END ROCKFALL placed=" + count + " occlusion2F=" + occ2.ToString("F1") + "% occlusion1F=" + occ1.ToString("F1") + "% at " + dir);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static string Pick(System.Random rng, params string[] paths) => paths[rng.Next(paths.Length)];

    static bool PlaceBoulder(string path, float x, float z, float h, float w, float yaw, bool onTerrace, Transform root)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) return false;
        Vector3 foot;
        if (onTerrace) foot = new Vector3(x, 6.93f, z);
        else
        {
            if (!Physics.Raycast(new Vector3(x, 25, z), Vector3.down, out var hit, 30f)) return false;
            if (hit.point.y > 6f || hit.point.y < -2f) return false;
            foot = new Vector3(x, hit.point.y + .05f, z);
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
        go.name = "West end boulder";
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var parts = go.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) { UnityEngine.Object.DestroyImmediate(go); return false; }
        var b = BoundsOf(parts);
        float s = Mathf.Min(h / b.size.y, w / Mathf.Max(b.size.x, b.size.z));
        go.transform.localScale *= s;
        b = BoundsOf(parts);
        go.transform.position += foot - new Vector3(b.center.x, b.min.y, b.center.z);
        if (!go.GetComponentInChildren<Collider>())
        {
            var blk = new GameObject("Rock blocker");
            blk.transform.SetParent(root, false);
            blk.transform.position = b.center;
            var box = blk.AddComponent<BoxCollider>();
            box.size = b.size;
        }
        return true;
    }

    static bool PlaceBush(string path, float x, float z, float h, float yaw, bool onTerrace, Transform root)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) return false;
        Vector3 foot;
        if (onTerrace) foot = new Vector3(x, 6.98f, z);
        else
        {
            if (!Physics.Raycast(new Vector3(x, 25, z), Vector3.down, out var hit, 30f)) return false;
            if (hit.point.y > 6f || hit.point.y < -2f) return false;
            foot = new Vector3(x, hit.point.y + .05f, z);
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
        go.name = "West end bush";
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var parts = go.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) { UnityEngine.Object.DestroyImmediate(go); return false; }
        var b = BoundsOf(parts);
        float s = h / b.size.y;
        go.transform.localScale *= s;
        b = BoundsOf(parts);
        go.transform.position += foot - new Vector3(b.center.x, b.min.y, b.center.z);
        return true;
    }

    static bool PlaceTree(string path, float x, float z, float h, float yaw, Transform root)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) return false;
        if (!Physics.Raycast(new Vector3(x, 25, z), Vector3.down, out var hit, 30f)) return false;
        if (hit.point.y > 6f) return false;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, root);
        go.name = "West end tree";
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var parts = go.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) { UnityEngine.Object.DestroyImmediate(go); return false; }
        var b = BoundsOf(parts);
        float s = h / b.size.y;
        go.transform.localScale *= s;
        b = BoundsOf(parts);
        go.transform.position += new Vector3(x - b.center.x, (hit.point.y + .1f) - b.min.y, z - b.center.z);
        return true;
    }

    static Bounds BoundsOf(Renderer[] parts)
    {
        var b = parts[0].bounds;
        foreach (var p in parts) b.Encapsulate(p.bounds);
        return b;
    }

    static float Occlusion(Vector3 cam)
    {
        int total = 0, blocked = 0;
        for (float tx = -40f; tx <= -34.5f; tx += 1f)
            for (float tz = 15f; tz <= 30f; tz += 1f)
                for (float ty = -1f; ty <= 16f; ty += 3f)
                {
                    var target = new Vector3(tx, ty, tz);
                    var d = Vector3.Distance(cam, target);
                    if (d < .5f) continue;
                    total++;
                    if (Physics.Raycast(cam, (target - cam).normalized, out var hit, d - .15f))
                        blocked++;
                }
        return total == 0 ? 0 : 100f * blocked / total;
    }

    static void CaptureSet(Camera camera, string dir, string prefix)
    {
        var follow = camera.GetComponent<DemoCamera>();
        if (follow != null) follow.enabled = false;
        camera.orthographic = false;
        camera.fieldOfView = 55;

        var shots = new (Vector3 pos, Vector3 look, string name)[]
        {
            (new Vector3(-30.8f, 16f, 11.6f), new Vector3(-30.8f, 8f, 20.6f), "game-west-end"),
            (new Vector3(-28.5f, 12f, 18.5f), new Vector3(-34.5f, 9f, 24f), "along-walkway"),
            (new Vector3(-31.0f, 9.8f, 19.2f), new Vector3(-33.2f, 8.2f, 21.2f), "close-up"),
            (new Vector3(-31.0f, 2.5f, 25.0f), new Vector3(-35.0f, 1.0f, 21.0f), "ground-floor"),
        };
        foreach (var s in shots)
        {
            camera.transform.position = s.pos;
            camera.transform.LookAt(s.look);
            Physics.SyncTransforms();
            Capture(camera, Path.Combine(dir, prefix + "-" + s.name + ".png"), 1280, 900);
        }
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
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
