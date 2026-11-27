using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Reflection;
using System.Linq;
[InitializeOnLoad]
public static class LatestStoryUiVerification
{
    static int stage=-2;static double began,startedAt;static string report="Graphics-enabled Unity Play Mode, API-driven UI states.\n";static Vector3 originalPlayerPosition;static bool hasOriginal;
    static LatestStoryUiVerification(){if(SessionState.GetBool("LatestStoryUi",false)){began=EditorApplication.timeSinceStartup;EditorApplication.update+=Tick;}}
    [MenuItem("Vampire Demo/Verify Reference UI")]
    public static void Run(){stage=-2;report="Windowed UI reference review / "+DateTime.Now.ToString("O")+"\n";EditorSceneManager.OpenScene("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");SessionState.SetBool("LatestStoryUi",true);began=EditorApplication.timeSinceStartup;startedAt=began;hasOriginal=false;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
    static object Call(object target,string method){return target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,null);}
    static void Finish(int code){RestorePlayer();EditorApplication.update-=Tick;File.WriteAllText("/private/tmp/vampire-ui-review-result.txt",code.ToString());if(SessionState.GetBool("ReviewKeepOpen",false)){EditorApplication.isPlaying=false;}else EditorApplication.Exit(code);}
    static void RestorePlayer(){if(!hasOriginal||!PrologueNarrative.Instance)return;var agent=PrologueNarrative.Instance.GetComponent<UnityEngine.AI.NavMeshAgent>();if(agent&&agent.isOnNavMesh)agent.Warp(originalPlayerPosition);}
    static void Tick()
    {
        if(CinematicChapterReveal.IsPlaying)return;
        if(!EditorApplication.isPlaying||!PrologueNarrative.Instance)return;
        if(EditorApplication.timeSinceStartup-startedAt>120){report+="TIMEOUT after 120 seconds\n";Finish(1);return;}
        if(EditorApplication.timeSinceStartup-began<4)return;began=EditorApplication.timeSinceStartup;
        const string folder="Evidence/latest-story-ui-20261109/";Directory.CreateDirectory(folder);
        try{
            var n=PrologueNarrative.Instance;
            if(stage==-2){originalPlayerPosition=n.transform.position;hasOriginal=true;report+="Automated UI capture warps the player to the emblem; restored on finish\n";var clue=UnityEngine.Object.FindObjectsOfType<DemoInteractable>().First(x=>x.clueId=="emblem");UnityEngine.AI.NavMeshHit point;if(UnityEngine.AI.NavMesh.SamplePosition(clue.transform.position+new Vector3(-1,0,-1),out point,3,UnityEngine.AI.NavMesh.AllAreas))n.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(point.position);}
            else if(stage==-1){ScreenCapture.CaptureScreenshot(folder+"pickup.png");}
            else if(stage==0){var clue=UnityEngine.Object.FindObjectsOfType<DemoInteractable>().First(x=>x.clueId=="emblem");clue.Activate();report+="Inspection opened="+EvidenceInspection.IsOpen+" paused="+(Time.timeScale==0)+"\n";}
            else if(stage==1){ScreenCapture.CaptureScreenshot(folder+"inspection.png");}
            else if(stage==2){EvidenceInspection.Active.Close();n.Witness();Call(n,"PreparePortrait");var image=(StoryModelImage)typeof(PrologueNarrative).GetField("portrait",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(n);var previous=RenderTexture.active;RenderTexture.active=image.Image;var pixels=new Texture2D(image.Image.width,image.Image.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,image.Image.width,image.Image.height),0,0);pixels.Apply();int visible=pixels.GetPixels32().Count(c=>c.a>10);report+="Model portrait nontransparent pixels="+visible+"\n";File.WriteAllBytes(folder+"witness-model.png",pixels.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pixels);RenderTexture.active=previous;if(visible<100)throw new Exception("Portrait blank");}
            else if(stage==3){ScreenCapture.CaptureScreenshot(folder+"conversation.png");}
            else if(stage==4){typeof(PrologueNarrative).GetField("topic",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(n,0);typeof(PrologueNarrative).GetField("line",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(n,2);}
            else if(stage==5){ScreenCapture.CaptureScreenshot(folder+"long-dialogue.png");}
            else if(stage==6){Call(n,"Close");var clue=UnityEngine.Object.FindObjectsOfType<DemoInteractable>().First(x=>x.clueId=="trail");clue.Activate();typeof(EvidenceInspection).GetField("expanded",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(EvidenceInspection.Active,true);}
            else if(stage==7){ScreenCapture.CaptureScreenshot(folder+"expanded-notes.png");}
            else{if(EvidenceInspection.Active)EvidenceInspection.Active.Close();Call(n,"Close");report+="World time restored="+(Time.timeScale==1)+"\n";File.WriteAllText(folder+"visual-api-checks.txt",report);SessionState.SetBool("LatestStoryUi",false);Finish(0);}
            stage++;
        }catch(Exception ex){File.WriteAllText(folder+"visual-api-checks.txt",report+ex);SessionState.SetBool("LatestStoryUi",false);Finish(1);}
    }
}
