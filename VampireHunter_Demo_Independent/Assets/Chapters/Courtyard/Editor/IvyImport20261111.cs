using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Imports low-poly-ivy, builds a URP alpha-clipped material and prefab, and renders a preview.
public static class IvyImport20261111
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/Ivy20261111/";
    const string OutDir = "Evidence/ivy-20261111/";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        AssetDatabase.Refresh();
        string fbx = Root + "low-poly-ivy.fbx";
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (!imp) { Debug.LogError("ivy FBX not imported"); if (Application.isBatchMode) EditorApplication.Exit(1); return; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.SaveAndReimport();

        string normalPath = Root + "textures/ivy_normal.png";
        var ni = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (ni && ni.textureType != TextureImporterType.NormalMap)
        {
            ni.textureType = TextureImporterType.NormalMap;
            ni.SaveAndReimport();
        }
        var diffusePath = Root + "textures/ivy.png";
        var di = AssetImporter.GetAtPath(diffusePath) as TextureImporter;
        if (di && !di.alphaIsTransparency)
        {
            di.alphaIsTransparency = true;
            di.SaveAndReimport();
        }

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.name = "LowPolyIvy";
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diffusePath));
        mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Smoothness", .15f);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.SetFloat("_AlphaClip", 1f);
        mat.SetFloat("_Cutoff", .35f);
        mat.EnableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", "TransparentCutout");
        mat.renderQueue = 2450;
        string matPath = Root + "LowPolyIvy.mat";
        AssetDatabase.DeleteAsset(matPath);
        AssetDatabase.CreateAsset(mat, matPath);
        mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "low-poly-ivy";
        var rs = inst.GetComponentsInChildren<Renderer>();
        foreach (var r in rs)
        {
            r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
            if (r.name.Contains("lod 1") || r.name.Contains("lod 2")) r.enabled = false;
        }
        var b = Bounds(inst);
        int verts = rs.Sum(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh
            ? r.GetComponent<MeshFilter>().sharedMesh.vertexCount : 0);
        var report = "PASS low-poly-ivy renderers=" + rs.Length + " vertices=" + verts +
                     " bounds=" + b.size + " center=" + b.center + " minY=" + b.min.y + "\n";
        foreach (var r in rs) report += "  " + r.name + " bounds=" + r.bounds.size + "\n";
        File.WriteAllText(OutDir + "import-report.txt", report);

        string prefab = Root + "low-poly-ivy.prefab";
        AssetDatabase.DeleteAsset(prefab);
        PrefabUtility.SaveAsPrefabAsset(inst, prefab);
        Preview(inst, b);
        UnityEngine.Object.DestroyImmediate(inst);
        AssetDatabase.SaveAssets();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Preview(GameObject go, Bounds b)
    {
        var camObj = new GameObject("probe camera");
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.12f, .13f, .15f);
        cam.fieldOfView = 35f;
        float radius = b.extents.magnitude;
        cam.nearClipPlane = .02f; cam.farClipPlane = radius * 40f;
        cam.transform.position = b.center + new Vector3(0f, .25f, -1f).normalized * radius * 3.2f;
        cam.transform.LookAt(b.center);
        var key = new GameObject("key").AddComponent<Light>();
        key.type = LightType.Directional; key.intensity = 2.2f;
        key.transform.rotation = Quaternion.Euler(35, -40, 0);
        var fill = new GameObject("fill").AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = .8f;
        fill.transform.rotation = Quaternion.Euler(10, 150, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.45f, .46f, .5f);
        var rt = new RenderTexture(900, 700, 24);
        var tex = new Texture2D(900, 700, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply();
        File.WriteAllBytes(OutDir + "preview-ivy.png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(camObj);
        UnityEngine.Object.DestroyImmediate(key.gameObject);
        UnityEngine.Object.DestroyImmediate(fill.gameObject);
    }
}
