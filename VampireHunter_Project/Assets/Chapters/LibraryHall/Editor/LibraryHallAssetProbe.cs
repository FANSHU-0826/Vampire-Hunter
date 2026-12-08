using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class LibraryHallAssetProbe
{
    const string Out = "Evidence/library-hall-v1-20261117/asset-probe.txt";

    [MenuItem("Tools/Library Hall/Probe Reusable Assets")]
    public static void Run()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Out));
        var lines = new List<string>();
        lines.Add("Unity " + Application.unityVersion + "  graphics=" + GraphicsSettings.currentRenderPipeline);
        lines.Add("--- FBX sub assets ---");

        string[] fbx =
        {
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/gothic-architectural-structures/source/GothicStructures.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/stone-pillar/source/StonePillar_low.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/balustrade-arch-stone/source/Balustrada 3 low.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Ivy20261111/low-poly-ivy.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/NewAssets20261111/hooded-figure-statue/source/model.glb",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/stone-stairs/source/model.dae",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Window_1.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Window_2.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Window_3.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Door_Round.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Bonfire_Lit.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Bench_1.fbx",
            "Assets/Chapters/Courtyard/ThirdParty/Props20261111/FBX/Crate.fbx"
        };

        foreach (var path in fbx)
        {
            if (!File.Exists(path))
            {
                lines.Add("[missing] " + path);
                continue;
            }
            lines.Add("== " + path);
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is GameObject go)
                {
                    var bounds = Measure(go);
                    lines.Add(string.Format("   GO  {0}  size=({1:F2},{2:F2},{3:F2})",
                        go.name, bounds.size.x, bounds.size.y, bounds.size.z));
                }
                else if (asset is Mesh mesh)
                {
                    lines.Add(string.Format("   MESH {0}  verts={1} size={2}", mesh.name,
                        mesh.vertexCount, mesh.bounds.size.ToString("F2")));
                }
            }
        }

        lines.Add("--- prefab bounds ---");
        string[] prefabs =
        {
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/prefabs/gothic-architectural-structures.prefab",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/prefabs/stone-pillar.prefab",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/prefabs/balustrade-arch-stone.prefab",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/prefabs/gothic-arch-bay.prefab",
            "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/prefabs/stone-stairs-fit.prefab",
            "Assets/Chapters/Courtyard/ThirdParty/NewAssets20261111/prefabs/hooded-figure-statue.prefab",
            "Assets/Chapters/Courtyard/ThirdParty/Ivy20261111/low-poly-ivy.prefab",
            "Assets/Demo/Characters/Hunter/Torch/Hunter_TorchVisual.prefab"
        };
        foreach (var path in prefabs)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { lines.Add("[missing] " + path); continue; }
            var b = Measure(prefab);
            lines.Add(string.Format("{0}  size=({1:F2},{2:F2},{3:F2}) minY={4:F2} children={5}",
                Path.GetFileNameWithoutExtension(path), b.size.x, b.size.y, b.size.z, b.min.y,
                prefab.GetComponentsInChildren<Renderer>(true).Length));
        }

        lines.Add("--- materials sharing base maps ---");
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Chapters/Courtyard/Materials", "Assets/Demo/Environment/Materials" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m || !m.HasProperty("_BaseMap")) continue;
            var tex = m.GetTexture("_BaseMap");
            lines.Add(string.Format("{0} shader={1} tex={2} color={3}", Path.GetFileName(p), m.shader.name,
                tex ? tex.name : "none", m.color));
        }

        lines.Add("--- expanse/terrain textures usable for stone ---");
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var n = Path.GetFileName(p).ToLowerInvariant();
            if (n.Contains("stone") || n.Contains("cobble") || n.Contains("brick") || n.Contains("wood") ||
                n.Contains("marble") || n.Contains("slate"))
                lines.Add("   " + p);
        }

        File.WriteAllLines(Out, lines);
        Debug.Log("PROBE WROTE " + Out + "\n" + string.Join("\n", lines.Take(400)));
        EditorApplication.Exit(0);
    }

    static Bounds Measure(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }
}
