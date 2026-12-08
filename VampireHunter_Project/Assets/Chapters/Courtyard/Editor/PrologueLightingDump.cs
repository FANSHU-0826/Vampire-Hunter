using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class PrologueLightingDump
{
    const string ScenePath = "Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity";
    const string OutDir = "Evidence/courtyard-prologue-lighting-20261111/";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var sb = new StringBuilder();
        sb.AppendLine("Prologue lighting dump " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("scene " + ScenePath);

        sb.AppendLine("\nROOTS:");
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            int lights = root.GetComponentsInChildren<Light>(true).Length;
            int volumes = root.GetComponentsInChildren<Volume>(true).Length;
            sb.AppendLine("  " + root.name + " | lights=" + lights + " volumes=" + volumes +
                          " children=" + root.GetComponentsInChildren<Transform>(true).Length);
        }

        sb.AppendLine("\nLIGHTS:");
        foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(true))
        {
            sb.AppendLine("  " + Path(l.transform) + " | type=" + l.type + " color=" + l.color +
                          " intensity=" + l.intensity + " range=" + l.range + " spot=" + l.spotAngle +
                          " shadows=" + l.shadows + " rot=" + l.transform.rotation.eulerAngles);
        }

        sb.AppendLine("\nVOLUMES:");
        foreach (var v in UnityEngine.Object.FindObjectsOfType<Volume>(true))
        {
            sb.AppendLine("  " + Path(v.transform) + " | global=" + v.isGlobal + " profile=" +
                          (v.sharedProfile ? AssetDatabase.GetAssetPath(v.sharedProfile) : "null") +
                          " weight=" + v.weight);
            if (v.sharedProfile)
                foreach (var c in v.sharedProfile.components)
                    sb.AppendLine("    component " + c.GetType().Name + " enabled=" + c.active);
        }

        sb.AppendLine("\nRENDERSETTINGS:");
        sb.AppendLine("  skybox=" + (RenderSettings.skybox ? RenderSettings.skybox.name + " (" + AssetDatabase.GetAssetPath(RenderSettings.skybox) + ")" : "null"));
        sb.AppendLine("  ambientMode=" + RenderSettings.ambientMode + " intensity=" + RenderSettings.ambientIntensity);
        sb.AppendLine("  ambientSky=" + RenderSettings.ambientSkyColor + " equator=" + RenderSettings.ambientEquatorColor + " ground=" + RenderSettings.ambientGroundColor);
        sb.AppendLine("  fog=" + RenderSettings.fog + " mode=" + RenderSettings.fogMode + " color=" + RenderSettings.fogColor + " density=" + RenderSettings.fogDensity);
        sb.AppendLine("  reflectionIntensity=" + RenderSettings.reflectionIntensity);
        sb.AppendLine("  sun=" + (RenderSettings.sun ? Path(RenderSettings.sun.transform) : "null"));

        File.WriteAllText(OutDir + "prologue-lighting-dump.txt", sb.ToString());
        Debug.Log(sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static string Path(Transform t)
    {
        var parts = new System.Collections.Generic.List<string>();
        while (t) { parts.Insert(0, t.name); t = t.parent; }
        return string.Join("/", parts);
    }
}
