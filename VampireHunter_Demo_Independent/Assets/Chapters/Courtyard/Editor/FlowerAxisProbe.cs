using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FlowerAxisProbe
{
    const string BaseDir = "Assets/Chapters/Courtyard/ThirdParty/Flowers20261125/fbx/";
    static readonly string[] Names =
    {
        "flowpink_001", "flowpink_002", "flowpink_026",
        "lakegrass_001", "lakegrass_006", "Cylinder_005", "Geranium"
    };
    static readonly float[] Angles = { 0f, 90f, 180f, 270f };

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sb = new StringBuilder();
            foreach (var name in Names)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(BaseDir + name + ".fbx");
                if (!fbx) { sb.AppendLine(name + " MISSING"); continue; }
                var go = (GameObject)UnityEngine.Object.Instantiate(fbx);
                var parts = go.GetComponentsInChildren<Renderer>();
                sb.AppendLine("== " + name);
                foreach (var angle in Angles)
                {
                    go.transform.rotation = Quaternion.Euler(angle, 0, 0);
                    go.transform.position = Vector3.zero;
                    Physics.SyncTransforms();

                    double flowerSum = 0, leafSum = 0;
                    int flowerN = 0, leafN = 0;
                    float minY = float.MaxValue, maxY = float.MinValue;
                    foreach (var r in parts)
                    {
                        var mesh = r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
                        if (!mesh) continue;
                        var mats = r.sharedMaterials;
                        var verts = mesh.vertices;
                        var m = r.transform.localToWorldMatrix;
                        for (int i = 0; i < verts.Length; i++)
                        {
                            float y = m.MultiplyPoint3x4(verts[i]).y;
                            minY = Mathf.Min(minY, y);
                            maxY = Mathf.Max(maxY, y);
                        }
                        // classify vertices by the mesh's dominant material name
                        string matName = mats.Length > 0 && mats[0] ? mats[0].name : "";
                        bool flower = matName.Contains("Material.001") || matName.Contains("Material.002") ||
                                      matName.Contains("Material.005") || matName.Contains("Geranium");
                        if (flower)
                        {
                            for (int i = 0; i < verts.Length; i++) { flowerSum += m.MultiplyPoint3x4(verts[i]).y; flowerN++; }
                        }
                        else
                        {
                            for (int i = 0; i < verts.Length; i++) { leafSum += m.MultiplyPoint3x4(verts[i]).y; leafN++; }
                        }
                    }
                    double flowerMean = flowerN > 0 ? flowerSum / flowerN : 0;
                    double leafMean = leafN > 0 ? leafSum / leafN : 0;
                    sb.AppendLine(string.Format("   angle={0,5}  flowerMeanY={1,7:F2}  leafMeanY={2,7:F2}  diff={3,7:F2}  minY={4,7:F2} maxY={5,7:F2}",
                        angle, flowerMean, leafMean, flowerMean - leafMean, minY, maxY));
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
            Debug.Log("AXIS PROBE\n" + sb);
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }
}
