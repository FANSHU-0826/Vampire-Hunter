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
    public static class CombatFacingAudit
    {
        const string Pending="CombatFacingAudit.Pending";
        public const string Root="Evidence/combat-test-20261129/combo-facing-p9";
        static IEnumerator runner;
        static CombatArena arena;
        static float next;
        static int lastFrame=-1;
        static string mode,output;
        static bool sampling,checking;
        static int passed,failed;
        static readonly StringBuilder csv=new StringBuilder(),report=new StringBuilder();
        static readonly List<float[]> samples=new List<float[]>();
        static CombatFacingAudit(){EditorApplication.update+=Tick;}

        [MenuItem("Vampire Demo/Combat Test/Probe R Combo Facing")]
        public static void Menu(){Begin("manual");}
        public static void Begin(string version,string evidenceRoot=Root)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first.");
            EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);EditorSceneManager.playModeStartScene=null;
            SessionState.SetString(Pending,version);SessionState.SetString(Pending+".Root",evidenceRoot);EditorApplication.EnterPlaymode();
        }
        static float Heading(Vector3 direction)=>Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
        static Vector3 BodyForward(CombatFighter h,HumanBodyBones left,HumanBodyBones right)
            =>Vector3.Cross(h.motion.actor.GetBoneTransform(right).position-h.motion.actor.GetBoneTransform(left).position,Vector3.up).normalized;
        static float[] Angles()
        {
            var h=arena.hero;
            return new[]{Heading(h.transform.forward),Heading(BodyForward(h,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg)),
                Heading(BodyForward(h,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm)),Heading(h.motion.actor.bodyRotation*Vector3.forward)};
        }
        static string F(float value)=>value.ToString("F4",CultureInfo.InvariantCulture);
        static void Tick()
        {
            if(string.IsNullOrEmpty(SessionState.GetString(Pending,"")) || !EditorApplication.isPlaying || Time.timeSinceLevelLoad<.3f)return;
            try
            {
                if(runner==null)
                {
                    output=SessionState.GetString(Pending+".Root",Root)+"/"+SessionState.GetString(Pending,"");Directory.CreateDirectory(output);
                    checking=SessionState.GetString(Pending,"")!="before";passed=failed=0;
                    report.Clear();csv.Clear();csv.AppendLine("case,time,state,motion,phase,root_yaw,pelvis_yaw,chest_yaw,body_yaw");
                    report.AppendLine("R facing probe / "+DateTime.Now.ToString("O")+" / Unity "+Application.unityVersion);
                    next=0;lastFrame=-1;runner=Run();
                }
                if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
                if(sampling)
                {
                    var h=arena.hero;float[] a=Angles();samples.Add(new[]{Time.time,a[0],a[1],a[2],a[3]});
                    csv.AppendLine(mode+","+F(Time.time)+","+h.State+","+h.motion.Key+","+F(h.motion.Phase)+","+string.Join(",",a.Select(F)));
                    Debug.DrawRay(h.transform.position+Vector3.up*.05f,h.transform.forward*1.5f,Color.green,1f/30);
                    Debug.DrawRay(h.transform.position+Vector3.up*.1f,BodyForward(h,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg)*1.5f,Color.cyan,1f/30);
                }
                if(Time.time<next)return;
                if(runner.MoveNext())next=Time.time+(runner.Current is float seconds?seconds:0);
                else Finish();
            }
            catch(Exception e){report.AppendLine(e.ToString());Finish();}
        }
        static void Place(CombatFighter h,Vector3 point)
        {h.body.enabled=false;h.transform.SetPositionAndRotation(point,Quaternion.identity);h.body.enabled=true;Physics.SyncTransforms();}
        static void Check(bool value,string name)
        {if(!checking)return;if(value)passed++;else failed++;report.AppendLine((value?"PASS ":"FAIL ")+name);}
        static IEnumerator Run()
        {
            arena=UnityEngine.Object.FindObjectOfType<CombatArena>();arena.automated=true;
            foreach(var e in arena.enemies){e.hasControl=false;e.health=10000;}
            var h=arena.hero;h.weapon.equipped=true;h.moveInput=Vector3.zero;
            Time.captureFramerate=60;
            foreach(string scenario in new[]{"no-target","nearby-unlocked","locked","yaw137-nearby","yaw350-target"})
            {
                mode=scenario;sampling=false;
                while(h.State!=CombatState.Free || h.SpecialRemaining>0)yield return .05f;
                Place(h,Vector3.zero);h.target=null;
                float yaw=scenario=="yaw137-nearby"?137:scenario=="yaw350-target"?350:0;
                h.transform.rotation=Quaternion.Euler(0,yaw,0);
                foreach(var e in arena.enemies)Place(e,new Vector3(12,0,12));
                if(scenario!="no-target")Place(arena.enemies[0],h.transform.rotation*new Vector3(1.1f,0,1.6f));
                if(scenario=="locked" || scenario=="yaw350-target")h.target=arena.enemies[0];
                h.motion.Play("Sword Stance",.15f);yield return .6f;
                float[] start=Angles();samples.Clear();sampling=true;h.stamina=100;
                bool started=h.Request(CombatCommand.Special);float duration=h.motion.Duration;
                report.AppendLine(scenario+" started="+started+" duration="+F(duration)+" start="+string.Join(",",start.Select(F)));
                float[] endPose=null;
                while(h.State==CombatState.Attack)
                {
                    if(h.motion.Phase>.97f)endPose=Angles();
                    yield return 0f;
                }
                int returnStart=samples.Count;
                yield return .65f;
                float[] end=Angles();sampling=false;
                float rootStep=0,pelvisStep=0;
                for(int i=Mathf.Max(1,returnStart);i<samples.Count;i++)
                {rootStep=Mathf.Max(rootStep,Mathf.Abs(Mathf.DeltaAngle(samples[i-1][1],samples[i][1])));pelvisStep=Mathf.Max(pelvisStep,Mathf.Abs(Mathf.DeltaAngle(samples[i-1][2],samples[i][2])));}
                report.AppendLine(scenario+" end="+string.Join(",",end.Select(F))+" delta="+string.Join(",",start.Zip(end,(a,b)=>F(Mathf.DeltaAngle(a,b))))+
                    " returnMaxStep(root/pelvis)="+F(rootStep)+"/"+F(pelvisStep));
                if(endPose!=null)report.AppendLine(scenario+" clipEndingPose="+string.Join(",",endPose.Select(F)));
                float rootDrift=samples.Max(a=>Mathf.Abs(Mathf.DeltaAngle(start[0],a[1])));
                var twists=samples.Select(a=>Mathf.DeltaAngle(a[1],a[2])).ToArray();
                Check(started,scenario+" R starts");
                Check(h.State==CombatState.Free,scenario+" R completes normally");
                Check(rootDrift<.1f && Mathf.Abs(Mathf.DeltaAngle(start[0],end[0]))<.1f,scenario+" controller facing unchanged throughout combo (max="+F(rootDrift)+")");
                Check(Mathf.Abs(Mathf.DeltaAngle(start[1],end[1]))<.5f && Mathf.Abs(Mathf.DeltaAngle(start[2],end[2]))<.5f,scenario+" rendered pelvis/chest return to starting facing");
                Check(rootStep<.1f && pelvisStep<.5f,scenario+" return has no angular snap (pelvis step="+F(pelvisStep)+")");
                Check(twists.Max()-twists.Min()>20,scenario+" natural animated body twist remains");
            }
            while(h.SpecialRemaining>0)yield return .05f;
            mode="cancel-to-roll";Place(h,Vector3.zero);h.target=null;h.moveInput=Vector3.zero;
            foreach(var e in arena.enemies)Place(e,new Vector3(12,0,12));
            h.stamina=100;h.Request(CombatCommand.Special);sampling=true;
            while(!h.CanCancel())yield return 0f;
            h.moveInput=Vector3.right;bool rolled=h.Request(CombatCommand.Roll);
            Check(rolled,"Roll can still cancel R in an allowed gap");
            while(h.State==CombatState.Roll)yield return 0f;
            h.moveInput=Vector3.zero;yield return .2f;sampling=false;
            Check(Mathf.Abs(Mathf.DeltaAngle(90,Heading(h.transform.forward)))<1,"Cancelled R does not pull facing back from requested roll direction");
        }
        static void Finish()
        {
            if(checking)report.AppendLine("RESULT passed="+passed+" failed="+failed);
            sampling=false;runner=null;Time.captureFramerate=0;SessionState.EraseString(Pending);
            File.WriteAllText(output+"/facing.csv",csv.ToString());File.WriteAllText(output+"/probe.txt",report.ToString());
            Debug.Log("COMBAT_FACING_PROBE "+output+"\n"+report);EditorApplication.ExitPlaymode();
        }
    }
}
