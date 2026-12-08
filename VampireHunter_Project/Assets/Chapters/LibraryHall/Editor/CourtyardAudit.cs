using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class CourtyardAudit
{
    const string Scene = "Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity";
    const string Evidence = "Evidence/courtyard-sky-audit-20261207";

    [MenuItem("Vampire Demo/Audit courtyard sky objects")]
    public static void Inspect()
    {
        Directory.CreateDirectory(Evidence);
        var scene = EditorSceneManager.OpenScene(Scene);
        var report = new System.Text.StringBuilder();
        report.AppendLine("Scene " + scene.path + " | Unity " + Application.unityVersion);
        foreach (var rootName in new[] { "Courtyard", "LibraryHall", "Cathedral passage" })
        {
            var root = GameObject.Find(rootName);
            if (!root) continue;
            var renderers = root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
            var bounds = BoundsOf(renderers);
            report.AppendLine($"ROOT {rootName} active={root.activeInHierarchy} renderers={renderers.Length} " +
                $"center={bounds.center} size={bounds.size}");
            foreach (var renderer in renderers)
                if (renderer.bounds.center.y > 8f || renderer.bounds.size.y > 12f)
                    report.AppendLine($"SKY root={rootName} name={renderer.name} " +
                        $"center={renderer.bounds.center} size={renderer.bounds.size} " +
                        $"chain={Chain(renderer.transform)}");
        }
        var all = Object.FindObjectsOfType<Renderer>().Where(r => r.enabled).ToArray();
        foreach (var renderer in all)
        {
            var name = renderer.name.ToLowerInvariant();
            var chain = Chain(renderer.transform);
            if (name.Contains("astrarium") || name.Contains("armillary") || name.Contains("instrument"))
                report.AppendLine($"ASTRARIUM name={renderer.name} center={renderer.bounds.center} " +
                    $"size={renderer.bounds.size} chain={chain}");
            if ((name.Contains("pier") || name.Contains("column") || name.Contains("pillar")) &&
                renderer.bounds.size.y > 5f)
                report.AppendLine($"COLUMN name={renderer.name} center={renderer.bounds.center} " +
                    $"size={renderer.bounds.size} chain={chain}");
            if (name.Contains("torch") || name.Contains("brazier") || name.Contains("lantern") ||
                name.Contains("candle"))
                report.AppendLine($"LIGHT name={renderer.name} center={renderer.bounds.center} " +
                    $"size={renderer.bounds.size} chain={chain}");
        }
        File.WriteAllText(Evidence + "/audit.txt", report.ToString());
        Debug.Log("COURTYARD AUDIT\n" + report);
    }

    static Bounds BoundsOf(IEnumerable<Renderer> renderers)
    {
        var first = true;
        var bounds = new Bounds();
        foreach (var renderer in renderers)
        {
            if (first) { bounds = renderer.bounds; first = false; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return bounds;
    }

    static string Chain(Transform transform)
    {
        var names = new List<string>();
        for (var cursor = transform; cursor; cursor = cursor.parent)
        {
            names.Add(cursor.name);
            if (names.Count >= 6) break;
        }
        return string.Join(" < ", names);
    }

    [MenuItem("Vampire Demo/Identify courtyard screen objects")]
    public static void Identify()
    {
        Directory.CreateDirectory(Evidence);
        EditorSceneManager.OpenScene(Scene);
        var cameras = Object.FindObjectsOfType<Camera>().Where(c => c.enabled).ToArray();
        var cameraObject = new GameObject("Temporary identify camera");
        var camera = cameraObject.AddComponent<Camera>();
        var report = new System.Text.StringBuilder();
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 70f;
            camera.aspect = 1500f / 950f;
            camera.transform.position = new Vector3(10f, 2.5f, 5f);
            camera.transform.LookAt(new Vector3(36f, 9f, -18f));
            foreach (var renderer in Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy))
            {
                var bounds = renderer.bounds;
                var center = camera.WorldToScreenPoint(bounds.center);
                if (center.z <= 0) continue;
                var corners = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    var point = new Vector3(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    corners[i] = camera.WorldToScreenPoint(point);
                }
                if (corners.Any(p => p.z <= .01f)) continue;
                float minX = corners.Min(p => p.x), maxX = corners.Max(p => p.x);
                float minY = corners.Min(p => p.y), maxY = corners.Max(p => p.y);
                float height = maxY - minY, width = maxX - minX;
                if (height > 1200f || width > 1200f) continue;
                // Image pixels are top-left; WorldToScreenPoint is bottom-left.
                const float imageHeight = 950f;
                float rightX = 1350f, rightY = imageHeight - 550f;
                float frontX = 650f, frontY = imageHeight - 780f;
                bool rightColumn = minX <= rightX && rightX <= maxX && minY <= rightY && rightY <= maxY;
                bool foreground = minX <= frontX && frontX <= maxX && minY <= frontY && frontY <= maxY;
                bool rightRegion = center.x > 1050f && center.x < 1500f && center.y > 80f &&
                    center.y < 900f && height > 40f;
                if ((rightColumn || foreground || rightRegion) && height > 8)
                    report.AppendLine($"HIT screen=({(minX + maxX) * .5f:F0},{(minY + maxY) * .5f:F0}) " +
                        $"height={height:F0} name={renderer.name} world={bounds.center} size={bounds.size} " +
                        $"chain={Chain(renderer.transform)}");
            }
        }
        finally
        {
            foreach (var item in cameras) item.enabled = true;
            Object.DestroyImmediate(cameraObject);
        }
        File.WriteAllText(Evidence + "/identify.txt", report.ToString());
        Debug.Log("COURTYARD IDENTIFY\n" + report);
    }

    public static void IdentifySky()
    {
        Directory.CreateDirectory(Evidence);
        EditorSceneManager.OpenScene(Scene);
        var cameras = Object.FindObjectsOfType<Camera>().Where(c => c.enabled).ToArray();
        var cameraObject = new GameObject("Temporary sky identify camera");
        var camera = cameraObject.AddComponent<Camera>();
        var report = new System.Text.StringBuilder();
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 70f;
            camera.aspect = 1500f / 950f;
            camera.transform.position = new Vector3(10f, 2.5f, 5f);
            camera.transform.LookAt(new Vector3(65f, 15f, -25f));
            const float imageHeight = 950f;
            float targetX = 330f, targetY = imageHeight - 85f;
            foreach (var renderer in Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy))
            {
                var bounds = renderer.bounds;
                var corners = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    var point = new Vector3(
                        (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                    corners[i] = camera.WorldToScreenPoint(point);
                }
                if (corners.Any(p => p.z <= .01f)) continue;
                float minX = corners.Min(p => p.x), maxX = corners.Max(p => p.x);
                float minY = corners.Min(p => p.y), maxY = corners.Max(p => p.y);
                float height = maxY - minY, width = maxX - minX;
                if (height > 2000f || width > 2000f) continue;
                if (minX <= targetX && targetX <= maxX && minY <= targetY && targetY <= maxY)
                    report.AppendLine($"SKYHIT screen=({(minX + maxX) * .5f:F0},{(minY + maxY) * .5f:F0}) " +
                        $"height={height:F0} name={renderer.name} world={bounds.center} size={bounds.size} " +
                        $"chain={Chain(renderer.transform)}");
            }
        }
        finally
        {
            foreach (var item in cameras) item.enabled = true;
            Object.DestroyImmediate(cameraObject);
        }
        File.WriteAllText(Evidence + "/identify-sky.txt", report.ToString());
        Debug.Log("COURTYARD SKY IDENTIFY\n" + report);
    }

    public static void CaptureViews()
    {
        Directory.CreateDirectory(Evidence);
        EditorSceneManager.OpenScene(Scene);
        var cameras = Object.FindObjectsOfType<Camera>().Where(c => c.enabled).ToArray();
        var fillObject = new GameObject("Temporary courtyard view fill");
        var fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .82f, .7f);
        fill.intensity = 1.1f;
        fill.shadows = LightShadows.Soft;
        fillObject.transform.rotation = Quaternion.Euler(48f, 30f, 0f);
        var cameraObject = new GameObject("Temporary courtyard view camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1500, 950, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 70f;
            camera.targetTexture = target;
            Shoot("view-east-columns.png", new Vector3(10f, 2.5f, 5f), new Vector3(36f, 9f, -18f));
            Shoot("view-sky-instruments.png", new Vector3(10f, 2.5f, 5f), new Vector3(65f, 15f, -25f));
            Shoot("view-library-front.png", new Vector3(15f, 2.5f, -5f), new Vector3(40f, 3f, -15f));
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
            camera.transform.position = from;
            camera.transform.LookAt(at);
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            var output = Path.GetFullPath(Evidence + "/" + name);
            File.WriteAllBytes(output, pixels.EncodeToPNG());
            Debug.Log("COURTYARD VIEW " + output);
        }
    }

    public static void Capture()
    {
        Directory.CreateDirectory(Evidence);
        EditorSceneManager.OpenScene(Scene);
        var root = GameObject.Find("Courtyard");
        var renderers = root ? root.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray()
            : Object.FindObjectsOfType<Renderer>().Where(r => r.enabled).ToArray();
        var bounds = BoundsOf(renderers);
        var cameras = Object.FindObjectsOfType<Camera>().Where(c => c.enabled).ToArray();
        var cameraObject = new GameObject("Temporary courtyard audit camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1600, 1000, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 72f;
            camera.transform.position = bounds.center + new Vector3(0f, bounds.size.y * .35f, -bounds.size.z * .75f);
            camera.transform.LookAt(bounds.center + Vector3.up * bounds.size.y * .45f);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            var output = Path.GetFullPath(Evidence + "/courtyard-sky.png");
            File.WriteAllBytes(output, pixels.EncodeToPNG());
            Debug.Log("COURTYARD CAPTURE " + output);
        }
        finally
        {
            foreach (var item in cameras) item.enabled = true;
            RenderTexture.active = previous;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(cameraObject);
        }
    }
}
