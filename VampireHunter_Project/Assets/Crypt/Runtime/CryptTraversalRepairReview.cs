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
    // Explicit opt-in only, using isolated saves and the actual chapter input/physics.
    public sealed class CryptTraversalRepairReview:MonoBehaviour
    {
        public string Output;
        CryptChapter c;CryptCombatDriver d;CryptUtilityPropSet props;CryptInputFrame input;
        readonly List<string> results=new List<string>(),errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--crypt-review-four-repairs");if(i<0 || i+1>=args.Length)return;
            string output=Path.GetFullPath(args[i+1]);var chapter=FindObjectOfType<CryptChapter>();chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(output,"isolated-saves");chapter.GetComponent<CryptCombatDriver>().Automated=true;Camera.main.GetComponent<CryptCinematics>().enabled=false;
            new GameObject("Packaged four repairs verification").AddComponent<CryptTraversalRepairReview>().Output=output;
        }
        void OnEnable(){Application.logMessageReceived+=Logged;}
        void OnDisable(){Application.logMessageReceived-=Logged;}
        void Logged(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Check(bool pass,string text){results.Add((pass?"PASS ":"FAIL ")+text);Debug.Log(results.Last());if(!pass)throw new Exception(text);}
        IEnumerator Start()
        {
            Directory.CreateDirectory(Output+"/images");yield return null;yield return null;
            c=FindObjectOfType<CryptChapter>();d=c.GetComponent<CryptCombatDriver>();props=FindObjectOfType<CryptUtilityPropSet>();c.InputOverride=()=>input;
            int code=0;var stack=new Stack<IEnumerator>();stack.Push(Cases());
            while(stack.Count>0){object next;try{var run=stack.Peek();if(!run.MoveNext()){stack.Pop();continue;}next=run.Current;if(next is IEnumerator nested){stack.Push(nested);continue;}}catch(Exception e){results.Add("FAIL "+e);code=1;break;}yield return next;}
            if(errors.Count>0)code=1;
            File.WriteAllText(Output+"/verification.txt","Unity="+Application.unityVersion+"\nPlatform="+Application.platform+"\nGPU="+SystemInfo.graphicsDeviceName+"\nActual chapter input/controller/camera/physics/AI; explicit fixtures, isolated saves; not a complete OS input playthrough.\n"+string.Join("\n",results)+"\nRuntimeErrors="+errors.Count+"\n"+string.Join("\n",errors)+"\nExit="+code);
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
            #else
            Application.Quit(code);
            #endif
        }
        void Reset(int preset=1){input=default;c.CloseModal();c.SetPreset(preset);c.elite.enabled=false;d.Capture(false);d.Arena.yaw=0;d.Arena.pitch=28;d.Arena.distance=5.2f;d.Arena.CameraRig.Reset();}
        IEnumerator Pose(Vector3 hero,float yaw=0,float pitch=24,float distance=4.5f)
        {
            c.Warp(hero);d.Arena.yaw=yaw;d.Arena.pitch=pitch;d.Arena.distance=distance;d.Arena.CameraRig.Reset();
            for(int i=0;i<36;i++){d.Arena.TickChapterCamera(.03f);yield return null;}
            // Automated players can render hundreds of frames per second. Let real-time
            // foreground fades settle before judging or exporting a review view.
            yield return new WaitForSecondsRealtime(.3f);
        }
        void Photo(string name){var texture=CryptUtilityPropBuildReview.Render(d.Arena.view);File.WriteAllBytes(Output+"/images/"+name+".png",texture.EncodeToPNG());Destroy(texture);}
        void PressE(){d.ProcessInput(new CryptInputFrame{Interact=true});}
        bool SafeCamera()
        {
            var repair=FindObjectOfType<CryptTraversalRepairSet>();
            return !Physics.OverlapSphere(d.Arena.view.transform.position,.12f,1<<8,QueryTriggerInteraction.Ignore).Any(x=>x.name!="Gothic stone pier" && x.name!="Pier base" && !repair.bodies.Contains(x));
        }
        IEnumerator Body(string action,GameObject visual)
        {
            var target=props.originalTargets.Single(x=>x.action==action && (action!="checkpoint" || Vector3.Distance(x.transform.position,new Vector3(visual.transform.position.x,.5f,visual.transform.position.z))<.1f));
            var binding=target.GetComponent<CryptInteractionView>();var body=binding.bodies[0];
            foreach(var direction in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
            {
                Reset(action=="checkpoint" && visual.transform.position.z<10?0:1);yield return new WaitForSeconds(.35f);
                var center=visual.transform.position;var b=body.bounds;
                float extent=Mathf.Abs(direction.x)*b.extents.x+Mathf.Abs(direction.z)*b.extents.z;
                var start=new Vector3(b.center.x,0,b.center.z)-direction*(extent+d.Fighter.body.radius+.40f);
                c.Warp(start);d.Arena.yaw=0;d.Arena.CameraRig.Reset();yield return null;
                float began=Time.time,minClearance=float.PositiveInfinity;
                while(Time.time-began<1.1f)
                {
                    var toward=new Vector3(b.center.x-c.transform.position.x,0,b.center.z-c.transform.position.z).normalized;
                    var local=Quaternion.Euler(0,-d.Arena.CameraYaw,0)*toward;input=new CryptInputFrame{Move=new Vector2(local.x,local.z)};yield return null;
                    foreach(var solid in binding.bodies)
                    {
                        var nearest=solid.bounds.ClosestPoint(new Vector3(c.transform.position.x,solid.bounds.center.y,c.transform.position.z));
                        minClearance=Mathf.Min(minClearance,Vector2.Distance(new Vector2(nearest.x,nearest.z),new Vector2(c.transform.position.x,c.transform.position.z)));
                    }
                }
                input=default;yield return null;
                float remaining=Vector3.Dot(new Vector3(b.center.x,0,b.center.z)-c.transform.position,direction);
                Check(minClearance>d.Fighter.body.radius-.10f && minClearance<d.Fighter.body.radius+.15f,action+" blocks physical approach "+direction+"; minimum clearance="+minClearance.ToString("F2")+"; start="+start+"; end="+c.transform.position);
            }
        }
        IEnumerator Cases()
        {
            var repair=FindObjectOfType<CryptTraversalRepairSet>();
            Check(repair && repair.bodies.Length==5 && repair.bodies.All(x=>x && !x.isTrigger && x.enabled),"five solid body colliders installed separately from activation triggers");
            Check(repair.obstacles.Length==4 && repair.obstacles.All(x=>x.carving),"four physical prop navigation footprints carve around solid objects");
            Check(props.originalTargets.All(x=>x.GetComponent<Collider>().isTrigger && x.GetComponent<DemoInteractable>()),"all original activation triggers and components retained");
            Reset(0);yield return new WaitForSeconds(.35f);yield return Pose(new Vector3(0,0,18.5f),0,28);
            Check(d.NearestInteraction() && d.NearestInteraction().action=="seal","04 ancient seal remains selectable above its low physical plinth");
            yield return Pose(new Vector3(-4,0,15.5f),0,24);Check(d.NearestInteraction() && d.NearestInteraction().action=="record","04 field notes remain selectable");
            Reset(0);yield return new WaitForSeconds(.35f);yield return Pose(new Vector3(2,0,4),0,24);
            Check(d.NearestInteraction() && d.NearestInteraction().action=="checkpoint","solid checkpoint retains its original E target");PressE();Check(c.progress.beforeCheckpointUsed,"checkpoint E still records original progress once");
            if(!Environment.GetCommandLineArgs().Contains("-crypt-skip-body"))
            {
                yield return Body("start",props.runeStone);yield return Body("preparation",props.preparationLectern);
                foreach(var checkpoint in props.checkpoints)yield return Body("checkpoint",checkpoint);
            }
            Reset();yield return new WaitForSeconds(.35f);
            yield return Pose(new Vector3(2,0,34.8f),0,24,3.6f);Photo("05-solid-rune-stone");
            yield return Pose(new Vector3(-.2f,0,35.5f),77,20,3.6f);
            Check(d.NearestInteraction() && d.NearestInteraction().action=="start","same approach point selects visible central rune stone instead of closer lectern");
            var focus=d.GetComponent<CryptInteractionFocus>();var selected=d.NearestInteraction();
            d.Arena.yaw+=.2f;d.Arena.TickChapterCamera(.03f);Check(d.NearestInteraction()==selected,"minor camera motion retains selected target without flicker");Photo("05-rune-stone-selected");
            yield return Pose(new Vector3(-.2f,0,35.5f),258,20,3.6f);
            Check(d.NearestInteraction() && d.NearestInteraction().action=="preparation","turning camera at same point selects open book preparation");
            PressE();Check(c.PreparationOpen,"E executes the displayed preparation target");c.TogglePreparation();yield return null;
            yield return Pose(new Vector3(-.2f,0,35.5f),77,20,3.6f);PressE();Check(c.progress.InCombat,"E executes central rune stone and begins original battle");
            Check(!d.NearestInteraction() || d.NearestInteraction().action!="start","battle start target no longer advertises another begin-battle interaction during combat");

            Reset();yield return new WaitForSeconds(.35f);yield return Pose(new Vector3(0,0,56.2f));
            Check(!d.NearestInteraction() || d.NearestInteraction().action!="exit","old early exit point no longer offers exit interaction");PressE();Check(!c.CompletionOpen,"pressing E at old early point cannot complete the chapter");
            yield return Pose(new Vector3(0,0,59),0,18,3.7f);Check(d.NearestInteraction() && d.NearestInteraction().action=="exit","door-front approach offers exit at aligned anchor");
            PressE();Check(!c.CompletionOpen && c.Notice.Contains("Defeat"),"exit still requires guardian defeat");
            c.progress.BeginCombat();c.progress.Win();c.ApplyWorld();c.elite.enabled=false;PressE();Check(!c.CompletionOpen && c.Notice.Contains("fragment"),"exit still requires antidote fragment");
            c.progress.fragment=true;PressE();Check(!c.CompletionOpen && c.Notice.Contains("survivor"),"exit still requires survivor testimony");
            c.progress.survivorHeard=true;PressE();Check(c.CompletionOpen,"all original requirements open completion at door front");c.CloseModal();Photo("05-door-front-exit");

            yield return Pose(new Vector3(7,0,47.5f),90);yield return null;
            var visibility=d.Arena.view.GetComponent<CryptCameraVisibility>();
            Check(d.Arena.CameraRig.Reach>2.5f && !visibility.HeroHidden && SafeCamera(),"east short-pier camera keeps third-person distance and visible hero; reach="+d.Arena.CameraRig.Reach.ToString("F2"));Photo("05-east-pier-camera-fixed");
            yield return Pose(new Vector3(9.8f,0,43),270);yield return null;
            Check(d.Arena.CameraRig.Reach>2.2f && !visibility.HeroHidden && SafeCamera(),"near-wall camera finds safe lifted/side position; reach="+d.Arena.CameraRig.Reach.ToString("F2"));Photo("05-side-wall-camera-fixed");
            bool safe=true,visible=true;float largestStep=0;Vector3 previous=d.Arena.view.transform.position;
            for(int i=0;i<100;i++)
            {
                d.Arena.yaw=270+Mathf.Sin(i*.045f)*100;yield return null;
                safe&=SafeCamera();visible&=!visibility.HeroHidden;largestStep=Mathf.Max(largestStep,Vector3.Distance(previous,d.Arena.view.transform.position));previous=d.Arena.view.transform.position;
            }
            Check(safe && visible,"continuous orbit near wall stays outside wall and keeps hero visible");Check(largestStep<1.6f,"continuous orbit avoids large camera jumps; maximum frame displacement="+largestStep.ToString("F2"));
            yield return Pose(new Vector3(7,0,47.5f),90);
            Check(d.NearestInteraction() && d.NearestInteraction().action=="survivor","camera-only faded pier does not hide the reachable survivor interaction");PressE();Check(c.progress.survivorHeard && c.ModalOpen,"visible survivor E retains testimony and story modal");c.CloseModal();
            Reset();yield return new WaitForSeconds(.35f);c.BeginBattle();c.elite.GetComponent<NavMeshAgent>().Warp(new Vector3(0,0,50.4f));c.elite.ReceiveBurst(1000); // Corpse fixture, separate from real-AI trial below.
            yield return Pose(new Vector3(0,0,49),0,28);
            Check(d.NearestInteraction()==null && d.EssenceNearby && d.InteractionHint.Contains("Hold E"),"closer essence preserves its deliberate hold-E priority");
            yield return Pose(new Vector3(0,0,51.9f),0,28);Check(d.NearestInteraction() && d.NearestInteraction().action=="fragment","closer visible fragment remains selectable when essence is nearby");
            PressE();Check(c.progress.fragment && c.ModalOpen && !c.progress.essenceConsumed,"fragment E keeps original story and does not consume nearby essence");c.CloseModal();
            foreach(var route in new[]{new[]{new Vector3(0,0,3),new Vector3(0,0,20)},new[]{new Vector3(0,0,23.5f),new Vector3(0,0,31)},new[]{new Vector3(0,0,35.5f),new Vector3(0,0,50.4f)},new[]{new Vector3(0,0,56),new Vector3(0,0,59)}})
            {var path=new NavMeshPath();Check(NavMesh.CalculatePath(route[0],route[1],NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"navigation route remains complete "+route[0]+" to "+route[1]);}
            Reset();yield return new WaitForSeconds(.35f);Check(c.BeginBattle(),"actual AI regression battle starts in preparation area");c.elite.enabled=true;c.Warp(new Vector3(0,0,42.4f));yield return null;
            input=new CryptInputFrame{Lock=true};yield return null;input=default;yield return new WaitForSeconds(.3f);
            float beganBattle=Time.time,nextClick=0,nextTrace=0;int attacks=0,casts=0,dodges=0;var trace=new List<string>();
            while(!c.progress.cleared && !c.GetComponent<DemoHealth>().IsDead && Time.time-beganBattle<30)
            {
                input=default;var delta=c.elite.transform.position-c.transform.position;delta.y=0;
                if(Time.time>=nextTrace){nextTrace=Time.time+.25f;trace.Add((Time.time-beganBattle).ToString("F2")+", HP="+c.GetComponent<DemoHealth>().Health+", guardianHP="+c.elite.GetComponent<DemoEnemy>().Health+", state="+d.Fighter.State+", sword="+d.Fighter.weapon.equipped+", dist="+delta.magnitude.ToString("F2")+", facing="+d.Fighter.transform.forward+", enemyDir="+delta.normalized+", cameraYaw="+d.Arena.CameraYaw.ToString("F1")+", hitCount="+d.Fighter.HitsDealt+", shield="+c.elite.Shielded);}
                if(d.ChapterActionReady && c.elite.PreparingHeavyStrike && c.elite.HeavyWindupProgress>.6f)
                {
                    var side=Vector3.Cross(Vector3.up,c.elite.HeavyDirection).normalized;var local=Quaternion.Euler(0,-d.Arena.CameraYaw,0)*side;
                    input.Move=new Vector2(local.x,local.z);input.Dodge=true;dodges++;
                }
                else if(d.ChapterActionReady && c.elite.Shielded && c.GetSkillStatus(CryptSkill.BloodBurst).Available)
                {d.Capture(false);var point=d.Arena.view.WorldToScreenPoint(c.elite.transform.position);input=new CryptInputFrame{Burst=true,Pointer=point};casts++;}
                else if(delta.magnitude>1.65f){var local=Quaternion.Euler(0,-d.Arena.CameraYaw,0)*delta.normalized;input.Move=new Vector2(local.x,local.z);}
                else if(d.ChapterActionReady && Time.time>nextClick){d.Capture(true);input.Click=true;nextClick=Time.time+.7f;attacks++;}
                yield return null;
            }
            input=default;File.WriteAllText(Output+"/combat-trace.txt",string.Join("\n",trace));Check(c.progress.cleared && casts>0 && attacks>0,"guardian AI battle clears through paid blood burst, timed dodges and real sword contact; casts="+casts+", dodges="+dodges+", clicks="+attacks+", HP="+c.GetComponent<DemoHealth>().Health);Photo("05-combat-regression");
            Reset(0);yield return new WaitForSeconds(.35f);
            var cinema=d.Arena.view.GetComponent<CryptCinematics>();var presenter=d.Arena.view.GetComponent<DemoPresentation>();
            Check(cinema.PlayEntrance(true),"existing entrance presentation can still start with chapter camera repairs");yield return null;
            var column=FindObjectOfType<CryptFreeAssetSet>().stoneColumns[0].GetComponentInChildren<MeshRenderer>();column.forceRenderingOff=true;
            d.Arena.view.GetComponent<CryptCameraObstruction>().SendMessage("LateUpdate");Check(column.forceRenderingOff,"fade restoration preserves cinematic-owned rendering flags");column.forceRenderingOff=false;presenter.Skip();yield return null;
            Reset();yield return new WaitForSeconds(.35f);yield return Pose(new Vector3(0,0,35.1f),0,28,5.2f);Photo("05-preparation-fixed");
            Check(errors.Count==0,"repair views and runtime checks completed without errors");
        }
    }
}
#endif
