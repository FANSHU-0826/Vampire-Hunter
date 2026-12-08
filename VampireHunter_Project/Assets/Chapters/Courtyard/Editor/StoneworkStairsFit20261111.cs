using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// The imported stone-stairs asset has ~45–49 degree flights, which Unity's default 45 degree
// navmesh agent cannot bake, so the upper floor stays unreachable. This stretches each flight
// along the stair axis (keeping every riser height) and trims the mid landing so both flights
// fall to about 40 degrees, then saves a fitted mesh + prefab used by the courtyard generator.
public static class StoneworkStairsFit20261111
{
    const string Root = "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/";
    const string OutDir = "Evidence/courtyard-full-rebuild-20261110/";

    // Source walk landmarks measured from the DAE (model space, metres).
    const float UpperStart = -4.94f, UpperEnd = -.55f;
    const float LandingEnd = 4.93f;
    const float LowerEnd = 9.04f;
    // Target run at scale 0.7: upper 4.4 m, landing 2.0 m, lower 3.8 m (world metres).
    const float Sz = .70f;

    [MenuItem("Vampire Demo/Fit Courtyard Stone Stairs")]
    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        var log = new StringBuilder();

        string prefabPath = Root + "prefabs/stone-stairs.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (!prefab) { Fail("missing " + prefabPath, log); return; }
        var mf = prefab.GetComponentInChildren<MeshFilter>();
        if (!mf || !mf.sharedMesh) { Fail("no mesh in " + prefabPath, log); return; }

        var srcMesh = mf.sharedMesh;
        string srcPath = AssetDatabase.GetAssetPath(srcMesh);
        var imp = (ModelImporter)AssetImporter.GetAtPath(srcPath);
        if (imp && !imp.isReadable) { imp.isReadable = true; imp.SaveAndReimport(); }

        var verts = srcMesh.vertices;
        float zMin = verts.Min(v => v.z), zMax = verts.Max(v => v.z);
        float upperRun = 4.4f / Sz, landingRun = 2.0f / Sz, lowerRun = 3.8f / Sz;
        float upperK = upperRun / (UpperEnd - UpperStart);
        float landingK = landingRun / (LandingEnd - UpperEnd);
        float lowerK = lowerRun / (LowerEnd - LandingEnd);
        float upperStop = UpperStart + upperRun;
        float landingStop = upperStop + landingRun;
        float lowerStop = landingStop + lowerRun;
        float tailShift = lowerStop - LowerEnd;

        for (int i = 0; i < verts.Length; i++)
        {
            float z = verts[i].z, nz = z;
            if (z <= UpperStart) nz = z;
            else if (z <= UpperEnd) nz = UpperStart + (z - UpperStart) * upperK;
            else if (z <= LandingEnd) nz = upperStop + (z - UpperEnd) * landingK;
            else if (z <= LowerEnd) nz = landingStop + (z - LandingEnd) * lowerK;
            else nz = z + tailShift;
            verts[i].z = nz;
        }

        var mesh = new Mesh { name = "stone-stairs-fit_Mesh", indexFormat = srcMesh.indexFormat };
        mesh.vertices = verts;
        mesh.triangles = srcMesh.triangles;
        if (srcMesh.normals != null) mesh.normals = srcMesh.normals;
        if (srcMesh.uv != null) mesh.uv = srcMesh.uv;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        string meshPath = Root + "prefabs/stone-stairs-fit_Mesh.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        var go = new GameObject("stone-stairs-fit");
        go.AddComponent<MeshFilter>().sharedMesh = saved;
        var mr = go.AddComponent<MeshRenderer>();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "materials/StoneStairs.mat");
        mr.sharedMaterial = mat;
        go.isStatic = true;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;

        string outPrefab = Root + "prefabs/stone-stairs-fit.prefab";
        AssetDatabase.DeleteAsset(outPrefab);
        PrefabUtility.SaveAsPrefabAsset(go, outPrefab);
        UnityEngine.Object.DestroyImmediate(go);

        var b = saved.bounds;
        log.AppendLine("stone-stairs-fit " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        log.AppendLine("  source z " + zMin.ToString("F2") + ".." + zMax.ToString("F2") +
                       " -> walk runs upper " + (upperRun * Sz).ToString("F2") + "m landing " +
                       (landingRun * Sz).ToString("F2") + "m lower " + (lowerRun * Sz).ToString("F2") + "m at scale " + Sz);
        log.AppendLine("  fitted bounds=" + b.size + " minY=" + b.min.y.ToString("F2"));
        log.AppendLine("  world walk: platform south z=" + (25.8f - 4.94f * Sz).ToString("F2") +
                       " .. upper end z=" + (25.8f - 9.87f * Sz - upperStop * Sz).ToString("F2") +
                       " .. landing end z=" + (25.8f - 9.87f * Sz - landingStop * Sz).ToString("F2") +
                       " .. toe z=" + (25.8f - 9.87f * Sz - lowerStop * Sz).ToString("F2"));
        log.AppendLine("  slopes upper=" + (Mathf.Atan(4.98f / upperRun) * Mathf.Rad2Deg).ToString("F1") +
                       " deg lower=" + (Mathf.Atan(4.15f / lowerRun) * Mathf.Rad2Deg).ToString("F1") + " deg");
        File.WriteAllText(OutDir + "stonework-stairs-fit.txt", log.ToString());
        Debug.Log(log.ToString());
        AssetDatabase.SaveAssets();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Fail(string message, StringBuilder log)
    {
        log.AppendLine("FAIL " + message);
        File.WriteAllText(OutDir + "stonework-stairs-fit.txt", log.ToString());
        Debug.LogWarning(log.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(1);
    }
}
