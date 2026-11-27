using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Reflection;
[InitializeOnLoad]
public static class FieldNotesVerification
{
    static int step;static double since;static string report="Field Notes: windowed Play Mode; reference UI and actual scene destruction.\n";static int failures;
    const string Folder="Evidence/field-notes-20261109/";
    static FieldNotesVerification(){if(SessionState.GetBool("FieldNotesTest",false)){since=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}}
    [MenuItem("Vampire Demo/Verify Field Notes")]
    public static void Run(){if(EditorApplication.isPlaying)return;Directory.CreateDirectory(Folder);step=0;failures=0;SessionState.SetBool("FieldNotesTest",true);EditorSceneManager.OpenScene("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");since=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
    static void Check(bool ok,string label){report+=(ok?"PASS ":"FAIL ")+label+"\n";if(!ok)failures++;}
    static void Select(FieldNotesJournal notes,string value){typeof(FieldNotesJournal).GetField("selected",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(notes,value);}
    static void Tick()
    {
        if(CinematicChapterReveal.IsPlaying)return;
        if(!EditorApplication.isPlaying||!FieldNotesJournal.Instance)return;
        if(EditorApplication.timeSinceStartup-since<3)return;since=EditorApplication.timeSinceStartup;
        try{
            var n=FieldNotesJournal.Instance;
            if(step==0){n.NewGame();Check(n.Has("mission")&&!n.Has("trail"),"New journal contains mission, no undiscovered clue");n.Open();Check(Time.timeScale==0&&FieldNotesJournal.BlocksInput,"Open pauses and blocks world input");}
            else if(step==1){ScreenCapture.CaptureScreenshot(Folder+"initial.png");}
            else if(step==2){n.Close();Check(Time.timeScale==1,"Close restores world time");var inv=UnityEngine.Object.FindObjectOfType<DemoInvestigation>();inv.Record("trail");inv.Record("emblem");inv.Record("witness");n.Record("trail");Check(n.Has("trail")&&n.Has("emblem")&&n.Has("witness"),"Clue records enter journal idempotently");n.Open();}
            else if(step==3){ScreenCapture.CaptureScreenshot(Folder+"reference-state.png");}
            else if(step==4){Select(n,"emblem");}
            else if(step==5){ScreenCapture.CaptureScreenshot(Folder+"cross-entry.png");}
            else if(step==6){Select(n,"mission");Check(!n.Resolve(false)&&n.WrongAttempt&&!n.Concluded,"Wrong deduction keeps investigation retryable");}
            else if(step==7){ScreenCapture.CaptureScreenshot(Folder+"wrong-feedback.png");}
            else if(step==8){Check(n.Resolve(true)&&n.Concluded&&n.Has("forest"),"Correct deduction records result and forest location");}
            else if(step==9){ScreenCapture.CaptureScreenshot(Folder+"conclusion.png");}
            else if(step==10){Scene old=SceneManager.GetActiveScene();Scene next=SceneManager.CreateScene("FieldNotes_ChapterTransition_Verification");SceneManager.SetActiveScene(next);SceneManager.UnloadSceneAsync(old);}
            else if(step==11){Check(!FieldNotesJournal.IsOpen&&Time.timeScale==1,"Scene transition closes notebook and restores time");Check(!UnityEngine.Object.FindObjectOfType<DemoInvestigation>(),"Original scene and investigation component destroyed");Check(n.Has("trail")&&n.Has("emblem")&&n.Has("witness")&&n.Concluded&&n.WrongAttempt,"All records and deduction result survive scene destruction");Check(UnityEngine.Object.FindObjectsOfType<FieldNotesJournal>().Length==1,"Exactly one persistent journal");n.Open();Check(n.Has("forest")&&FieldNotesJournal.IsOpen,"Journal opens in chapter without prologue player");}
            else if(step==12){ScreenCapture.CaptureScreenshot(Folder+"after-scene-change.png");}
            else if(step==13){n.Close();n.NewGame();Check(!n.Has("trail")&&!n.Concluded&&!n.WrongAttempt,"Explicit new game resets session records");}
            else{Finish();return;}
            step++;
        }catch(Exception ex){report+=ex+"\n";failures++;Finish();}
    }
    static void Finish(){File.WriteAllText(Folder+"checks.txt",report);File.WriteAllText("/private/tmp/fieldnotes-result.txt",failures.ToString());SessionState.SetBool("FieldNotesTest",false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
}
