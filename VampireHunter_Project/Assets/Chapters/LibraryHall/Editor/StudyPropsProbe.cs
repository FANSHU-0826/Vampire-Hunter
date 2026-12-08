using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class StudyPropsProbe
{
    const string Scene = "Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity";
    const string Marker = "Vampire.Library.StudyProps";
    const string OutDir = "Evidence/library-study-props-20261207";
    static double deadline;
    static int passes;
    static int failures;

    public static void Run()
    {
        Directory.CreateDirectory(Path.GetFullPath(OutDir));
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(Marker, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Arm()
    {
        if (!SessionState.GetBool(Marker, false)) return;
        deadline = EditorApplication.timeSinceStartup + 120;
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
        chapter.StartCoroutine(Check(chapter));
    }

    static void Finish(int code)
    {
        SessionState.EraseBool(Marker);
        Debug.Log($"STUDY RESULT passes={passes} failures={failures} exit={code}");
        EditorApplication.Exit(code);
    }

    static void Verify(bool pass, string description)
    {
        if (pass) passes++;
        else failures++;
        Debug.Log("STUDY " + (pass ? "PASS " : "FAIL ") + description);
    }

    static IEnumerator Check(CourtyardChapter chapter)
    {
        yield return new WaitForSeconds(.8f);
        var hall = chapter.libraryConnection.continuousHall;
        var root = hall.Find("Formal shelf maze/Study props");
        Verify(root != null, "Study props root exists");
        if (!root)
        {
            Finish(1);
            yield break;
        }

        var expected = new Dictionary<string, Vector3>
        {
            { "HourGlass", new Vector3(21.0f, .955f, 4.35f) },
            { "CandleHolder", new Vector3(6.0f, 1.0f, 3.4f) },
            { "Scale", new Vector3(5.0f, 1.0f, 3.1f) },
            { "LockedBook", new Vector3(5.0f, 1.0f, 3.7f) },
            { "Globe", new Vector3(21.9f, .955f, 4.7f) },
            { "CandleStand", new Vector3(20.2f, .955f, 4.7f) }
        };
        foreach (var pair in expected)
        {
            var child = root.Find(pair.Key);
            Verify(child != null, pair.Key + " exists");
            if (!child) continue;
            var renderer = child.GetComponentInChildren<Renderer>();
            var local = hall.InverseTransformPoint(child.position);
            Verify(Vector3.Distance(local, pair.Value) < .03f,
                pair.Key + " position=" + local.ToString("F2"));
            Verify(renderer && renderer.enabled, pair.Key + " renderer enabled");
            if (renderer)
            {
                var bounds = renderer.bounds;
                float bottom = hall.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z)).y;
                Verify(Mathf.Abs(bottom - pair.Value.y) < .02f,
                    pair.Key + " rests on surface bottom=" + bottom.ToString("F3"));
            }
            Verify(child.GetComponentsInChildren<Collider>().Length == 0, pair.Key + " has no collider");
            var origin = child.position + Vector3.up * 2f;
            bool hit = Physics.Raycast(origin, Vector3.down, out var surface, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var surfaceLocal = hit ? hall.InverseTransformPoint(surface.point) : Vector3.zero;
            Verify(hit && Mathf.Abs(surfaceLocal.y - pair.Value.y) < .04f,
                pair.Key + " has table surface below y=" + surfaceLocal.y.ToString("F3") +
                " hit=" + (hit ? surface.collider.name : "none"));
        }
        var map = GameObject.Find("B_LayoutMap");
        Verify(map != null, "layout map anchor still present");
        var mapLocal = map ? hall.InverseTransformPoint(map.transform.position) : Vector3.zero;
        Verify(Mathf.Abs(mapLocal.x - 21f) < .1f && Mathf.Abs(mapLocal.z - 4.7f) < .1f,
            "layout map anchor untouched");
        Finish(failures == 0 ? 0 : 1);
    }

    public static void Capture()
    {
        Directory.CreateDirectory(Path.GetFullPath(OutDir));
        EditorSceneManager.OpenScene(Scene);
        var connection = Object.FindObjectsOfType<CourtyardLibraryConnection>()
            .Single(item => item.continuousHall);
        var hall = connection.continuousHall;
        var cameras = Object.FindObjectsOfType<Camera>().Where(item => item.enabled).ToArray();
        var fillObject = new GameObject("Temporary study prop fill");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .82f, .66f);
        fill.intensity = 1.2f;
        fill.shadows = LightShadows.Soft;
        fillObject.transform.rotation = Quaternion.Euler(52f, 28f, 0f);
        var cameraObject = new GameObject("Temporary study prop camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1500, 950, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 65f;
            camera.targetTexture = target;
            Shoot("01-map-desk.png", new Vector3(23.2f, 2.5f, .9f), new Vector3(21f, .95f, 4.7f));
            Shoot("02-stone-credenza.png", new Vector3(5.5f, 5.5f, 3.4f), new Vector3(5.5f, 1.0f, 3.4f));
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
            Debug.Log("STUDY CAPTURE " + output);
        }
    }
}
