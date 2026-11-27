using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Imports the four user-supplied stonework packs and builds URP materials + prefabs + previews:
// gothic-architectural-structures (FBX from .blend), stone-stairs (DAE from zip),
// stone-pillar (FBX), Balustrade balcony Arch-Stone (OBJ, millimetre scale).
// It deliberately does not touch any scene.
public static class StoneworkImport20261111
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/";
    const string OutDir = "Evidence/stonework-20261111/";
    const string RockTexDir = "Assets/Chapters/Courtyard/ThirdParty/RockPacks20261111/mossy_stone_wall_2k/textures/";
    static readonly StringBuilder log = new StringBuilder();

    [MenuItem("Vampire Demo/Import Courtyard Stonework 20261111")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        Directory.CreateDirectory(Root + "materials");
        Directory.CreateDirectory(Root + "prefabs");
        AssetDatabase.Refresh();
        log.AppendLine("Courtyard stonework import " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        ImportGothic();
        ImportStairs();
        ImportPillar();
        ImportBalustrade();

        File.WriteAllText(OutDir + "import-report.txt", log.ToString());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("STONEWORK IMPORT DONE");
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    // ---------- gothic-architectural-structures ----------

    static void ImportGothic()
    {
        string dir = Root + "gothic-architectural-structures/";
        string fbx = dir + "source/GothicStructures.fbx";
        if (!ConfigureModel(fbx)) return;

        var gothCol = MakeLit("Gothic_column",
            dir + "textures/GothCol_t.jpeg", dir + "textures/GothCol_n-srgb.jpeg",
            dir + "textures/GothCol_r@channels=G.png", null, .18f);
        var bogen = MakeLit("Gothic_arch",
            dir + "textures/Bogen_t.jpg", dir + "textures/Bogen_n.jpg",
            dir + "textures/Bogen_r.jpg", null, .18f);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "gothic-architectural-structures";
        AssignGothicMaterials(inst, gothCol, bogen);

        var b = Bounds(inst);
        log.AppendLine("PASS gothic-architectural-structures | renderers=" +
            inst.GetComponentsInChildren<Renderer>().Length + " triangles=" + Tris(inst) +
            " bounds=" + b.size + " minY=" + b.min.y);
        Preview(inst, "gothic", b);
        SavePrefab(inst, Root + "prefabs/gothic-architectural-structures.prefab");

        // single bay, pivot at base centre
        var bayInst = UnityEngine.Object.Instantiate(model);
        bayInst.name = "gothic-arch-bay";
        AssignGothicMaterials(bayInst, gothCol, bogen);
        var bayChild = bayInst.GetComponentsInChildren<Transform>()
            .FirstOrDefault(t => t.name == "GothCol");
        if (bayChild == null) { log.AppendLine("WARN gothic bay child GothCol not found"); }
        else
        {
            var wrapper = new GameObject("gothic-arch-bay");
            bayChild.SetParent(wrapper.transform, true);
            var bb = Bounds(wrapper);
            foreach (Transform t in wrapper.transform)
                t.position -= new Vector3(bb.center.x, bb.min.y, bb.center.z);
            var nb = Bounds(wrapper);
            log.AppendLine("PASS gothic-arch-bay | bounds=" + nb.size + " minY=" + nb.min.y +
                           " centre=" + nb.center);
            SavePrefab(wrapper, Root + "prefabs/gothic-arch-bay.prefab");
        }
        UnityEngine.Object.DestroyImmediate(bayInst);
    }

    // ---------- stone-stairs ----------

    static void ImportStairs()
    {
        string dir = Root + "stone-stairs/";
        string dae = dir + "source/model.dae";
        if (!ConfigureModel(dae)) return;

        var mat = MakeLit("StoneStairs",
            dir + "textures/standardSurface1_albedo.jpg",
            dir + "textures/standardSurface1_normal.png",
            dir + "textures/standardSurface1_roughness.jpg",
            dir + "textures/standardSurface1_metallic.jpg", .2f);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(dae);
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "stone-stairs";
        AssignSingleMaterial(inst, mat);
        var b = Bounds(inst);
        log.AppendLine("PASS stone-stairs | renderers=" + inst.GetComponentsInChildren<Renderer>().Length +
            " triangles=" + Tris(inst) + " bounds=" + b.size + " minY=" + b.min.y);
        log.AppendLine("  note: standardSurface1_AO.jpg not used (URP Lit has no AO slot wired here)");
        Preview(inst, "stairs", b);
        SavePrefab(inst, Root + "prefabs/stone-stairs.prefab");
    }

    // ---------- stone-pillar ----------

    static void ImportPillar()
    {
        string dir = Root + "stone-pillar/";
        string fbx = dir + "source/StonePillar_low.fbx";
        if (!ConfigureModel(fbx)) return;

        var mat = MakeLit("StonePillar_low",
            dir + "textures/StonePillar_low_BaseColor.png",
            dir + "textures/StonePillar_low_Normal.png",
            dir + "textures/StonePillar_low_Roughness.png",
            dir + "textures/StonePillar_low_Metallic.png", .2f);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "stone-pillar";
        AssignSingleMaterial(inst, mat);
        var b = Bounds(inst);
        log.AppendLine("PASS stone-pillar | renderers=" + inst.GetComponentsInChildren<Renderer>().Length +
            " triangles=" + Tris(inst) + " bounds=" + b.size + " minY=" + b.min.y);
        Preview(inst, "pillar", b);
        SavePrefab(inst, Root + "prefabs/stone-pillar.prefab");
    }

    // ---------- balustrade ----------

    static void ImportBalustrade()
    {
        string dir = Root + "balustrade-arch-stone/";
        // The source OBJ is 230,808 triangles for a single 2.2 m bay; the courtyard runs about 80
        // bays, so the bay is decimated to 12,694 triangles (Blender collapse, millimetre scale
        // baked in) and that fitted FBX is what the prefab uses. The raw OBJ stays in source/.
        string obj = dir + "source/Balustrada 3 low.fbx";
        var imp = AssetImporter.GetAtPath(obj) as ModelImporter;
        if (!imp) { log.AppendLine("FAIL balustrade FBX not imported: " + obj); return; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importNormals = ModelImporterNormals.Import;
        imp.SaveAndReimport();

        Material mat;
        string diff = RockTexDir + "mossy_stone_wall_diff_2k.jpg";
        string norm = RockTexDir + "mossy_stone_wall_nor_gl_2k.exr";
        if (File.Exists(diff))
        {
            mat = MakeLit("Balustrade_stone", diff, norm, null, null, .25f);
            mat.SetTextureScale("_BaseMap", new Vector2(.55f, .55f));
            mat.SetTextureScale("_BumpMap", new Vector2(.55f, .55f));
            EditorUtility.SetDirty(mat);
            log.AppendLine("  balustrade material uses mossy_stone_wall_2k textures");
        }
        else
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Balustrade_stone" };
            mat.SetColor("_BaseColor", new Color(.52f, .5f, .46f));
            mat.SetFloat("_Smoothness", .22f);
            string p = Root + "materials/Balustrade_stone.mat";
            AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(mat, p);
            mat = AssetDatabase.LoadAssetAtPath<Material>(p);
            log.AppendLine("  WARN mossy stone textures missing, balustrade uses flat stone colour");
        }

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(obj);
        var inst = UnityEngine.Object.Instantiate(model);
        inst.name = "balustrade-arch-stone";
        AssignSingleMaterial(inst, mat);
        var b = Bounds(inst);
        log.AppendLine("PASS balustrade-arch-stone | renderers=" + inst.GetComponentsInChildren<Renderer>().Length +
            " triangles=" + Tris(inst) + " bounds=" + b.size + " minY=" + b.min.y +
            " (decimated from 230,808; raw OBJ and AC-1/AC-2 promo renders kept in source/ and reference/)");
        Preview(inst, "balustrade", b);
        SavePrefab(inst, Root + "prefabs/balustrade-arch-stone.prefab");
    }

    // ---------- shared ----------

    static void AssignGothicMaterials(GameObject root, Material col, Material arch)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            int slots = SlotsOf(r);
            r.sharedMaterials = slots >= 3 ? new[] { col, col, arch }
                : slots == 2 ? new[] { col, arch }
                : Enumerable.Repeat(col, slots).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
            log.AppendLine("  gothic renderer " + r.name + " slots=" + slots);
        }
    }

    static void AssignSingleMaterial(GameObject root, Material mat)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials = Enumerable.Repeat(mat, SlotsOf(r)).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    static int SlotsOf(Renderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf && mf.sharedMesh) return Mathf.Max(1, mf.sharedMesh.subMeshCount);
        return Mathf.Max(1, r.sharedMaterials.Length);
    }

    static bool ConfigureModel(string path)
    {
        var imp = AssetImporter.GetAtPath(path) as ModelImporter;
        if (!imp) { log.AppendLine("FAIL model not imported: " + path); return false; }
        imp.materialImportMode = ModelImporterMaterialImportMode.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importBlendShapes = false;
        imp.meshCompression = ModelImporterMeshCompression.Off;
        imp.SaveAndReimport();
        return true;
    }

    static Material MakeLit(string name, string basePath, string normalPath,
                           string roughnessPath, string metallicPath, float fallbackSmoothness)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = name;
        m.enableInstancing = true;
        m.SetFloat("_Smoothness", fallbackSmoothness);
        m.SetFloat("_Metallic", 0f);

        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
        if (baseTex) m.SetTexture("_BaseMap", baseTex);
        else log.AppendLine("  WARN base map missing: " + basePath);

        if (!string.IsNullOrEmpty(normalPath) && File.Exists(normalPath))
        {
            var ni = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.maxTextureSize = 2048;
                ni.SaveAndReimport();
            }
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        }

        if (!string.IsNullOrEmpty(roughnessPath) && File.Exists(roughnessPath))
        {
            var ms = PackMetallicSmoothness(roughnessPath, metallicPath, name + "_MetallicSmoothness");
            m.SetTexture("_MetallicGlossMap", ms);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 1f);
        }
        else log.AppendLine("  note: no roughness map for " + name + ", scalar smoothness used");

        string path = Root + "materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Texture2D PackMetallicSmoothness(string roughnessPath, string metallicPath, string name)
    {
        var rough = Readable(roughnessPath);
        var metal = !string.IsNullOrEmpty(metallicPath) && File.Exists(metallicPath) ? Readable(metallicPath) : null;
        int w = rough.width, h = rough.height;
        var roughPix = rough.GetPixels32();
        var outPix = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float r = roughPix[i].r / 255f;
                float mt = metal != null ? metal.GetPixelBilinear((x + .5f) / w, (y + .5f) / h).r : 0f;
                outPix[i] = new Color32((byte)Mathf.RoundToInt(mt * 255f), 0, 0,
                                        (byte)Mathf.RoundToInt((1f - r) * 255f));
            }
        var packed = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        packed.SetPixels32(outPix);
        packed.Apply();
        string path = Root + "materials/" + name + ".png";
        File.WriteAllBytes(path, packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(packed);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.sRGBTexture = false;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D Readable(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!ti) throw new Exception("Texture not imported: " + path);
        ti.isReadable = true;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void SavePrefab(GameObject go, string path)
    {
        AssetDatabase.DeleteAsset(path);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        log.AppendLine("  prefab " + path);
        UnityEngine.Object.DestroyImmediate(go);
    }

    static int Tris(GameObject go)
    {
        int n = 0;
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = mf.sharedMesh;
            if (!mesh) continue;
            for (int s = 0; s < mesh.subMeshCount; s++) n += (int)(mesh.GetIndexCount(s) / 3);
        }
        return n;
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
        float radius = Mathf.Max(.2f, b.extents.magnitude);
        var rig = new GameObject("probe rig");
        var cam = rig.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.12f, .13f, .15f);
        cam.fieldOfView = 35f;
        cam.nearClipPlane = .02f;
        cam.farClipPlane = radius * 60f;

        var key = new GameObject("key").AddComponent<Light>();
        key.type = LightType.Directional; key.intensity = 2.4f;
        key.transform.rotation = Quaternion.Euler(38, -35, 0);
        var fill = new GameObject("fill").AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = .9f;
        fill.transform.rotation = Quaternion.Euler(8, 155, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.45f, .46f, .5f);

        var dirs = new[]
        {
            ("a", new Vector3(1f, .35f, -1.15f)),
            ("b", new Vector3(-1.1f, .3f, 1f)),
        };
        const int W = 900, H = 700;
        var rt = new RenderTexture(W, H, 24);
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        foreach (var (tag, d) in dirs)
        {
            cam.transform.position = b.center + d.normalized * radius * 3.1f;
            cam.transform.LookAt(b.center);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            File.WriteAllBytes(OutDir + "preview-" + name + "-" + tag + ".png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
        }
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(rig);
        UnityEngine.Object.DestroyImmediate(key.gameObject);
        UnityEngine.Object.DestroyImmediate(fill.gameObject);
    }
}
