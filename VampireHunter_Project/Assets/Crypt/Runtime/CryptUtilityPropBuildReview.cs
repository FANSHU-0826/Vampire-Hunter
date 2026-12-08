#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VampireHunter.Crypt
{
    // Opt-in review of the actual player. Normal play never creates this driver.
    public sealed class CryptUtilityPropBuildReview:MonoBehaviour
    {
        string output;readonly List<string> results=new List<string>(),errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--crypt-review-utility");if(i<0 || i+1>=args.Length)return;
            string path=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(path);var chapter=FindObjectOfType<CryptChapter>();chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(path,"isolated-saves");chapter.GetComponent<CryptCombatDriver>().Automated=true;
            Camera.main.GetComponent<CryptCinematics>().enabled=false;new GameObject("Packaged utility prop review").AddComponent<CryptUtilityPropBuildReview>().output=path;
        }
        void OnEnable(){Application.logMessageReceived+=Logged;}
        void OnDisable(){Application.logMessageReceived-=Logged;}
        void Logged(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Check(bool pass,string text){results.Add((pass?"PASS ":"FAIL ")+text);}
        IEnumerator Start()
        {
            yield return null;yield return null;var set=FindObjectOfType<CryptUtilityPropSet>();
            Check(set && set.puddles.Length==4 && set.checkpoints.Length==2 && set.runeStone && set.preparationLectern && set.exitDoor,"all five selected models survive packaging in 04/05");
            Check(set.GetComponentsInChildren<Collider>(true).Length==0 && set.GetComponentsInChildren<DemoInteractable>(true).Length==0,"new visuals add no collision or interaction authority");
            Check(set.originalTargets.Length==5 && set.originalTargets.All(t=>t && t.GetComponent<DemoInteractable>() && t.GetComponent<Collider>().isTrigger),"all five original chapter targets retain their trigger and interaction components");
            Check(set.originals.Length==9 && set.originals.All(s=>s.renderer && !s.renderer.enabled),"nine old block renderers stay hidden in the player");
            Check(set.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial && r.sharedMaterial.shader.isSupported && !r.sharedMaterial.shader.name.Contains("Error")),"all new material shaders survive stripping and are supported");
            Check(set.waterMaterial.shader.name=="VampireHunter/CryptPuddle" && set.waterMaterial.GetColor("_WaterTint").a<.4f,"A1 retains transparent soft-shore water in the player");
            Check(set.runeMaterial.shader.name=="VampireHunter/CryptRuneStone" && set.runeMaterial.GetFloat("_MossDarkening")>.85f && set.runeMaterial.GetColor("_RuneColor").r>set.runeMaterial.GetColor("_RuneColor").b*10,"C1 retains dark moss and crimson rune material controls");
            yield return new WaitForSeconds(.5f);
            Check(set.checkpoints.All(c=>c.GetComponentsInChildren<ParticleSystem>().Any(p=>p.isPlaying && p.particleCount>0)),"both lantern checkpoints emit the shared natural flame");
            var stack=new Stack<IEnumerator>();stack.Push(Capture(FindObjectOfType<CryptChapter>(),Path.Combine(output,"images")));
            while(stack.Count>0){object next;try{var run=stack.Peek();if(!run.MoveNext()){stack.Pop();continue;}next=run.Current;if(next is IEnumerator nested){stack.Push(nested);continue;}}catch(Exception e){results.Add("FAIL "+e);break;}yield return next;}
            Check(errors.Count==0,"all 04/05 screenshots render without runtime errors");
            File.WriteAllText(Path.Combine(output,"packaged-review.txt"),"Unity "+Application.unityVersion+" / "+Application.platform+" / "+SystemInfo.graphicsDeviceName+"\nActual player camera renders; no HUD; isolated saves.\n"+string.Join("\n",results)+"\nRuntimeErrors="+errors.Count+"\n"+string.Join("\n",errors));Application.Quit(results.Any(r=>r.StartsWith("FAIL "))?1:0);
        }
        public static IEnumerator View(CryptChapter chapter,Vector3 hero,float yaw,float pitch,float distance)
        {
            chapter.Warp(hero);var driver=chapter.GetComponent<CryptCombatDriver>();driver.Arena.yaw=yaw;driver.Arena.pitch=pitch;driver.Arena.distance=distance;driver.Arena.CameraRig.Reset();
            for(int i=0;i<24;i++){driver.Arena.TickChapterCamera(.03f);yield return null;}
        }
        public static Texture2D Render(Camera camera)
        {
            var target=new RenderTexture(1600,1000,24);var previous=camera.targetTexture;var active=RenderTexture.active;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();return image;
            }
            finally{camera.targetTexture=previous;RenderTexture.active=active;target.Release();Destroy(target);}
        }
        static void Save(Camera camera,string output){var image=Render(camera);File.WriteAllBytes(output,image.EncodeToPNG());Destroy(image);}
        public static IEnumerator Capture(CryptChapter chapter,string output)
        {
            Directory.CreateDirectory(output);var driver=chapter.GetComponent<CryptCombatDriver>();driver.Automated=true;driver.Capture(false);Camera.main.GetComponent<CryptCinematics>().enabled=false;
            chapter.SetPreset(0);chapter.elite.enabled=false;
            yield return View(chapter,new Vector3(.6f,0,6),65,25,3.2f);Save(driver.Arena.view,Path.Combine(output,"04-first-lantern-checkpoint.png"));
            yield return View(chapter,new Vector3(.3f,0,6.7f),270,48,3.6f);Save(driver.Arena.view,Path.Combine(output,"04-soft-shore-puddles.png"));
            chapter.SetPreset(1);chapter.elite.enabled=false;yield return new WaitForSeconds(.35f);
            yield return View(chapter,new Vector3(.35f,0,27.7f),0,28,3.6f);Save(driver.Arena.view,Path.Combine(output,"04-return-lantern-checkpoint.png"));
            yield return View(chapter,new Vector3(0,0,35.2f),0,29,5.2f);Save(driver.Arena.view,Path.Combine(output,"05-preparation-and-rune-stone.png"));
            yield return View(chapter,new Vector3(.35f,0,35.1f),0,24,3.2f);Save(driver.Arena.view,Path.Combine(output,"05-crimson-rune-stone.png"));
            yield return View(chapter,new Vector3(-.7f,0,34.4f),0,24,3.2f);Save(driver.Arena.view,Path.Combine(output,"05-open-book-preparation.png"));
            yield return View(chapter,new Vector3(0,0,43),0,30,9);Save(driver.Arena.view,Path.Combine(output,"05-hall.png"));
            chapter.progress.BeginCombat();chapter.progress.Win();chapter.ApplyWorld();chapter.elite.enabled=false;yield return new WaitForSeconds(.35f);
            yield return View(chapter,new Vector3(0,0,58.2f),0,18,3.7f);Save(driver.Arena.view,Path.Combine(output,"05-chapel-oak-door.png"));
        }
    }
}
#endif
