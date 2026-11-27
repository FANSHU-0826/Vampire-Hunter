using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class IvySceneProbe
{
    const string Scene = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation.unity";
    const string OutDir = "Evidence/ivy-20261111/";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var all = UnityEngine.Object.FindObjectsOfType<Transform>(true)
            .Where(t => t.name == "Low-poly ivy").ToArray();
        var log = new StringBuilder("ivy objects=" + all.Length + "\n");
        foreach (var t in all.Take(4))
        {
            log.AppendLine("object pos=" + t.position + " localScale=" + t.localScale);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                log.AppendLine("  " + r.name + " enabled=" + r.enabled + " bounds=" + r.bounds.size +
                               " mat=" + (r.sharedMaterial ? r.sharedMaterial.name : "null"));
        }
        File.WriteAllText(OutDir + "scene-probe.txt", log.ToString());

        var cam = GameObject.Find("CameraRig")?.GetComponent<Camera>();
        if (cam)
        {
            var follow = cam.GetComponent<DemoCamera>();
            bool followWas = follow ? follow.enabled : false;
            var pos = cam.transform.position; var rot = cam.transform.rotation;
            bool ortho = cam.orthographic; float fov = cam.fieldOfView; float size = cam.orthographicSize;
            if (follow) follow.enabled = false;
            cam.orthographic = false; cam.fieldOfView = 55f;
            cam.transform.position = new Vector3(-10f, 5f, -2f);
            cam.transform.LookAt(new Vector3(-10f, 4f, 22f));
            var rt = new RenderTexture(1600, 1000, 24);
            var tex = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); tex.Apply();
            File.WriteAllBytes(OutDir + "scene-ivy.png", tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            cam.transform.position = pos; cam.transform.rotation = rot;
            cam.orthographic = ortho; cam.fieldOfView = fov; cam.orthographicSize = size;
            if (follow) follow.enabled = followWas;
        }
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
