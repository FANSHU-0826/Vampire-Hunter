using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class FlowerOrientationProbe
{
    const string BaseDir = "Assets/Chapters/Courtyard/ThirdParty/Flowers20261125/fbx/";

    static readonly string[] Names =
    {
        "flowpink_001", "flowpink_002", "flowpink_026",
        "lakegrass_001", "lakegrass_006", "Cylinder_005", "Geranium"
    };

    static float RotFor(string n) => n == "Geranium" ? 0f : 180f;
    static float StemFor(string n) => (n == "flowpink_001" || n == "flowpink_002") ? .35f : 0f;

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/flower-orientation-20261125"));
            Directory.CreateDirectory(dir);

            var sun = new GameObject("Probe sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1f, .97f, .92f);
            sun.transform.rotation = Quaternion.Euler(55, -40, 0);
            var fill = new GameObject("Probe fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = .55f;
            fill.color = new Color(.8f, .85f, 1f);
            fill.transform.rotation = Quaternion.Euler(35, 140, 0);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Probe floor";
            floor.transform.localScale = new Vector3(8, 1, 8);
            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Probe floor" };
            floorMat.SetColor("_BaseColor", new Color(.35f, .35f, .38f));
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;

            var camGo = new GameObject("Probe camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.10f, .13f, .18f);
            cam.fieldOfView = 32;
            cam.transform.position = new Vector3(2.2f, 1.6f, -5.4f);
            cam.transform.LookAt(new Vector3(0, 0.85f, 0));

            float[] angles = { 0f, 90f, 180f, 270f };
            foreach (var name in Names)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(BaseDir + name + ".fbx");
                if (!fbx) { Debug.LogWarning("Missing " + name); continue; }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                go.transform.rotation = Quaternion.Euler(RotFor(name), 0, 0);
                var parts = go.GetComponentsInChildren<Renderer>();
                float stem = StemFor(name);
                if (parts.Length > 0)
                {
                    var b = BoundsOf(parts);
                    float s = 2.0f / Mathf.Max(b.size.x, Mathf.Max(b.size.y, Mathf.Max(b.size.z, 1e-3f)));
                    go.transform.localScale *= s;
                    b = BoundsOf(parts);
                    go.transform.position = new Vector3(0, stem - b.min.y + .01f, 0);
                }
                if (stem > 0)
                {
                    var stalk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    stalk.name = "Added stem";
                    Object.DestroyImmediate(stalk.GetComponent<Collider>());
                    stalk.transform.position = new Vector3(0, stem * .5f, 0);
                    stalk.transform.localScale = new Vector3(.025f, stem * .5f, .025f);
                    var sm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    sm.SetColor("_BaseColor", new Color(.20f, .42f, .12f));
                    stalk.GetComponent<Renderer>().sharedMaterial = sm;
                }
                Physics.SyncTransforms();
                Render(cam, Path.Combine(dir, "result-" + name + ".png"), 1200, 1000);
                Object.DestroyImmediate(go);
            }

            Debug.Log("ORIENTATION PROBE done at " + dir);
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
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
