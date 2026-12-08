using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Unity 2022.3 has no native glTF importer. This reads the six-prop GLB
// directly, preserves each node's mesh/material, and writes prefabs.
public static class StudyPropsImport
{
    const string Root = "Assets/Chapters/LibraryHall/ThirdParty/StudyProps20261207";
    const string Source = Root + "/source/6_medieval_fantasy_study_props.glb";
    const string Evidence = "Evidence/library-study-props-20261207";
    static readonly string[] Props = { "HourGlass", "CandleHolder", "CandleStand", "LockedBook", "Scale", "Globe" };

    static Dictionary<string, object> json;
    static byte[] bin;
    static int binOffset;
    static List<object> views, accessors, meshes, nodes, materials, images;
    static int[] parents;
    static readonly Dictionary<int, Material> materialCache = new Dictionary<int, Material>();

    [MenuItem("Vampire Demo/Import study props")]
    public static void Run()
    {
        Directory.CreateDirectory(Root + "/Meshes");
        Directory.CreateDirectory(Root + "/Materials");
        Directory.CreateDirectory(Root + "/Textures");
        Directory.CreateDirectory(Root + "/Prefabs");
        Directory.CreateDirectory(Evidence);
        AssetDatabase.Refresh();

        json = CourtyardRuinsImport20261110.LoadGlbJson(Source, out bin, out binOffset);
        views = (List<object>)json["bufferViews"];
        accessors = (List<object>)json["accessors"];
        meshes = (List<object>)json["meshes"];
        nodes = (List<object>)json["nodes"];
        materials = (List<object>)json["materials"];
        images = (List<object>)json["images"];
        parents = Enumerable.Repeat(-1, nodes.Count).ToArray();
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = (Dictionary<string, object>)nodes[i];
            if (!node.ContainsKey("children")) continue;
            foreach (var child in (List<object>)node["children"])
                parents[CourtyardRuinsImport20261110.ToInt(child)] = i;
        }

        var report = new StringBuilder();
        report.AppendLine("Unity " + Application.unityVersion + " | " + Source);
        report.AppendLine("run " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        foreach (var prop in Props)
        {
            int node = FindNode(prop);
            if (node < 0) throw new InvalidOperationException("Missing GLB node " + prop);
            int meshNode = FirstChildWithMesh(node);
            if (meshNode < 0) throw new InvalidOperationException("Missing mesh node under " + prop);
            int meshIndex = CourtyardRuinsImport20261110.ToInt(((Dictionary<string, object>)nodes[meshNode])["mesh"]);
            var primitive = (Dictionary<string, object>)((List<object>)((Dictionary<string, object>)meshes[meshIndex])["primitives"])[0];
            int materialIndex = primitive.ContainsKey("material")
                ? CourtyardRuinsImport20261110.ToInt(primitive["material"]) : 0;
            var mesh = BuildMesh(prop, primitive, WorldMatrix(meshNode));
            var material = BuildMaterial(materialIndex);
            var prefab = BuildPrefab(prop, mesh, material);
            report.AppendLine($"{prop}: verts={mesh.vertexCount} tris={mesh.triangles.Length / 3} " +
                $"material={material.name} bounds={mesh.bounds.size.ToString("F3")} prefab={prefab}");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        File.WriteAllText(Evidence + "/import-report.txt", report.ToString());
        Debug.Log("STUDY PROPS IMPORT PASS\n" + report);
    }

    static int FindNode(string name)
    {
        for (int i = 0; i < nodes.Count; i++)
            if (((Dictionary<string, object>)nodes[i]).TryGetValue("name", out var value) &&
                (value as string) == name) return i;
        return -1;
    }

    static int FirstChildWithMesh(int node)
    {
        var data = (Dictionary<string, object>)nodes[node];
        if (!data.ContainsKey("children")) return -1;
        foreach (var child in (List<object>)data["children"])
        {
            int index = CourtyardRuinsImport20261110.ToInt(child);
            if (((Dictionary<string, object>)nodes[index]).ContainsKey("mesh")) return index;
        }
        return -1;
    }

    static Matrix4x4 WorldMatrix(int index)
    {
        var local = LocalMatrix((Dictionary<string, object>)nodes[index]);
        return parents[index] < 0 ? local : WorldMatrix(parents[index]) * local;
    }

    static Matrix4x4 LocalMatrix(Dictionary<string, object> node)
    {
        if (node.ContainsKey("matrix"))
        {
            var values = (List<object>)node["matrix"];
            var matrix = new Matrix4x4();
            for (int column = 0; column < 4; column++)
                matrix.SetColumn(column, new Vector4(
                    (float)(double)values[column * 4],
                    (float)(double)values[column * 4 + 1],
                    (float)(double)values[column * 4 + 2],
                    (float)(double)values[column * 4 + 3]));
            return matrix;
        }
        var position = ReadVector(node, "translation", Vector3.zero);
        var rotation = ReadQuaternion(node);
        var scale = ReadVector(node, "scale", Vector3.one);
        return Matrix4x4.TRS(position, rotation, scale);
    }

    static Vector3 ReadVector(Dictionary<string, object> data, string key, Vector3 fallback)
    {
        if (!data.TryGetValue(key, out var raw)) return fallback;
        var values = (List<object>)raw;
        return new Vector3((float)(double)values[0], (float)(double)values[1], (float)(double)values[2]);
    }

    static Quaternion ReadQuaternion(Dictionary<string, object> data)
    {
        if (!data.TryGetValue("rotation", out var raw)) return Quaternion.identity;
        var values = (List<object>)raw;
        return new Quaternion((float)(double)values[0], (float)(double)values[1],
            (float)(double)values[2], (float)(double)values[3]);
    }

    static Mesh BuildMesh(string name, Dictionary<string, object> primitive, Matrix4x4 world)
    {
        var attributes = (Dictionary<string, object>)primitive["attributes"];
        var positions = CourtyardRuinsImport20261110.ReadFloats(bin, binOffset, views,
            (Dictionary<string, object>)accessors[CourtyardRuinsImport20261110.ToInt(attributes["POSITION"])], 3);
        int count = positions.Length / 3;
        var normals = attributes.ContainsKey("NORMAL")
            ? CourtyardRuinsImport20261110.ReadFloats(bin, binOffset, views,
                (Dictionary<string, object>)accessors[CourtyardRuinsImport20261110.ToInt(attributes["NORMAL"])], 3)
            : null;
        var uvs = attributes.ContainsKey("TEXCOORD_0")
            ? CourtyardRuinsImport20261110.ReadFloats(bin, binOffset, views,
                (Dictionary<string, object>)accessors[CourtyardRuinsImport20261110.ToInt(attributes["TEXCOORD_0"])], 2)
            : null;
        if (!primitive.ContainsKey("indices")) throw new InvalidOperationException("Non-indexed GLB primitive");
        var indices = CourtyardRuinsImport20261110.ReadIndices(bin, binOffset, views,
            (Dictionary<string, object>)accessors[CourtyardRuinsImport20261110.ToInt(primitive["indices"])]);

        var vertices = new Vector3[count];
        var normalArray = new Vector3[count];
        var uvArray = new Vector2[count];
        var normalMatrix = world.inverse.transpose;
        var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        for (int i = 0; i < count; i++)
        {
            var point = world.MultiplyPoint3x4(new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]));
            point.x = -point.x;
            vertices[i] = point;
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
            if (normals != null)
            {
                var normal = normalMatrix.MultiplyVector(new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2])).normalized;
                normal.x = -normal.x;
                normalArray[i] = normal;
            }
            if (uvs != null) uvArray[i] = new Vector2(uvs[i * 2], uvs[i * 2 + 1]);
        }
        // Each source mesh sits at a different showcase position; pivot at its
        // own base centre and convert centimetres to metres.
        var pivot = new Vector3((min.x + max.x) * .5f, min.y, (min.z + max.z) * .5f);
        for (int i = 0; i < count; i++) vertices[i] = (vertices[i] - pivot) * .01f;

        var triangles = new int[indices.Length];
        for (int i = 0; i + 2 < indices.Length; i += 3)
        {
            triangles[i] = indices[i];
            triangles[i + 1] = indices[i + 2];
            triangles[i + 2] = indices[i + 1];
        }

        var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        if (normals != null) mesh.SetNormals(normalArray);
        if (uvs != null) mesh.SetUVs(0, uvArray);
        mesh.SetTriangles(triangles, 0, true);
        if (normals == null) mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string path = Root + "/Meshes/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Material BuildMaterial(int index)
    {
        if (materialCache.TryGetValue(index, out var cached)) return cached;
        var data = (Dictionary<string, object>)materials[index];
        string name = data.TryGetValue("name", out var rawName) ? (string)rawName : "Material" + index;
        string path = Root + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        var pbr = data.TryGetValue("pbrMetallicRoughness", out var rawPbr)
            ? (Dictionary<string, object>)rawPbr : new Dictionary<string, object>();
        var baseColor = Color.white;
        if (pbr.TryGetValue("baseColorFactor", out var rawFactor))
        {
            var factor = (List<object>)rawFactor;
            baseColor = new Color((float)(double)factor[0], (float)(double)factor[1],
                (float)(double)factor[2], (float)(double)factor[3]);
        }
        float metallic = pbr.TryGetValue("metallicFactor", out var rawMetal) ? (float)(double)rawMetal : 1f;
        float roughness = pbr.TryGetValue("roughnessFactor", out var rawRough) ? (float)(double)rawRough : 1f;

        var baseTexture = LoadTexture(GetTextureIndex(pbr, "baseColorTexture"), true, false, name + "_Base");
        var normalTexture = LoadTexture(GetTextureIndex(data, "normalTexture"), false, true, name + "_Normal");
        var emissiveTexture = LoadTexture(GetTextureIndex(data, "emissiveTexture"), true, false, name + "_Emissive");
        // The source marks every material alpha-blended; only the hourglass is
        // actually transparent. The rest stay opaque to avoid sorting artefacts.
        bool glass = name == "Hour_Glass";

        material.SetColor("_BaseColor", glass ? new Color(.62f, .78f, .88f, .28f) : baseColor);
        material.SetFloat("_Metallic", glass ? 0f : metallic);
        material.SetFloat("_Smoothness", glass ? .95f : 1f - roughness);
        material.SetFloat("_Cull", 0f);
        if (baseTexture && !glass) material.SetTexture("_BaseMap", baseTexture);
        if (normalTexture)
        {
            material.SetTexture("_BumpMap", normalTexture);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale", 1f);
        }
        if (emissiveTexture)
        {
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", emissiveTexture);
            material.SetColor("_EmissionColor", Color.white * 1.5f);
        }
        if (glass)
        {
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.renderQueue = (int)RenderQueue.Transparent;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        EditorUtility.SetDirty(material);
        materialCache[index] = material;
        return material;
    }

    static int GetTextureIndex(Dictionary<string, object> data, string key)
    {
        if (!data.TryGetValue(key, out var raw)) return -1;
        var texture = (Dictionary<string, object>)raw;
        return texture.TryGetValue("index", out var index)
            ? CourtyardRuinsImport20261110.ToInt(index) : -1;
    }

    static Texture2D LoadTexture(int imageIndex, bool sRGB, bool normal, string name)
    {
        if (imageIndex < 0) return null;
        var image = (Dictionary<string, object>)images[imageIndex];
        if (!image.ContainsKey("bufferView")) return null;
        int viewIndex = CourtyardRuinsImport20261110.ToInt(image["bufferView"]);
        var view = (Dictionary<string, object>)views[viewIndex];
        int viewOffset = view.ContainsKey("byteOffset") ? CourtyardRuinsImport20261110.ToInt(view["byteOffset"]) : 0;
        int length = CourtyardRuinsImport20261110.ToInt(view["byteLength"]);
        int imageOffset = image.ContainsKey("byteOffset") ? CourtyardRuinsImport20261110.ToInt(image["byteOffset"]) : 0;
        var encoded = new byte[length];
        Array.Copy(bin, binOffset + viewOffset + imageOffset, encoded, 0, length);

        var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!decoded.LoadImage(encoded)) throw new InvalidOperationException("Unable to decode " + name);
        string path = Root + "/Textures/" + name + ".png";
        File.WriteAllBytes(path, decoded.EncodeToPNG());
        Object.DestroyImmediate(decoded);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = sRGB;
        importer.maxTextureSize = 512;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static GameObject BuildPrefab(string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        string path = Root + "/Prefabs/" + name + ".prefab";
        AssetDatabase.DeleteAsset(path);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }
}
