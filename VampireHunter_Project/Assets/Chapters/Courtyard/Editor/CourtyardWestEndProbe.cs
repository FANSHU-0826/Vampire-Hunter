using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class CourtyardWestEndProbe
{
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity");
            var report = new System.Text.StringBuilder();
            var floors = new Dictionary<string, Bounds>();

            float x0 = -42f, x1 = -22f, z0 = 10f, z1 = 30f, step = .5f;
            int cols = Mathf.RoundToInt((x1 - x0) / step) + 1;
            int rows = Mathf.RoundToInt((z1 - z0) / step) + 1;

            report.AppendLine("MAP x " + x0 + ".." + x1 + " step " + step + " (west->east)");
            for (int r = 0; r < rows; r++)
            {
                float z = z0 + r * step;
                var line = new System.Text.StringBuilder();
                line.Append("z=" + z.ToString("F1").PadLeft(6) + " ");
                for (int c = 0; c < cols; c++)
                {
                    float x = x0 + c * step;
                    char ch = ' ';
                    if (Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out var hit, 6.5f))
                    {
                        if (hit.point.y >= 6.3f && hit.point.y <= 8.2f)
                        {
                            bool walkable = NavMesh.SamplePosition(new Vector3(x, hit.point.y + .3f, z), out var nav, 1.2f, NavMesh.AllAreas)
                                && Mathf.Abs(nav.position.y - hit.point.y) < .8f;
                            ch = walkable ? '#' : '.';
                            var name = hit.collider.name;
                            if (!floors.TryGetValue(name, out var b))
                                floors[name] = new Bounds(hit.point, Vector3.zero);
                            else { b.Encapsulate(hit.point); floors[name] = b; }
                        }
                    }
                    line.Append(ch);
                }
                report.AppendLine(line.ToString());
            }

            report.AppendLine("FLOOR COLLIDERS (x/z extents of sampled floor hits):");
            foreach (var kv in floors.OrderByDescending(kv => kv.Value.size.x * kv.Value.size.z))
                report.AppendLine(string.Format("  {0,-55} x[{1,7:F2}..{2,7:F2}] y[{3,6:F2}..{4,6:F2}] z[{5,7:F2}..{6,7:F2}]",
                    kv.Key, kv.Value.min.x, kv.Value.max.x, kv.Value.min.y, kv.Value.max.y, kv.Value.min.z, kv.Value.max.z));

            // Westmost walkable sample on the terrace.
            Vector3? west = null;
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows; r++)
                {
                    float x = x0 + c * step, z = z0 + r * step;
                    if (!Physics.Raycast(new Vector3(x, 12f, z), Vector3.down, out var hit, 6.5f)) continue;
                    if (hit.point.y < 6.3f || hit.point.y > 8.2f) continue;
                    if (!NavMesh.SamplePosition(new Vector3(x, hit.point.y + .3f, z), out var nav, 1.2f, NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(nav.position.y - hit.point.y) >= .8f) continue;
                    if (west == null || x < west.Value.x) west = new Vector3(x, hit.point.y, z);
                }
            report.AppendLine("WESTMOST WALKABLE: " + (west.HasValue ? west.Value.ToString("F2") : "none"));

            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/courtyard-west-end-20261125"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "probe.txt"), report.ToString());
            Debug.Log(report.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
}
