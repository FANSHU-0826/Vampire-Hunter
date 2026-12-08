using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VampireCombatTest.Editor
{
    [InitializeOnLoad]
    public static class CombatTestVerification
    {
        const string Key="VampireCombatTest.Verify";
        static IEnumerator runner;
        static double next;
        static readonly StringBuilder report=new StringBuilder();
        static int passed,failed;
        static CombatArena arena;
        static readonly StringBuilder trace=new StringBuilder();
        static int captures;
        static int guardCaptures;
        static CombatTestVerification()
        {EditorApplication.update+=Tick;}

        [MenuItem("Vampire Demo/Combat Test/Run Play Mode Verification")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play mode first.");
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);
            EditorSceneManager.playModeStartScene=null;
            Directory.CreateDirectory("Evidence/normal-aim-p18-20261130/regression");
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad<.25f) return;
            try
            {
                if(runner==null){report.Clear();trace.Clear();captures=0;guardCaptures=0;passed=failed=0;runner=Verify();next=0;}
                if(arena && arena.hero && arena.hero.State==CombatState.Attack)
                {
                    var h=arena.hero;
                    trace.AppendLine(Time.time.ToString("F3")+","+h.motion.Key+","+h.motion.Phase.ToString("F3")+","+h.weapon.BladeBase.ToString("F3")+","+h.weapon.BladeTip.ToString("F3"));
                    int stage=h.motion.Key=="Mixamo Sword Combo"?(h.motion.Phase>.64f?3:h.motion.Phase>.39f?2:h.motion.Phase>.18f?1:0):h.motion.Key=="Sword Attack" && h.motion.Phase>.35f?4:0;
                    if(stage>captures) { captures=stage;ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/action-"+stage+".png"); }
                }
                if(arena && arena.hero && arena.hero.motion.Key=="Sword Block")
                {
                    float phase=arena.hero.motion.SourcePhase;
                    int stage=phase>.95f?4:phase>.7f?3:phase>.45f?2:phase>.2f?1:0;
                    if(stage>guardCaptures){guardCaptures=stage;ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/guard-"+stage+".png");}
                }
                if(Time.unscaledTime<next)return;
                if(runner.MoveNext())next=Time.unscaledTime+(runner.Current is float seconds?seconds:.05f);
                else Finish();
            }
            catch(Exception e){failed++;report.AppendLine(e.ToString());Finish();}
        }
        static void Check(bool condition,string name)
        {if(condition)passed++;else failed++;report.AppendLine((condition?"PASS ":"FAIL ")+name);}
        static void Position(CombatFighter fighter,Vector3 position,Quaternion rotation)
        {
            fighter.body.enabled=false;fighter.transform.SetPositionAndRotation(position,rotation);fighter.body.enabled=true;Physics.SyncTransforms();
        }
        static IEnumerator Verify()
        {
            arena=UnityEngine.Object.FindObjectOfType<CombatArena>();
            Check(arena,"Arena exists");if(!arena)yield break;
            arena.automated=true;
            var hero=arena.hero;hero.guardStyle=GuardStyle.LegacyTimed;var enemy=arena.enemies[0];
            foreach(var e in arena.enemies)e.hasControl=false;
            foreach(var fighter in arena.enemies.Concat(new[]{hero}))
            {
                Check(fighter.beast ? !fighter.motion.actor.isHuman : fighter.motion.actor.avatar && fighter.motion.actor.avatar.isValid && fighter.motion.actor.avatar.isHuman,fighter.label+" valid skeleton (Generic Beast / Humanoid fighter)");
                Check(fighter.motion.library.All(m=>m.clip),fighter.label+" complete clip references");
            }
            Position(hero,new Vector3(0,0,-7),Quaternion.identity);
            foreach(var e in arena.enemies)Position(e,new Vector3(8,0,5+Array.IndexOf(arena.enemies,e)),Quaternion.identity);
            yield return .1f;
            Check(!hero.weapon.equipped && !hero.weapon.sword.gameObject.activeSelf,"Stowed sword starts hidden");
            Check(hero.Request(CombatCommand.Equip) && hero.State==CombatState.Draw,"F command starts draw");
            bool earlyHidden=true,drawRevealed=false;
            while(hero.State==CombatState.Draw)
            {
                if(hero.motion.SourcePhase<.30f)earlyHidden &= !hero.weapon.sword.gameObject.activeSelf;
                if(hero.motion.SourcePhase>.50f)drawRevealed |= hero.weapon.sword.gameObject.activeSelf;
                yield return .01f;
            }
            Check(earlyHidden && drawRevealed,"Drawing reveals sword at extraction rather than flashing at start");
            Check(hero.weapon.equipped && hero.weapon.sword.gameObject.activeSelf,"Draw completes with visible equipped sword");
            Check(hero.Request(CombatCommand.Equip) && hero.State==CombatState.Sheathe,"F command starts sheathing");
            bool sheathVisible=true;
            while(hero.State==CombatState.Sheathe)
            {sheathVisible &= hero.weapon.sword.gameObject.activeSelf;yield return .01f;}
            Check(sheathVisible,"Sword remains visible throughout sheathing animation");
            Check(!hero.weapon.equipped && !hero.weapon.sword.gameObject.activeSelf,"Sword hides when sheathing completes");
            ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/sheathed-hidden.png");
            yield return .25f;
            Check(!hero.weapon.sword.gameObject.activeSelf,"Sword stays hidden during unarmed idle");
            Check(hero.Request(CombatCommand.Equip),"F draws again after hiding");
            while(hero.State==CombatState.Draw)yield return .01f;
            Check(hero.weapon.equipped && hero.weapon.sword.gameObject.activeSelf,"Redraw restores visible sword for combat");
            ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/redrawn-visible.png");
            hero.motion.Play("Sword Stance");
            Check(hero.attacks.Length==3 && hero.attacks.All(a=>a.id=="light0" || a.id=="light1" || a.id=="special"),"Downstroke, backhand and special definitions exist");
            Check(hero.attacks.Where(a=>a.id=="light0"||a.id=="light1").All(a=>Mathf.Abs(a.speed-1.35f)<.001f),"Both complete normal cuts use 1.35x playback");
            Check(!Enum.GetNames(typeof(CombatCommand)).Contains("Heavy"),"Separate heavy command removed");
            Check(hero.attacks.Single(a=>a.id=="light0").motion=="Sword Attack","Normal reuses existing sword clip");
            Check(hero.attacks.Single(a=>a.id=="light0").from==0 && hero.attacks.Single(a=>a.id=="light0").to==1 && hero.attacks.Single(a=>a.id=="light1").motion=="Sword Attack" && hero.attacks.Single(a=>a.id=="light1").from==1 && hero.attacks.Single(a=>a.id=="light1").to==0,"Full original downstroke plus complete historical P5 clip");
            hero.stamina=0;
            int before=hero.ActionsStarted;
            Check(!hero.Request(CombatCommand.Special) && hero.ActionsStarted==before,"Insufficient stamina rejects special");
            hero.stamina=100;
            Check(hero.Request(CombatCommand.Special),"Special starts");
            Check(Mathf.Abs(hero.stamina-64)<.1f,"Special costs 36 once");
            Check(!hero.CanCancel(),"Special start cannot cancel");
            Check(hero.attacks.Single(a=>a.id=="special").windows.Length==3,"Special has three hit windows");
            yield return hero.motion.Duration+.3f;
            Check(hero.weapon.sword.gameObject.activeSelf,"Sword remains equipped");
            hero.stamina=100;hero.moveInput=Vector3.zero;
            Check(hero.Request(CombatCommand.Roll),"Dodge begins");
            float rollDuration=hero.motion.Duration;
            report.AppendLine("ROLL sourceSeconds="+hero.motion.Length("Roll")+" speed="+CombatFighter.RollPlaybackSpeed+" durationSeconds="+rollDuration);
            yield return rollDuration*.32f;
            Check(hero.RollingInvulnerable,"Dodge middle has invulnerability");
            float hp=hero.health;
            hero.Receive(enemy,15,false,false);
            Check(hero.health==hp,"Dodge prevents damage");
            yield return rollDuration+.2f;
            Check(!hero.RollingInvulnerable,"Invulnerability ends");
            Position(hero,new Vector3(0,0,-7),Quaternion.identity);
            Position(enemy,new Vector3(0,0,-5.7f),Quaternion.Euler(0,180,0));
            hero.stamina=100;
            Check(hero.Request(CombatCommand.Guard),"Timed guard begins");
            Check(hero.motion.SourcePhase==0,"Guard starts at source clip beginning");
            Check(Mathf.Abs(hero.motion.Duration-.60f)<.001f,"Full guard animation retains 0.60 second duration");
            yield return .18f;
            hp=hero.health;int blocks=hero.Blocks;
            hero.Receive(enemy,15,false,false);
            Check(hero.health==hp && hero.Blocks==blocks+1,"Front attack parried");
            Check(enemy.State==CombatState.Hurt,"Parry staggers attacker");
            Check(!hero.GuardActive,"Guard consumed after one attack");
            yield return .39f;
            Check(hero.motion.Key=="Sword Block" && hero.motion.SourcePhase>.90f,"Guard reaches source ending within original duration");
            Check(!hero.GuardActive,"Visual guard ending does not extend defense window");
            yield return .8f;
            Check(hero.State==CombatState.Free,"Full guard exits naturally into stance");
            hero.stamina=100;hero.Request(CombatCommand.Guard);
            yield return .18f;
            Position(enemy,hero.transform.position-hero.transform.forward*1.2f,Quaternion.identity);
            hp=hero.health;hero.Receive(enemy,15,false,false);
            Check(hero.health<hp,"Rear attack bypasses guard");
            yield return .7f;
            hero.stamina=100;
            Position(hero,new Vector3(0,0,-7),Quaternion.identity);
            Position(enemy,new Vector3(0,0,-5.8f),Quaternion.Euler(0,180,0));
            hero.target=enemy;enemy.health=enemy.maxHealth;
            int normalStart=hero.ActionsStarted;
            var transitions=new List<string>();
            Action<string,string> record=(previous,nextKey)=>transitions.Add(nextKey);
            hero.motion.Transition+=record;
            Check(hero.Request(CombatCommand.Light),"First left click starts downstroke");
            Check(hero.Attack.id=="light0" && !hero.motion.Backward,"First normal runs right-high to left-low");
            Check(Mathf.Abs(hero.stamina-78)<.1f,"First normal costs 22 stamina");
            float victimHP=enemy.health;
            float downDuration=hero.motion.Duration;
            yield return downDuration*.20f;
            Vector3 downHigh=hero.transform.InverseTransformPoint(hero.weapon.hand.position);
            ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/down-high.png");
            yield return downDuration*.15f;
            Vector3 downLow=hero.transform.InverseTransformPoint(hero.weapon.hand.position);
            Check(downLow.x<downHigh.x-.4f && downLow.y<downHigh.y-.4f,"Downstroke moves own right-high to left-low ("+downHigh+" -> "+downLow+")");
            ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/down-low.png");
            float beforeQueued=hero.stamina;
            Check(!hero.Request(CombatCommand.Light) && hero.ActionsStarted==normalStart+1,"Early second click is buffered, not played during strike");
            Check(hero.stamina==beforeQueued,"Buffered second click costs nothing before execution");
            float beforeSecond=hero.stamina;
            while(hero.Attack!=null && hero.Attack.id=="light0")
            {beforeSecond=hero.stamina;yield return .01f;}
            Check(hero.Attack!=null && hero.Attack.id=="light1" && hero.motion.Key=="Sword Attack" && hero.motion.Backward,"Buffered left click starts complete historical P5 motion");
            Check(hero.ActionsStarted==normalStart+2,"Exactly two inputs authorize two strikes");
            Check(Mathf.Abs(hero.stamina-(beforeSecond-22))<1.5f,"Second normal spends its own 22 stamina, allowing frame regeneration");
            Check(hero.Attack!=null && hero.Attack.from==1 && hero.Attack.to==0 && Mathf.Abs(hero.motion.Duration-hero.motion.Length("Sword Attack")/hero.Attack.speed)<.001f,"Second cut preserves full P5 range at selected playback speed");
            Check(!transitions.Contains("Sword Stance"),"Two cuts blend without resetting to stance");
            float upDuration=hero.motion.Duration;
            yield return Mathf.Max(.001f,upDuration*(.65f-hero.motion.Phase));
            Vector3 upLow=hero.transform.InverseTransformPoint(hero.weapon.BladeTip);
            ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/p5-low.png");
            yield return upDuration*.14f;
            Vector3 upHigh=hero.transform.InverseTransformPoint(hero.weapon.BladeTip);
            Check(upHigh.x>upLow.x+.5f && upHigh.y>upLow.y+.5f,"Historical P5 blade samples retained ("+upLow+" -> "+upHigh+")");
            ScreenCapture.CaptureScreenshot("Evidence/normal-aim-p18-20261130/regression/p5-high.png");
            yield return upDuration*(1-hero.motion.Phase)+.3f;
            hero.motion.Transition-=record;
            Check(Mathf.Abs(enemy.health-(victimHP-64))<.1f,"Two opposing cuts deal 32+32 without duplicate hits");
            Check(hero.ActionsStarted==normalStart+2 && hero.State==CombatState.Free,"No third strike without another left click");
            yield return 1.4f;
            Check(hero.stamina>90,"Stamina recovers after pair");
            enemy.health=500;
            Check(hero.Request(CombatCommand.Light) && hero.Attack.id=="light0","After a pause first click resets to downstroke");
            yield return hero.motion.Length("Sword Attack")/hero.attacks.Single(a=>a.id=="light0").speed+.2f;
            Check(hero.ActionsStarted==normalStart+3,"One click alone never auto-triggers the return cut");
            Check(hero.State==CombatState.Free,"Standalone downstroke completes its normal recovery");
            Check(hero.Request(CombatCommand.Light) && hero.Attack.id=="light1","Ordinary paced click after full downstroke recovery still starts rising cut");
            yield return hero.motion.Duration+.3f;
            // Editor wall-clock waits may run ahead of Play time while the window is unfocused.
            for(int settle=0;hero.State==CombatState.Attack && settle<150;settle++)yield return .02f;
            hero.stamina=100;
            Check(hero.Request(CombatCommand.Light) && hero.Attack.id=="light0","Fresh pair begins downstroke (state="+hero.State+", phase="+hero.motion.Phase+")");
            yield return 1.0f;
            Check(!hero.Request(CombatCommand.Light) && hero.Attack.id=="light0","Second click at one second waits for complete first animation");
            yield return hero.motion.Duration*(1-hero.motion.Phase)+.08f;
            Check(hero.Attack!=null && hero.Attack.id=="light1" && hero.Attack.from==1,"One-second click executes P5 after first clip completes");
            yield return hero.motion.Duration+.3f;
            Check(hero.Request(CombatCommand.Guard),"Guard remains available after normal recovery");
            yield return .8f;
            Check(hero.Request(CombatCommand.Light) && hero.Attack.id=="light0","Defensive action resets normal sequence");
            yield return hero.motion.Length("Sword Attack")/hero.attacks.Single(a=>a.id=="light0").speed+.2f;
            yield return .7f;
            enemy.health=500;hero.stamina=100;
            int tripleStart=hero.ActionsStarted;
            Check(hero.Request(CombatCommand.Light),"Continuous three-click sequence starts");
            Check(!hero.Request(CombatCommand.Light),"Fast double click buffers the backhand");
            yield return hero.motion.Duration+.08f;
            Check(hero.Attack!=null && hero.Attack.id=="light1","Fast double click reaches second cut");
            Check(!hero.Request(CombatCommand.Light),"Third click buffers during backhand strike");
            yield return hero.motion.Duration+.10f;
            Check(hero.Attack!=null && hero.Attack.id=="light0","Continuous third click cycles back to downstroke");
            yield return hero.motion.Length("Sword Attack")/hero.attacks.Single(a=>a.id=="light0").speed+.2f;
            Check(hero.ActionsStarted==tripleStart+3 && hero.State==CombatState.Free,"Three clicks yield exactly three cuts and stop");
            enemy.health=500;
            foreach(string id in new[]{"light0","light1","special"})
            {
                Position(hero,new Vector3(0,0,-7),Quaternion.identity);
                Position(enemy,new Vector3(0,0,-5.9f),Quaternion.Euler(0,180,0));
                var definition=hero.attacks.Single(a=>a.id==id);
                float previous=enemy.health;
                hero.BeginAttack(definition);
                yield return Mathf.Max(hero.motion.Duration,hero.motion.Length("Sword Attack"))+.6f;
                float damage=previous-enemy.health;
                Check(damage>0,id+" animated blade contact (damage="+damage+")");
                Check(Mathf.Abs(damage-definition.damage*definition.windows.Length)<.1f,id+" independently counted strike windows");
            }
            yield return .3f;
            Position(enemy,new Vector3(6,0,6),Quaternion.identity);
            hp=enemy.health;hero.BeginAttack(hero.attacks.Single(a=>a.id=="light0"));
            yield return Mathf.Max(hero.motion.Duration,hero.motion.Length("Sword Attack"))+.6f;
            Check(enemy.health==hp,"Miss does not cause remote damage");
            Position(enemy,new Vector3(0,0,-5.9f),Quaternion.Euler(0,180,0));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=8;
            wall.transform.position=new Vector3(0,1,-6.45f);wall.transform.localScale=new Vector3(3,2,.12f);
            Physics.SyncTransforms();hp=enemy.health;
            hero.BeginAttack(hero.attacks.Single(a=>a.id=="light0"));
            yield return Mathf.Max(hero.motion.Duration,hero.motion.Length("Sword Attack"))+.6f;
            Check(enemy.health==hp,"Wall prevents otherwise reachable animated hit");
            UnityEngine.Object.Destroy(wall);yield return .1f;
            hero.stamina=100;
            Check(hero.Request(CombatCommand.Special),"Special restarts after cooldown");
            var special=hero.attacks.Single(a=>a.id=="special");
            yield return hero.motion.Duration*((special.cancelWindows[0].x+special.cancelWindows[0].y)*.5f);
            Check(hero.CanCancel(),"Special exposes first inter-strike cancel window");
            float cancelStamina=hero.stamina;
            Check(hero.Request(CombatCommand.Roll) && hero.State==CombatState.Roll,"Roll cancels only in permitted gap");
            Check(hero.stamina<=cancelStamina-19.9f,"Cancel spends dodge cost without refund");
            float afterCancel=enemy.health;
            yield return 3f;
            Check(enemy.health==afterCancel,"Cancelled special cannot emit remaining strikes");
            hp=hero.health;
            arena.SetPause(true);
            float savedStamina=hero.stamina;
            yield return .25f;
            Check(hero.stamina==savedStamina,"Pause freezes stamina");
            arena.SetPause(false);
            hero.Receive(enemy,999,true,true);
            Check(!hero.Alive && hero.State==CombatState.Dead,"Lethal damage enters death");
            yield return hero.motion.Duration+.1f;
            Check(hero.gameObject.activeSelf,"Death is displayed before scene reset");
            Check(!hero.Request(CombatCommand.Light),"Dead hero rejects attack input");
            float lowest=new[]{HumanBodyBones.Head,HumanBodyBones.Hips,HumanBodyBones.LeftHand,HumanBodyBones.RightHand,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}
                .Min(b=>hero.motion.actor.GetBoneTransform(b).position.y);
            Check(lowest>=.01f && lowest<.18f,"Death pose settles on floor (lowest joint="+lowest.ToString("F3")+")");
            arena.Restart();yield return .5f;
            arena=UnityEngine.Object.FindObjectOfType<CombatArena>();arena.automated=true;
            Check(arena.hero.health==100 && arena.hero.stamina==100,"Restart restores health and stamina");
            Check(arena.hero.ActionsStarted==0 && !arena.hero.target && arena.hero.Blocks==0,"Restart clears prior action state");
            yield return 7f;
            Check(arena.enemies.Any(e=>e.ActionsStarted>0),"Live squad approaches and initiates attacks");
            Check(arena.hero.health<100,"Live enemy animated attack can damage player");
        }
        static void Finish()
        {
            SessionState.EraseBool(Key);runner=null;
            string directory="Evidence/normal-aim-p18-20261130/regression";Directory.CreateDirectory(directory);
            report.Insert(0,"Runtime verification / "+DateTime.Now.ToString("O")+"\nUnity "+Application.unityVersion+"\n");
            report.AppendLine("RESULT passed="+passed+" failed="+failed);
            report.AppendLine("Visual transition approval still requires model playback review.");
            File.WriteAllText(directory+"/play-verification.txt",report.ToString());
            File.WriteAllText(directory+"/blade-trace.csv",trace.ToString());
            Debug.Log("COMBAT_VERIFY "+(failed==0?"PASS":"FAIL")+" passed="+passed+" failed="+failed);
            EditorApplication.ExitPlaymode();
        }
    }
}
