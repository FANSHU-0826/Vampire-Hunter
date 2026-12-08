using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Adds dense, patchy fog to the duplicated prologue-lighting courtyard: raises the cloned
// volumetric fog density and lays soft fog banks over the gorge, camp, chapel and terrace.
public static class CourtyardFogPatches
{
    const string Scene = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string OutDir = "Evidence/courtyard-fog-20261111/";
    const string TexPath = "Assets/Chapters/Courtyard/RedesignV1/FogPatch.png";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var log = new List<string>();

        var atmo = UnityEngine.Object.FindObjectsOfType<Volume>(true)
            .FirstOrDefault(v => v.name == "Settlement atmosphere");
        if (atmo && atmo.sharedProfile)
        {
            var fog = atmo.sharedProfile.components.OfType<VolumetricFogVolumeComponent>().FirstOrDefault();
            if (fog != null)
            {
                fog.density.Override(.55f);
                fog.attenuationDistance.Override(20f);
                fog.distance.Override(180f);
                fog.baseHeight.Override(-8f);
                fog.maximumHeight.Override(42f);
                fog.enableGround.Override(false);
                fog.enableMainLightContribution.Override(true);
                fog.scattering.Override(.5f);
                fog.tint.Override(new Color(.32f, .34f, .36f));
                EditorUtility.SetDirty(atmo.sharedProfile);
                log.Add("volumetric fog density=.55 attenuation=20 tint=.32 mainLight=on");
            }
        }

        var tex = FogTexture();
        var soft = FogMaterial("FogPatch", tex, .48f);
        var dense = FogMaterial("FogPatchDense", tex, .72f);

        var old = GameObject.Find("Fog patches");
        if (old) UnityEngine.Object.DestroyImmediate(old);
        var root = new GameObject("Fog patches").transform;

        // pos, size, yaw, horizontal, dense
        var patches = new (Vector3 pos, Vector2 size, float yaw, bool horizontal, bool dense)[]
        {
            (new Vector3(12f, -8f, -18f), new Vector2(22f, 14f), 10f, true, true),
            (new Vector3(21f, -8.5f, -21f), new Vector2(24f, 16f), -15f, true, true),
            (new Vector3(30f, -8f, -17f), new Vector2(20f, 13f), 25f, true, true),
            (new Vector3(7f, -9f, -26f), new Vector2(18f, 12f), 5f, true, true),
            (new Vector3(16f, -4f, -15f), new Vector2(20f, 12f), -8f, true, true),
            (new Vector3(-24f, .9f, 4f), new Vector2(13f, 9f), 18f, true, false),
            (new Vector3(-16f, .7f, 8f), new Vector2(11f, 8f), -22f, true, false),
            (new Vector3(27f, 1.7f, 1f), new Vector2(11f, 8f), 12f, true, false),
            (new Vector3(33f, 1.5f, 8f), new Vector2(12f, 9f), -18f, true, false),
            (new Vector3(-34f, .7f, -20f), new Vector2(13f, 10f), 30f, true, false),
            (new Vector3(-20f, .6f, -18f), new Vector2(14f, 10f), -10f, true, false),
            (new Vector3(18f, 1.3f, -11f), new Vector2(12f, 9f), 0f, true, false),
            (new Vector3(40f, 1.6f, 16f), new Vector2(15f, 11f), -20f, true, false),
            (new Vector3(20f, -6f, -18f), new Vector2(26f, 15f), 0f, true, true)
        };

        int i = 0;
        foreach (var p in patches)
        {
            AddFog(root, p.pos, p.size, p.yaw, p.horizontal, p.dense ? dense : soft, ref i);
        }
        // Crossed vertical banks in the gorge to give the fog volume instead of a flat sheet.
        AddFog(root, new Vector3(17f, -4.5f, -14f), new Vector2(20f, 11f), 0f, false, dense, ref i);
        AddFog(root, new Vector3(26f, -4f, -19f), new Vector2(18f, 10f), -25f, false, dense, ref i);
        AddFog(root, new Vector3(8f, -1f, -22f), new Vector2(16f, 9f), 15f, false, soft, ref i);
        var drift = root.gameObject.AddComponent<FogDrift>();
        drift.speed = .08f;
        drift.distance = 2f;
        drift.bob = .4f;
        drift.swayDegrees = 5f;
        log.Add("added " + i + " fog quads; FogDrift attached");

        EditorSceneManager.SaveScene(scene, Scene);
        AssetDatabase.SaveAssets();
        Capture(OutDir + "fog.png");
        File.WriteAllText(OutDir + "fog-report.txt", string.Join("\n", log) + "\n");
        Debug.Log(string.Join("\n", log));
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void AddFog(Transform root, Vector3 pos, Vector2 size, float yaw, bool horizontal, Material mat, ref int count)
    {
        if (horizontal)
        {
            var q = MakeQuad(root, mat, pos, size, Quaternion.Euler(90f, yaw, 0f));
            q.name = "Fog bank " + (++count);
            return;
        }
        var a = MakeQuad(root, mat, pos, size, Quaternion.Euler(0f, yaw, 0f));
        a.name = "Fog bank " + (++count);
        var b = MakeQuad(root, mat, pos, size, Quaternion.Euler(0f, yaw + 90f, 0f));
        b.name = "Fog bank " + (++count);
    }

    static GameObject MakeQuad(Transform root, Material mat, Vector3 pos, Vector2 size, Quaternion rot)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(root, false);
        q.transform.position = pos;
        q.transform.rotation = rot;
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return q;
    }

    static Texture2D FogTexture()
    {
        var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float dx = (x - 128f) / 128f, dy = (y - 128f) / 128f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 1f - Mathf.SmoothStep(.15f, .95f, d);
                float n = Mathf.PerlinNoise(x * .035f + 11.3f, y * .035f + 7.7f);
                a *= Mathf.Lerp(.55f, 1f, n);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
        tex.Apply();
        File.WriteAllBytes(TexPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(TexPath);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
    }

    static Material FogMaterial(string name, Texture2D tex, float alpha)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.name = name;
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetColor("_BaseColor", new Color(.72f, .76f, .8f, alpha));
        if (tex) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Cull", 0f);
        string path = "Assets/Chapters/Courtyard/RedesignV1/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static void Capture(string file)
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
        var t = new Texture2D(1800, 1000, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        t.ReadPixels(new Rect(0, 0, 1800, 1000), 0, 0); t.Apply();
        File.WriteAllBytes(file, t.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(t);
        cam.transform.position = pos; cam.transform.rotation = rot;
        cam.orthographic = ortho; cam.fieldOfView = fov; cam.orthographicSize = size;
        if (follow) follow.enabled = followWas;
    }
}
