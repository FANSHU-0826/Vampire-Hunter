using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PrologueRoadSurface
{
    const string ScenePath = "Assets/Demo/Scenes/Prologue_CastleVista.unity";
    const string Landscape = "Continuous terrain and layered ridges";
    const string Verge = "Ridge verge ground";
    const int Columns = 35;

    public static void Repair()
    {
        EditorSceneManager.OpenScene(ScenePath);
        OrbitSceneBuilder.RebuildRoadRenderMeshes();
        Audit();
    }

    public static void Audit()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var landscape = GameObject.Find(Landscape).GetComponent<MeshFilter>();
        var verge = GameObject.Find(Verge).GetComponent<MeshFilter>();
        var terrain = Object.FindObjectOfType<Terrain>();
        var farCollider = TemporaryCollider(landscape);
        var roadCollider = TemporaryCollider(verge);
        var village = terrain.GetComponent<TerrainCollider>();
        var vertices = verge.sharedMesh.vertices;
        int rows = vertices.Length / Columns;
        var gaps = new List<(Vector3 point, float gap, string surface)>();
        for (int row = 0; row < rows - 1; row++)
        for (int quarter = 0; quarter < 4; quarter++)
        for (int side = -16; side <= 16; side++)
        {
            int column = Columns / 2 + side;
            Vector3 point = Vector3.Lerp(vertices[row * Columns + column], vertices[(row + 1) * Columns + column], quarter / 4f);
            var ray = new Ray(verge.transform.TransformPoint(point) + Vector3.up * 65f, Vector3.down);
            if (!roadCollider.Raycast(ray, out var road, 140f)) continue;
            foreach (var other in new Collider[] { farCollider, village })
                if (other.Raycast(ray, out var hit, 140f))
                    gaps.Add((road.point, road.point.y - hit.point.y, other == village ? "village" : "backdrop"));
        }

        foreach (var surface in gaps.GroupBy(g => g.surface))
        {
            var near = surface.Where(g => Mathf.Abs(g.gap) <= .035f).ToArray();
            var through = surface.Where(g => g.gap < 0f).ToArray();
            Debug.Log($"RIDGE OVERLAP {surface.Key} near={near.Length}, above={through.Length}, samples={surface.Count()}");
            foreach (var g in near.OrderBy(g => g.point.x).Where((_, i) => i % Math.Max(1, near.Length / 12) == 0).Take(12))
                Debug.Log($"RIDGE NEAR {surface.Key} {g.point:F2} gap={g.gap:F3}");
            foreach (var g in through.OrderBy(g => g.gap).Take(6))
                Debug.Log($"RIDGE THROUGH {surface.Key} {g.point:F2} gap={g.gap:F3}");
        }

        Object.DestroyImmediate(farCollider);
        Object.DestroyImmediate(roadCollider);
    }

    static MeshCollider TemporaryCollider(MeshFilter filter)
    {
        var collider = filter.gameObject.AddComponent<MeshCollider>();
        collider.sharedMesh = filter.sharedMesh;
        return collider;
    }
}
