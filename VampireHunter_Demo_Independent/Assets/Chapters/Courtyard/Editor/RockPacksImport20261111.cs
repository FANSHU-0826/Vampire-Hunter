using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Imports the three new rock/material packs (converted from Blender to FBX) and builds URP
// materials + prefabs + preview renders. It deliberately does not touch any scene.
public static class RockPacksImport20261111
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/RockPacks20261111/";
    const string OutDir = "Evidence/rock-packs-20261111/";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        Directory.CreateDirectory(Root + "prefabs");
        Directory.CreateDirectory(Root + "materials");
        AssetDatabase.Refresh();
        var log = new StringBuilder();
        log.AppendLine("Rock packs import " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        ImportPack("mossy_stone_wall_2k", "mossy_stone_wall_diff_2k.jpg", "mossy_stone_wall_nor_gl_2k.exr", .28f, log);
        ImportPack("rock_face_02_1k", "rock_face_02_diff_1k.jpg", "rock_face_02_nor_gl_1k.exr", .2f, log);
        ImportPack("rock_moss_set_02_2k", "rock_moss_set_02_diff_2k.jpg", "rock_moss_set_02_nor_gl_2k.exr", .2f, log);

        File.WriteAllText(OutDir + "import-report.txt", log.ToString());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void ImportPack(string pack, string diffName, string normalName, float smoothness, StringBuilder log)
    {
        string fbx = Root + pack + "/" + pack + ".fbx";
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (!imp) { log.AppendLine("FAIL " + pack + " FBX not imported"); return; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.SaveAndReimport();

        string normalPath = Root + pack + "/textures/" + normalName;
        var ni = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (ni && ni.textureType != TextureImporterType.NormalMap)
        {
            ni.textureType = TextureImporterType.NormalMap;
            ni.SaveAndReimport();
        }

        var mat = Lit(pack, Root + pack + "/textures/" + diffName, normalPath, smoothness);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (!model) { log.AppendLine("FAIL " + pack + " load"); return; }
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = pack;

        var rs = inst.GetComponentsInChildren<Renderer>();
        foreach (var r in rs)
        {
            r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
        }
        var b = Bounds(inst);
        int verts = rs.Sum(r => r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh
            ? r.GetComponent<MeshFilter>().sharedMesh.vertexCount : 0);
        log.AppendLine("PASS " + pack + " renderers=" + rs.Length + " vertices=" + verts +
                       " bounds=" + b.size + " center=" + b.center + " minY=" + b.min.y);
        foreach (var r in rs)
            log.AppendLine("  " + r.name + " bounds=" + r.bounds.size);

        string prefab = Root + "prefabs/" + pack + ".prefab";
        AssetDatabase.DeleteAsset(prefab);
        PrefabUtility.SaveAsPrefabAsset(inst, prefab);
        Preview(inst, pack, b);
        UnityEngine.Object.DestroyImmediate(inst);
    }

    static Material Lit(string name, string diffPath, string normalPath, float smoothness)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = name;
        m.enableInstancing = true;
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Cull", 0f);
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
        if (d) m.SetTexture("_BaseMap", d);
        var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        string path = Root + "materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void Preview(GameObject go, string name, Bounds b)
    {
        var camObj = new GameObject("probe camera");
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.12f, .13f, .15f);
        cam.fieldOfView = 35f;
        float radius = b.extents.magnitude;
        cam.nearClipPlane = .05f;
        cam.farClipPlane = radius * 40f;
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

        var rt = new RenderTexture(900, 700, 24);
        var tex = new Texture2D(900, 700, TextureFormat.RGB24, false);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply();
        File.WriteAllBytes(OutDir + "preview-" + name + ".png", tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(camObj);
        UnityEngine.Object.DestroyImmediate(key.gameObject);
        UnityEngine.Object.DestroyImmediate(fill.gameObject);
    }
}
