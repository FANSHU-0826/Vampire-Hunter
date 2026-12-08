#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace VampireHunter.Crypt
{
    // Opt-in validation of the actual player build, with a separate save directory.
    public sealed class CryptEffectsBuildVerification : MonoBehaviour
    {
        string output;
        readonly List<string> results = new List<string>();
        readonly List<string> errors = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--crypt-verify-effects");
            if (index < 0 || index + 1 >= args.Length) return;
            string folder = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(folder);
            var chapter = FindObjectOfType<CryptChapter>();
            chapter.autoLoad = false;
            chapter.saveDirectoryOverride = Path.Combine(folder, "test-saves");
            Camera.main.GetComponent<CryptCinematics>().enabled = false;
            new GameObject("Packaged effects verification").AddComponent<CryptEffectsBuildVerification>().output = folder;
        }

        void OnEnable(){Application.logMessageReceived += Logged;}
        void OnDisable(){Application.logMessageReceived -= Logged;}
        void Logged(string message,string stack,LogType type)
        {if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(message+"\n"+stack);}
        void Check(bool pass,string name){results.Add((pass?"PASS ":"FAIL ")+name);}

        IEnumerator Start()
        {
            yield return null; yield return null;
            var checks=Checks();
            while(true)
            {
                object next;
                try{if(!checks.MoveNext())break;next=checks.Current;}
                catch(Exception error){results.Add("FAIL "+error);break;}
                yield return next;
            }
            Check(errors.Count==0,"no runtime errors while creating packaged effects");
            File.WriteAllText(Path.Combine(output,"packaged-effects.txt"),"Unity "+Application.unityVersion+" / "+Application.platform+" / "+SystemInfo.graphicsDeviceName+"\n"+string.Join("\n",results)+"\n"+string.Join("\n",errors));
            Application.Quit(results.Any(r=>r.StartsWith("FAIL "))?1:0);
        }

        IEnumerator Checks()
        {
            var chapter=FindObjectOfType<CryptChapter>();
            Check(chapter.telegraphMaterial && chapter.telegraphMaterial.shader.isSupported && Shader.Find("VampireHunter/CryptTelegraph"),"telegraph shader survives player stripping and is supported");
            var point=chapter.transform.position+Vector3.forward*2;
            var circle=CryptEffects.Telegraph(point,2.4f,1.7f);
            var fan=CryptEffects.FanTelegraph(point+Vector3.right*4,Vector3.left,2.4f,60,1.7f);
            Check(circle.transform.Find("Stylized telegraph fill") && fan.transform.Find("Stylized telegraph fill"),"circle and directional danger fills are created in the player");
            foreach(var renderer in circle.GetComponentsInChildren<Renderer>().Concat(fan.GetComponentsInChildren<Renderer>()))
                Check(renderer.sharedMaterial.shader.isSupported,"packaged danger material is supported: "+renderer.name);
            CryptEffects.Burst(point,Color.red);
            CryptEffects.Shatter(point+Vector3.right*2);
            CryptEffects.Spark(point+Vector3.left*2);
            yield return new WaitForSeconds(.12f);
            foreach(string name in new[]{"Blood burst streaks","Blood burst mist plumes","Shield crystal shards","Shatter energy sparks"})
                Check(FindObjectsOfType<ParticleSystem>().Any(p=>p.name==name && p.particleCount>0),"packaged effect emits live particles: "+name);
            var art=FindObjectOfType<CryptFreeAssetSet>();
            if(art)
            {
                Check(art.stoneColumns.Length==20 && art.altar && art.gravestones.Length==6,"packaged scene retains imported stone columns, carved altar and gravestones");
                Check(art.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).All(m=>m && m.shader && m.shader.isSupported && !m.shader.name.Contains("Error")),"new art materials survive player shader stripping");
                Check(art.originals.Where(s=>s.filter && s.filter.sharedMesh!=s.mesh).All(s=>s.renderer.sharedMaterial.GetTexture("_BaseMap") && s.renderer.sharedMaterial.GetTexture("_BumpMap")),"packaged stone floor retains scanned color and normal textures");
                Check(art.torches.SelectMany(t=>t.GetComponentsInChildren<ParticleSystem>()).Any(p=>p.isPlaying && p.particleCount>0),"packaged imported torch prefabs emit live fire particles");
            }
            var furnishings=FindObjectOfType<CryptBrazierLecternSet>();
            if(furnishings)
            {
                Check(furnishings.braziers.Length==9 && furnishings.lectern,"packaged scene retains nine detailed iron braziers and the open-book lectern");
                Check(furnishings.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial.shader.isSupported && r.sharedMaterial.GetTexture("_BaseMap") && r.sharedMaterial.GetTexture("_BumpMap")),"packaged replacement models retain supported textured URP materials");
                Check(furnishings.GetComponentsInChildren<ParticleSystem>().All(p=>p.isPlaying && p.particleCount>0 && p.GetComponent<Renderer>().sharedMaterial.GetTexture("_BaseMap")),"packaged braziers emit live alpha-textured flame and embers");
                var flames=furnishings.GetComponentsInChildren<ParticleSystem>().Where(p=>p.name=="Brazier tapered flame").ToArray();
                Check(flames.Length==9 && flames.All(p=>p.textureSheetAnimation.enabled && p.textureSheetAnimation.numTilesX==8 && p.textureSheetAnimation.numTilesY==4),"packaged braziers retain the 32-frame fire animation");
                Check(flames.All(p=>p.GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_FLIPBOOKBLENDING_ON") && p.GetComponent<Renderer>().sharedMaterial.GetColor("_BaseColor").maxColorComponent<=1.2f),"packaged fire keeps flipbook interpolation and restrained brightness");
                Check(furnishings.stoppedEffects.All(e=>!e.activeInHierarchy) && FindObjectsOfType<CryptInteractable>().Any(t=>t.action=="record"),"packaged scene stops the old block fire and preserves the notes investigation target");
            }
            var walls=FindObjectOfType<CryptWallTorchSet>();
            if(walls)
            {
                Check(walls.wallSegments.Length==19 && walls.wallPanels.Length==80 && walls.torches.Length==6,"packaged scene retains A1 masonry and all six B2 wall torches");
                Check(walls.wallPanels.All(p=>{var m=p.GetComponent<Renderer>().sharedMaterial;return m.shader.isSupported && m.GetTexture("_BaseMap") && m.GetTexture("_BumpMap");}) && walls.torches.All(t=>t.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.isSupported),"packaged stone walls and iron torches retain supported textured URP materials");
                Check(walls.croppedTorch.bounds.max.z<=.406f && walls.croppedTorch.GetIndexCount(0)/3<19336 && walls.removedLegacyWallTriangles>1000,"packaged scene keeps the supplied-wall trim and legacy brick removal");
                var wallFlames=walls.GetComponentsInChildren<ParticleSystem>().Where(p=>p.name=="Wall torch natural flame").ToArray();
                Check(wallFlames.Length==6 && wallFlames.All(p=>p.isPlaying && p.particleCount>0 && p.textureSheetAnimation.enabled && p.textureSheetAnimation.numTilesX==8 && p.textureSheetAnimation.numTilesY==4 && p.GetComponent<Renderer>().sharedMaterial.IsKeywordEnabled("_FLIPBOOKBLENDING_ON")),"packaged B2 torches emit the refined 32-frame natural fire");
                Check(walls.GetComponentsInChildren<Collider>(true).Length==0 && walls.GetComponentsInChildren<DemoInteractable>(true).Length==0 && FindObjectsOfType<CryptInteractable>().Any(t=>t.action=="record"),"packaged wall imports preserve existing collision and investigation authority");
                var cut=FindObjectOfType<CryptCameraCutaway>();Check(walls.GetComponentsInChildren<MeshRenderer>().All(r=>cut.vaultRibs.Contains(r)),"packaged masonry retains the chapter camera cutaway links");
            }
            yield return new WaitForSeconds(1.8f);
            Check(!FindObjectsOfType<CryptEffects>().Any(),"all temporary packaged effects expire");
            if(Environment.GetCommandLineArgs().Contains("--crypt-fire-review")) yield return CryptFireBuildReview.Capture(chapter,Path.Combine(output,"images"));
            if(Environment.GetCommandLineArgs().Contains("--crypt-wall-review")) yield return CryptWallTorchBuildReview.Capture(chapter,Path.Combine(output,"images"));
        }
    }
}
#endif
