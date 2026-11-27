using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using System.IO;
[InitializeOnLoad]
public static class ChapterRevealVerification
{
    const string Folder="Evidence/chapter-reveal-camera-20261109/";
    static int step,failures;static string report="Windowed Unity Play Mode cinematic chapter reveal with camera move.\n";static double began;static Vector3 initial;
    static ChapterRevealVerification(){if(SessionState.GetBool("RevealTest",false))EditorApplication.update+=Tick;}
    [MenuItem("Vampire Demo/Verify Chapter Reveal")]
    public static void Run(){if(EditorApplication.isPlaying)return;step=0;failures=0;Directory.CreateDirectory(Folder);SessionState.SetBool("RevealTest",true);EditorSceneManager.OpenScene("Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity");began=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;EditorApplication.isPlaying=true;}
    static void Check(bool ok,string label){report+=(ok?"PASS ":"FAIL ")+label+"\n";if(!ok)failures++;}
    static DemoCamera Follow(){return UnityEngine.Object.FindObjectOfType<DemoCamera>();}
    static void Tick()
    {
        if(!EditorApplication.isPlaying||!PrologueNarrative.Instance)return;
        var reveal=PrologueNarrative.Instance.GetComponent<CinematicChapterReveal>();if(!reveal)return;
        try{
            float elapsed=reveal.Elapsed;
            var camera=Camera.main;
            if(step==0)
            {
                // Elapsed is only meaningful after Start has installed the camera override.
                if(!reveal.CameraOverridden)return;
                Check(CinematicChapterReveal.IsPlaying&&PrologueNarrative.BlocksInput,"Input locked during reveal");
                Check(Time.timeScale==1,"World time continues");
                FieldNotesJournal.Ensure().Open();Check(!FieldNotesJournal.IsOpen,"Notebook cannot interrupt reveal");
                Check(Mathf.Approximately(CinematicChapterReveal.EvaluateTitleAlpha(.6f),0)&&Mathf.Approximately(CinematicChapterReveal.EvaluateTitleAlpha(1.8f),1),"Fade-in endpoints 0.6 and 1.8 seconds");
                Check(Mathf.Approximately(CinematicChapterReveal.EvaluateTitleAlpha(4),1)&&Mathf.Approximately(CinematicChapterReveal.EvaluateTitleAlpha(5.2f),0),"Hold/fade-out endpoints 4.0 and 5.2 seconds");
                Check(Mathf.Approximately(CinematicChapterReveal.EvaluateCameraBlend(.6f),0)&&Mathf.Approximately(CinematicChapterReveal.EvaluateCameraBlend(4),1),"Camera move endpoints 0.6 and 4.0 seconds");
                Check(reveal.CameraOverridden,"Cinematic camera override active");
                var follow=Follow();Check(follow&&!follow.enabled,"Follow camera suspended during reveal");
                var ambienceClip=Resources.Load<AudioClip>("ChapterReveal/PrologueAmbience");
                Check(ambienceClip&&Mathf.Abs(ambienceClip.length-5.2f)<.05f,"Bundled reveal ambience loads at 5.2 seconds");
                var ambienceSource=PrologueNarrative.Instance.GetComponent<AudioSource>();
                Check(ambienceSource&&ambienceSource.isPlaying&&ambienceSource.volume>0,"Reveal ambience plays during title");
                report+="First camera sample elapsed="+elapsed+" blend="+reveal.CameraBlend+"\n";
                Check(reveal.CameraStartApplied,"Close pose installed before timeline");
                Check(camera&&Vector3.Distance(camera.transform.position,reveal.EvaluateCameraPosition(elapsed))<.02f,"Camera follows cinematic path at first sample");
                Check(camera&&Vector3.Distance(reveal.CameraStartPosition,reveal.CameraBasePosition)>.5f,"Close pose differs from gameplay pose");
                initial=PrologueNarrative.Instance.transform.position;
                ScreenCapture.CaptureScreenshot(Folder+"close.png");step++;
            }
            else if(step==1&&elapsed>=1.1f)
            {
                report+="Fade-in sample elapsed="+elapsed+" alpha="+reveal.TitleAlpha+" camera="+reveal.CameraBlend+"\n";
                Check(Mathf.Abs(reveal.TitleAlpha-CinematicChapterReveal.EvaluateTitleAlpha(elapsed))<.02f,"Live title alpha matches timeline at sample");
                Check(CinematicChapterReveal.EvaluateTitleAlpha(1.1f)>0&&CinematicChapterReveal.EvaluateTitleAlpha(1.1f)<1,"Fade-in curve is intermediate at 1.1 seconds");
                if(elapsed<4f)Check(reveal.CameraBlend>0&&reveal.CameraBlend<1,"Camera blend in progress");
                Check(camera&&Vector3.Distance(camera.transform.position,reveal.CameraStartPosition)>.2f,"Camera has left the close pose");
                if(elapsed<1.8f)ScreenCapture.CaptureScreenshot(Folder+"fade-in.png");else report+="Fade-in screenshot skipped; frame arrived at "+elapsed+"\n";
                step++;
            }
            else if(step==2&&elapsed>=2.2f)
            {
                Check(reveal.LiveBlurReady,"Live blur render target and material ready");
                Check(Mathf.Abs(reveal.TitleAlpha-1)<.02f,"CanvasGroup alpha reaches full title hold");
                Check(Vector3.Distance(initial,PrologueNarrative.Instance.transform.position)<.05f,"Player remains at opening position");
                Check(elapsed>=3.9f||(camera&&Vector3.Distance(camera.transform.position,reveal.CameraBasePosition)>.3f),"Camera not yet settled during title hold");
                if(elapsed<3.2f)ScreenCapture.CaptureScreenshot(Folder+"title-hold.png");else report+="Hold screenshot skipped; frame arrived at "+elapsed+"\n";
                step++;
            }
            else if(step==3&&elapsed>=3.4f)
            {
                report+="Rise sample elapsed="+elapsed+" camera="+reveal.CameraBlend+"\n";
                Check(reveal.CameraBlend>.5f&&reveal.CameraBlend<=1,"Camera blend past midpoint before settle");
                if(elapsed<4f)ScreenCapture.CaptureScreenshot(Folder+"camera-rise.png");else report+="Rise screenshot skipped; frame arrived at "+elapsed+"\n";
                step++;
            }
            else if(step==4&&elapsed>=4.4f)
            {
                report+="Fade-out sample elapsed="+elapsed+" alpha="+reveal.TitleAlpha+" camera="+reveal.CameraBlend+"\n";
                Check(camera&&Vector3.Distance(camera.transform.position,reveal.CameraBasePosition)<.03f,"Camera settled at gameplay pose before fade-out");
                if(!reveal.Finished)
                {
                    Check(reveal.TitleAlpha>0&&reveal.TitleAlpha<1,"Intermediate fade-out alpha");
                    ScreenCapture.CaptureScreenshot(Folder+"fade-out.png");
                }
                else report+="Fade-out screenshot skipped; reveal already finished at "+elapsed+"\n";
                step++;
            }
            else if(step==5&&reveal.Finished)
            {
                Check(!CinematicChapterReveal.IsPlaying&&!PrologueNarrative.BlocksInput,"Input unlocks after 5.2 seconds");
                Check(FieldNotesJournal.Ensure().Has("prologue-reveal"),"Chapter reveal completion retained in session");
                Check(Time.timeScale==1,"World time unchanged after reveal");
                var follow=Follow();Check(follow&&follow.enabled,"Follow camera restored after reveal");
                Check(camera&&Vector3.Distance(camera.transform.position,reveal.CameraBasePosition)<.03f,"Camera pose handed back without offset");
                FieldNotesJournal.Ensure().Open();Check(FieldNotesJournal.IsOpen,"Notebook usable after reveal");FieldNotesJournal.Ensure().Close();began=EditorApplication.timeSinceStartup;step++;
            }
            else if(step==6&&EditorApplication.timeSinceStartup-began>.4){ScreenCapture.CaptureScreenshot(Folder+"hud-restored.png");step++;}
            else if(step==7){File.WriteAllText(Folder+"checks.txt",report);File.WriteAllText("/private/tmp/reveal-result.txt",failures.ToString());SessionState.SetBool("RevealTest",false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
        }catch(Exception ex){report+=ex;File.WriteAllText(Folder+"checks.txt",report);File.WriteAllText("/private/tmp/reveal-result.txt","1");SessionState.SetBool("RevealTest",false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}
