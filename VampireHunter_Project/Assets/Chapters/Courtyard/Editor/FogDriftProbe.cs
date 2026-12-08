using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Enters Play Mode briefly and verifies that FogDrift actually moves a fog bank.
public static class FogDriftProbe
{
    const string Scene = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string OutDir = "Evidence/courtyard-fog-20261111/";
    static double start;
    static Vector3 before;
    static GameObject root;
    static bool wasEnabled;
    static EnterPlayModeOptions wasOptions;

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        root = GameObject.Find("Fog patches");
        if (!root) { Write("FAIL: no Fog patches root"); Exit(1); return; }
        if (!root.GetComponent<FogDrift>()) { Write("FAIL: no FogDrift component"); Exit(1); return; }
        before = root.transform.GetChild(0).position;

        wasEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        wasOptions = EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        start = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying)
        {
            if (EditorApplication.timeSinceStartup - start > 15.0)
            {
                Write("FAIL: Play Mode did not start");
                EditorApplication.update -= Tick;
                Exit(1);
            }
            return;
        }
        if (EditorApplication.timeSinceStartup - start < 4.0) return;
        var after = root.transform.GetChild(0).position;
        float moved = Vector3.Distance(before, after);
        Write((moved > 0.02f ? "PASS" : "FAIL") + " fog drift moved=" + moved.ToString("F3") +
              "m before=" + before + " after=" + after);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.update += Quit;
    }

    static void Quit()
    {
        if (EditorApplication.isPlaying) return;
        EditorApplication.update -= Quit;
        EditorSettings.enterPlayModeOptionsEnabled = wasEnabled;
        EditorSettings.enterPlayModeOptions = wasOptions;
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static void Write(string s)
    {
        File.WriteAllText(OutDir + "drift-test.txt", s + "\n");
        Debug.Log(s);
    }

    static void Exit(int code)
    {
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
