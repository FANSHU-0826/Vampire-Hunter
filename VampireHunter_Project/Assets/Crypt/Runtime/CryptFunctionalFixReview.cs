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
    // Opt-in regression against production input, physics, AI and isolated save files.
    public sealed class CryptFunctionalFixReview:MonoBehaviour
    {
        public string Output;
        CryptChapter c;CryptCombatDriver d;CombatFighter f;DemoHealth hp;CryptInputFrame input;
        readonly List<string> results=new List<string>(),errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--crypt-review-functional-fixes");if(i<0 || i+1>=args.Length)return;
            string output=Path.GetFullPath(args[i+1]);var chapter=FindObjectOfType<CryptChapter>();
            chapter.autoLoad=false;chapter.saveDirectoryOverride=Path.Combine(output,"isolated-saves");chapter.GetComponent<CryptCombatDriver>().Automated=true;Camera.main.GetComponent<CryptCinematics>().enabled=false;
            new GameObject("Five functional repairs verification").AddComponent<CryptFunctionalFixReview>().Output=output;
        }
        void OnEnable(){Application.logMessageReceived+=Logged;}
        void OnDisable(){Application.logMessageReceived-=Logged;}
        void Logged(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)errors.Add(text+"\n"+stack);}
        void Check(bool pass,string text){results.Add((pass?"PASS ":"FAIL ")+text);Debug.Log(results.Last());if(!pass)throw new Exception(text);}
        IEnumerator Start()
        {
            Directory.CreateDirectory(Output);Application.runInBackground=true;Application.targetFrameRate=60;
            yield return null;yield return null;c=FindObjectOfType<CryptChapter>();d=c.GetComponent<CryptCombatDriver>();f=d.Fighter;hp=c.GetComponent<DemoHealth>();c.InputOverride=()=>input;
            int code=0;var stack=new Stack<IEnumerator>();stack.Push(Cases());
            while(stack.Count>0){object next;try{var run=stack.Peek();if(!run.MoveNext()){stack.Pop();continue;}next=run.Current;if(next is IEnumerator nested){stack.Push(nested);continue;}}catch(Exception e){results.Add("FAIL "+e);code=1;break;}yield return next;}
            if(errors.Count>0)code=1;
            File.WriteAllText(Output+"/verification.txt","Unity="+Application.unityVersion+"\nPlatform="+Application.platform+"\nGPU="+SystemInfo.graphicsDeviceName+"\nProduction chapter/controller, injected input frames, real physics and guardian AI, isolated save fault injection; not a full OS input playthrough.\n"+string.Join("\n",results)+"\nRuntimeErrors="+errors.Count+"\n"+string.Join("\n",errors)+"\nExit="+code);
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
            #else
            Application.Quit(code);
            #endif
        }
        void Reset(int preset=1,bool sword=true)
        {
            input=default;c.CloseModal();if(c.PreparationOpen)c.TogglePreparation();c.SetPreset(preset);c.elite.enabled=false;c.ritual.enabled=false;
            f.weapon.equipped=sword;f.ResetForChapter(100);d.Capture(false);d.Arena.yaw=0;d.Arena.pitch=26;d.Arena.distance=4.5f;d.Arena.ClearChapterLock();
        }
        IEnumerator Press(CryptInputFrame frame){input=frame;yield return null;input=default;yield return null;}
        IEnumerator MoveSample(Vector2 move,bool sprint,Action<float> done)
        {
            Reset(0,sprint);c.Warp(new Vector3(0,0,sprint?38:12));yield return new WaitForSeconds(.2f);
            input=new CryptInputFrame{Move=move,Sprint=sprint};yield return new WaitForSeconds(sprint?.75f:.35f);
            float start=Time.time,path=0;var previous=c.transform.position;
            while(Time.time-start<.3f){yield return null;var delta=c.transform.position-previous;delta.y=0;path+=delta.magnitude;previous=c.transform.position;}
            float speed=path/(Time.time-start);done(speed);input=default;results.Add("MEASURE movement="+move+", sprint="+sprint+", speed="+speed.ToString("F3"));yield return new WaitForSeconds(.2f);
        }
        IEnumerator NPCStrike(bool triggerEnabled,bool solid,Action<int> result)
        {
            Reset();yield return new WaitForSeconds(.2f);Check(c.BeginBattle(),"guardian strike fixture begins explicitly");
            var trigger=FindObjectsOfType<CryptInteractable>().Single(x=>x.action=="survivor").GetComponent<Collider>();trigger.enabled=triggerEnabled;
            c.elite.GetComponent<NavMeshAgent>().Warp(new Vector3(7.95f,0,49));c.Warp(new Vector3(10,0,49));
            GameObject wall=null;if(solid){wall=new GameObject("QA solid cover");wall.layer=8;wall.transform.position=new Vector3(9,1,49);wall.AddComponent<BoxCollider>().size=new Vector3(.2f,2,.8f);}
            c.elite.enabled=true;Physics.SyncTransforms();int before=hp.Health;yield return new WaitForSeconds(2.45f);
            result(before-hp.Health);results.Add("MEASURE heavy damage="+(before-hp.Health)+", trigger="+triggerEnabled+", solid="+solid+", state="+c.elite.AttackState);
            trigger.enabled=true;c.elite.enabled=false;if(wall)Destroy(wall);yield return null;
        }
        string SavePath=>Path.Combine(c.SaveDirectory,"crypt-v1.json");
        bool LoadValue(CryptProgress value){string json=JsonUtility.ToJson(value);File.WriteAllText(SavePath,json);File.WriteAllText(SavePath+".bak",json);return c.Load();}
        void Invalid(string label,Action<CryptProgress> mutate)
        {
            var bad=CryptProgress.Preset(1);mutate(bad);string json=JsonUtility.ToJson(bad);
            Check(!LoadValue(bad) && c.SaveRecoveryRequired && c.SessionBlocked,"reject impossible save: "+label);
            c.Save();c.SendMessage("OnApplicationQuit");
            Check(File.ReadAllText(SavePath)==json && File.ReadAllText(SavePath+".bak")==json,"protect invalid originals: "+label);
            Check(LoadValue(CryptProgress.Preset(1)) && !c.SaveRecoveryRequired,"valid replacement restores recovery path: "+label);
        }
        IEnumerator Cases()
        {
            float a=0,b=0,analog=0;
            yield return MoveSample(Vector2.up,false,x=>a=x);yield return MoveSample(Vector2.one,false,x=>b=x);
            Check(Mathf.Abs(a-2.3f)<.08f && Mathf.Abs(b-a)<.06f,"walking cardinal/diagonal both capped at 2.3 m/s: "+a+" / "+b);
            yield return MoveSample(Vector2.up*.5f,false,x=>analog=x);Check(Mathf.Abs(analog-a*.5f)<.07f,"half magnitude movement remains proportional");
            yield return MoveSample(Vector2.up,true,x=>a=x);yield return MoveSample(Vector2.one,true,x=>b=x);
            Check(Mathf.Abs(a-4.5f)<.12f && Mathf.Abs(b-a)<.08f,"steady sprint cardinal/diagonal both capped at 4.5 m/s: "+a+" / "+b);

            foreach(bool captured in new[]{false,true})foreach(bool overUI in new[]{false,true})
            {
                Reset(0);c.Warp(new Vector3(0,0,14));yield return new WaitForSeconds(.2f);d.Capture(captured);
                int count=f.ActionsStarted;yield return Press(new CryptInputFrame{Dodge=true,PointerOverUI=overUI});yield return new WaitForSeconds(.1f);
                Check(f.State==CombatState.Roll && f.ActionsStarted==count+1 && f.stamina<100,"Space roll independent of capture="+captured+", pointerUI="+overUI);
            }
            Reset(0);c.Warp(new Vector3(0,0,14));yield return new WaitForSeconds(.2f);
            yield return Press(new CryptInputFrame{Equip=true,PointerOverUI=true});yield return new WaitForSeconds(.1f);
            Check(f.State==CombatState.Sheathe,"R sheathe accepted with free cursor over HUD");
            Reset(0);c.Warp(new Vector3(0,0,14));yield return new WaitForSeconds(.2f);int actions=f.ActionsStarted;
            yield return Press(new CryptInputFrame{Combo=true,PointerOverUI=true});yield return new WaitForSeconds(.1f);
            Check(f.State==CombatState.Attack && f.ActionsStarted==actions+1,"F special accepted with free cursor over HUD");
            Reset(0);yield return new WaitForSeconds(.2f);actions=f.ActionsStarted;
            yield return Press(new CryptInputFrame{Click=true,Pointer=new Vector2(Screen.width*.5f,Screen.height*.5f)});
            Check(f.ActionsStarted==actions,"first free-cursor mouse click captures without an accidental attack");
            c.TogglePreparation();actions=f.ActionsStarted;yield return Press(new CryptInputFrame{Dodge=true,Combo=true,Equip=true});
            Check(f.ActionsStarted==actions && Time.timeScale==0,"preparation menu still blocks keyboard actions");c.TogglePreparation();yield return null;

            Reset();c.Warp(new Vector3(0,0,41.5f));yield return new WaitForSeconds(.25f);
            var proxy=c.elite.GetComponent<CombatFighter>();yield return Press(new CryptInputFrame{Lock=true,Pointer=new Vector2(Screen.width*.5f,Screen.height*.5f)});
            Check(!d.Arena.Locked && !d.Arena.CanTarget(proxy) && !d.Arena.HasThreat(12) && c.Notice.Contains("Rune Stone"),"unstarted guardian excluded from lock/threat and gives preparation guidance");
            c.Warp(new Vector3(0,0,43));c.transform.rotation=Quaternion.identity;yield return null;
            Check(!d.Arena.Assist(f),"unstarted guardian excluded from melee aim assist");d.Capture(true);actions=f.ActionsStarted;
            yield return Press(new CryptInputFrame{Click=true});Check(f.ActionsStarted==actions && c.Notice.Contains("has not begun"),"aimed melee on unstarted guardian gives guidance without action");
            c.Warp(new Vector3(0,0,41.5f));yield return new WaitForSeconds(.2f);d.Capture(false);
            int bp=c.progress.bp,corruption=c.progress.committedC,enemyHP=c.elite.GetComponent<DemoEnemy>().Health;
            var pointer=d.Arena.view.WorldToScreenPoint(c.elite.transform.position);
            yield return Press(new CryptInputFrame{Burst=true,Pointer=new Vector2(pointer.x,pointer.y)});yield return new WaitForSeconds(1.05f);
            Check(c.Action==null && c.progress.bp==bp && c.progress.committedC==corruption && c.elite.GetComponent<DemoEnemy>().Health==enemyHP && c.elite.Shielded && c.Notice.Contains("Rune Stone"),"real Q against unstarted guardian costs no BP/C and retains shield/health");
            Check(!c.TryBurst(c.elite.transform.position) && c.progress.bp==bp,"direct Q API also rejects unstarted guardian");
            Reset();c.Warp(new Vector3(0,0,38));yield return new WaitForSeconds(.2f);bool explorationCast=c.TryBurst(new Vector3(0,0,39));Check(explorationCast,"ordinary exploration Q remains available: "+c.Notice);yield return new WaitForSeconds(1.05f);
            Check(c.progress.bp==0 && c.progress.committedC==30,"legitimate exploration Q keeps original cost");
            Reset();yield return new WaitForSeconds(.2f);Check(c.BeginBattle(),"explicit start remains available");c.Warp(new Vector3(0,0,41.5f));yield return new WaitForSeconds(.2f);
            Check(d.Arena.CanTarget(proxy) && d.Arena.HasThreat(12) && d.Arena.ToggleTargetLock(),"started guardian becomes a lockable combat threat");
            Check(c.TryBurst(c.elite.transform.position),"started guardian accepts Blood Burst");yield return new WaitForSeconds(1.05f);
            Check(!c.elite.Shielded && c.elite.GetComponent<DemoEnemy>().Health==c.elite.GetComponent<DemoEnemy>().maxHealth-30 && c.progress.bp==0 && c.progress.pendingC==5,"combat Q breaks shield, deals 30 and pays pending C once");
            float cd=c.GetSkillStatus(CryptSkill.BloodBurst).CooldownRemaining;c.TogglePreparation();yield return new WaitForSecondsRealtime(.25f);
            Check(Mathf.Abs(c.GetSkillStatus(CryptSkill.BloodBurst).CooldownRemaining-cd)<.01f,"menu still freezes skill cooldown");c.TogglePreparation();
            hp.TakeDamage(1000,true);yield return null;c.Retry();yield return null;
            Check(hp.Health==100 && f.health==100 && f.stamina==100 && f.body.enabled && !c.progress.InCombat && c.progress.pendingC==0 && c.progress.committedC==25,"death retry restores controller and rolls back pending corruption");

            int covered=0,open=0,solid=0;yield return NPCStrike(true,false,x=>covered=x);yield return NPCStrike(false,false,x=>open=x);yield return NPCStrike(true,true,x=>solid=x);
            Check(covered==18 && open==18,"NPC interaction trigger no longer absorbs real guardian heavy strike");
            Check(solid==0,"solid cover still blocks real guardian heavy strike");

            Reset();yield return null;Directory.CreateDirectory(c.SaveDirectory);
            Invalid("uninfected clear",p=>{p.infected=false;p.cleared=true;p.fragment=true;p.survivorHeard=true;p.phase="Cleared";p.bp=0;p.burstEquipped=false;});
            Invalid("echo gate before infection",p=>{p.infected=false;p.bp=0;p.burstEquipped=false;});
            Invalid("unknown phase",p=>p.phase="Won");Invalid("phase/clear contradiction",p=>p.phase="Cleared");
            Invalid("combat without infection",p=>{p.phase="Combat";p.infected=false;});
            Invalid("combat without echo gate",p=>{p.phase="Combat";p.echoAttuned=false;});
            Invalid("reward before victory",p=>p.survivorHeard=true);Invalid("essence before victory",p=>p.essenceConsumed=true);
            Invalid("permanent fallen without infection",p=>{p.infected=false;p.permanentFallen=true;p.committedC=100;});
            Invalid("pending corruption outside combat",p=>p.pendingC=5);Invalid("corruption overflow",p=>{p.phase="Combat";p.pendingC=90;});
            var cleared=CryptProgress.Preset(1);cleared.BeginCombat();cleared.Win();cleared.fragment=cleared.survivorHeard=cleared.essenceConsumed=true;cleared.savedHP=73;cleared.potions=1;cleared.resumeRoom=4;
            Check(LoadValue(cleared) && c.progress.cleared && c.progress.fragment && c.progress.survivorHeard && c.progress.essenceConsumed && c.progress.savedHP==73 && c.progress.potions==1 && c.progress.resumeRoom==4,"coherent cleared save retains rewards, supplies, health and room 04");
            c.ApplyWorld();c.CloseModal();string clearedNotice=c.Notice;yield return Press(new CryptInputFrame{Lock=true,Pointer=new Vector2(Screen.width*.5f,Screen.height*.5f)});
            Check(!d.Arena.Locked && c.Notice==clearedNotice && !c.RejectUnstartedGuardian(c.elite.GetComponent<DemoEnemy>()),"lock after victory does not show unstarted-ritual guidance");
            cleared.schemaVersion=1;cleared.echoAttuned=false;Check(LoadValue(cleared) && c.progress.schemaVersion==3 && c.progress.echoAttuned,"schema one completed save migrates echo gate");
            cleared.schemaVersion=2;cleared.echoAttuned=true;Check(LoadValue(cleared) && c.progress.schemaVersion==3,"schema two completed save migrates normally");
            var combat=CryptProgress.Preset(1);combat.BeginCombat();combat.PayBlood(20,5);combat.potions=1;
            Check(LoadValue(combat) && !c.progress.InCombat && c.progress.pendingC==0 && c.progress.committedC==25 && c.progress.potions==1 && c.progress.resumeRoom==5,"combat interruption preserves supplies and rolls back pending C at safe 05 entry");
            combat.schemaVersion=1;combat.echoAttuned=false;Check(LoadValue(combat) && c.progress.echoAttuned && !c.progress.InCombat,"schema one interrupted combat migrates and recovers");
            var dead=CryptProgress.Preset(1);dead.savedHP=0;Check(LoadValue(dead) && c.progress.savedHP==100,"dead save still recovers through retry rules");
            var fallen=CryptProgress.Preset(1);fallen.permanentFallen=true;fallen.committedC=100;fallen.bp=150;Check(LoadValue(fallen) && c.progress.permanentFallen && c.progress.bp==150,"valid permanent fallen state remains irreversible");
            Check(LoadValue(new CryptProgress()) && !c.progress.infected,"fresh pre-infection save remains valid");
            var good=CryptProgress.Preset(1);good.foundCloth=true;LoadValue(good);string backup=File.ReadAllText(SavePath+".bak");
            File.WriteAllText(SavePath,"{broken");Check(c.Load() && c.progress.foundCloth && !string.IsNullOrEmpty(c.SaveNotice),"syntax-bad primary recovers backup");
            c.Save();Check(File.ReadAllText(SavePath+".bak")==backup,"saving recovered progress preserves last good backup");
            File.WriteAllText(SavePath,JsonUtility.ToJson(new CryptProgress{phase="Invalid"}));Check(c.Load() && c.progress.foundCloth,"logical-bad primary also recovers backup");
            c.Save();Check(File.ReadAllText(SavePath+".bak")==backup,"logical-bad primary never replaces valid backup during rotation");
            c.ApplyWorld();c.RestoreSavedLocation();yield return null;
        }
    }
}
#endif
