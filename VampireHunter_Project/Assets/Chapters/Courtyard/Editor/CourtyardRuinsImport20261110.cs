using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Imports the three newly supplied ruin assets into the independent demo.
// ancient-ruin-c ships only as .glb, which Unity 2022.3 cannot import natively,
// so its mesh is decoded directly from the glTF buffer and saved as a mesh asset.
public static class CourtyardRuinsImport20261110
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/CourtyardRuins20261110";
    const string EvidenceDir = "Evidence/courtyard-ruins-20261110";
    const int ShotWidth = 1280;
    const int ShotHeight = 960;
    static readonly StringBuilder Report = new StringBuilder();
    static int failures;

    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(EvidenceDir);
            Report.AppendLine("Unity " + Application.unityVersion + " | URP Lit | source " + Root);
            Report.AppendLine("run " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            AssetDatabase.Refresh();

            Attempt("ancient-ruin-c", ImportAncientRuinC);
            Attempt("ruined-elden-ring-church", ImportEldenRingChurch);
            Attempt("ancient-ruins-pack", ImportAncientRuinsPack);

            AssetDatabase.SaveAssets();
            Report.AppendLine(failures == 0 ? "RESULT PASS assets=3" : "RESULT FAIL count=" + failures);
            File.WriteAllText(Path.Combine(EvidenceDir, "import-report.txt"), Report.ToString());
            Debug.Log(Report.ToString());
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }
        catch (Exception e)
        {
            Report.AppendLine("FATAL " + e);
            try { File.WriteAllText(Path.Combine(EvidenceDir, "import-report.txt"), Report.ToString()); } catch { }
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static void Attempt(string label, Action body)
    {
        try { body(); }
        catch (Exception e)
        {
            failures++;
            Report.AppendLine("FAIL " + label + " | " + e.Message);
            Debug.LogException(e);
        }
    }

    // ---------- assets ----------

    static void ImportAncientRuinC()
    {
        string folder = Root + "/ancient-ruin-c";
        string source = Directory.GetFiles(folder + "/source", "*.glb").Single().Replace('\\', '/');
        string texDir = folder + "/textures";
        string colorPath = Directory.GetFiles(texDir, "Color_*.jpeg").Single().Replace('\\', '/');
        string normalPath = Directory.GetFiles(texDir, "NormalGL_*.jpeg").Single().Replace('\\', '/');
        string metalPath = Directory.GetFiles(texDir, "ORM_*channels=B.jpeg").Single().Replace('\\', '/');
        string roughPath = Directory.GetFiles(texDir, "ORM_*channels=G.jpeg").Single().Replace('\\', '/');

        var color = LoadTexture(colorPath, true, false, false);
        var normal = LoadTexture(normalPath, false, true, false);
        var ms = PackMetallicSmoothness(texDir, metalPath, roughPath, "ancient-ruin-c_MetallicSmoothness");
        var material = MakeLit(folder, "ancient-ruin-c_URP", color, normal, ms);

        var mesh = LoadGlbMesh(source);
        string meshPath = folder + "/ancient-ruin-c_Mesh.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        var savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        var go = new GameObject("ancient-ruin-c");
        go.AddComponent<MeshFilter>().sharedMesh = savedMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        string prefabPath = folder + "/ancient-ruin-c_URP.prefab";
        SavePrefab(go, prefabPath);

        Report.AppendLine("PASS ancient-ruin-c | glb-mesh vertices=" + savedMesh.vertexCount +
                          " triangles=" + (savedMesh.triangles.Length / 3) + " bounds=" + savedMesh.bounds.size.ToString("F3") +
                          " | URP material + prefab + " + RenderViews(prefabPath, "ancient-ruin-c") + " previews");
    }

    static void ImportEldenRingChurch()
    {
        string folder = Root + "/ruined-elden-ring-church";
        string texDir = folder + "/textures";
        var mats = new Dictionary<string, Material>();
        mats["trimsheet"] = MakeLit(folder, "Church_Trimsheet_URP",
            LoadTexture(Find(texDir, "Church_Trimsheet_Diffuse"), true, false, false),
            LoadTexture(Find(texDir, "Church_Trimsheet_Normal"), false, true, false),
            PackMetallicSmoothness(texDir, null, Find(texDir, "Church_Trimsheet_Roughness"), "Church_Trimsheet_MetallicSmoothness"));
        mats["ground"] = MakeLit(folder, "Church_Ground_URP",
            LoadTexture(Find(texDir, "Church_Ground_Diffuse"), true, false, false),
            LoadTexture(Find(texDir, "Church_Ground_Normal"), false, true, false),
            PackMetallicSmoothness(texDir, Find(texDir, "Church_Ground_Metallic"), Find(texDir, "Church_Ground_Roughness"), "Church_Ground_MetallicSmoothness"));
        mats["pillar"] = MakeLit(folder, "Pillar_Fence_URP",
            LoadTexture(Find(texDir, "Pillar_Fence_Diffuse"), true, false, false),
            LoadTexture(Find(texDir, "Pillar_Fence_Normal"), false, true, false),
            PackMetallicSmoothness(texDir, Find(texDir, "Pillar_Fence_Metallic"), Find(texDir, "Pillar_Fence_Roughness"), "Pillar_Fence_MetallicSmoothness"));
        mats["rocks"] = MakeLit(folder, "Rocks_Tilemap_URP",
            LoadTexture(Find(texDir, "Rocks_Tilemap_Diffuse"), true, false, false),
            LoadTexture(Find(texDir, "Rocks_Tilemap_Normal"), false, true, false),
            PackMetallicSmoothness(texDir, null, Find(texDir, "Rocks_Tilemap_Roughness"), "Rocks_Tilemap_MetallicSmoothness"));

        Func<string, string, Material> pick = (materialName, objectName) =>
        {
            string m = (materialName ?? "").ToLowerInvariant();
            string o = (objectName ?? "").ToLowerInvariant();
            if (m.Contains("trim")) return mats["trimsheet"];
            if (m.Contains("ground") || m.Contains("floor")) return mats["ground"];
            if (m.Contains("fence") || m.Contains("pillar")) return mats["pillar"];
            if (m.Contains("rock") || m.Contains("wall")) return mats["rocks"];
            if (o.Contains("pillar") || o.Contains("fence")) return mats["pillar"];
            if (o.Contains("rock") || o.Contains("wall")) return mats["rocks"];
            if (o.Contains("ground") || o.Contains("floor")) return mats["ground"];
            return mats["trimsheet"];
        };

        string fbx = Directory.GetFiles(folder + "/source", "*.fbx").Single().Replace('\\', '/');
        string prefabPath = folder + "/ruined-elden-ring-church_URP.prefab";
        var stats = BuildFbxPrefab(fbx, "ruined-elden-ring-church", prefabPath, pick);
        Report.AppendLine("PASS ruined-elden-ring-church | fbx meshes=" + stats.meshes + " vertices=" + stats.vertices +
                          " triangles=" + stats.triangles + " bounds=" + stats.bounds.ToString("F3") + " | " + stats.materialLog +
                          " | URP materials + prefab + " + RenderViews(prefabPath, "ruined-elden-ring-church") + " previews");
    }

    static void ImportAncientRuinsPack()
    {
        string folder = Root + "/ancient-ruins-pack";
        string texDir = folder + "/textures";
        var walls = MakeLit(folder, "AncientRuins_Walls_URP",
            LoadTexture(Find(texDir, "Walls1Color"), true, false, false), null,
            PackMetallicSmoothness(texDir, null, Find(texDir, "Wall1Roughness"), "Walls1_MetallicSmoothness"));
        var pillars = MakeLit(folder, "AncientRuins_Pillars_URP",
            LoadTexture(Find(texDir, "Pilar1Color"), true, false, false), null,
            PackMetallicSmoothness(texDir, null, Find(texDir, "Pilar1Roughness"), "Pilar1_MetallicSmoothness"));

        // Source material names are only "Estructura1" (walls and bricks) and
        // "Material.001" (pillars); the object name is the more reliable signal.
        Func<string, string, Material> pick = (materialName, objectName) =>
        {
            string m = (materialName ?? "").ToLowerInvariant();
            string o = (objectName ?? "").ToLowerInvariant();
            if (m.Contains("estructura") || m.Contains("wall") || m.Contains("brick")) return walls;
            if (m.Contains("material") || m.Contains("pilar") || m.Contains("pillar")) return pillars;
            if (o.Contains("wall") || o.Contains("brick") || o.Contains("ruin")) return walls;
            return pillars;
        };

        string fbx = folder + "/source/RuinsPack.fbx";
        string prefabPath = folder + "/ancient-ruins-pack_URP.prefab";
        var stats = BuildFbxPrefab(fbx, "ancient-ruins-pack", prefabPath, pick);
        int shots = int.Parse(RenderViews(prefabPath, "ancient-ruins-pack"))
                    + int.Parse(RenderDetail(prefabPath, "ancient-ruins-pack", "Pillar1"))
                    + int.Parse(RenderDetail(prefabPath, "ancient-ruins-pack", "Wall2"));
        Report.AppendLine("PASS ancient-ruins-pack | fbx meshes=" + stats.meshes + " vertices=" + stats.vertices +
                          " triangles=" + stats.triangles + " bounds=" + stats.bounds.ToString("F3") + " | " + stats.materialLog +
                          " | URP materials + prefab + " + shots + " previews");
    }

    // ---------- model helpers ----------

    struct ModelStats
    {
        public int meshes;
        public long vertices;
        public long triangles;
        public Vector3 bounds;
        public string materialLog;
    }

    static ModelStats BuildFbxPrefab(string fbxPath, string modelName, string prefabPath,
        Func<string, string, Material> pick)
    {
        // Slot names only exist while the model imports its own materials, so probe with
        // the standard import once and then switch back to no-material mode.
        var importer = (ModelImporter)AssetImporter.GetAtPath(fbxPath);
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();
        var probe = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (probe == null) throw new Exception("FBX not loaded: " + fbxPath);
        var probeRenderers = probe.GetComponentsInChildren<Renderer>();
        var slotNames = probeRenderers.Select(r => r.sharedMaterials.Select(m => m ? m.name : "").ToArray()).ToArray();

        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.isReadable = false;
        importer.SaveAndReimport();

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        var instance = UnityEngine.Object.Instantiate(model);
        instance.name = modelName;
        var renderers = instance.GetComponentsInChildren<Renderer>();
        var log = new List<string>();
        for (int i = 0; i < renderers.Length; i++)
        {
            var names = i < slotNames.Length ? slotNames[i] : new string[0];
            var assigned = new Material[renderers[i].sharedMaterials.Length];
            var used = new List<string>();
            for (int k = 0; k < assigned.Length; k++)
            {
                string slot = names.Length == 0 ? "" : names[Mathf.Min(k, names.Length - 1)];
                assigned[k] = pick(slot, renderers[i].name);
                used.Add((string.IsNullOrEmpty(slot) ? "(unnamed)" : slot) + "->" + assigned[k].name);
            }
            renderers[i].sharedMaterials = assigned;
            log.Add(renderers[i].name + ": " + string.Join(", ", used));
        }
        SavePrefab(instance, prefabPath);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var prefabRenderers = prefab.GetComponentsInChildren<Renderer>();
        var filters = prefab.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh).Select(f => f.sharedMesh).Distinct().ToArray();
        var b = prefabRenderers[0].bounds;
        foreach (var r in prefabRenderers) b.Encapsulate(r.bounds);
        return new ModelStats
        {
            meshes = filters.Length,
            vertices = filters.Sum(m => (long)m.vertexCount),
            triangles = filters.Sum(m => (long)m.triangles.Length / 3),
            bounds = b.size,
            materialLog = string.Join(" ; ", log)
        };
    }

    static void SavePrefab(GameObject go, string path)
    {
        AssetDatabase.DeleteAsset(path);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
    }

    // ---------- glb ----------

    public static Mesh LoadGlbMesh(string glbPath)
    {
        var json = LoadGlbJson(glbPath, out var bin, out var binOffset);
        var views = (List<object>)json["bufferViews"];
        var accessors = (List<object>)json["accessors"];
        var meshes = (List<object>)json["meshes"];
        var nodes = (List<object>)json["nodes"];

        var chunks = new List<CombineInstance>();
        var materials = new List<int>();
        foreach (var nodeObj in nodes)
        {
            var node = (Dictionary<string, object>)nodeObj;
            if (!node.ContainsKey("mesh")) continue;
            var meshJson = (Dictionary<string, object>)meshes[ToInt(node["mesh"])];
            foreach (var primObj in (List<object>)meshJson["primitives"])
            {
                var prim = (Dictionary<string, object>)primObj;
                var attrs = (Dictionary<string, object>)prim["attributes"];
                var mesh = BuildPrimitive(bin, binOffset, views, accessors, attrs, prim);
                chunks.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                materials.Add(prim.ContainsKey("material") ? ToInt(prim["material"]) : 0);
            }
        }
        if (chunks.Count == 0) throw new Exception("GLB has no mesh primitives");
        var combined = new Mesh { name = Path.GetFileNameWithoutExtension(glbPath) };
        combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combined.CombineMeshes(chunks.ToArray(), true, false);
        combined.RecalculateBounds();
        return combined;
    }

    static Mesh BuildPrimitive(byte[] bin, int binOffset, List<object> views, List<object> accessors,
        Dictionary<string, object> attrs, Dictionary<string, object> prim)
    {
        var posAcc = (Dictionary<string, object>)accessors[ToInt(attrs["POSITION"])];
        int count = ToInt(posAcc["count"]);
        var positions = ReadFloats(bin, binOffset, views, posAcc, 3);
        var normals = attrs.ContainsKey("NORMAL")
            ? ReadFloats(bin, binOffset, views, (Dictionary<string, object>)accessors[ToInt(attrs["NORMAL"])], 3)
            : null;
        var uvs = attrs.ContainsKey("TEXCOORD_0")
            ? ReadFloats(bin, binOffset, views, (Dictionary<string, object>)accessors[ToInt(attrs["TEXCOORD_0"])], 2)
            : null;
        if (!prim.ContainsKey("indices")) throw new Exception("Non-indexed primitive is not supported");

        var indices = ReadIndices(bin, binOffset, views, (Dictionary<string, object>)accessors[ToInt(prim["indices"])]);

        var verts = new Vector3[count];
        var nrm = new Vector3[count];
        var uv = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            // glTF is right-handed with -Z forward; Unity is left-handed. Mirror X and
            // flip winding below so faces keep facing outward.
            verts[i] = new Vector3(-positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
            if (normals != null) nrm[i] = new Vector3(-normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
            if (uvs != null) uv[i] = new Vector2(uvs[i * 2], uvs[i * 2 + 1]);
        }
        var tris = new int[indices.Length];
        for (int t = 0; t + 2 < indices.Length; t += 3)
        {
            tris[t] = indices[t];
            tris[t + 1] = indices[t + 2];
            tris[t + 2] = indices[t + 1];
        }

        var mesh = new Mesh { name = "ancient-ruin-c", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        if (normals != null) mesh.SetNormals(nrm);
        if (uvs != null) mesh.SetUVs(0, uv);
        mesh.SetTriangles(tris, 0, true);
        return mesh;
    }

    public static Dictionary<string, object> LoadGlbJson(string path, out byte[] bytes, out int binOffset)
    {
        bytes = File.ReadAllBytes(path);
        if (BitConverter.ToUInt32(bytes, 0) != 0x46546C67) throw new Exception("Not a GLB file: " + path);
        int p = 12;
        Dictionary<string, object> json = null;
        binOffset = -1;
        while (p + 8 <= bytes.Length)
        {
            int chunkLength = BitConverter.ToInt32(bytes, p);
            int chunkType = BitConverter.ToInt32(bytes, p + 4);
            if (chunkType == 0x4E4F534A)
                json = (Dictionary<string, object>)ParseJson(Encoding.UTF8.GetString(bytes, p + 8, chunkLength));
            else if (chunkType == 0x004E4942)
                binOffset = p + 8;
            p += 8 + chunkLength;
        }
        if (json == null || binOffset < 0) throw new Exception("GLB missing JSON or BIN chunk: " + path);
        return json;
    }

    public static float[] ReadFloats(byte[] bin, int binOffset, List<object> views, Dictionary<string, object> accessor, int comps)
    {
        int viewIndex = ToInt(accessor["bufferView"]);
        int componentType = ToInt(accessor["componentType"]);
        if (componentType != 5126) throw new Exception("Unsupported accessor componentType " + componentType);
        int count = ToInt(accessor["count"]);
        int accessorOffset = accessor.ContainsKey("byteOffset") ? ToInt(accessor["byteOffset"]) : 0;
        var view = (Dictionary<string, object>)views[viewIndex];
        int viewOffset = view.ContainsKey("byteOffset") ? ToInt(view["byteOffset"]) : 0;
        int stride = view.ContainsKey("byteStride") ? ToInt(view["byteStride"]) : comps * 4;
        int start = binOffset + viewOffset + accessorOffset;
        var result = new float[count * comps];
        for (int k = 0; k < count; k++)
            for (int c = 0; c < comps; c++)
                result[k * comps + c] = BitConverter.ToSingle(bin, start + k * stride + c * 4);
        return result;
    }

    public static int[] ReadIndices(byte[] bin, int binOffset, List<object> views, Dictionary<string, object> accessor)
    {
        int viewIndex = ToInt(accessor["bufferView"]);
        int componentType = ToInt(accessor["componentType"]);
        int count = ToInt(accessor["count"]);
        int accessorOffset = accessor.ContainsKey("byteOffset") ? ToInt(accessor["byteOffset"]) : 0;
        var view = (Dictionary<string, object>)views[viewIndex];
        int viewOffset = view.ContainsKey("byteOffset") ? ToInt(view["byteOffset"]) : 0;
        int start = binOffset + viewOffset + accessorOffset;
        var result = new int[count];
        int size = componentType == 5125 ? 4 : componentType == 5123 ? 2 : componentType == 5121 ? 1 : 0;
        if (size == 0) throw new Exception("Unsupported index componentType " + componentType);
        for (int k = 0; k < count; k++)
            result[k] = size == 4 ? (int)BitConverter.ToUInt32(bin, start + k * 4)
                : size == 2 ? BitConverter.ToUInt16(bin, start + k * 2)
                : bin[start + k];
        return result;
    }

    // ---------- json ----------

    static object ParseJson(string s)
    {
        int i = 0;
        return ParseJsonValue(s, ref i);
    }

    static object ParseJsonValue(string s, ref int i)
    {
        SkipWhitespace(s, ref i);
        char c = s[i];
        if (c == '{')
        {
            i++;
            var dict = new Dictionary<string, object>();
            SkipWhitespace(s, ref i);
            if (s[i] == '}') { i++; return dict; }
            while (true)
            {
                SkipWhitespace(s, ref i);
                string key = ParseJsonString(s, ref i);
                SkipWhitespace(s, ref i);
                if (s[i] != ':') throw new Exception("JSON: expected ':' at " + i);
                i++;
                dict[key] = ParseJsonValue(s, ref i);
                SkipWhitespace(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return dict; }
                throw new Exception("JSON: expected ',' or '}' at " + i);
            }
        }
        if (c == '[')
        {
            i++;
            var list = new List<object>();
            SkipWhitespace(s, ref i);
            if (s[i] == ']') { i++; return list; }
            while (true)
            {
                list.Add(ParseJsonValue(s, ref i));
                SkipWhitespace(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return list; }
                throw new Exception("JSON: expected ',' or ']' at " + i);
            }
        }
        if (c == '"') return ParseJsonString(s, ref i);
        if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
        if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
        if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
        int start = i;
        while (i < s.Length && ("+-0123456789.eE".IndexOf(s[i]) >= 0)) i++;
        if (start == i) throw new Exception("JSON: unexpected character at " + i);
        return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
    }

    static string ParseJsonString(string s, ref int i)
    {
        if (s[i] != '"') throw new Exception("JSON: expected string at " + i);
        i++;
        var sb = new StringBuilder();
        while (true)
        {
            char c = s[i++];
            if (c == '"') return sb.ToString();
            if (c != '\\') { sb.Append(c); continue; }
            char e = s[i++];
            switch (e)
            {
                case '"': sb.Append('"'); break;
                case '\\': sb.Append('\\'); break;
                case '/': sb.Append('/'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'u':
                    sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 4;
                    break;
                default: throw new Exception("JSON: bad escape \\" + e);
            }
        }
    }

    static void SkipWhitespace(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
    }

    public static int ToInt(object o) => (int)(double)o;

    // ---------- textures and materials ----------

    static string Find(string dir, string token)
    {
        var hit = Directory.GetFiles(dir, "*.png")
            .Where(f => Path.GetFileName(f).Contains(token) && !f.EndsWith("_MetallicSmoothness.png"))
            .ToArray();
        if (hit.Length != 1) throw new Exception("Expected one texture matching " + token + " in " + dir + ", found " + hit.Length);
        return hit[0].Replace('\\', '/');
    }

    static Texture2D LoadTexture(string path, bool srgb, bool normalMap, bool readable)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new Exception("Texture not imported: " + path);
        importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = srgb;
        importer.isReadable = readable;
        importer.mipmapEnabled = !readable;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D PackMetallicSmoothness(string dir, string metallicPath, string roughnessPath, string name)
    {
        var rough = LoadTexture(roughnessPath, false, false, true);
        var metal = metallicPath != null ? LoadTexture(metallicPath, false, false, true) : null;
        int w = rough.width, h = rough.height;
        var roughPix = rough.GetPixels32();
        var packed = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        var outPix = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int index = y * w + x;
                float r = roughPix[index].r / 255f;
                float m = metal != null ? metal.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h).r : 0f;
                outPix[index] = new Color32((byte)Mathf.RoundToInt(m * 255f), 0, 0, (byte)Mathf.RoundToInt((1f - r) * 255f));
            }
        packed.SetPixels32(outPix);
        packed.Apply();
        string path = (dir + "/" + name + ".png").Replace('\\', '/');
        File.WriteAllBytes(path, packed.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(packed);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material MakeLit(string folder, string name, Texture2D baseMap, Texture2D normalMap, Texture2D metallicSmoothness)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetTexture("_BaseMap", baseMap);
        material.SetColor("_BaseColor", Color.white);
        if (normalMap != null)
        {
            material.SetTexture("_BumpMap", normalMap);
            material.EnableKeyword("_NORMALMAP");
        }
        if (metallicSmoothness != null)
        {
            material.SetTexture("_MetallicGlossMap", metallicSmoothness);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Metallic", 1f);
            material.SetFloat("_Smoothness", 1f);
        }
        string path = folder + "/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ---------- preview ----------

    static string RenderViews(string prefabPath, string label)
    {
        var views = new[]
        {
            ("front", new Vector3(1f, 0.62f, -1f)),
            ("back", new Vector3(-1f, 0.55f, 1f)),
            ("low", new Vector3(0.12f, 0.16f, -1f))
        };
        var instance = InstantiatePrefab(prefabPath);
        var bounds = PrefabBounds(instance);
        foreach (var (name, direction) in views)
            RenderShot(instance, bounds, direction, label + "-" + name);
        UnityEngine.Object.DestroyImmediate(instance);
        return views.Length.ToString();
    }

    static string RenderDetail(string prefabPath, string label, string childName)
    {
        var instance = InstantiatePrefab(prefabPath);
        var child = instance.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == childName);
        if (child == null)
        {
            UnityEngine.Object.DestroyImmediate(instance);
            return "0";
        }
        var bounds = PrefabBounds(child.gameObject);
        RenderShot(instance, bounds, new Vector3(0.85f, 0.45f, -1f), label + "-detail-" + childName);
        UnityEngine.Object.DestroyImmediate(instance);
        return "1";
    }

    static GameObject InstantiatePrefab(string prefabPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) throw new Exception("Prefab missing: " + prefabPath);
        return (GameObject)UnityEngine.Object.Instantiate(prefab);
    }

    static Bounds PrefabBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new Exception("No renderers under " + root.name);
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    static void RenderShot(GameObject instance, Bounds bounds, Vector3 direction, string fileName)
    {
        float radius = Mathf.Max(0.0001f, bounds.extents.magnitude);

        var cameraObject = new GameObject("PreviewCamera");
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.10f, 0.11f, 0.13f);
        camera.fieldOfView = 36f;
        camera.allowHDR = true;
        camera.nearClipPlane = radius * 0.002f;
        camera.farClipPlane = radius * 40f;
        camera.transform.position = bounds.center + direction.normalized * radius * 3.1f;
        camera.transform.LookAt(bounds.center);

        var lights = new List<GameObject>();
        Action<float, float, float, float> addLight = (intensity, x, y, z) =>
        {
            var light = new GameObject("PreviewLight").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.transform.rotation = Quaternion.Euler(x, y, z);
            lights.Add(light.gameObject);
        };
        addLight(1.6f, 38f, -42f, 0f);
        addLight(0.9f, 12f, 150f, 0f);
        addLight(0.45f, 62f, 60f, 0f);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.60f, 0.62f, 0.67f);
        RenderSettings.fog = false;

        var rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var shot = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false, false);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        shot.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
        shot.Apply();
        File.WriteAllBytes(Path.Combine(EvidenceDir, fileName + ".png"), shot.EncodeToPNG());

        camera.targetTexture = null;
        RenderTexture.active = null;
        rt.Release();
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(shot);
        UnityEngine.Object.DestroyImmediate(cameraObject);
        foreach (var light in lights) UnityEngine.Object.DestroyImmediate(light);
    }
}
