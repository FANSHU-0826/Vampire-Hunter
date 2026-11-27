using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FlowerPrefabRotationProbe
{
    const string PrefabDir = "Assets/Chapters/Courtyard/ThirdParty/Flowers20261125/prefabs/";

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/flower-orientation-20261125"));
            Directory.CreateDirectory(dir);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(55, -40, 0);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = new Vector3(10, 1, 10);
            var fm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            fm.SetColor("_BaseColor", new Color(.34f, .34f, .36f));
            floor.GetComponent<Renderer>().sharedMaterial = fm;

            var camGo = new GameObject("Cam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.1f, .13f, .18f);
            cam.fieldOfView = 42;
            cam.transform.position = new Vector3(4.2f, 3.1f, -6.8f);
            cam.transform.LookAt(new Vector3(0, 0.7f, 0));

            string[] names = { "Geranium", "Pink_flower_A", "Pink_flower_patch", "Lake_grass_A" };
            foreach (var name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + name + ".prefab");
                if (!prefab) { Debug.LogWarning("Missing " + name); continue; }
                var row = new List<GameObject>();
                for (int mode = 0; mode < 2; mode++)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    var baseRot = go.transform.rotation;
                    go.transform.rotation = mode == 0
                        ? Quaternion.Euler(0, 40, 0)                    // current scene behaviour: overwrite
                        : Quaternion.Euler(0, 40, 0) * baseRot;         // preserve prefab rotation
                    var parts = go.GetComponentsInChildren<Renderer>();
                    var b = BoundsOf(parts);
                    float s = 1.5f / Mathf.Max(b.size.y, 1e-3f);
                    go.transform.localScale *= s;
                    b = BoundsOf(parts);
                    go.transform.position = new Vector3((mode - .5f) * 2.6f, -b.min.y + .01f, 0);
                    row.Add(go);
                }
                Physics.SyncTransforms();
                Render(cam, Path.Combine(dir, "prefabrot-" + name + ".png"), 1400, 700);
                foreach (var go in row) UnityEngine.Object.DestroyImmediate(go);
            }
            Debug.Log("PREFAB ROT PROBE done");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static Bounds BoundsOf(Renderer[] parts)
    {
        var b = parts[0].bounds;
        foreach (var p in parts) b.Encapsulate(p.bounds);
        return b;
    }

    static void Render(Camera camera, string file, int width, int height)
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
