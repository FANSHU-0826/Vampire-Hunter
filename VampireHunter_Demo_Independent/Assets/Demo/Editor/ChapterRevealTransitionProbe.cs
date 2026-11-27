using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
using System.Text;
[InitializeOnLoad]
public static class ChapterRevealTransitionProbe
{
    const string Folder="Evidence/chapter-reveal-transition-20261109/";
    static readonly float[] Captures={4.8f,5.1f,5.3f,5.6f};
    static int captureIndex;static double began;static float finishedAt=-1;static StringBuilder log=new StringBuilder();
    static ChapterRevealTransitionProbe(){if(SessionState.GetBool("TransitionProbe",false))EditorApplication.update+=Tick;}
    [MenuItem("Vampire Demo/Probe Chapter Reveal Transition")]
    public static void Run(){if(EditorApplication.isPlaying)return;Directory.CreateDirectory(Folder);captureIndex=0;finishedAt=-1;log.Clear();began=EditorApplication.timeSinceStartup;SessionState.SetBool("TransitionProbe",true);EditorSceneManager.OpenScene("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||!PrologueNarrative.Instance)return;
        var reveal=PrologueNarrative.Instance.GetComponent<CinematicChapterReveal>();if(!reveal)return;
        try{
            if(reveal.Finished&&finishedAt<0)finishedAt=Time.unscaledTime;
            float e=reveal.Finished?CinematicChapterReveal.Duration+Mathf.Max(0,Time.unscaledTime-finishedAt):reveal.Elapsed;
            var cam=Camera.main;var player=PrologueNarrative.Instance.transform;var follow=UnityEngine.Object.FindObjectOfType<DemoCamera>();
            if(reveal.CameraStartApplied&&e>=4.6f&&e<=6.5f)
                log.AppendLine(string.Format("{0} {1:F3} cam={2} rot={3} player={4} follow={5} base={6} start={7}",Time.frameCount,e,cam.transform.position,cam.transform.eulerAngles,player.position,follow?follow.enabled.ToString():"none",reveal.CameraBasePosition,reveal.CameraStartPosition));
            while(captureIndex<Captures.Length&&e>=Captures[captureIndex]){ScreenCapture.CaptureScreenshot(Folder+"t"+Captures[captureIndex].ToString("F1")+".png");captureIndex++;}
            if(reveal.Finished&&finishedAt>0&&Time.unscaledTime-finishedAt>.6f&&captureIndex>=Captures.Length)
            {
                log.AppendLine("FINISHED follow="+(follow?follow.enabled.ToString():"none")+" target="+(follow&&follow.target?follow.target.name:"none")+" offset="+(follow?follow.offset.ToString():"none"));
                foreach(var c in UnityEngine.Object.FindObjectsOfType<DemoInteractable>())log.AppendLine("CLUE "+c.clueId+" "+c.transform.position);
                log.AppendLine("CAMERA "+cam.transform.position+" DIST_PLAYER "+Vector3.Distance(cam.transform.position,player.position));
                File.WriteAllText(Folder+"transition.txt",log.ToString());
                File.WriteAllText("/private/tmp/transition-result.txt","done");
                SessionState.SetBool("TransitionProbe",false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
            }
            else if(EditorApplication.timeSinceStartup-began>40&&!reveal.Finished){File.WriteAllText(Folder+"transition.txt",log.ToString()+"\nTIMEOUT elapsed="+e);File.WriteAllText("/private/tmp/transition-result.txt","timeout");SessionState.SetBool("TransitionProbe",false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
        }catch(Exception ex){File.WriteAllText(Folder+"transition.txt",log.ToString()+"\n"+ex);File.WriteAllText("/private/tmp/transition-result.txt","error");SessionState.SetBool("TransitionProbe",false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}
