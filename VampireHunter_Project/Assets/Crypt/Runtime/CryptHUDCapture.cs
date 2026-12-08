#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace VampireHunter.Crypt
{
    // Optional developer export in standalone builds. Inactive without the explicit command-line flag.
    public sealed class CryptHUDCapture:MonoBehaviour
    {
        CryptChapter chapter;
        string output;
        bool captureFailed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--crypt-feedback-capture");
            int review=Array.IndexOf(args,"--crypt-review-session");
            if(review>=0 && review+1<args.Length)
            {
                var reviewChapter=FindObjectOfType<CryptChapter>();
                if(reviewChapter){reviewChapter.saveRootOverride=Path.GetFullPath(args[review+1]);reviewChapter.autoLoad=Array.IndexOf(args,"--crypt-cinematic-showcase")<0;}
                return;
            }
            if(index<0 || index+1>=args.Length)return;
            var chapter=FindObjectOfType<CryptChapter>();if(!chapter)return;
            string output=Path.GetFullPath(args[index+1]);Directory.CreateDirectory(output);
            chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(output,"capture-saves");
            var driver=new GameObject("Developer HUD export").AddComponent<CryptHUDCapture>();driver.chapter=chapter;driver.output=output;
        }
        IEnumerator Start()
        {
            Screen.SetResolution(1440,900,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            var health=chapter.GetComponent<DemoHealth>();var movement=chapter.GetComponent<DemoMovement>();
            chapter.SetPreset(1);chapter.BeginBattle();chapter.elite.enabled=false;chapter.Warp(new Vector3(0,0,43.2f));health.RestoreChapterHealth(50);movement.SelectEnemy(chapter.elite.GetComponent<DemoEnemy>());
            yield return new WaitForSeconds(.15f);yield return Capture("hud-ready.png");
            chapter.TryBurst(chapter.elite.transform.position);yield return new WaitForSeconds(.95f);yield return Capture("hud-cooldown.png");
            chapter.SetPreset(2);chapter.elite.enabled=false;chapter.Warp(new Vector3(0,0,43.2f));health.RestoreChapterHealth(50);yield return new WaitForSeconds(.2f);yield return Capture("hud-no-bp.png");
            chapter.SetPreset(1);chapter.elite.enabled=false;chapter.Warp(new Vector3(0,0,43.2f));health.RestoreChapterHealth(50);chapter.TryHeal(true);yield return new WaitForSeconds(1.45f);yield return Capture("hud-regeneration-cooldown.png");
            chapter.SetPreset(0);yield return new WaitForSeconds(.2f);yield return Capture("hud-human.png");
            File.WriteAllText(Path.Combine(output,"standalone-hud.txt"),"Unity "+Application.unityVersion+" / "+Application.platform+"\nResolution="+Screen.width+"x"+Screen.height+"\nNative framebuffer export; isolated capture-saves; no OS keyboard or mouse automation.\nCaptureValid="+!captureFailed+"\nExit="+(captureFailed?1:0)+"\n");
            Application.Quit(captureFailed?1:0);
        }
        IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            var texture=ScreenCapture.CaptureScreenshotAsTexture();int visible=0;
            foreach(var pixel in texture.GetPixels32())if(pixel.r+pixel.g+pixel.b>15)visible++;
            string destination=output;
            if(visible<1000){captureFailed=true;destination=Path.Combine(output,"failed-hidden-captures");Directory.CreateDirectory(destination);}
            File.WriteAllBytes(Path.Combine(destination,name),texture.EncodeToPNG());
            File.WriteAllText(Path.Combine(destination,name+".diagnostic.txt"),"VisiblePixels="+visible+"\nPlayerOnNavMesh="+chapter.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh+"\nPlayerPosition="+chapter.transform.position+"\n");Destroy(texture);
        }
    }
}
#endif
