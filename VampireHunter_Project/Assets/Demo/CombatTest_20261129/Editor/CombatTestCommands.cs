using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VampireCombatTest.Editor
{
    // Explicit local commands only; idle unless a request is written in this project.
    [InitializeOnLoad]
    public static class CombatTestCommands
    {
        const string Request = "Temp/combat-test.command";
        const string Result = "Evidence/combat-test-20261129/command-result.txt";
        static double next;
        static CombatTestCommands() { EditorApplication.update += Tick; }
        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .5;
            if (SessionState.GetBool("CombatPosePending",false) && EditorApplication.isPlaying && Time.timeSinceLevelLoad>.25f)
            {SessionState.EraseBool("CombatPosePending");CombatPoseAudit.Capture();return;}
            if (SessionState.GetBool("CombatBackhandPending",false) && EditorApplication.isPlaying && Time.timeSinceLevelLoad>.25f)
            {SessionState.EraseBool("CombatBackhandPending");CombatBackhandAudit.TraceLibrary();return;}
            if (!File.Exists(Request)) return;
            string command = File.ReadAllText(Request).Trim();
            File.Delete(Request);
            try
            {
                if (command == "rebuild") CombatTestBuilder.Build(CombatTestBuilder.ScenePath);
                else if (command == "update-normal") CombatTestBuilder.ApplySingleNormalAttack();
                else if (command == "build") CombatTestBuilder.Create();
                else if (command == "audit-backhand")
                {
                    EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);EditorSceneManager.playModeStartScene=null;
                    SessionState.SetBool("CombatBackhandPending",true);EditorApplication.EnterPlaymode();
                }
                else if (command == "pose-review")
                {
                    EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);
                    EditorSceneManager.playModeStartScene=null;
                    SessionState.SetBool("CombatPosePending",true);EditorApplication.EnterPlaymode();
                }
                else if (command == "verify") CombatTestVerification.Run();
                else if (command == "verify-view") CombatViewVerification.Begin();
                else if (command == "manual-view") CombatViewVerification.BeginManual();
                else if (command == "view-state") CombatViewVerification.CaptureManual();
                else if (command == "verify-facing-p10") CombatFacingAudit.Begin("facing","Evidence/combat-test-20261129/camera-lock-p10");
                else if (command == "probe-facing") CombatFacingAudit.Begin("before");
                else if (command == "probe-facing-after") CombatFacingAudit.Begin("after");
                else if (command == "record-p5") CombatP5Recording.Begin();
                else if (command == "record-pair") CombatPairRecording.Begin();
                else if (command == "play")
                {
                    EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);
                    EditorSceneManager.playModeStartScene = null;
                    EditorApplication.EnterPlaymode();
                }
                else if (command == "poses") CombatPoseAudit.Capture();
                else if (command == "stop") EditorApplication.ExitPlaymode();
                else throw new InvalidOperationException("Unknown combat command: " + command);
                File.WriteAllText(Result, DateTime.Now.ToString("O") + " ACCEPTED " + command);
            }
            catch (Exception e) { File.WriteAllText(Result, "FAILED " + command + "\n" + e); Debug.LogException(e); }
        }
    }
}
