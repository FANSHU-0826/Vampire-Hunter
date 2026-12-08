using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CourtyardOverview
{
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity");
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/courtyard-overview-20261125"));
            Directory.CreateDirectory(dir);

            var camera = GameObject.Find("CameraRig").GetComponent<Camera>();
            var follow = camera.GetComponent<DemoCamera>();
            bool followWasEnabled = follow != null && follow.enabled;
            var camPos = camera.transform.position;
            var camRot = camera.transform.rotation;
            bool camOrtho = camera.orthographic;
            float camFov = camera.fieldOfView;

            if (follow != null) follow.enabled = false;

            // Top-down orthographic plan of the whole courtyard.
            bool fogWasOn = RenderSettings.fog;
            RenderSettings.fog = false;
            camera.orthographic = true;
            camera.orthographicSize = 46f;
            camera.transform.position = new Vector3(-3f, 120f, 14f);
            camera.transform.rotation = Quaternion.Euler(90, 0, 0);
            Physics.SyncTransforms();
            Capture(camera, Path.Combine(dir, "plan.png"), 2000, 2000);
            RenderSettings.fog = fogWasOn;

            // High three-quarter overviews.
            camera.orthographic = false;
            camera.fieldOfView = 55;
            var shots = new (Vector3 pos, Vector3 look, string name)[]
            {
                (new Vector3(-52f, 70f, -46f), new Vector3(-6f, 2f, 18f), "overview-southwest"),
                (new Vector3(52f, 60f, -40f), new Vector3(-6f, 2f, 18f), "overview-southeast"),
                (new Vector3(-6f, 55f, 72f), new Vector3(-6f, 2f, 14f), "overview-north"),
            };
            foreach (var s in shots)
            {
                camera.transform.position = s.pos;
                camera.transform.LookAt(s.look);
                Physics.SyncTransforms();
                Capture(camera, Path.Combine(dir, s.name + ".png"), 1800, 1200);
            }

            if (follow != null) follow.enabled = followWasEnabled;
            camera.transform.position = camPos;
            camera.transform.rotation = camRot;
            camera.orthographic = camOrtho;
            camera.fieldOfView = camFov;

            Debug.Log("OVERVIEW done at " + dir);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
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
