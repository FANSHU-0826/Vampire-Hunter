using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class CourtyardProbe
{
    public static void Run()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
            "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation.unity");
        var sb = new StringBuilder();
        Vector3[] points =
        {
            new Vector3(14.5f, 0, -8f), new Vector3(14.5f, 0, -6.8f), new Vector3(14.5f, 0, -5f),
            new Vector3(14.5f, 0, -3.6f), new Vector3(16f, 0, -1.4f), new Vector3(20f, 0, -1f),
            new Vector3(12f, 0, -4f), new Vector3(16f, 0, 2f)
        };
        // path probes from spawn
        var spawn = new Vector3(-32.5f, 0, -5f);
        foreach (var t in new[] { new Vector3(16, 0, -1.4f), new Vector3(14.5f, 0, -5f), new Vector3(20, 0, -1f) })
        {
            var path = new NavMeshPath();
            bool ok = NavMesh.SamplePosition(t, out var d, 3f, NavMesh.AllAreas) && NavMesh.CalculatePath(spawn, d.position, NavMesh.AllAreas, path);
            sb.AppendLine("path " + t + " ok=" + ok + " status=" + path.status + " corners=" + path.corners.Length);
        }
        foreach (var p in points)
        {
            Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 120);
            bool sampled = NavMesh.SamplePosition(p, out var nav, 8f, NavMesh.AllAreas);
            sb.AppendLine(string.Format("{0} -> collider={1} hitY={2:F2} navFound={3} navY={4:F2}",
                p, hit.collider ? hit.collider.name : "none", hit.point.y, sampled, nav.position.y));
        }
        var tri = NavMesh.CalculateTriangulation();
        sb.AppendLine("navmesh verts=" + tri.vertices.Length + " tris=" + (tri.indices.Length / 3));
        var b = new Bounds(tri.vertices.Length > 0 ? tri.vertices[0] : Vector3.zero, Vector3.zero);
        foreach (var v in tri.vertices) b.Encapsulate(v);
        sb.AppendLine("navmesh bounds=" + b.min.ToString("F1") + " .. " + b.max.ToString("F1"));
        sb.AppendLine("terrace grid (x -15..21, z 13..29), found within 0.4:");
        for (float z = 13; z <= 29; z += 4)
        {
            var line = new StringBuilder("z=" + z + ": ");
            for (float x = -15; x <= 21; x += 3)
                line.Append(NavMesh.SamplePosition(new Vector3(x, 4.4f, z), out var h, .4f, NavMesh.AllAreas) ? "O" : ".");
            sb.AppendLine(line.ToString());
        }
        File.WriteAllText("Evidence/courtyard-rebuild-20261110/probe.txt", sb.ToString());
        EditorApplication.Exit(0);
    }
}
