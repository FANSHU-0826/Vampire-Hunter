#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;
namespace VampireHunter.Crypt
{
    public sealed class CryptVisibilityBalanceReview:MonoBehaviour
    {
        public string Output;
        CryptChapter c;CryptCombatDriver d;CombatFighter f;CryptInputFrame input;
        readonly List<string> results=new List<string>(),errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--crypt-review-visibility-balance");if(i<0 || i+1>=args.Length)return;
            string output=Path.GetFullPath(args[i+1]);var chapter=FindObjectOfType<CryptChapter>();chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(output,"isolated-saves");chapter.GetComponent<CryptCombatDriver>().Automated=true;Camera.main.GetComponent<CryptCinematics>().enabled=false;
            new GameObject("Visibility and modest difficulty review").AddComponent<CryptVisibilityBalanceReview>().Output=output;
        }
        void OnEnable(){Application.logMessageReceived+=Logged;}
        void OnDisable(){Application.logMessageReceived-=Logged;}
        void Logged(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Check(bool pass,string text){results.Add((pass?"PASS ":"FAIL ")+text);Debug.Log(results.Last());if(!pass)throw new Exception(text);}
        IEnumerator Start()
        {
            Directory.CreateDirectory(Output+"/images");Application.runInBackground=true;Application.targetFrameRate=60;yield return null;yield return null;
            c=FindObjectOfType<CryptChapter>();d=c.GetComponent<CryptCombatDriver>();f=d.Fighter;c.InputOverride=()=>input;
            int code=0;var stack=new Stack<IEnumerator>();stack.Push(Cases());
            while(stack.Count>0){object next;try{var run=stack.Peek();if(!run.MoveNext()){stack.Pop();continue;}next=run.Current;if(next is IEnumerator nested){stack.Push(nested);continue;}}catch(Exception e){results.Add("FAIL "+e);code=1;break;}yield return next;}
            if(errors.Count>0)code=1;
            File.WriteAllText(Output+"/verification.txt","Unity="+Application.unityVersion+"\nPlatform="+Application.platform+"\nGPU="+SystemInfo.graphicsDeviceName+"\nProduction camera/materials/controller/physics/guardian AI, scripted fixtures, isolated saves; camera images are runtime renders without HUD. Not complete native-input playthrough or human difficulty acceptance.\n"+string.Join("\n",results)+"\nRuntimeErrors="+errors.Count+"\n"+string.Join("\n",errors)+"\nExit="+code);
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
            #else
            Application.Quit(code);
            #endif
        }
        void Reset(int preset=1)
        {
            input=default;c.CloseModal();if(c.PreparationOpen)c.TogglePreparation();c.SetPreset(preset);c.elite.enabled=false;c.ritual.enabled=false;f.weapon.equipped=true;f.ResetForChapter(100);d.Capture(false);d.Arena.ClearChapterLock();d.Arena.yaw=0;d.Arena.pitch=26;d.Arena.distance=4.5f;
        }
        static Renderer[] VisibleParts(GameObject go)=>go?go.GetComponentsInChildren<Renderer>().Where(x=>x.enabled && x.gameObject.activeInHierarchy && x.sharedMaterials.Any(m=>m)).ToArray():new Renderer[0];
        static Bounds BoundsOf(Renderer[] parts){var b=parts[0].bounds;foreach(var r in parts.Skip(1))b.Encapsulate(r.bounds);return b;}
        IEnumerator Pose(Vector3 point,float yaw)
        {
            c.Warp(point);d.Arena.yaw=yaw;d.Arena.pitch=26;d.Arena.distance=4.5f;d.Arena.CameraRig.Reset();d.Arena.view.GetComponent<CryptCameraObstruction>().ResetPose();
            for(int i=0;i<18;i++)yield return null;yield return new WaitForSecondsRealtime(.2f);
        }
        void Photo(string name){var t=CryptUtilityPropBuildReview.Render(d.Arena.view);File.WriteAllBytes(Output+"/images/"+name+".png",t.EncodeToPNG());Destroy(t);}
        IEnumerator Cases()
        {
            Reset();yield return new WaitForSeconds(.3f);
            Check(c.elite.GetComponent<DemoEnemy>().Health==150 && c.elite.GetComponent<DemoEnemy>().maxHealth==150 && c.elite.GetComponent<CombatFighter>().maxHealth==150,"guardian body and combat proxy consistently use 150 HP");
            var art=FindObjectOfType<CryptFreeAssetSet>();var props=FindObjectOfType<CryptUtilityPropSet>();var stones=FindObjectOfType<CryptHudStonePolishSet>();var fire=FindObjectOfType<CryptBrazierLecternSet>();var walls=FindObjectOfType<CryptWallTorchSet>();
            var groups=new Dictionary<string,GameObject>{{"rune",props.runeStone},{"book",props.preparationLectern},{"checkpoint04",props.checkpoints[0]},{"checkpoint05",props.checkpoints[1]},{"column",art.stoneColumns[0]},{"coffin",stones.coffins[0]},{"rubble",stones.rubble[0]},{"collapsed",stones.collapsedPier},{"grave",art.gravestones[0]},{"skull",art.skulls[0]},{"torch",walls.torches[0]},{"brazier",fire.braziers[0]}};
            foreach(var group in groups)
            {
                var parts=VisibleParts(group.Value);Check(parts.Length>0,group.Key+" has visible scene renderers");var bounds=BoundsOf(parts);
                foreach(var direction in new[]{Vector3.forward,Vector3.back})
                {
                    var point=new Vector3(bounds.center.x,0,bounds.center.z)+direction*(bounds.extents.z+.85f);
                    if(!NavMesh.SamplePosition(point,out var sample,2,NavMesh.AllAreas)){results.Add("SKIP no nearby navigable pose "+group.Key+direction);continue;}
                    float yaw=direction.z>0?0:180;yield return Pose(sample.position,yaw);
                    Check(parts.All(r=>r.enabled && !r.forceRenderingOff && CryptCameraObstruction.Opacity(r)>=.44f),group.Key+" remains rendered near player, side="+direction+", minimum opacity="+parts.Min(CryptCameraObstruction.Opacity).ToString("F2"));
                    Check(!d.Arena.view.GetComponent<CryptCameraVisibility>().HeroHidden,group.Key+" approach keeps hero visible");
                    if(direction.z>0 && (group.Key=="rune" || group.Key=="coffin" || group.Key=="collapsed"))Photo("near-"+group.Key);
                }
            }
            var columnParts=VisibleParts(art.stoneColumns[0]);var b=BoundsOf(columnParts);yield return Pose(new Vector3(b.center.x,0,b.center.z+b.extents.z+.9f),180);
            Check(columnParts.All(r=>CryptCameraObstruction.Opacity(r)>.99f),"a nearby column outside the camera-to-hero line stays fully opaque");
            // Hold a reproducible genuinely occluded view, independent of the solver's avoidance.
            d.enabled=false;f.hasControl=false;d.Arena.view.transform.position=new Vector3(b.center.x,b.min.y+2,b.center.z-b.extents.z-1.5f);d.Arena.view.transform.LookAt(c.transform.position+Vector3.up*1.05f);yield return new WaitForSecondsRealtime(.3f);
            Check(columnParts.Any(r=>CryptCameraObstruction.Opacity(r)<.99f) && columnParts.All(r=>CryptCameraObstruction.Opacity(r)>=.44f && r.enabled && !r.forceRenderingOff),"actual foreground occlusion fades partially and retains a visible silhouette");Photo("foreground-column-retained");d.enabled=true;f.hasControl=true;d.Arena.CameraRig.Reset();
            var visibility=d.Arena.view.GetComponent<CryptCameraVisibility>();yield return Pose(new Vector3(10,0,49),90);
            Check(!visibility.SurvivorHidden && !visibility.EntryHidden,"NPC and entrance are never disabled by proximity visibility policy");
            Reset(0);yield return null;var cinema=Camera.main.GetComponent<CryptCinematics>();var presenter=Camera.main.GetComponent<DemoPresentation>();Check(cinema.PlayEntrance(true),"entrance cinematic still opens");yield return null;presenter.Skip();yield return null;yield return null;yield return null;
            var cut=d.Arena.view.GetComponent<CryptCameraCutaway>();cut.SendMessage("LateUpdate");
            Check(columnParts.All(r=>!r || !r.enabled || !r.forceRenderingOff),"cinematic cutaway ownership releases its hidden flags back to gameplay");

            Reset();yield return new WaitForSeconds(.2f);Check(c.BeginBattle(),"guardian tuning trial starts through original preparation rules");c.Warp(new Vector3(0,0,38));c.elite.enabled=true;yield return new WaitForSeconds(1.1f);
            Check(Mathf.Abs(c.elite.GetComponent<NavMeshAgent>().speed-1.4f)<.01f,"shielded pursuit uses modestly increased 1.4 m/s speed");
            c.elite.ReceiveBurst(30);yield return new WaitForSeconds(1.3f);Check(Mathf.Abs(c.elite.GetComponent<NavMeshAgent>().speed-1.8f)<.01f,"broken-shield pursuit uses 1.8 m/s speed");
            Check(c.elite.GetComponent<DemoEnemy>().Health==120 && !c.elite.Shielded,"blood burst still deals exactly 30 and opens shield");
            Reset();yield return new WaitForSeconds(.2f);c.BeginBattle();c.Warp(new Vector3(0,0,43.2f));c.elite.enabled=true;
            float until=Time.time+4;while(c.elite.AttackState!="Heavy strike" && Time.time<until)yield return null;Check(c.elite.AttackState=="Heavy strike","real guardian AI enters readable heavy windup");float started=Time.time;
            while(c.elite.AttackState=="Heavy strike" && Time.time<until)yield return null;float impact=Time.time;Check(Mathf.Abs(impact-started-.9f)<.07f,"heavy telegraph retains 0.9 second reaction time");
            Check(c.GetComponent<DemoHealth>().Health==82,"heavy damage remains 18 rather than increasing punishment");
            until=Time.time+2;while(c.elite.AttackState!="Heavy strike" && Time.time<until)yield return null;
            Check(c.elite.AttackState=="Heavy strike" && Mathf.Abs(Time.time-impact-1.25f)<.08f,"real AI returns to attack after 1.25 second recovery");c.elite.enabled=false;
            var bank=c.GetComponent<CryptSoundscape>().Bank;
            Check(bank.Find("heavyWindup").clips.Select(x=>x.name).OrderBy(x=>x).SequenceEqual(new[]{"GuardianBreath","GuardianGrunt"}),"guardian windup sound remains repository-gap creature breath/grunt cues");
            Check(bank.Find("heavySwing").clips.Single().name=="Swish10","guardian swing sound remains Swish10 weapon whoosh");
        }
    }
}
#endif
