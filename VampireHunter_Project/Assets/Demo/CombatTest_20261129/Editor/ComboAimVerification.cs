using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace VampireCombatTest.Editor {
[InitializeOnLoad] public static class ComboAimVerification {
const string Key="AttackAimP18";public const string Output="Evidence/normal-aim-p18-20261130";
static IEnumerator run;static CombatArena a;static CombatFighter h,e;static float resume,lastYaw;static int frame=-1,pass,fail;static StringBuilder report,trace;
static ComboAimVerification(){EditorApplication.update+=Tick;}
[MenuItem("Vampire Demo/Combat Test/Verify Mouse Steering Attacks")]
public static void Begin(){Directory.CreateDirectory(Output);if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);EditorSceneManager.playModeStartScene=null;SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||Time.timeSinceLevelLoad<.3f)return;try{
if(run==null){a=UnityEngine.Object.FindObjectOfType<CombatArena>();a.automated=true;h=a.hero;e=a.enemies[0];foreach(var z in a.enemies){z.hasControl=false;z.health=10000;Place(z,new Vector3(12,0,12));}h.weapon.equipped=true;report=new StringBuilder(DateTime.Now.ToString("O")+" Unity "+Application.unityVersion+" Metal Play Mode\n");trace=new StringBuilder("time,phase,root_yaw,aim_yaw,delta,health,attack\n");pass=fail=0;Time.captureFramerate=60;resume=0;run=Cases();}
if(frame==Time.frameCount)return;frame=Time.frameCount;
if(h.SteeringAttack){float step=Mathf.Abs(Mathf.DeltaAngle(lastYaw,h.transform.eulerAngles.y));trace.AppendLine(Time.time+","+h.motion.Phase+","+h.transform.eulerAngles.y+","+a.yaw+","+step+","+e.health+","+h.Attack.id);if(step>CombatFighter.ComboTurnSpeed*Time.deltaTime+.2f){fail++;report.AppendLine("FAIL angular speed bound "+step);}}
lastYaw=h.transform.eulerAngles.y;
if(Time.time<resume)return;if(run.MoveNext())resume=Time.time+Convert.ToSingle(run.Current);else Finish();
}catch(Exception ex){fail++;report.AppendLine(ex.ToString());Finish();}}
static void Check(bool ok,string s){if(ok)pass++;else fail++;report.AppendLine((ok?"PASS ":"FAIL ")+s);}
static void Place(CombatFighter f,Vector3 p){f.body.enabled=false;f.transform.SetPositionAndRotation(p,Quaternion.identity);f.body.enabled=true;Physics.SyncTransforms();}
static IEnumerator Ready(float rootYaw=0){while(h.State!=CombatState.Free || h.SpecialRemaining>0)yield return .1f;if(a.Locked)a.ToggleTargetLock();Place(h,new Vector3(0,0,-7));h.transform.rotation=Quaternion.Euler(0,rootYaw,0);a.yaw=0;a.pitch=22;h.target=null;h.moveInput=Vector3.zero;h.sprint=false;h.stamina=100;lastYaw=rootYaw;yield return 1.2f;}
static IEnumerator Cases(){
// Both full normal clips use the same view-driven steering as R.
foreach(string id in new[]{"light0","light1"}) {
var preparation=Ready(120);while(preparation.MoveNext())yield return preparation.Current;
h.BeginAttack(h.attacks.Single(x=>x.id==id));yield return .30f;
Check(h.SteeringAttack&&!h.SteeringCombo&&Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,0))<2,id+" opening turns from old body heading to visible mouse heading");
a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));yield return .22f;
Check(h.SteeringAttack&&Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,85))<2,id+" accepts mouse steering during swing");
while(h.State==CombatState.Attack&&h.motion.Phase<.70f)yield return .01f;a.yaw=160;yield return .20f;
Check(h.SteeringAttack&&Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,160))<2,id+" keeps accepting steering late in the full cut");
while(h.SteeringAttack)yield return .01f;float reached=h.transform.eulerAngles.y;yield return .25f;
Check(Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,reached))<.1f,id+" ending does not snap back");
preparation=Ready(120);while(preparation.MoveNext())yield return preparation.Current;Place(e,new Vector3(0,0,-5.9f));float before=e.health;
h.BeginAttack(h.attacks.Single(x=>x.id==id));yield return h.motion.Duration+.2f;
Check(Mathf.Abs(before-e.health-32)<.1f,id+" camera-directed actual blade contact deals exactly 32");
Place(e,new Vector3(12,0,12));preparation=Ready();while(preparation.MoveNext())yield return preparation.Current;Place(e,new Vector3(3,0,-7));Check(a.ToggleTargetLock(),id+" target lock begins");yield return 1.2f;
h.BeginAttack(h.attacks.Single(x=>x.id==id));float original=a.yaw;a.ApplyLook(new Vector2(-10,0));yield return .22f;
Check(a.Locked==e&&Mathf.Abs(Mathf.DeltaAngle(a.yaw,original-17))<.1f,id+" locked swing keeps target and accepts horizontal mouse");
Check(Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,a.yaw))<2,id+" locked swing follows manually adjusted view");
while(h.SteeringAttack)yield return .01f;Place(e,new Vector3(12,0,12));
}
var reset=Ready();while(reset.MoveNext())yield return reset.Current;h.moveInput=Vector3.right;h.Request(CombatCommand.Light);a.yaw=75;yield return .3f;
Check(h.SteeringAttack&&h.transform.position.x>.15f&&Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,75))<2,"Normal attack can strafe slowly while mouse controls facing independently");h.moveInput=Vector3.zero;while(h.SteeringAttack)yield return .01f;
reset=Ready();while(reset.MoveNext())yield return reset.Current;int actions=h.ActionsStarted;h.Request(CombatCommand.Light);yield return .2f;h.Request(CombatCommand.Light);a.yaw=90;
while(h.Attack==null||h.Attack.id!="light1")yield return .01f;yield return .2f;Check(h.SteeringAttack&&Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,90))<2,"Queued backhand inherits current mouse direction");a.yaw=140;yield return .2f;Check(h.SteeringAttack&&Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,140))<2,"Queued backhand remains steerable");while(h.SteeringAttack)yield return .01f;Check(h.ActionsStarted==actions+2,"Two clicks still produce exactly two complete cuts");

var ready=Ready(120);while(ready.MoveNext())yield return ready.Current;
float visibleOpening=a.CameraYaw;Check(h.Request(CombatCommand.Special),"R starts with actor facing away from view");yield return .4f;
Check(Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,visibleOpening))<2,"Opening strike turns to mouse view instead of old body heading");
a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));a.ApplyLook(new Vector2(10,0));yield return .4f;
Check(h.SteeringCombo && Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,visibleOpening+85))<2,"Mouse turns combo during first strike");
while(h.motion.Phase<.44f)yield return .01f;a.yaw=175;yield return .4f;
Check(h.SteeringCombo && Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,175))<2,"Second strike keeps accepting direction changes");
while(h.motion.Phase<.73f)yield return .01f;a.yaw=260;yield return .4f;
Check(h.SteeringCombo && Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,260))<2,"Third strike keeps accepting direction changes");
while(h.SteeringCombo)yield return .01f;float end=h.transform.eulerAngles.y;yield return .4f;
Check(Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,end))<.1f,"Combo ending preserves reached heading without snap-back");
ready=Ready(100);while(ready.MoveNext())yield return ready.Current;Place(e,new Vector3(0,0,-5.9f));float hp=e.health;h.target=null;h.Request(CombatCommand.Special);yield return h.motion.Duration+.3f;
Check(Mathf.Abs(hp-e.health-72)<.1f,"Camera-directed R hits enemy in view for all three 24-damage cuts");
ready=Ready();while(ready.MoveNext())yield return ready.Current;Place(e,new Vector3(3,0,-7));Check(a.ToggleTargetLock(),"Lock active for steering test");yield return 1.2f;h.Request(CombatCommand.Special);float aim=a.yaw;a.ApplyLook(new Vector2(-10,0));yield return .2f;
Check(a.Locked==e,"Mouse steering retains selected enemy");Check(Mathf.Abs(Mathf.DeltaAngle(a.yaw,aim+ -17))<.1f,"Locked R accepts horizontal mouse input");Check(Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,a.yaw))<2,"Locked combo follows manually adjusted heading");
a.SetPause(true);float heading=h.transform.eulerAngles.y;a.ApplyLook(new Vector2(10,0));for(int i=0;i<8;i++)yield return 0;
Check(h.transform.eulerAngles.y==heading,"Pause freezes combo steering");a.SetPause(false);
while(h.SteeringCombo)yield return .01f;
Check(h.State==CombatState.Free,"Steered combo returns to free state");
}
static void Finish(){SessionState.EraseBool(Key);Time.captureFramerate=0;Time.timeScale=1;report.AppendLine("RESULT passed="+pass+" failed="+fail);File.WriteAllText(Output+"/result.txt",report.ToString());File.WriteAllText(Output+"/trace.csv",trace.ToString());run=null;EditorApplication.ExitPlaymode();}
}}
