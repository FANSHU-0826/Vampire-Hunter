using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class LibraryHallBuilder
{
    // Coordinates are in the rotated hall's local frame. Leave the threshold,
    // exterior ground and subfloor intact.
    static readonly Bounds HallClearance = new Bounds(new Vector3(21f, 6.015f, 15.08f),
        new Vector3(42.08f, 11.97f, 29.92f));

    const string TerrainClearanceAsset = MazeMeshFolder + "Courtyard terrain hall clearance.asset";
    const string HallInspectionFolder = "Evidence/library-hall-clearance-20261207";

    [MenuItem("Vampire Demo/Clear courtyard terrain from library")]
    public static void ApplyFormalHallClearance()
    {
        var scene = EditorSceneManager.OpenScene(MazeScene);
        var connection = Object.FindObjectsOfType<CourtyardLibraryConnection>().Single(item => item.continuousHall);
        var hall = connection.continuousHall;
        var ground = GameObject.Find("Playable rock shelf and southern gorge");
        var terrain = ground.GetComponent<MeshFilter>();
        var terrainCollider = ground.GetComponent<MeshCollider>();
        var toHall = hall.worldToLocalMatrix * terrain.transform.localToWorldMatrix;
        var current = terrain.sharedMesh;
        var cut = CutHallVolume(current, toHall, out int removed, out Vector3 centroid);
        Debug.Log($"HALL CLEARANCE courtyard terrain intersects {removed} triangles; local centroid {centroid}");
        if (removed == 0)
        {
            Object.DestroyImmediate(cut);
            if (AssetDatabase.GetAssetPath(current) != TerrainClearanceAsset)
                throw new InvalidOperationException("No terrain overlap was reproduced.");
            CaptureHallClearance(hall, new Vector3(10.6f,1f,7.6f), "after");
            return;
        }

        CaptureHallClearance(hall, centroid, "before");
        var saved = SaveClearanceMesh(cut, TerrainClearanceAsset);
        var collisionCut = CutHallVolume(terrainCollider.sharedMesh, toHall, out int collisionRemoved, out _);
        Debug.Log($"HALL CLEARANCE courtyard collision intersects {collisionRemoved} triangles");
        if (collisionRemoved > 0)
            terrainCollider.sharedMesh = SaveClearanceMesh(collisionCut, MazeMeshFolder + "Courtyard collision hall clearance.asset");
        else
            Object.DestroyImmediate(collisionCut);
        terrain.sharedMesh = saved;
        VerifyClearance(terrainCollider.sharedMesh, toHall, "collision");

        var surface = connection.GetComponentInParent<NavMeshSurface>();
        if (!surface || !surface.navMeshData)
            throw new InvalidOperationException("The formal hall connection has no baked navigation surface.");
        var puzzle = Object.FindObjectsOfType<LibraryHallPuzzle>().Single();
        var facade = Object.FindObjectsOfType<CourtyardLibraryFacade>().Single(item => item.lockedBarrier);
        var moving = new[] { puzzle.r1.transform, puzzle.r2.transform, puzzle.r3.transform, puzzle.doorLeft, puzzle.doorRight }
            .SelectMany(part => part.GetComponentsInChildren<Collider>())
            .Append(facade.lockedBarrier).Where(item => item.enabled).ToArray();
        var navigation = surface.navMeshData;
        var entranceObstacle = facade.lockedBarrier.GetComponent<NavMeshObstacle>();
        bool obstacleEnabled = entranceObstacle && entranceObstacle.enabled;
        try
        {
            foreach (var collider in moving) collider.enabled = false;
            if (entranceObstacle) entranceObstacle.enabled = false;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            var baked = surface.navMeshData;
            if (!baked) throw new InvalidOperationException("Formal hall clearance NavMesh bake produced no data.");
            surface.RemoveData();
            EditorUtility.CopySerialized(baked, navigation);
            EditorUtility.SetDirty(navigation);
            surface.navMeshData = navigation;
            surface.AddData();
            Object.DestroyImmediate(baked);
        }
        finally
        {
            foreach (var collider in moving) collider.enabled = true;
            if (entranceObstacle) entranceObstacle.enabled = obstacleEnabled;
        }

        VerifyClearance(saved, toHall, "render");
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Unable to save formal hall clearance.");
        AssetDatabase.SaveAssets();
        CaptureHallClearance(hall, centroid, "after");
    }

    static Mesh SaveClearanceMesh(Mesh mesh, string path)
    {
        mesh.name = Path.GetFileNameWithoutExtension(path);
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(mesh);
        return existing;
    }

    static void VerifyClearance(Mesh mesh, Matrix4x4 toHall, string label)
    {
        var recheck = CutHallVolume(mesh, toHall, out int overlap, out _);
        Object.DestroyImmediate(recheck);
        if (overlap != 0) throw new InvalidOperationException(label + " ground still enters the hall: " + overlap);
        Debug.Log($"HALL CLEARANCE remaining overlapping {label} triangles=0");
    }

    readonly struct ClearanceVertex
    {
        public readonly Vector3 position, hallPosition, normal;
        public readonly Vector2 uv;
        public readonly Vector4 tangent;
        public ClearanceVertex(Vector3 p, Vector3 local, Vector3 n, Vector2 u, Vector4 t)
        {
            position = p;
            hallPosition = local;
            normal = n;
            uv = u;
            tangent = t;
        }
        public static ClearanceVertex Between(ClearanceVertex a, ClearanceVertex b, float t) =>
            new ClearanceVertex(Vector3.Lerp(a.position, b.position, t), Vector3.Lerp(a.hallPosition, b.hallPosition, t),
                Vector3.Lerp(a.normal, b.normal, t).normalized, Vector2.Lerp(a.uv, b.uv, t),
                Vector4.Lerp(a.tangent, b.tangent, t));
    }

    internal static Mesh CutHallVolume(Mesh mesh, Matrix4x4 toHall, out int affected, out Vector3 center)
    {
        var positions = mesh.vertices;
        var normals = mesh.normals;
        var uv = mesh.uv;
        var tangents = mesh.tangents;
        var vertices = new ClearanceVertex[positions.Length];
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = new ClearanceVertex(positions[i], toHall.MultiplyPoint3x4(positions[i]), normals.Length == positions.Length ? normals[i] : Vector3.up,
                uv.Length == vertices.Length ? uv[i] : Vector2.zero, tangents.Length == vertices.Length ? tangents[i] : Vector4.zero);
        var output = new List<ClearanceVertex>(vertices);
        var byMaterial = new List<int>[mesh.subMeshCount];
        var min = HallClearance.min;
        var max = HallClearance.max;
        affected = 0;
        center = Vector3.zero;
        for (int submesh = 0; submesh < byMaterial.Length; submesh++)
        {
            var result = byMaterial[submesh] = new List<int>();
            var indices = mesh.GetTriangles(submesh);
            for (int i = 0; i < indices.Length; i += 3)
            {
                int ia = indices[i], ib = indices[i + 1], ic = indices[i + 2];
                var a = vertices[ia];
                var b = vertices[ib];
                var c = vertices[ic];
                var triangle = new Bounds(a.hallPosition, Vector3.zero);
                triangle.Encapsulate(b.hallPosition);
                triangle.Encapsulate(c.hallPosition);
                if (!HallClearance.Intersects(triangle))
                {
                    result.Add(ia); result.Add(ib); result.Add(ic);
                    continue;
                }

                var inside = new List<ClearanceVertex> { a,b,c };
                var outside = new List<List<ClearanceVertex>>();
                for (int plane = 0; plane < 6 && inside.Count >= 3; plane++)
                {
                    int axis = plane / 2;
                    bool lower = (plane & 1) == 0;
                    float boundary = lower ? min[axis] : max[axis];
                    Split(inside, axis, boundary, lower, out var next, out var rest);
                    inside = next;
                    if (rest.Count >= 3) outside.Add(rest);
                }
                if (inside.Count < 3 || !HasArea(inside))
                {
                    result.Add(ia); result.Add(ib); result.Add(ic);
                    continue;
                }

                affected++;
                center += inside.Aggregate(Vector3.zero, (sum, v) => sum + v.hallPosition) / inside.Count;
                foreach (var polygon in outside)
                {
                    if (!HasArea(polygon)) continue;
                    int start = output.Count;
                    output.AddRange(polygon);
                    for (int k = 1; k + 1 < polygon.Count; k++)
                    {
                        result.Add(start);
                        result.Add(start + k);
                        result.Add(start + k + 1);
                    }
                }
            }
        }
        if (affected > 0) center /= affected;
        var clipped = new Mesh { indexFormat = output.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        clipped.SetVertices(output.Select(v => v.position).ToList());
        clipped.SetNormals(output.Select(v => v.normal).ToList());
        if (uv.Length != 0) clipped.SetUVs(0, output.Select(v => v.uv).ToList());
        if (tangents.Length != 0) clipped.SetTangents(output.Select(v => v.tangent).ToList());
        clipped.subMeshCount = byMaterial.Length;
        for (int i = 0; i < byMaterial.Length; i++) clipped.SetTriangles(byMaterial[i], i);
        clipped.RecalculateBounds();
        return clipped;
    }

    static bool HasArea(List<ClearanceVertex> polygon)
    {
        var first = polygon[0].position;
        for (int i = 1; i + 1 < polygon.Count; i++)
            if (Vector3.Cross(polygon[i].position - first, polygon[i + 1].position - first).sqrMagnitude > .00000001f)
                return true;
        return false;
    }

    static void Split(List<ClearanceVertex> polygon, int axis, float boundary, bool lower,
        out List<ClearanceVertex> inside, out List<ClearanceVertex> outside)
    {
        inside = new List<ClearanceVertex>(polygon.Count + 1);
        outside = new List<ClearanceVertex>(polygon.Count + 1);
        for (int i = 0; i < polygon.Count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % polygon.Count];
            float da = (a.hallPosition[axis] - boundary) * (lower ? 1 : -1);
            float db = (b.hallPosition[axis] - boundary) * (lower ? 1 : -1);
            bool aInside = da > .00001f;
            if (aInside) inside.Add(a); else outside.Add(a);
            if (aInside == (db > .00001f)) continue;
            var crossing = ClearanceVertex.Between(a, b, Mathf.Clamp01(da / (da - db)));
            inside.Add(crossing);
            outside.Add(crossing);
        }
    }

    internal static void CaptureHallClearance(Transform hall, Vector3 overlapCenter, string name)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
        string folder = Path.GetFullPath(HallInspectionFolder);
        Directory.CreateDirectory(folder);
        var temporary = new GameObject("Temporary hall inspection camera");
        var camera = temporary.AddComponent<Camera>();
        var texture = RenderTexture.GetTemporary(1200, 780, 24);
        var old = RenderTexture.active;
        var pixels = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = texture;
            camera.fieldOfView = 63f;
            Vector3[] checkpoints = { overlapCenter, new Vector3(10.6f,1.2f,7.6f), new Vector3(30.3f,1.2f,15.6f),
                new Vector3(14.1f,1.2f,23.1f), new Vector3(21,1.2f,26.3f) };
            for (int i = 0; i < checkpoints.Length; i++)
            {
                var focus = checkpoints[i];
                for (int side = 0; side < 2; side++)
                {
                    var offset = side == 0 ? new Vector3(1.9f, 3.5f, -3.45f) : new Vector3(-1.85f,3.1f,3.5f);
                    camera.transform.position = hall.TransformPoint(focus + offset);
                    camera.transform.LookAt(hall.TransformPoint(focus));
                    camera.Render();
                    RenderTexture.active = texture;
                    pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);
                    File.WriteAllBytes(Path.Combine(folder, $"{name}-{i}-{side}.png"), pixels.EncodeToPNG());
                }
            }
        }
        finally
        {
            RenderTexture.active = old;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(texture);
            Object.DestroyImmediate(pixels);
            Object.DestroyImmediate(temporary);
        }
    }
}
