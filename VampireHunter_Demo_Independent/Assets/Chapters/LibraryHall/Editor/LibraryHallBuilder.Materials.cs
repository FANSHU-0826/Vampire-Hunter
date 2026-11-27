using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class LibraryHallBuilder
{
    const string TexFloor = "Assets/Chapters/Courtyard/ThirdParty/LowerCourtyard20261113/";
    const string TexWall = "Assets/Chapters/Courtyard/ThirdParty/PolyHaven/broken_wall/";
    const string TexMoss = "Assets/Chapters/Courtyard/ThirdParty/PolyHaven/mossy_stone_wall/";
    const string TexWood = "Assets/Demo/Environment/TerracedVillage/";

    static Material matFloor, matWall, matWallDark, matTrim, matPale, matMoss, matWood,
                    matWoodWarm, matBrass, matIron, matBooks, matParchment, matRug,
                    matCloth, matBanner, matGlass, matWax, matFlame, matShaft, matEmber, matVault,
                    matCarved, matDoor;

    static Material Material_(string name, Color color, Shader shader = null)
    {
        string path = Mats + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = false;
        if (!m)
        {
            m = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit"));
            created = true;
        }
        m.name = name;
        m.color = color;
        m.enableInstancing = true;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (created) AssetDatabase.CreateAsset(m, path);
        else EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D LoadTexture(string path, bool linear = false, bool normal = false)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool dirty = false;
            if (importer.sRGBTexture == linear) { importer.sRGBTexture = !linear; dirty = true; }
            if (normal && importer.textureType != TextureImporterType.NormalMap)
            { importer.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (dirty) { importer.SaveAndReimport(); }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void PBR(Material m, string diffuse, string normal, string rough, Color tint, float smoothness)
    {
        var d = LoadTexture(diffuse);
        if (d) m.SetTexture("_BaseMap", d);
        if (!string.IsNullOrEmpty(normal))
        {
            var nrm = LoadTexture(normal, false, true);
            if (nrm) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
        }
        if (!string.IsNullOrEmpty(rough)) m.SetTexture("_MetallicGlossMap", null);
        m.color = tint;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
    }

    static void Emissive(Material m, Color color, float intensity)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * intensity);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    }

    static Texture2D Generated(string name, int w, int h, Action<Color32[], int, int> paint,
                               bool sRGB = true, bool clamp = false, float normalStrength = 0f)
    {
        var pixels = new Color32[w * h];
        paint(pixels, w, h);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, !sRGB);
        tex.SetPixels32(pixels);
        tex.Apply(true);
        string path = Gen + name + ".png";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.sRGBTexture = sRGB;
            importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void BuildMaterials()
    {
        matFloor = Material_("Hall_Floor_Flagstone", Color.white);
        PBR(matFloor, TexFloor + "cobblestone_floor_001_diff_2k.jpg",
            TexFloor + "cobblestone_floor_001_nor_gl_2k.exr",
            TexFloor + "cobblestone_floor_001_rough_2k.jpg",
            new Color(0.58f, 0.57f, 0.53f), 0.3f);

        matWall = Material_("Hall_Wall_Ashlar", Color.white);
        PBR(matWall, TexWall + "broken_wall_Diffuse_2k.jpg",
            TexWall + "broken_wall_nor_gl_2k.jpg", TexWall + "broken_wall_Rough_2k.jpg",
            new Color(0.80f, 0.80f, 0.80f), 0.14f);

        matWallDark = Material_("Hall_Wall_Shadow", new Color(0.22f, 0.24f, 0.26f));
        PBR(matWallDark, TexWall + "broken_wall_Diffuse_2k.jpg",
            TexWall + "broken_wall_nor_gl_2k.jpg", null,
            new Color(0.46f, 0.49f, 0.52f), 0.12f);

        matMoss = Material_("Hall_Mossy_Stone", Color.white);
        PBR(matMoss, TexMoss + "mossy_stone_wall_Diffuse_2k.jpg",
            TexMoss + "mossy_stone_wall_nor_gl_2k.jpg", TexMoss + "mossy_stone_wall_Rough_2k.jpg",
            new Color(0.46f, 0.50f, 0.44f), 0.15f);

        matVault = Material_("Hall_Vault_Web", new Color(0.52f, 0.55f, 0.58f));
        PBR(matVault, TexWall + "broken_wall_Diffuse_2k.jpg",
            TexWall + "broken_wall_nor_gl_2k.jpg", null,
            new Color(0.54f, 0.57f, 0.60f), 0.1f);

        matTrim = Material_("Hall_Carved_Trim", new Color(0.40f, 0.41f, 0.40f));
        PBR(matTrim, TexWall + "broken_wall_Diffuse_2k.jpg",
            TexWall + "broken_wall_nor_gl_2k.jpg", null,
            new Color(0.52f, 0.52f, 0.50f), 0.22f);

        matPale = Material_("Hall_Pale_Stone", new Color(0.66f, 0.65f, 0.60f));
        PBR(matPale, TexWall + "broken_wall_Diffuse_2k.jpg",
            TexWall + "broken_wall_nor_gl_2k.jpg", null,
            new Color(0.78f, 0.76f, 0.70f), 0.18f);

        matWood = Material_("Hall_Shelf_Timber", Color.white);
        var woodTex = LoadTexture(TexWood + "Texture_wood_tiled_02_a.tif");
        if (woodTex) matWood.SetTexture("_BaseMap", woodTex);
        var woodN = LoadTexture(TexWood + "Texture_wood_tiled_02_n.tif", false, true);
        if (woodN) { matWood.SetTexture("_BumpMap", woodN); matWood.EnableKeyword("_NORMALMAP"); }
        matWood.color = new Color(0.50f, 0.36f, 0.22f);
        matWood.SetFloat("_Smoothness", 0.22f);

        matWoodWarm = Material_("Hall_Polished_Timber", Color.white);
        if (woodTex) matWoodWarm.SetTexture("_BaseMap", woodTex);
        if (woodN) { matWoodWarm.SetTexture("_BumpMap", woodN); matWoodWarm.EnableKeyword("_NORMALMAP"); }
        matWoodWarm.color = new Color(0.60f, 0.44f, 0.26f);
        matWoodWarm.SetFloat("_Smoothness", 0.34f);

        matCarved = Material_("Hall_Carved_Pale", new Color(0.86f, 0.84f, 0.78f));
        PBR(matCarved, TexWall + "broken_wall_Diffuse_2k.jpg",
            TexWall + "broken_wall_nor_gl_2k.jpg", null,
            new Color(0.92f, 0.90f, 0.84f), 0.22f);

        matDoor = Material_("Hall_Door_Oak", new Color(0.26f, 0.19f, 0.13f));
        if (woodTex) matDoor.SetTexture("_BaseMap", woodTex);
        if (woodN) { matDoor.SetTexture("_BumpMap", woodN); matDoor.EnableKeyword("_NORMALMAP"); }
        matDoor.SetFloat("_Smoothness", 0.18f);

        matBrass = Material_("Hall_Aged_Brass", new Color(0.74f, 0.55f, 0.22f));
        matBrass.SetFloat("_Metallic", 0.55f);
        matBrass.SetFloat("_Smoothness", 0.62f);

        matIron = Material_("Hall_Black_Iron", new Color(0.10f, 0.10f, 0.11f));
        matIron.SetFloat("_Metallic", 0.45f);
        matIron.SetFloat("_Smoothness", 0.35f);

        matBooks = Material_("Hall_Book_Rows", Color.white);
        var bookTex = Generated("BookSpines", 2048, 256, PaintBookSpines);
        matBooks.SetTexture("_BaseMap", bookTex);
        matBooks.color = Color.white;
        matBooks.SetFloat("_Smoothness", 0.24f);

        matParchment = Material_("Hall_Parchment", Color.white);
        matParchment.SetTexture("_BaseMap", Generated("Parchment", 512, 512, PaintParchment));
        matParchment.SetFloat("_Smoothness", 0.12f);

        matRug = Material_("Hall_Carpet", Color.white);
        matRug.SetTexture("_BaseMap", Generated("Carpet", 512, 1024, PaintCarpet));
        matRug.SetFloat("_Smoothness", 0.08f);

        matCloth = Material_("Hall_Red_Velvet", new Color(0.36f, 0.06f, 0.08f));
        matCloth.SetFloat("_Smoothness", 0.15f);
        matCloth.SetFloat("_Cull", 0f);

        matBanner = Material_("Hall_Banner_Emblem", Color.white);
        var banner = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Chapters/Courtyard/RedesignV1/BannerEmblem.png");
        if (banner)
        {
            var imp = AssetImporter.GetAtPath("Assets/Chapters/Courtyard/RedesignV1/BannerEmblem.png") as TextureImporter;
            if (imp != null && imp.wrapMode != TextureWrapMode.Clamp)
            { imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport(); }
            matBanner.SetTexture("_BaseMap", banner);
        }
        matBanner.color = new Color(0.62f, 0.16f, 0.14f);
        matBanner.SetFloat("_Smoothness", 0.1f);
        matBanner.SetFloat("_Cull", 0f);

        matGlass = Material_("Hall_Stained_Glass", Color.white);
        var glass = Generated("StainedGlass", 768, 1536, PaintStainedGlass);
        matGlass.SetTexture("_BaseMap", glass);
        matGlass.SetTexture("_EmissionMap", glass);
        matGlass.color = new Color(1f, 1f, 1f);
        Emissive(matGlass, new Color(0.78f, 0.85f, 1f), 1.55f);
        if (matGlass.HasProperty("_Smoothness")) matGlass.SetFloat("_Smoothness", 0.6f);
        matGlass.SetFloat("_Cull", 0f);

        matWax = Material_("Hall_Candle_Wax", new Color(0.90f, 0.82f, 0.62f));
        matWax.SetFloat("_Smoothness", 0.35f);

        matFlame = Material_("Hall_Flame", new Color(1f, 0.62f, 0.22f));
        Emissive(matFlame, new Color(1f, 0.55f, 0.16f), 6f);

        matEmber = Material_("Hall_Brazier_Coals", new Color(0.9f, 0.32f, 0.06f));
        Emissive(matEmber, new Color(1f, 0.35f, 0.06f), 3.2f);

        matShaft = Material_("Hall_Moon_Shaft", Color.white,
            Shader.Find("Universal Render Pipeline/Unlit"));
        var beam = Generated("MoonBeam", 128, 512, PaintBeam);
        matShaft.SetTexture("_BaseMap", beam);
        matShaft.color = new Color(0.64f, 0.78f, 1f) * (Detailed ? 0.80f : 0.62f);
        matShaft.SetFloat("_Surface", 1f);
        matShaft.SetFloat("_Blend", 2f);
        matShaft.SetFloat("_SrcBlend", 1f);
        matShaft.SetFloat("_DstBlend", 1f);
        matShaft.SetFloat("_ZWrite", 0f);
        matShaft.SetFloat("_Cull", 0f);
        matShaft.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        matShaft.SetOverrideTag("RenderType", "Transparent");
        matShaft.renderQueue = 3000;
        AssetDatabase.SaveAssets();
    }

    // ---------- procedural art ----------

    static readonly Color32[] BookPalette =
    {
        new Color32(92, 34, 30, 255),   new Color32(116, 54, 34, 255),
        new Color32(86, 64, 40, 255),   new Color32(64, 74, 50, 255),
        new Color32(50, 60, 82, 255),   new Color32(88, 42, 58, 255),
        new Color32(120, 96, 52, 255),  new Color32(62, 52, 42, 255),
        new Color32(98, 78, 56, 255),   new Color32(74, 44, 32, 255),
        new Color32(56, 72, 72, 255),   new Color32(110, 84, 44, 255),
        new Color32(84, 32, 24, 255),   new Color32(132, 112, 76, 255)
    };

    static void PaintBookSpines(Color32[] px, int w, int h)
    {
        var rng = new System.Random(4711);
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(12, 9, 7, 255);
        int x = 0;
        while (x < w)
        {
            int bw = 9 + rng.Next(20);
            var col = BookPalette[rng.Next(BookPalette.Length)];
            float shade = 0.78f + (float)rng.NextDouble() * 0.34f;
            int top = 6 + rng.Next(14);
            for (int bx = x; bx < Mathf.Min(w, x + bw - 2); bx++)
            {
                for (int y = 0; y < h; y++)
                {
                    float v = shade;
                    if (y < top) v *= 0.62f;
                    if (y > h - 8) v *= 0.55f;
                    float edge = 1f - Mathf.Abs((bx - x) / (float)Mathf.Max(1, bw - 2) - 0.5f) * 2f;
                    v *= 0.78f + edge * 0.2f;
                    v *= 0.94f + (float)rng.NextDouble() * 0.12f;
                    px[y * w + bx] = new Color32(
                        (byte)Mathf.Clamp(col.r * v, 0, 255),
                        (byte)Mathf.Clamp(col.g * v, 0, 255),
                        (byte)Mathf.Clamp(col.b * v, 0, 255), 255);
                }
                // gilt bands on some volumes
                if (rng.NextDouble() < 0.35)
                {
                    int gy = h - 22 - rng.Next(h / 2);
                    for (int gx = x + 1; gx < Mathf.Min(w, x + bw - 2); gx++)
                    {
                        int yy = Mathf.Clamp(gy + rng.Next(3), 0, h - 1);
                        px[yy * w + gx] = new Color32(132, 106, 52, 255);
                    }
                }
            }
            x += bw;
        }
    }

    static void PaintParchment(Color32[] px, int w, int h)
    {
        var rng = new System.Random(1201);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.012f, y * 0.012f);
                float grain = 0.86f + n * 0.2f + (float)rng.NextDouble() * 0.05f;
                px[y * w + x] = new Color32((byte)(214 * grain), (byte)(200 * grain), (byte)(166 * grain), 255);
            }
        // ink plan: three ranks of shelves and a north gate glyph
        var ink = new Color32(52, 40, 26, 255);
        void Line(int x0, int y0, int x1, int y1)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int s = 0; s <= steps; s++)
            {
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, s / (float)steps));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, s / (float)steps));
                for (int d = -1; d <= 1; d++)
                {
                    int yy = Mathf.Clamp(y + d, 0, h - 1);
                    px[yy * w + Mathf.Clamp(x, 0, w - 1)] = ink;
                }
            }
        }
        Line(90, 110, 420, 110); Line(90, 300, 420, 300); Line(90, 420, 420, 420);
        Line(120, 110, 120, 420); Line(250, 110, 250, 420); Line(390, 110, 390, 420);
        for (int i = 0; i < 7; i++) Line(150 + i * 34, 150, 150 + i * 34, 190);
        for (int i = 0; i < 4; i++) Line(110 + i * 80, 330, 150 + i * 80, 330);
        for (int i = 0; i < 3; i++) Line(96 + i * 60, 470, 96 + i * 60, 500);
        for (int i = 0; i < 26; i++)
            px[rng.Next(w) + w * rng.Next(h)] = new Color32(120, 100, 74, 255);
        for (int i = 0; i < 900; i++)
        {
            int x = rng.Next(w), y = rng.Next(h);
            float v = 0.9f;
            px[y * w + x] = new Color32((byte)(214 * v), (byte)(200 * v), (byte)(166 * v), 255);
        }
    }

    static void PaintCarpet(Color32[] px, int w, int h)
    {
        var rng = new System.Random(90210);
        Color32 field = new Color32(64, 17, 20, 255);
        Color32 field2 = new Color32(80, 24, 24, 255);
        Color32 gold = new Color32(118, 92, 46, 255);
        Color32 navy = new Color32(28, 34, 56, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float weave = 0.88f + 0.12f * Mathf.Sin(x * 1.7f) * Mathf.Sin(y * 1.7f);
                float wear = 0.84f + Mathf.PerlinNoise(x * 0.02f, y * 0.02f) * 0.3f;
                var c = ((x / 8 + y / 8) % 2 == 0) ? field : field2;
                float k = weave * wear;
                px[y * w + x] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
            }
        void Rect(int x0, int y0, int x1, int y1, Color32 c, int thick)
        {
            for (int t = 0; t < thick; t++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    px[Mathf.Clamp(y0 + t, 0, h - 1) * w + x] = c;
                    px[Mathf.Clamp(y1 - t, 0, h - 1) * w + x] = c;
                }
                for (int y = y0; y <= y1; y++)
                {
                    px[y * w + Mathf.Clamp(x0 + t, 0, w - 1)] = c;
                    px[y * w + Mathf.Clamp(x1 - t, 0, w - 1)] = c;
                }
            }
        }
        Rect(14, 14, w - 15, h - 15, gold, 7);
        Rect(34, 34, w - 35, h - 35, navy, 16);
        Rect(58, 58, w - 59, h - 59, gold, 4);
        for (int gy = 120; gy < h - 100; gy += 132)
            for (int gx = 96; gx < w - 60; gx += 128)
                for (int i = 0; i < 26; i++)
                    for (int j = 0; j < 26; j++)
                    {
                        int d = Mathf.Abs(i - 13) + Mathf.Abs(j - 13);
                        if (d < 12 && d > 6)
                            px[Mathf.Clamp(gy + j, 0, h - 1) * w + Mathf.Clamp(gx + i, 0, w - 1)] = gold;
                        if (d <= 3)
                            px[Mathf.Clamp(gy + j, 0, h - 1) * w + Mathf.Clamp(gx + i, 0, w - 1)] = navy;
                    }
        for (int i = 0; i < 5200; i++)
        {
            int x = rng.Next(w), y = rng.Next(h);
            var c = px[y * w + x];
            float k = 0.86f + (float)rng.NextDouble() * 0.18f;
            px[y * w + x] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
        }
    }

    static void PaintBeam(Color32[] px, int w, int h)
    {
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);
            float along = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v * 1.6f)) *
                          Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - v) * 3.2f));
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float across = Mathf.Sin(u * Mathf.PI);
                across = Mathf.Pow(across, 1.5f);
                float grain = .86f + Mathf.PerlinNoise(x * .12f, y * .05f) * .28f;
                float a = Mathf.Clamp01(across * along * grain);
                byte g = (byte)(a * 255f);
                px[y * w + x] = new Color32(g, g, g, 255);
            }
        }
    }

    static void PaintStainedGlass(Color32[] px, int w, int h)
    {
        var rng = new System.Random(777);
        Color32 lead = new Color32(18, 17, 22, 255);
        Color32 field = new Color32(30, 46, 92, 255);
        Color32 field2 = new Color32(44, 34, 78, 255);
        Color32 ruby = new Color32(126, 34, 42, 255);
        Color32 gold = new Color32(168, 132, 56, 255);
        Color32 emerald = new Color32(38, 84, 74, 255);
        Color32 sky = new Color32(64, 104, 168, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = ((x / 64 + y / 64) % 2 == 0) ? field : field2;
                float v = .86f + Mathf.PerlinNoise(x * .01f, y * .01f) * .28f;
                px[y * w + x] = new Color32((byte)Mathf.Clamp(c.r * v, 0, 255),
                                            (byte)Mathf.Clamp(c.g * v, 0, 255),
                                            (byte)Mathf.Clamp(c.b * v, 0, 255), 255);
            }

        // diamond lattice
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d1 = Mathf.Repeat((x + y) * .5f, 52f);
                float d2 = Mathf.Repeat((x - y) * .5f, 52f);
                if (d1 < 5f || d2 < 5f) px[y * w + x] = lead;
            }

        void Disc(int cx, int cy, int r, Color32 inner, Color32 ring, int ringW)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    int dx = x - cx, dy = y - cy;
                    int d = (int)Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    if (d > r - ringW) { px[y * w + x] = ring; continue; }
                    float shade = .92f + (float)rng.NextDouble() * .16f;
                    px[y * w + x] = new Color32((byte)Mathf.Clamp(inner.r * shade, 0, 255),
                                                (byte)Mathf.Clamp(inner.g * shade, 0, 255),
                                                (byte)Mathf.Clamp(inner.b * shade, 0, 255), 255);
                }
        }

        // head rose
        Disc(w / 2, 230, 178, ruby, gold, 14);
        Disc(w / 2, 230, 96, sky, gold, 10);
        Disc(w / 2, 230, 34, gold, lead, 6);
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.PI * 2f * i / 8f;
            for (int t = 100; t < 168; t++)
            {
                int x = w / 2 + (int)(Mathf.Sin(a) * t);
                int y = 230 + (int)(Mathf.Cos(a) * t);
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                px[y * w + x] = lead;
                px[Mathf.Clamp(y + 1, 0, h - 1) * w + x] = lead;
            }
        }

        // three medallions down the light
        for (int i = 0; i < 3; i++)
        {
            int cy = 560 + i * 300;
            Disc(w / 2, cy, 118, ruby, gold, 12);
            Disc(w / 2, cy, 74, emerald, gold, 9);
            Disc(w / 2, cy, 26, gold, lead, 5);
            for (int s = 0; s < 6; s++)
            {
                float a = Mathf.PI * 2f * s / 6f + i;
                for (int t = 78; t < 112; t++)
                {
                    int x = w / 2 + (int)(Mathf.Sin(a) * t);
                    int y = cy + (int)(Mathf.Cos(a) * t);
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    px[y * w + x] = lead;
                }
            }
        }

        // border band of alternating ruby and gold
        int band = 66;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (x >= band && x < w - band && y >= band / 2 && y < h - band / 2) continue;
                bool edge = x < band || x >= w - band || y < band / 2 || y >= h - band / 2;
                if (!edge) continue;
                int cell = (x / 46 + y / 46) % 2;
                px[y * w + x] = cell == 0 ? ruby : gold;
                if (x % 46 < 4 || y % 46 < 4) px[y * w + x] = lead;
            }

        for (int i = 0; i < 6000; i++)
        {
            int x = rng.Next(w), y = rng.Next(h);
            var c = px[y * w + x];
            float k = .9f + (float)rng.NextDouble() * .12f;
            px[y * w + x] = new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
        }
    }
}
