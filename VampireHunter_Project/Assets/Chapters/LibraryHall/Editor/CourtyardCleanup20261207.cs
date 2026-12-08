using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Removes the leftover library-front piers and the placeholder cube lanterns
// from the formal courtyard, replacing the latter with the imported CandleStand.
public static class CourtyardCleanup20261207
{
    const string Scene = "Assets/Demo/LibraryConnection/Courtyard_LibraryHall.unity";
    const string CandleStand = "Assets/Chapters/LibraryHall/ThirdParty/StudyProps20261207/Prefabs/CandleStand.prefab";
    const string Evidence = "Evidence/courtyard-cleanup-20261207";

    public static void Verify()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        int piers = 0, oldLanterns = 0, candelabra = 0, astraria = 0, columns = 0;
        foreach (var item in Object.FindObjectsOfType<Transform>(true))
        {
            if (!item.gameObject.activeInHierarchy) continue;
            if (item.name.StartsWith("Right attached pier", StringComparison.Ordinal) ||
                item.name.StartsWith("Left attached pier", StringComparison.Ordinal)) piers++;
            if (item.name == "Reference path lantern") oldLanterns++;
            if (item.name == "CandleStand path light") candelabra++;
            if (item.name.IndexOf("astrarium", StringComparison.OrdinalIgnoreCase) >= 0) astraria++;
            if (item.name.StartsWith("GothiColumn", StringComparison.Ordinal)) columns++;
        }
        var facade = GameObject.Find("East-bank library vestibule");
        var report = $"COURTYARD VERIFY activePiers={piers} oldLanterns={oldLanterns} " +
            $"candelabra={candelabra} astraria={astraria} columns={columns} facade={(facade ? facade.activeInHierarchy : false)} " +
            $"scene={scene.path}";
        File.WriteAllText(Evidence + "/verify.txt", report + "\n");
        Debug.Log(report);
        if (piers != 0 || oldLanterns != 0 || candelabra == 0 || astraria != 0 || columns != 0 || !facade)
            throw new InvalidOperationException(report);
    }

    public static void CaptureLamp()
    {
        EditorSceneManager.OpenScene(Scene);
        var cameras = Object.FindObjectsOfType<Camera>().Where(c => c.enabled).ToArray();
        var cameraObject = new GameObject("Temporary lamp camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1200, 800, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        try
        {
            foreach (var item in cameras) item.enabled = false;
            camera.fieldOfView = 55f;
            camera.transform.position = new Vector3(7f, 1.8f, -4f);
            camera.transform.LookAt(new Vector3(10f, 1.4f, -8f));
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.GetFullPath(Evidence + "/candle-stand-closeup.png"), pixels.EncodeToPNG());
            Debug.Log("COURTYARD LAMP CAPTURE");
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

    [MenuItem("Vampire Demo/Clean courtyard leftovers")]
    public static void Run()
    {
        Directory.CreateDirectory(Evidence);
        var scene = EditorSceneManager.OpenScene(Scene);
        int piers = 0, lanterns = 0, astraria = 0;

        var vestibule = GameObject.Find("East-bank library vestibule");
        if (vestibule)
        {
            foreach (var child in vestibule.GetComponentsInChildren<Transform>(true))
            {
                if (!child.gameObject.activeSelf) continue;
                if (child.name.StartsWith("Right attached pier", StringComparison.Ordinal) ||
                    child.name.StartsWith("Left attached pier", StringComparison.Ordinal))
                {
                    child.gameObject.SetActive(false);
                    piers++;
                }
            }
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CandleStand);
        if (!prefab) throw new InvalidOperationException("Missing CandleStand prefab at " + CandleStand);
        var lanternsToReplace = Object.FindObjectsOfType<Transform>(true)
            .Where(item => item.gameObject.activeInHierarchy && item.name == "Reference path lantern")
            .ToArray();
        foreach (var lantern in lanternsToReplace)
        {
            var parent = lantern.parent;
            var position = lantern.position;
            var rotation = lantern.rotation;
            var replacement = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            replacement.name = "CandleStand path light";
            replacement.transform.position = position;
            replacement.transform.rotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
            var lightObject = new GameObject("Candle light");
            lightObject.transform.SetParent(replacement.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .62f, .30f);
            light.intensity = 5f;
            light.range = 8f;
            light.shadows = LightShadows.None;
            Object.DestroyImmediate(lantern.gameObject);
            lanterns++;
        }

        int grounded = 0;
        foreach (var item in Object.FindObjectsOfType<Transform>(true))
        {
            if (!item.gameObject.activeInHierarchy || item.name != "CandleStand path light") continue;
            var position = item.position;
            if (Physics.Raycast(new Vector3(position.x, position.y + 3f, position.z), Vector3.down,
                    out var ground, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                item.position = new Vector3(position.x, ground.point.y + .005f, position.z);
                grounded++;
            }
        }

        int columns = 0;
        foreach (var item in Object.FindObjectsOfType<Transform>(true))
        {
            if (!item.gameObject.activeInHierarchy) continue;
            if (item.name.IndexOf("astrarium", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                item.gameObject.SetActive(false);
                astraria++;
            }
            if (item.name.StartsWith("GothiColumn", StringComparison.Ordinal))
            {
                item.gameObject.SetActive(false);
                columns++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save courtyard cleanup.");
        AssetDatabase.SaveAssets();
        var report = $"COURTYARD CLEANUP piers={piers} lanterns={lanterns} grounded={grounded} astraria={astraria} columns={columns} scene={Scene}";
        File.WriteAllText(Evidence + "/cleanup.txt", report + "\n");
        Debug.Log(report);
    }
}
