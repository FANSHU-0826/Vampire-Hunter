using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace VampireCombatTest.Editor {
[InitializeOnLoad] public static class AttackMoveVerification {
const string Key="AttackMoveP15";public const string Output="Evidence/attack-move-p15-20261130";
static IEnumerator run;static CombatArena a;static CombatFighter h,e;static float resume;static int frame=-1,pass,fail;static StringBuilder report,trace;
static AttackMoveVerification(){EditorApplication.update+=Tick;}
[MenuItem("Vampire Demo/Combat Test/Verify Reduced Attack Movement")]
public static void Begin(){Directory.CreateDirectory(Output);if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);EditorSceneManager.playModeStartScene=null;SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();}
static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||Time.timeSinceLevelLoad<.3f)return;try{
if(run==null){a=UnityEngine.Object.FindObjectOfType<CombatArena>();a.automated=true;h=a.hero;h.guardStyle=GuardStyle.LegacyTimed;e=a.enemies[0];foreach(var z in a.enemies){z.hasControl=false;z.health=10000;Place(z,new Vector3(12,0,12));}h.weapon.equipped=true;report=new StringBuilder(DateTime.Now.ToString("O")+" Unity "+Application.unityVersion+" Metal Play Mode\n");trace=new StringBuilder("time,state,phase,x,z,speed,stamina\n");pass=fail=0;Time.captureFramerate=60;resume=0;run=Cases();}
if(frame==Time.frameCount)return;frame=Time.frameCount;trace.AppendLine(Time.time+","+h.State+","+h.motion.Phase+","+h.transform.position.x+","+h.transform.position.z+","+h.AttackMovementSpeed+","+h.stamina);
if(Time.time<resume)return;if(run.MoveNext())resume=Time.time+Convert.ToSingle(run.Current);else Finish();
}catch(Exception ex){fail++;report.AppendLine(ex.ToString());Finish();}}
static void Check(bool ok,string s){if(ok)pass++;else fail++;report.AppendLine((ok?"PASS ":"FAIL ")+s);}
static void Place(CombatFighter f,Vector3 p){f.body.enabled=false;f.transform.SetPositionAndRotation(p,Quaternion.identity);f.body.enabled=true;Physics.SyncTransforms();}
static IEnumerator Ready(){h.moveInput=Vector3.zero;h.sprint=false;while(h.State!=CombatState.Free||h.SpecialRemaining>0)yield return .05f;yield return .25f;Place(h,new Vector3(0,0,-7));h.target=null;a.yaw=0;h.stamina=100;yield return .2f;}
static IEnumerator Cases(){
var ready=Ready();while(ready.MoveNext())yield return ready.Current;var p=h.transform.position;h.Request(CombatCommand.Light);yield return .4f;Check(Vector3.Distance(p,h.transform.position)<.04f,"Stationary attack stays stationary without movement input");
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.forward;yield return .5f;p=h.transform.position;h.Request(CombatCommand.Light);Check(Mathf.Abs(h.stamina-78)<.01f,"Walking attack pays normal 22 stamina once");yield return .3f;
float walked=Vector3.Distance(p,h.transform.position);Check(walked>.20f&&walked<.46f,"Walking attack keeps reduced motion (distance="+walked+")");Check(h.State==CombatState.Attack&&Mathf.Abs(h.AttackMovementSpeed-.92f)<.02f,"Normal attack settles to .92m/s cap");
h.moveInput=Vector3.zero;yield return .1f;p=h.transform.position;yield return .15f;Check(Vector3.Distance(p,h.transform.position)<.015f,"Releasing movement stops attack drift");
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.forward;h.sprint=true;yield return .6f;p=h.transform.position;h.stamina=100;h.Request(CombatCommand.Light);yield return .3f;float ran=Vector3.Distance(p,h.transform.position);Check(ran>.25f&&ran<.7f,"Run attack decelerates instead of freezing or retaining sprint speed ("+ran+")");Check(Mathf.Abs(h.AttackMovementSpeed-.92f)<.02f,"Holding Shift cannot increase attack movement cap");Check(Mathf.Abs(h.stamina-78)<.02f,"Reduced movement does not drain sprint stamina on top of attack cost");
h.moveInput=Vector3.right;yield return .2f;p=h.transform.position;yield return .2f;Check(h.transform.position.x>p.x+.12f,"Direction can be changed during attack");
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.right;h.BeginAttack(h.attacks.Single(x=>x.id=="light1"));p=h.transform.position;yield return .4f;Check(h.transform.position.x>p.x+.2f,"Reverse normal cut also supports slowed movement");
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.right;h.stamina=100;h.Request(CombatCommand.Special);yield return .4f;Check(h.SteeringCombo&&h.AttackMovementSpeed>.9f,"R combo also allows reduced strafing");a.yaw=90;yield return .4f;Check(Mathf.Abs(Mathf.DeltaAngle(h.transform.eulerAngles.y,90))<2,"R mouse facing remains independent from movement direction");
p=h.transform.position;a.SetPause(true);for(int i=0;i<8;i++)yield return 0;Check(h.transform.position==p,"Pause freezes reduced attack movement");a.SetPause(false);h.Receive(e,5,true,true);p=h.transform.position;yield return .2f;Check(h.State==CombatState.Hurt&&Vector3.Distance(p,h.transform.position)<.02f,"Being hit cancels attack movement immediately");
ready=Ready();while(ready.MoveNext())yield return ready.Current;var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=8;wall.transform.position=new Vector3(.8f,1,-7);wall.transform.localScale=new Vector3(.1f,2,5);Physics.SyncTransforms();h.moveInput=Vector3.right;h.Request(CombatCommand.Light);yield return .9f;Check(h.transform.position.x<.47f,"CharacterController prevents attacking through solid walls");UnityEngine.Object.Destroy(wall);
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.right;h.Request(CombatCommand.Guard);p=h.transform.position;yield return .3f;Check(Vector3.Distance(p,h.transform.position)<.02f,"Guard does not inherit attack movement");
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.right;h.Request(CombatCommand.Roll);p=h.transform.position;yield return .5f;Check(h.transform.position.x>p.x+.7f,"Roll retains its independent displacement");
ready=Ready();while(ready.MoveNext())yield return ready.Current;h.moveInput=Vector3.forward;h.Request(CombatCommand.Light);h.Receive(e,999,true,true);p=h.transform.position;yield return .4f;Check(!h.Alive&&Vector3.Distance(new Vector3(p.x,0,p.z),new Vector3(h.transform.position.x,0,h.transform.position.z))<.02f,"Death clears all attack movement");
}
static void Finish(){SessionState.EraseBool(Key);Time.captureFramerate=0;Time.timeScale=1;report.AppendLine("RESULT passed="+pass+" failed="+fail);File.WriteAllText(Output+"/result.txt",report.ToString());File.WriteAllText(Output+"/trace.csv",trace.ToString());run=null;EditorApplication.ExitPlaymode();}
}}
