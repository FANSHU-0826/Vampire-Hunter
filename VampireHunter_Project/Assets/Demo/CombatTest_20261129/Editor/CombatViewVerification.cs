using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VampireCombatTest.Editor
{
    [InitializeOnLoad]
    public static class CombatViewVerification
    {
        const string Pending="CombatViewVerification.Pending";
        const string Output="Evidence/combat-test-20261129/camera-lock-p10";
        static IEnumerator runner;
        static CombatArena a;
        static float next;
        static int frame=-1,passed,failed;
        static string stage;
        static readonly StringBuilder report=new StringBuilder(),trace=new StringBuilder();
        static CombatViewVerification(){EditorApplication.update+=Tick;}
        [MenuItem("Vampire Demo/Combat Test/Verify Lock and Camera")]
        public static void Begin()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
            Directory.CreateDirectory(Output);EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);
            EditorSceneManager.playModeStartScene=null;SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();
        }
        static string F(float n)=>n.ToString("F5",CultureInfo.InvariantCulture);
        static void Check(bool value,string text)
        {if(value)passed++;else failed++;report.AppendLine((value?"PASS ":"FAIL ")+text);}
        static void Place(CombatFighter f,Vector3 p)
        {f.body.enabled=false;f.transform.SetPositionAndRotation(p,Quaternion.identity);f.body.enabled=true;Physics.SyncTransforms();}
        public static void BeginManual()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
            Directory.CreateDirectory(Output);EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);
            EditorSceneManager.playModeStartScene=null;SessionState.SetBool(Pending+".Manual",true);
            SessionState.SetInt(Pending+".Capture",0);EditorApplication.EnterPlaymode();
        }
        public static void CaptureManual()
        {
            var arena=UnityEngine.Object.FindObjectOfType<CombatArena>();
            if(!arena || !EditorApplication.isPlaying)throw new InvalidOperationException("Manual scene must be playing.");
            int index=SessionState.GetInt(Pending+".Capture",0)+1;SessionState.SetInt(Pending+".Capture",index);
            File.AppendAllText(Output+"/manual-input.txt",DateTime.Now.ToString("O")+" capture="+index+" target="+(arena.Locked?arena.Locked.name:"none")+
                " combatTarget="+(arena.hero.target?arena.hero.target.name:"none")+" cameraYaw="+F(arena.CameraYaw)+" heroPosition="+arena.hero.transform.position+"\n");
            ScreenCapture.CaptureScreenshot(Output+"/manual-"+index.ToString("D2")+".png");
        }
        static void Tick()
        {
            if(SessionState.GetBool(Pending+".Manual",false) && EditorApplication.isPlaying && Time.timeSinceLevelLoad>.3f)
            {
                SessionState.EraseBool(Pending+".Manual");
                var arena=UnityEngine.Object.FindObjectOfType<CombatArena>();arena.hero.weapon.equipped=true;Place(arena.hero,Vector3.zero);
                Vector3[] positions={new Vector3(1.2f,0,3),new Vector3(-2.5f,0,4),new Vector3(3,0,5),new Vector3(0,0,8),new Vector3(4,0,7)};
                for(int i=0;i<arena.enemies.Length;i++){arena.enemies[i].hasControl=false;arena.enemies[i].health=1000;Place(arena.enemies[i],positions[i]);}
                File.WriteAllText(Output+"/manual-input.txt","Native MMB/wheel/WASD check / "+DateTime.Now.ToString("O")+"\n");
            }
            if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad<.3f)return;
            try
            {
                if(runner==null)
                {passed=failed=0;report.Clear();trace.Clear();trace.AppendLine("stage,time,game_time,lock_id,yaw,pitch,reach,camera_x,camera_y,camera_z");frame=-1;next=0;runner=Run();}
                if(Time.frameCount==frame)return;frame=Time.frameCount;
                if(a)
                {
                    var p=a.view.transform.position;
                    trace.AppendLine(stage+","+F(Time.unscaledTime)+","+F(Time.time)+","+(a.Locked?a.Locked.GetInstanceID():0)+","+F(a.CameraYaw)+","+F(a.CameraRig.Pitch)+","+F(a.CameraRig.Reach)+","+F(p.x)+","+F(p.y)+","+F(p.z));
                }
                if(Time.unscaledTime<next)return;
                if(runner.MoveNext())next=Time.unscaledTime+(runner.Current is float seconds?seconds:0);
                else Finish();
            }
            catch(Exception e){failed++;report.AppendLine(e.ToString());Finish();}
        }
        static IEnumerator Run()
        {
            a=UnityEngine.Object.FindObjectOfType<CombatArena>();a.automated=true;Time.captureFramerate=0;
            var h=a.hero;var e=a.enemies;
            foreach(var enemy in e){enemy.hasControl=false;enemy.health=1000;Place(enemy,new Vector3(20,0,20));}
            Place(h,Vector3.zero);h.weapon.equipped=true;h.moveInput=Vector3.zero;a.yaw=0;a.pitch=22;a.distance=5;
            stage="settle";yield return 1.2f;
            Place(e[0],new Vector3(1.2f,0,-1));Place(e[1],new Vector3(0,0,3));Place(e[2],new Vector3(-3,0,2));
            stage="nearest-lock";
            float startYaw=a.CameraYaw;
            Check(a.ToggleTargetLock() && a.Locked==e[0],"MMB command selects nearest visible enemy even outside screen center");
            Check(h.target==a.Locked,"Combat target updates in same frame as lock");
            Check(Mathf.Abs(Mathf.DeltaAngle(startYaw,a.CameraYaw))<.001f,"Lock does not immediately snap camera");
            float maxStep=0,previous=a.CameraYaw,lastTime=Time.unscaledTime,maxExcess=0;
            for(int i=0;i<60;i++)
            {
                yield return 0f;float step=Mathf.Abs(Mathf.DeltaAngle(previous,a.CameraYaw));maxStep=Mathf.Max(maxStep,step);
                maxExcess=Mathf.Max(maxExcess,step-CombatCameraRig.LockedYawSpeed*(Time.unscaledTime-lastTime));
                previous=a.CameraYaw;lastTime=Time.unscaledTime;
            }
            Check(maxExcess<.3f,"Locked rotation is rate limited (max step="+F(maxStep)+")");
            a.ScrollTargets(1);Check(a.Locked==e[2],"Wheel up advances one target in circular order");
            a.ScrollTargets(1);Check(a.Locked==e[2],"Same-direction wheel inertia cannot skip through targets");
            a.ScrollTargets(-1);Check(a.Locked==e[0],"Wheel down reverses to previous target");
            Check(h.target==e[0],"Wheel switch and combat target stay synchronized");
            yield return .22f;a.ScrollTargets(8);Check(a.Locked==e[2],"Large wheel delta still advances only one target");
            a.pitch=55;yield return .6f;
            startYaw=a.CameraYaw;float startPitch=a.CameraRig.Pitch;
            a.ToggleTargetLock();Check(!a.Locked && !h.target,"Second MMB unlocks both camera and combat target");
            Check(!a.TryGetLockMarker(out _),"Unlock removes white target dot");
            yield return .5f;
            Check(Mathf.Abs(Mathf.DeltaAngle(startYaw,a.CameraYaw))<.2f,"Unlock keeps current view instead of returning to stale yaw");
            Check(Mathf.Abs(a.CameraRig.Pitch-startPitch)<.2f,"Unlock also preserves current pitch");

            stage="filters";
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=8;
            wall.transform.position=new Vector3(.6f,1,-.5f);wall.transform.localScale=new Vector3(.8f,2,.3f);Physics.SyncTransforms();
            a.ToggleTargetLock();Check(a.Locked==e[1],"Nearest enemy behind wall is excluded");
            UnityEngine.Object.Destroy(wall);yield return .05f;
            e[1].health=0;yield return .05f;Check(!a.Locked && !h.target,"Dead target releases lock and combat target");
            Check(!a.TryGetLockMarker(out _),"Dead target cannot retain white dot");
            e[0].health=0;Place(e[2],new Vector3(0,0,16));a.ToggleTargetLock();
            Check(!a.Locked,"No lock acquired on dead or out-of-range enemies");
            e[0].health=1000;Place(e[0],new Vector3(0,0,4));
            Check(a.ToggleTargetLock() && a.Locked==e[0],"Visible target acquired before occlusion timing check");
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=8;wall.transform.position=new Vector3(0,1,2);wall.transform.localScale=new Vector3(3,2,.2f);Physics.SyncTransforms();
            yield return .3f;Check(a.Locked==e[0],"Brief occlusion does not flicker lock");
            yield return .8f;Check(!a.Locked && !h.target,"Sustained occlusion clears lock");
            UnityEngine.Object.Destroy(wall);yield return .05f;

            stage="stationary";a.yaw=0;a.pitch=22;
            foreach(var enemy in e)Place(enemy,new Vector3(20,0,20));
            yield return 1.5f;
            var positions=new List<Vector3>();var yaws=new List<float>();
            for(int i=0;i<60;i++){yield return 0f;positions.Add(a.view.transform.position);yaws.Add(a.CameraYaw);}
            Vector3 mean=positions.Aggregate(Vector3.zero,(sum,p)=>sum+p)/positions.Count;
            float positionJitter=positions.Max(p=>Vector3.Distance(mean,p));
            Check(positionJitter<.005f,"Stationary camera settles without jitter (max deviation="+F(positionJitter)+"m)");
            Check(yaws.Max()-yaws.Min()<.1f,"Stationary camera has no rotational drift");
            Check(Vector3.Angle(a.view.transform.forward,(a.CameraRig.Focus-a.view.transform.position).normalized)<.1f,"Orbit position and view orientation point at same smoothed pivot");

            stage="lock-deadzone";e[0].health=1000;Place(e[0],new Vector3(0,0,4));a.ToggleTargetLock();yield return 1f;
            Check(a.TryGetLockMarker(out var marker),"Locked on-screen enemy has a white dot");
            Vector3 expected=a.view.WorldToViewportPoint(e[0].transform.position+Vector3.up*1.25f);
            Check(Vector3.Distance(marker,expected)<.0001f,"White dot projects current locked target chest anchor");
            ScreenCapture.CaptureScreenshot(Output+"/locked-white-dot.png");yield return .05f;
            previous=a.CameraYaw;float yawDeviation=0;positions.Clear();
            for(int i=0;i<90;i++)
            {
                Place(e[0],new Vector3(Mathf.Sin(i*.65f)*.02f,0,4));yield return 0f;
                yawDeviation=Mathf.Max(yawDeviation,Mathf.Abs(Mathf.DeltaAngle(previous,a.CameraYaw)));positions.Add(a.view.transform.position);
            }
            mean=positions.Aggregate(Vector3.zero,(sum,p)=>sum+p)/positions.Count;
            Check(yawDeviation<.3f,"Target micro-movement stays inside yaw deadzone (max="+F(yawDeviation)+")");
            Check(positions.Max(p=>Vector3.Distance(mean,p))<.01f,"Target micro-movement cannot shake camera position");
            stage="combat-stability";Place(e[0],new Vector3(0,0,4));yield return .4f;
            h.stamina=100;Check(h.Request(CombatCommand.Special),"R combo starts while target locked");
            Vector3 combatCamera=a.view.transform.position;float combatYaw=a.CameraYaw,maxCombatShift=0,maxCombatYaw=0;
            while(h.State==CombatState.Attack)
            {
                yield return 0f;maxCombatShift=Mathf.Max(maxCombatShift,Vector3.Distance(combatCamera,a.view.transform.position));
                maxCombatYaw=Mathf.Max(maxCombatYaw,Mathf.Abs(Mathf.DeltaAngle(combatYaw,a.CameraYaw)));
            }
            Check(maxCombatShift<.01f && maxCombatYaw<.3f,"R body animation cannot shake camera pivot (shift="+F(maxCombatShift)+"m)");
            Check(Mathf.Abs(Vector3.Dot(a.view.transform.right,Vector3.up))<.001f,"Camera has no animation-driven roll");
            float oldYaw=a.yaw;a.ApplyLook(new Vector2(8,0));Check(a.yaw==oldYaw,"Locked horizontal mouse input does not fight automatic aim");
            a.ToggleTargetLock();
            ScreenCapture.CaptureScreenshot(Output+"/unlocked-no-dot.png");yield return .05f;
            foreach(var enemy in e)Place(enemy,new Vector3(20,0,20));

            stage="free-orbit";yield return .2f;
            oldYaw=a.yaw;previous=a.CameraYaw;a.ApplyLook(new Vector2(250,-250));
            Check(Mathf.Abs(a.yaw-oldYaw)<=20.41f,"Large mouse delta is bounded before orbit integration");
            Check(a.pitch<=55 && a.pitch>=12,"Pitch remains within comfortable limits");
            maxStep=0;maxExcess=0;lastTime=Time.unscaledTime;
            for(int i=0;i<60;i++)
            {
                yield return 0f;float step=Mathf.Abs(Mathf.DeltaAngle(previous,a.CameraYaw));maxStep=Mathf.Max(maxStep,step);
                maxExcess=Mathf.Max(maxExcess,step-CombatCameraRig.FreeYawSpeed*(Time.unscaledTime-lastTime));
                previous=a.CameraYaw;lastTime=Time.unscaledTime;
            }
            Check(maxExcess<.3f,"Free orbit turns smoothly (max step="+F(maxStep)+")");
            yield return .7f;
            Check(Mathf.Abs(Mathf.DeltaAngle(a.CameraYaw,a.yaw))<.1f,"Free orbit settles to input direction");

            stage="collision";a.yaw=0;a.pitch=22;a.distance=5;yield return 1.5f;
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=8;wall.transform.position=new Vector3(0,2,-2.5f);wall.transform.localScale=new Vector3(4,3,.2f);Physics.SyncTransforms();
            yield return .2f;
            Check(a.CameraRig.Reach<3,"Obstruction retracts camera safely");
            Check(!Physics.CheckSphere(a.view.transform.position,.15f,1<<8,QueryTriggerInteraction.Ignore),"Retracted camera does not intersect wall");
            float retracted=a.CameraRig.Reach;UnityEngine.Object.Destroy(wall);yield return .05f;
            Check(a.CameraRig.Reach-retracted<.12f,"Wall release does not pop camera back out");
            yield return 1.4f;Check(a.CameraRig.Reach>4.8f,"Camera gradually restores normal distance");
            float oldReach=a.CameraRig.Reach;a.ScrollTargets(1);yield return 0f;
            Check(oldReach-a.CameraRig.Reach<.12f,"Unlocked wheel zoom is smoothed too");

            stage="pause";Vector3 savedPosition=a.view.transform.position;Quaternion savedRotation=a.view.transform.rotation;
            a.SetPause(true);yield return .25f;
            Check(a.view.transform.position==savedPosition && a.view.transform.rotation==savedRotation,"Pause freezes camera exactly");
            Check(!a.ToggleTargetLock(),"Pause ignores lock command");
            a.SetPause(false);oldYaw=a.yaw;a.ApplyLook(new Vector2(250,0));
            Check(a.yaw==oldYaw,"Cursor recapture discards initial mouse warp");
        }
        static void Finish()
        {
            SessionState.EraseBool(Pending);runner=null;Time.captureFramerate=0;Time.timeScale=1;
            report.Insert(0,"Camera and lock verification / "+DateTime.Now.ToString("O")+" / Unity "+Application.unityVersion+"\n");
            report.AppendLine("RESULT passed="+passed+" failed="+failed);
            File.WriteAllText(Output+"/view-verification.txt",report.ToString());File.WriteAllText(Output+"/camera-trace.csv",trace.ToString());
            Debug.Log("COMBAT_VIEW_VERIFY passed="+passed+" failed="+failed);EditorApplication.ExitPlaymode();
        }
    }
}
