#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
namespace VampireHunter.Crypt
{
    // Explicit review flag only. Uses isolated progress; native exports include actual IMGUI.
    public sealed class CryptHudStonePolishReview:MonoBehaviour
    {
        public string Output;
        CryptChapter c;CryptCombatDriver d;
        readonly List<string> results=new List<string>(),errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--crypt-review-hud-stone");if(i<0 || i+1>=args.Length)return;
            Application.runInBackground=true;Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
            var chapter=FindObjectOfType<CryptChapter>();chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(Path.GetFullPath(args[i+1]),"isolated-saves");chapter.GetComponent<CryptCombatDriver>().Automated=true;Camera.main.GetComponent<CryptCinematics>().enabled=false;
            new GameObject("Packaged HUD and stone review").AddComponent<CryptHudStonePolishReview>().Output=Path.GetFullPath(args[i+1]);
        }
        void Update()
        {
            // Keep this scripted screenshot fixture running while its window is in the background.
            // The production focus-pause behavior is unchanged outside this opt-in review.
            if(c && c.FocusPaused){c.SetWindowFocus(true);c.ResumeAfterFocus();}
        }
        void OnEnable(){Application.logMessageReceived+=Logged;}
        void OnDisable(){Application.logMessageReceived-=Logged;}
        void Logged(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Check(bool pass,string text){results.Add((pass?"PASS ":"FAIL ")+text);Debug.Log(results.Last());if(!pass)throw new Exception(text);}
        IEnumerator Start()
        {
            Directory.CreateDirectory(Output+"/images");yield return null;yield return null;
            c=FindObjectOfType<CryptChapter>();d=c.GetComponent<CryptCombatDriver>();c.InputOverride=()=>default;
            var stack=new Stack<IEnumerator>();stack.Push(Cases());int code=0;
            while(stack.Count>0){object next;try{var run=stack.Peek();if(!run.MoveNext()){stack.Pop();continue;}next=run.Current;if(next is IEnumerator nested){stack.Push(nested);continue;}}catch(Exception e){results.Add("FAIL "+e);code=1;break;}yield return next;}
            if(errors.Count>0)code=1;
            File.WriteAllText(Output+"/verification.txt","Unity="+Application.unityVersion+"\nPlatform="+Application.platform+"\nGPU="+SystemInfo.graphicsDeviceName+"\nCapture="+(Application.isBatchMode?"actual camera render, without HUD":"actual player framebuffer including HUD")+"\nScripted chapter and actual rendering; isolated saves; not a complete OS input playthrough.\n"+string.Join("\n",results)+"\nRuntimeErrors="+errors.Count+"\n"+string.Join("\n",errors)+"\nExit="+code);
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
            #else
            Application.Quit(code);
            #endif
        }
        IEnumerator Pose(Vector3 hero,float yaw,float pitch,float reach)
        {
            c.Warp(hero);d.Arena.yaw=yaw;d.Arena.pitch=pitch;d.Arena.distance=reach;d.Arena.CameraRig.Reset();
            for(int i=0;i<28;i++){d.Arena.TickChapterCamera(.03f);yield return null;}yield return new WaitForSecondsRealtime(.35f);
        }
        IEnumerator Photo(string name)
        {
            Texture2D image;
            if(Application.isBatchMode)image=CryptUtilityPropBuildReview.Render(d.Arena.view);
            else{yield return new WaitForEndOfFrame();image=ScreenCapture.CaptureScreenshotAsTexture();}
            var pixels=image.GetPixels32();int visible=pixels.Count(p=>p.r+p.g+p.b>30);
            Check(visible>pixels.Length/20,"review image contains presented scene pixels: "+name+" / "+visible);
            File.WriteAllBytes(Output+"/images/"+name+".png",image.EncodeToPNG());Destroy(image);
        }
        static bool OutwardAndFinite(Mesh mesh)
        {
            var vertices=mesh.vertices;if(vertices.Any(v=>float.IsNaN(v.x) || float.IsInfinity(v.x)))return false;
            double volume=0;var center=vertices.Aggregate(Vector3.zero,(a,b)=>a+b)/vertices.Length;
            foreach(int sub in Enumerable.Range(0,mesh.subMeshCount))
            {
                var t=mesh.GetTriangles(sub);for(int i=0;i<t.Length;i+=3)
                {
                    var a=vertices[t[i]];var b=vertices[t[i+1]];var c=vertices[t[i+2]];var n=Vector3.Cross(b-a,c-a);
                    if(n.sqrMagnitude<.000000000001f || Vector3.Dot(n,(a+b+c)/3-center)<-.000001f)return false;
                    volume+=Vector3.Dot(a,Vector3.Cross(b,c))/6.0;
                }
            }
            return volume>.000001;
        }
        IEnumerator Cases()
        {
            var set=FindObjectOfType<CryptHudStonePolishSet>();
            Check(FindObjectsOfType<CryptHudStonePolishSet>().Length==1,"reapplying polish leaves one inventory");
            Check(set.collapsedPier && set.collapsedPier.GetComponentsInChildren<MeshRenderer>().Length==3,"entrance obstruction uses three fractured masses");
            Check(set.coffins.Length==4 && set.coffins.All(x=>x.GetComponentsInChildren<MeshFilter>().Length==5),"all four coffins use layered bodies and split lids");
            Check(set.rubble.Length>50 && set.rubbleVariants.Length==12,"near-ground rubble uses twelve irregular shared mesh variants; objects="+set.rubble.Length);
            Check(set.GetComponentsInChildren<Collider>(true).Length==0 && set.GetComponentsInChildren<DemoInteractable>(true).Length==0,"visual polish adds no collision or interaction authority");
            Check(set.originals.All(s=>s.renderer && !s.renderer.enabled),"replaced placeholder renderers stay hidden");
            var meshes=set.GetComponentsInChildren<MeshFilter>().Select(x=>x.sharedMesh).Distinct().ToArray();
            Check(meshes.All(m=>m && m.subMeshCount==2 && m.vertexCount>24 && m.normals.Length==m.vertexCount && m.uv.Length==m.vertexCount && m.tangents.Length==m.vertexCount),"all fracture meshes retain normals UVs tangents and separate cut surfaces");
            Check(meshes.All(OutwardAndFinite),"all generated fracture faces point outward with nonzero closed volume");
            Check(set.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterials.All(m=>m && m.shader.isSupported)),"foreground stone materials use supported URP shaders");
            Check(FindObjectOfType<CryptTraversalRepairSet>().bodies.Length==5,"previous solid prop repairs remain installed");
            Check(c.GetComponent<CryptCombatDriver>() && d.Arena.CameraRig.ResolvePosition!=null,"previous safe orbit policy remains installed");
            c.SetPreset(0);c.elite.enabled=false;yield return new WaitForSeconds(.3f);
            Check(c.ObjectivePhase=="EXPLORATION","human HUD identifies exploration phase");
            Check(!c.IsHudPoint(new Vector2(Screen.width*.14f,Screen.height*.28f)),"removed left instruction panel no longer blocks world pointer input");
            yield return Pose(new Vector3(0,0,6.2f),0,29,4.5f);yield return Photo("04-entry-hud-and-fractured-pier");
            yield return Pose(new Vector3(-4.0f,0,17),287,32,3.5f);yield return Photo("04-carved-cracked-sarcophagus");
            yield return Pose(new Vector3(1.2f,0,11),235,48,3.3f);yield return Photo("04-irregular-vault-fragments");
            c.SetPreset(1);c.elite.enabled=false;yield return new WaitForSeconds(.35f);yield return Pose(new Vector3(-.2f,0,35.5f),77,20,3.6f);
            Check(c.ObjectivePhase=="PREPARATION" && c.ObjectiveText.Contains("Rune Stone") && !c.ObjectiveText.Contains("pillar"),"preparation objective names the Rune Stone");
            Check(d.NearestInteraction() && d.NearestInteraction().action=="start" && d.InteractionHint.Contains("Rune Stone"),"selected E prompt uses the same Rune Stone name");
            yield return Photo("05-preparation-unified-hud");
            Check(c.TogglePreparation() && c.PreparationOpen,"preparation and full controls still open through existing menu path");
            yield return Photo("05-preparation-and-full-controls");c.TogglePreparation();yield return null;
            Check(c.BeginBattle(),"original battle can start from preparation");
            Check(c.ObjectivePhase=="BLOOD SHIELD" && !c.ObjectiveText.Contains("begin") && !c.PreparationGuidance.Contains("begin the ritual"),"battle start immediately replaces preparation guidance with shield state");
            Check(!d.NearestInteraction() || d.NearestInteraction().action!="start","old begin-battle E prompt stays suppressed during combat");
            c.Warp(new Vector3(0,0,43.2f));yield return Pose(new Vector3(0,0,43.2f),0,28,4.7f);yield return Photo("05-battle-unified-hud");
            Check(c.elite.ReceiveBurst(30),"HUD state fixture uses the original guardian shield-break entry point");yield return null;
            Check(!c.elite.Shielded && c.ObjectivePhase=="SHIELD BROKEN" && c.ObjectiveText.Contains("attack now"),"broken shield updates phase and action prompt immediately");
            yield return Photo("05-shield-broken-hud");
            c.progress.Win();c.ApplyWorld();c.elite.enabled=false;
            Check(c.ObjectivePhase=="CLEARED" && c.ObjectiveText.Contains("fragment") && !c.PreparationGuidance.Contains("begin the ritual"),"clear state asks for fragment without stale start instructions");
            c.progress.fragment=true;Check(c.ObjectiveText.Contains("survivor"),"fragment collection advances objective to survivor");
            c.progress.survivorHeard=true;Check(c.ObjectivePhase=="EXIT READY" && c.ObjectiveText.Contains("north passage"),"testimony advances phase to exit ready");
            foreach(var route in new[]{new[]{new Vector3(0,0,3),new Vector3(0,0,20)},new[]{new Vector3(0,0,35.5f),new Vector3(0,0,50.4f)}})
            {var path=new NavMeshPath();Check(NavMesh.CalculatePath(route[0],route[1],NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"original route stays complete "+route[0]+" to "+route[1]);}
            Check(errors.Count==0,"HUD and stone review completes without runtime errors");
        }
    }
}
#endif
