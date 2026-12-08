using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// File-triggered rebuild bridge: create Temp/courtyard-run.trigger from the shell while the
// editor is open; this runs RunLive once and writes Temp/courtyard-run.status. It never exits
// the editor and never touches the user's Play Mode without RunLive's own guard.
[InitializeOnLoad]
public static class CourtyardAutoRun
{
    const string Trigger = "Temp/courtyard-run.trigger";
    const string Status = "Temp/courtyard-run.status";
    static double nextCheck;

    static CourtyardAutoRun() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 1.0;
        if (!File.Exists(Trigger)) return;
        try { File.Delete(Trigger); } catch { return; }
        try
        {
            File.WriteAllText(Status, "running " + DateTime.Now.ToString("o"));
            CourtyardRebuild20261110.RunLive();
            File.WriteAllText(Status, "done " + DateTime.Now.ToString("o"));
        }
        catch (Exception e)
        {
            File.WriteAllText(Status, "error " + DateTime.Now.ToString("o") + "\n" + e);
            Debug.LogException(e);
        }
    }
}
