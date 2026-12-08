using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CourtyardWestEndDump
{
    public static void Run()
    {
        try
        {
            EditorSceneManager.OpenScene("Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity");
            var box = new Bounds(new Vector3(-31f, 9.5f, 23f), new Vector3(10f, 9f, 18f));
            var sb = new StringBuilder();
            sb.AppendLine("RENDERERS intersecting " + box);

            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>()
                .Where(r => r.enabled && r.bounds.Intersects(box))
                .OrderBy(r => r.bounds.min.x))
            {
                var b = r.bounds;
                var col = r.GetComponentInParent<Collider>();
                sb.AppendLine(string.Format("{0,-48} x[{1,7:F2}..{2,7:F2}] y[{3,6:F2}..{4,6:F2}] z[{5,7:F2}..{6,7:F2}] col={7}",
                    r.name, b.min.x, b.max.x, b.min.y, b.max.y, b.min.z, b.max.z, col ? col.GetType().Name : "-"));
            }

            sb.AppendLine();
            sb.AppendLine("COLLIDERS intersecting " + box);
            foreach (var c in UnityEngine.Object.FindObjectsOfType<Collider>()
                .Where(c => c.enabled && c.bounds.Intersects(box))
                .OrderBy(c => c.bounds.min.x))
            {
                var b = c.bounds;
                sb.AppendLine(string.Format("{0,-48} {1,-16} x[{2,7:F2}..{3,7:F2}] y[{4,6:F2}..{5,6:F2}] z[{6,7:F2}..{7,7:F2}]",
                    c.name, c.GetType().Name, b.min.x, b.max.x, b.min.y, b.max.y, b.min.z, b.max.z));
            }

            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence/courtyard-west-end-20261125"));
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "west-dump.txt"), sb.ToString());
            Debug.Log(sb.ToString());
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
}
