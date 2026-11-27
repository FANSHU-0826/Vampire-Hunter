using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Duplicates the current courtyard scene and transplants the prologue's whole lighting and
// volumetric-fog rig (Lighting root + post volume + atmosphere volume + RenderSettings).
public static class CourtyardPrologueLighting
{
    const string Src = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation.unity";
    const string Dst = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string Prologue = "Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity";
    const string OutDir = "Evidence/courtyard-prologue-lighting-20261111/";

    [MenuItem("Vampire Demo/Duplicate Courtyard With Prologue Lighting")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var log = new List<string>();
        AssetDatabase.DeleteAsset(Dst);
        if (!AssetDatabase.CopyAsset(Src, Dst)) { Fail("CopyAsset failed"); return; }
        AssetDatabase.Refresh();

        var dstScene = EditorSceneManager.OpenScene(Dst, OpenSceneMode.Single);
        log.Add("duplicate " + Dst);

        // Remove the courtyard's own lighting rig and global volumes; local torch point lights
        // live under Environment and are kept.
        foreach (var v in UnityEngine.Object.FindObjectsOfType<Volume>(true)) UnityEngine.Object.DestroyImmediate(v.gameObject);
        var oldLighting = GameObject.Find("Lighting");
        if (oldLighting) UnityEngine.Object.DestroyImmediate(oldLighting);
        log.Add("removed courtyard Lighting/Volumes");

        var proScene = EditorSceneManager.OpenScene(Prologue, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(proScene);
        log.Add("prologue opened additive");

        // Capture RenderSettings while the prologue is active.
        var skybox = RenderSettings.skybox;
        var ambientMode = RenderSettings.ambientMode;
        var ambientIntensity = RenderSettings.ambientIntensity;
        var ambientSky = RenderSettings.ambientSkyColor;
        var ambientEquator = RenderSettings.ambientEquatorColor;
        var ambientGround = RenderSettings.ambientGroundColor;
        var fog = RenderSettings.fog;
        var fogMode = RenderSettings.fogMode;
        var fogColor = RenderSettings.fogColor;
        var fogDensity = RenderSettings.fogDensity;
        var reflection = RenderSettings.reflectionIntensity;

        var wanted = new[] { "Lighting", "Post processing", "Settlement atmosphere" };
        var roots = proScene.GetRootGameObjects().Where(r => wanted.Contains(r.name)).ToArray();
        log.Add("prologue roots found: " + string.Join(", ", roots.Select(r => r.name)));

        SceneManager.SetActiveScene(dstScene);
        var copied = new List<GameObject>();
        foreach (var root in roots)
        {
            var copy = UnityEngine.Object.Instantiate(root, root.transform.position, root.transform.rotation);
            copy.name = root.name == "Lighting" ? "Prologue Lighting" : root.name;
            SceneManager.MoveGameObjectToScene(copy, dstScene);
            copied.Add(copy);
            log.Add("copied " + root.name + " -> " + copy.name +
                    " lights=" + copy.GetComponentsInChildren<Light>(true).Length +
                    " volumes=" + copy.GetComponentsInChildren<Volume>(true).Length);
        }

        AdaptLanterns(copied.First(c => c.name == "Prologue Lighting"), log);
        AdaptAtmosphere(copied, log);

        RenderSettings.skybox = skybox;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientIntensity = ambientIntensity;
        RenderSettings.ambientSkyColor = new Color(.16f, .2f, .28f);
        RenderSettings.ambientEquatorColor = new Color(.1f, .1f, .12f);
        RenderSettings.ambientGroundColor = new Color(.035f, .04f, .045f);
        RenderSettings.fog = fog;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        RenderSettings.reflectionIntensity = reflection;

        var moon = copied.SelectMany(c => c.GetComponentsInChildren<Light>(true))
                         .FirstOrDefault(l => l.type == LightType.Directional && l.name.Contains("Moonlight"));
        if (moon) moon.intensity = 1.6f;
        var rim = copied.SelectMany(c => c.GetComponentsInChildren<Light>(true))
                        .FirstOrDefault(l => l.type == LightType.Directional && l.name.Contains("Moon rim fill"));
        if (rim) rim.intensity = .55f;
        RenderSettings.sun = moon;
        log.Add("RenderSettings copied/adapted; sun=" + (moon ? moon.name : "null"));

        EditorSceneManager.CloseScene(proScene, true);
        EditorSceneManager.SaveScene(dstScene, Dst);
        AssetDatabase.SaveAssets();

        Capture(dstScene, OutDir + "prologue-lighting.png");
        File.WriteAllText(OutDir + "duplicate-report.txt", string.Join("\n", log) + "\n");
        Debug.Log(string.Join("\n", log));
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void AdaptLanterns(GameObject root, List<string> log)
    {
        var all = root.GetComponentsInChildren<Light>(true);
        var directions = all.Where(l => l.type == LightType.Directional).ToList();
        var lanterns = all.Where(l => l.type != LightType.Directional).ToList();
        var positions = new[]
        {
            new Vector3(-34f, 3.8f, -3f),  new Vector3(-26f, 3.4f, 6f),
            new Vector3(-15f, 3.4f, 7f),   new Vector3(2.5f, 4.6f, 16f),
            new Vector3(28f, 3.8f, 2f),    new Vector3(33f, 3.8f, 9f),
            new Vector3(8.5f, 8.6f, 27f),  new Vector3(15f, 8.6f, 27f),
            new Vector3(20f, 3.8f, -9f),   new Vector3(-21f, 10.2f, 25f),
            new Vector3(-12f, 10.2f, 25f), new Vector3(36f, 3.2f, -12f),
            new Vector3(-2f, 8.2f, 25f),   new Vector3(-34f, 4.5f, -8f)
        };
        for (int i = 0; i < lanterns.Count; i++)
        {
            var src = lanterns[i];
            var go = new GameObject("Courtyard lantern " + src.name);
            go.transform.SetParent(root.transform, true);
            go.transform.position = positions[Mathf.Min(i, positions.Length - 1)];
            var l = go.AddComponent<Light>();
            l.type = src.type; l.color = src.color; l.intensity = src.intensity; l.range = src.range;
            l.spotAngle = src.spotAngle; l.innerSpotAngle = src.innerSpotAngle;
            l.shadows = src.shadows; l.shadowStrength = src.shadowStrength; l.renderMode = src.renderMode;
        }
        foreach (var src in lanterns.Select(l => l.gameObject).Distinct().ToArray())
            UnityEngine.Object.DestroyImmediate(src);
        foreach (var d in directions) d.intensity *= 1.8f;
        log.Add("repositioned " + lanterns.Count + " prologue lanterns to courtyard key points");
    }

    static void AdaptAtmosphere(List<GameObject> copied, List<string> log)
    {
        const string AtmoSrc = "Assets/Demo/SettlementAtmosphere/Profile.asset";
        const string AtmoDst = "Assets/Chapters/Courtyard/RedesignV1/CourtyardPrologueAtmosphere.asset";
        AssetDatabase.DeleteAsset(AtmoDst);
        if (!AssetDatabase.CopyAsset(AtmoSrc, AtmoDst)) { log.Add("FAIL clone atmosphere profile"); return; }
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(AtmoDst);
        var fog = profile ? profile.components.OfType<VolumetricFogVolumeComponent>().FirstOrDefault() : null;
        if (fog != null)
        {
            fog.density.Override(.25f);
            fog.attenuationDistance.Override(20f);
            fog.distance.Override(160f);
            fog.baseHeight.Override(-4f);
            fog.maximumHeight.Override(45f);
            fog.enableMainLightContribution.Override(true);
            fog.scattering.Override(.35f);
            EditorUtility.SetDirty(profile);
        }
        var atmo = copied.First(c => c.name == "Settlement atmosphere").GetComponent<Volume>();
        if (atmo) atmo.sharedProfile = profile;
        log.Add("atmosphere profile cloned/adapted: density=.25, mainLight=on");
    }

    static void Fail(string msg)
    {
        Debug.LogError(msg);
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }

    static void Capture(Scene scene, string file)
    {
        var cam = GameObject.Find("CameraRig")?.GetComponent<Camera>();
        if (!cam) return;
        var follow = cam.GetComponent<DemoCamera>();
        bool followWas = follow ? follow.enabled : false;
        var pos = cam.transform.position; var rot = cam.transform.rotation;
        bool ortho = cam.orthographic; float fov = cam.fieldOfView; float size = cam.orthographicSize;
        if (follow) follow.enabled = false;
        cam.orthographic = false; cam.fieldOfView = 55f;
        cam.transform.position = new Vector3(-6f, 22f, -32f);
        cam.transform.LookAt(new Vector3(2f, 2f, 6f));
        var rt = new RenderTexture(1800, 1000, 24);
        var tex = new Texture2D(1800, 1000, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 1800, 1000), 0, 0); tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        cam.transform.position = pos; cam.transform.rotation = rot;
        cam.orthographic = ortho; cam.fieldOfView = fov; cam.orthographicSize = size;
        if (follow) follow.enabled = followWas;
    }
}
