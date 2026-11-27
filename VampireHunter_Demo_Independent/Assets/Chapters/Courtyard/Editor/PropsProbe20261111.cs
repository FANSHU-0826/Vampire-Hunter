using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class PropsProbe20261111
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/";
    const string OutDir = "Evidence/props-20261111/";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var log = new System.Text.StringBuilder();
        foreach (string name in new[] { "Crate", "Well", "Cart", "Fence", "Bench_2", "Bags", "Cauldron", "Package_1" })
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + name + ".fbx");
            if (!model) { log.AppendLine("MISSING " + name); continue; }
            var go = UnityEngine.Object.Instantiate(model);
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            log.AppendLine(name + " bounds=" + b.size + " center=" + b.center + " renderers=" + rs.Length +
                           " mats=" + string.Join(",", rs.SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct()));

            var camObj = new GameObject("probe camera");
            var cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.13f, .14f, .16f);
            cam.fieldOfView = 35f;
            float radius = b.extents.magnitude;
            cam.nearClipPlane = .05f; cam.farClipPlane = radius * 40f;
            cam.transform.position = b.center + new Vector3(1f, .7f, -1f).normalized * radius * 3.2f;
            cam.transform.LookAt(b.center);
            var key = new GameObject("key").AddComponent<Light>();
            key.type = LightType.Directional; key.intensity = 2.2f;
            key.transform.rotation = Quaternion.Euler(35, -40, 0);
            var fill = new GameObject("fill").AddComponent<Light>();
            fill.type = LightType.Directional; fill.intensity = .8f;
            fill.transform.rotation = Quaternion.Euler(10, 150, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.45f, .46f, .5f);

            var rt = new RenderTexture(700, 500, 24);
            var tex = new Texture2D(700, 500, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 700, 500), 0, 0); tex.Apply();
            File.WriteAllBytes(OutDir + "preview-" + name + ".png", tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(camObj);
            UnityEngine.Object.DestroyImmediate(key.gameObject);
            UnityEngine.Object.DestroyImmediate(fill.gameObject);
            UnityEngine.Object.DestroyImmediate(go);
        }
        File.WriteAllText(OutDir + "probe.txt", log.ToString());
        AssetDatabase.SaveAssets();
        EditorApplication.Exit(0);
    }
}
