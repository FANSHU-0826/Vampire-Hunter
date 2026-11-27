using System.IO;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine;

// Renders the chapel asset from four yaw angles so its traceried façade can be aimed at the plaza.
public static class ChapelYawProbe
{
    public static void Run()
    {
        const string path = "Assets/Chapters/Courtyard/ThirdParty/CourtyardAssets/collapsed-gothic-chapel-ruin/LOD0.fbx";
        const string outDir = "Evidence/courtyard-rebuild-20261110";
        Directory.CreateDirectory(outDir);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!model) { Debug.LogError("missing " + path); EditorApplication.Exit(1); return; }
        var go = (GameObject)Object.Instantiate(model);
        var renderers = go.GetComponentsInChildren<Renderer>();
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float radius = bounds.extents.magnitude;

        var camObj = new GameObject("probe camera");
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.12f, .13f, .15f);
        cam.fieldOfView = 36f;
        cam.nearClipPlane = radius * .01f;
        cam.farClipPlane = radius * 30f;
        var key = new GameObject("key").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 1.6f;
        key.transform.rotation = Quaternion.Euler(35, -40, 0);
        var fill = new GameObject("fill").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = .7f;
        fill.transform.rotation = Quaternion.Euler(10, 150, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.55f, .57f, .62f);

        var rt = new RenderTexture(900, 700, 24);
        var tex = new Texture2D(900, 700, TextureFormat.RGB24, false);
        foreach (int yaw in new[] { 0, 90, 180, 270 })
        {
            // Camera sits south of the model; the model is turned to show each face.
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            cam.transform.position = bounds.center + new Vector3(0, .35f, -1).normalized * radius * 3.4f;
            cam.transform.LookAt(bounds.center);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, "chapel-yaw-" + yaw + ".png"), tex.EncodeToPNG());
        }
        cam.targetTexture = null;
        RenderTexture.active = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(camObj);
        Object.DestroyImmediate(key.gameObject);
        Object.DestroyImmediate(fill.gameObject);
        Object.DestroyImmediate(go);
        File.WriteAllText(Path.Combine(outDir, "chapel-yaw.txt"), "camera at south (-z), model rotated by yaw\n");
        EditorApplication.Exit(0);
    }
}
