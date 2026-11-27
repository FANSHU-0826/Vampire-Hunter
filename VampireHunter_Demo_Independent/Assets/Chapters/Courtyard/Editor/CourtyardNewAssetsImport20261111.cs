using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Imports the three user-supplied hero assets and builds URP prefabs for the courtyard:
// hooded-figure-statue (GLB), medieval-tent (DAE), medieval-market-tent-02 (FBX).
public static class CourtyardNewAssetsImport20261111
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/NewAssets20261111/";
    const string OutDir = "Evidence/courtyard-new-assets-20261111/";
    static readonly List<string> report = new List<string>();

    [MenuItem("Vampire Demo/Import Courtyard New Assets")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        Directory.CreateDirectory(Root + "prefabs");
        Directory.CreateDirectory(Root + "materials");
        AssetDatabase.Refresh();
        report.Add("Courtyard new assets import " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        ImportFbxTent();
        ImportDaeTent();
        ImportGlbStatue();

        File.WriteAllText(OutDir + "import-report.txt", string.Join("\n", report) + "\n");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void ImportFbxTent()
    {
        string fbx = Root + "medieval-market-tent-02/source/tent_02_Sfab.fbx";
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (!imp) { report.Add("FAIL market-tent FBX not imported: " + fbx); return; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!model) { report.Add("FAIL market-tent FBX load"); return; }
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "medieval-market-tent-02";

        var front = Lit("Tent_02_front_back",
            Root + "medieval-market-tent-02/textures/tent_02_1_Tent_02_front_back_BaseColor.jpeg",
            Root + "medieval-market-tent-02/textures/tent_02_1_Tent_02_front_back_Normal.jpeg", .22f);
        var sides = Lit("Tent_02_sides",
            Root + "medieval-market-tent-02/textures/tent_02_1_Tent_02_sides_BaseColor.jpeg",
            Root + "medieval-market-tent-02/textures/tent_02_1_Tent_02_sides_Normal.jpeg", .22f);
        var top = Lit("Tent_02_top",
            Root + "medieval-market-tent-02/textures/tent_02_1_Tent_02_top_BaseColor.jpeg",
            Root + "medieval-market-tent-02/textures/tent_02_1_Tent_02_top_Normal.jpeg", .22f);
        var pole = Lit("Tent_02_pole",
            Root + "medieval-market-tent-02/textures/tent_02_1_pole_02_BaseColor.jpeg",
            Root + "medieval-market-tent-02/textures/tent_02_1_pole_02_Normal.jpeg", .2f);

        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            string n = (r.name + " " + string.Join(" ", r.sharedMaterials.Select(m => m ? m.name : ""))).ToLower();
            Material m = n.Contains("pole") ? pole : n.Contains("top") ? top
                : n.Contains("side") ? sides : front;
            r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
            report.Add("  fbx renderer " + r.name + " -> " + m.name);
        }

        var b = Bounds(inst);
        report.Add("PASS medieval-market-tent-02 | renderers=" + inst.GetComponentsInChildren<Renderer>().Length +
                   " bounds=" + b.size + " minY=" + b.min.y);
        SavePrefab(inst, Root + "prefabs/medieval-market-tent-02.prefab");
    }

    static void ImportDaeTent()
    {
        string dae = Root + "medieval-tent/model.dae";
        var imp = AssetImporter.GetAtPath(dae) as ModelImporter;
        if (!imp) { report.Add("FAIL medieval-tent DAE not imported by Unity: " + dae); return; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(dae);
        if (!model) { report.Add("FAIL medieval-tent DAE load"); return; }
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "medieval-tent";

        var tent = Lit("Tent_1011",
            Root + "medieval-tent/textures/Tent_1011_albedo.jpg",
            Root + "medieval-tent/textures/Tent_1011_normal.png", .22f, Root + "medieval-tent/textures/Tent_1011_opacity.jpg");
        var wood = Lit("Woods_1001",
            Root + "medieval-tent/textures/Woods_1001_albedo.jpg",
            Root + "medieval-tent/textures/Woods_1001_normal.png", .2f, Root + "medieval-tent/textures/Woods_1001_opacity.jpg");

        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            string n = (r.name + " " + string.Join(" ", r.sharedMaterials.Select(m => m ? m.name : ""))).ToLower();
            Material m = n.Contains("wood") ? wood : tent;
            r.sharedMaterials = Enumerable.Repeat(m, r.sharedMaterials.Length).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
            report.Add("  dae renderer " + r.name + " -> " + m.name);
        }

        var b = Bounds(inst);
        report.Add("PASS medieval-tent | renderers=" + inst.GetComponentsInChildren<Renderer>().Length +
                   " bounds=" + b.size + " minY=" + b.min.y);
        SavePrefab(inst, Root + "prefabs/medieval-tent.prefab");
    }

    static void ImportGlbStatue()
    {
        string glb = Root + "hooded-figure-statue/source/model.glb";
        Mesh mesh;
        try { mesh = CourtyardRuinsImport20261110.LoadGlbMesh(glb); }
        catch (Exception e) { report.Add("FAIL hooded statue GLB: " + e.Message); return; }
        mesh.name = "hooded-figure-statue_Mesh";
        string meshPath = Root + "hooded-figure-statue/hooded-figure-statue_Mesh.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        var savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        var mat = Lit("Hooded_figure_statue",
            Root + "hooded-figure-statue/textures/gltf_embedded_0.jpeg", null, .12f);
        var go = new GameObject("hooded-figure-statue");
        go.AddComponent<MeshFilter>().sharedMesh = savedMesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.On;

        var b = Bounds(go);
        report.Add("PASS hooded-figure-statue | vertices=" + savedMesh.vertexCount +
                   " triangles=" + (savedMesh.triangles.Length / 3) + " bounds=" + b.size + " minY=" + b.min.y);
        SavePrefab(go, Root + "prefabs/hooded-figure-statue.prefab");
    }

    static Material Lit(string name, string basePath, string normalPath, float smoothness, string opacityPath = null)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = name;
        m.enableInstancing = true;
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Cull", 0f);
        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
        if (baseTex) m.SetTexture("_BaseMap", baseTex);
        if (!string.IsNullOrEmpty(normalPath))
        {
            var ni = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        }
        if (!string.IsNullOrEmpty(opacityPath))
        {
            var o = AssetDatabase.LoadAssetAtPath<Texture2D>(opacityPath);
            if (o)
            {
                m.SetTexture("_BaseMap", baseTex);
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", .35f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = 2450;
            }
        }
        string path = Root + "materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static void SavePrefab(GameObject go, string path)
    {
        AssetDatabase.DeleteAsset(path);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        report.Add("  prefab " + path);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
