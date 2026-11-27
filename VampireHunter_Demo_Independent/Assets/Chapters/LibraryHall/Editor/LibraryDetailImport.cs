using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Prepares the second-round art assets dropped into 03藏书大厅设计资料/资源:
// gothic columns, monastery flagstone floor, open book, writing desk,
// astrarium and the gothic door texture set.
public static class LibraryDetailImport
{
    const string Base = "Assets/Chapters/LibraryHall/";
    const string Src = Base + "ThirdParty/LibraryDetail20261117/";
    const string Mats = Base + "Materials/";
    public const string Evidence = "Evidence/library-hall-detail-20261117/";

    public static void Prepare()
    {
        Directory.CreateDirectory(Evidence);
        ConfigureTextures();
        AssetDatabase.Refresh();
        BuildMaterials();
        ReportModelBounds();
    }

    static void Texture(string path, bool linear, bool normal, bool flipGreen)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { Debug.LogWarning("missing texture " + path); return; }
        bool dirty = false;
        if (importer.sRGBTexture == linear) { importer.sRGBTexture = !linear; dirty = true; }
        if (normal && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap; dirty = true;
        }
        if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
        if (flipGreen)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.flipGreenChannel = true;
            importer.SetTextureSettings(settings);
            dirty = true;
        }
        importer.maxTextureSize = 2048;
        importer.anisoLevel = 8;
        if (dirty) importer.SaveAndReimport();
    }

    static void ConfigureTextures()
    {
        string[] cols =
        {
            "GothiColumn-Concrete01", "GothiColumn-Concrete02", "GothiColumn-Concrete_03"
        };
        foreach (var c in cols)
        {
            Texture(Src + "columns/" + c + "_t.jpeg", false, false, false);
            Texture(Src + "columns/" + c + "_n.jpeg", true, true, false);
        }
        Texture(Src + "floor/monastery_stone_floor_diff_1k.jpg", false, false, false);
        Texture(Src + "floor/monastery_stone_floor_nor_gl_1k.exr", true, true, false);
        Texture(Src + "floor/monastery_stone_floor_rough_1k.exr", true, false, false);
        Texture(Src + "book/None_albedo.jpg", false, false, false);
        Texture(Src + "book/None_normal.png", true, true, false);
        Texture(Src + "book/None_roughness.jpg", true, false, false);
        Texture(Src + "door/door_Base_color_1001.png", false, false, false);
        Texture(Src + "door/door_Normal_DirectX_1001.png", true, true, true);
        Texture(Src + "door/door_Roughness_1001.png", true, false, false);
    }

    static Material Mat(string name, Color color)
    {
        string path = Mats + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.enableInstancing = true;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .18f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Tex(Material m, string diffuse, string normal = null, Color? tint = null)
    {
        var d = AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse);
        if (d) m.SetTexture("_BaseMap", d);
        if (!string.IsNullOrEmpty(normal))
        {
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
        }
        if (tint.HasValue) m.color = tint.Value;
    }

    static void BuildMaterials()
    {
        for (int i = 1; i <= 3; i++)
        {
            string stem = i == 3 ? "GothiColumn-Concrete_03" : "GothiColumn-Concrete0" + i;
            var m = Mat("Detail_Gothic_Column_" + i, new Color(.86f, .87f, .88f));
            Tex(m, Src + "columns/" + stem + "_t.jpeg", Src + "columns/" + stem + "_n.jpeg",
                new Color(.56f, .59f, .63f));
            m.SetFloat("_Smoothness", .07f);
        }

        var floor = Mat("Detail_Monastery_Floor", Color.white);
        Tex(floor, Src + "floor/monastery_stone_floor_diff_1k.jpg",
            Src + "floor/monastery_stone_floor_nor_gl_1k.exr", new Color(.56f, .55f, .53f));
        floor.SetFloat("_Smoothness", .30f);

        var book = Mat("Detail_Open_Book", Color.white);
        Tex(book, Src + "book/None_albedo.jpg", Src + "book/None_normal.png");
        book.SetFloat("_Smoothness", .1f);

        var door = Mat("Detail_Carved_Door", Color.white);
        Tex(door, Src + "door/door_Base_color_1001.png", Src + "door/door_Normal_DirectX_1001.png",
            new Color(.72f, .66f, .58f));
        door.SetFloat("_Smoothness", .22f);

        var brass = Mat("Detail_Astrarium_Brass", new Color(.50f, .38f, .18f));
        brass.SetFloat("_Metallic", .8f);
        brass.SetFloat("_Smoothness", .34f);

        var desk = Mat("Detail_Writing_Desk", new Color(.40f, .28f, .18f));
        desk.SetFloat("_Smoothness", .25f);

        AssetDatabase.SaveAssets();
    }

    static void ReportModelBounds()
    {
        string[] models =
        {
            Src + "columns/GothicColumns.fbx",
            Src + "astrarium/NoctuaAstrarium.fbx",
            Src + "desk/MedievalWritingDesk.fbx",
            Src + "book/OpenBook.obj"
        };
        var lines = new System.Collections.Generic.List<string>();
        foreach (var path in models)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { lines.Add("missing " + path); continue; }
            var renderers = prefab.GetComponentsInChildren<Renderer>(true);
            var b = new Bounds(prefab.transform.position, Vector3.zero);
            if (renderers.Length > 0) b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            int polys = prefab.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh).Sum(f => f.sharedMesh.triangles.Length / 3);
            lines.Add(string.Format("{0}  size=({1:F2},{2:F2},{3:F2}) minY={4:F2} renderers={5} tris={6}",
                Path.GetFileName(path), b.size.x, b.size.y, b.size.z, b.min.y, renderers.Length, polys));
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true).Take(1))
                if (mf.sharedMesh) lines.Add("   first mesh bounds " + mf.sharedMesh.bounds.size);
            int mats = prefab.GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct().Count();
            lines.Add("   distinct materials on import: " + mats);
        }
        File.WriteAllLines(Evidence + "model-bounds.txt", lines);
        Debug.Log(string.Join("\n", lines));
    }
}
