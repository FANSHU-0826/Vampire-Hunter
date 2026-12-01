using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace VampireCombatTest.Editor {
[InitializeOnLoad] public static class BloodBeastVerification {
const string Pending="BloodBeast.Pending";
static CombatArena arena;static CombatFighter h,b;static BloodBeastBrain brain;
static IEnumerator routine;static float resume;static int lastFrame=-1,passed,failed;
static StringBuilder report,trace;static string mode,stage;static RenderTexture rt;static Texture2D pixels;static int frame;static bool capturing;static string directory;
static BloodBeastVerification(){EditorApplication.update+=Tick;}
[MenuItem("Vampire Demo/Combat Test/Blood Beast/Verify Interactions")]
public static void Verify()=>Begin("verify");
[MenuItem("Vampire Demo/Combat Test/Blood Beast/Record Complete Motions")]
public static void Motions()=>Begin("motions");
[MenuItem("Vampire Demo/Combat Test/Blood Beast/Record Attack Interactions")]
public static void Interactions()=>Begin("interactions");
public static void Begin(string kind){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");mode=kind;directory=BloodBeastCommands.Output+"/"+kind;Directory.CreateDirectory(directory);EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);EditorSceneManager.playModeStartScene=null;SessionState.SetString(Pending,kind);EditorApplication.EnterPlaymode();}
static void Tick(){if(!EditorApplication.isPlaying || Time.timeSinceLevelLoad<.3f || string.IsNullOrEmpty(SessionState.GetString(Pending,"")))return;
try {
 if(routine==null){mode=SessionState.GetString(Pending,"");directory=BloodBeastCommands.Output+"/"+mode;Directory.CreateDirectory(directory);arena=Object.FindObjectOfType<CombatArena>();arena.automated=true;h=arena.hero;h.guardStyle=GuardStyle.LegacyTimed;b=arena.enemies.Single(e=>e.beast);brain=b.beast;brain.autonomous=false;
 foreach(var z in arena.enemies.Where(e=>!e.beast)){z.hasControl=false;z.body.enabled=false;z.transform.position=new Vector3(12,0,12);}
 report=new StringBuilder("Blood Beast runtime / "+DateTime.Now.ToString("O")+"\nUnity "+Application.unityVersion+" macOS Metal\n");trace=new StringBuilder("frame,time,stage,beast_state,motion,phase,hero_hp,beast_hp,hero_hits,beast_hits\n");passed=failed=frame=0;resume=0;lastFrame=-1;
 Time.captureFramerate=30;
 routine=mode=="motions"?ShowMotions():mode=="interactions"?ShowInteractions():Tests();
 }
 if(lastFrame==Time.frameCount)return;lastFrame=Time.frameCount;
 if(Time.time>=resume){if(!routine.MoveNext()){Finish();return;}resume=Time.time+Convert.ToSingle(routine.Current);}
 trace.AppendLine(frame+","+Time.time.ToString("F3")+","+stage+","+b.State+","+b.motion.Key+","+b.motion.Phase.ToString("F3")+","+h.health+","+b.health+","+h.HitsDealt+","+b.HitsDealt);
 if(capturing && Time.frameCount%2==0)Capture();
 }catch(Exception e){failed++;report.AppendLine("EXCEPTION "+e);Debug.LogException(e);Finish();}}
static void Check(bool ok,string message){report.AppendLine((ok?"PASS ":"FAIL ")+message);if(ok)passed++;else failed++;}
static void Position(CombatFighter f,Vector3 position,Quaternion rotation){f.body.enabled=false;f.transform.SetPositionAndRotation(position,rotation);f.body.enabled=true;f.moveInput=Vector3.zero;Physics.SyncTransforms();}
static void Pair(float distance=1.15f){Position(h,new Vector3(0,0,-6),Quaternion.identity);Position(b,new Vector3(0,0,-6+distance),Quaternion.Euler(0,180,0));h.target=b;b.target=h;h.weapon.equipped=true;h.motion.Play("Sword Stance",.1f);b.motion.Play("Idle1_Action",.1f);}
static AttackDefinition A(string id)=>b.attacks.Single(a=>a.id=="beast-"+id);
static IEnumerator Tests(){stage="Asset and graph validation";Pair();h.health=1000;b.health=1000;
Check(arena.enemies.Length==5,"Existing four Zombies plus one Beast in same combat scene");
Check(!b.motion.actor.isHuman,"Beast keeps original Generic skeleton");Check(b.motion.library.Length==20,"13 dynamic + 5 static + 2 authored motion entries");
Check(b.GetComponentInChildren<SkinnedMeshRenderer>().bones.Length==55,"55 skinned bones");
var material=b.GetComponentInChildren<Renderer>().sharedMaterial;
Check(material.shader.name=="Universal Render Pipeline/Lit" && ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(material.GetTexture("_BumpMap")))).textureType==TextureImporterType.NormalMap,"URP shader and correctly imported normal map");
var leap=b.motion.Find("Pounce").clip;float seam=leap.length*.5f;float largest=0;
foreach(var binding in AnimationUtility.GetCurveBindings(leap).Where(x=>x.propertyName.StartsWith("m_LocalPosition"))){var curve=AnimationUtility.GetEditorCurve(leap,binding);largest=Mathf.Max(largest,Mathf.Abs(curve.Evaluate(seam+.01f)-curve.Evaluate(seam-.01f))*.4f);}
Check(largest<.02f,"Pounce apex has continuous sampled positions (max seam delta="+largest+")");
Pair(3.7f);Check(arena.ToggleTargetLock() && arena.Locked==b && h.target==b,"Middle-button lock system targets Generic Blood Beast");arena.ToggleTargetLock();

foreach(var e in b.motion.library){b.motion.Play(e.key,.12f,0,1,1,false);yield return .22f;Check(b.motion.Ready && !float.IsNaN(b.motion.SourcePhase),"Playable evaluates "+e.key);if(e.key=="Recoil"){
var bones=b.GetComponentInChildren<SkinnedMeshRenderer>().bones;float radius=bones.Max(t=>Vector3.Distance(t.position,b.transform.position));
Check(radius<3.4f,"Recoil skin bones remain within character bounds (max radius="+radius+")");
var mesh=new Mesh();b.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(mesh);var bounds=mesh.bounds;Check(bounds.size.magnitude<6,"Baked recoil mesh has finite character-scale extents ("+bounds.size+")");Object.Destroy(mesh);
}}
b.Gesture("Idle1_Action",.2f,0,.1f);yield return .7f;
foreach(var id in new[]{"claws","bite","pounce"}){
Pair(id=="pounce"?3.7f:1.15f);float hp=h.health;int hits=b.HitsDealt;var attack=A(id);b.BeginAttack(attack);yield return b.motion.Duration+.35f;
Check(h.health<hp,id+" animated contact damages Hunter ("+(hp-h.health)+")");Check(b.HitsDealt-hits<=attack.windows.Length,id+" per-window hit deduplication");Check(b.State==CombatState.Free,id+" finishes and returns to locomotion");
if(id=="pounce")Check(Vector3.Distance(b.transform.position,h.transform.position)<1.5f,"Pounce translates to committed destination");yield return .7f;
}
Pair();float beastHP=b.health;h.BeginAttack(h.attacks.Single(a=>a.id=="light0"));yield return 1.9f;
Check(b.health==beastHP-32,"Hunter blade deals exactly 32 to Generic Beast");Check(b.LastDamageAt>0,"Beast records damage transaction");
Pair();b.BeginAttack(A("bite"));yield return .18f;float damagedAt=b.health;h.BeginAttack(h.attacks.Single(a=>a.id=="light0"));yield return .45f;
Check(b.State==CombatState.Hurt,"Hunter strike interrupts Beast wind-up into authored recoil");Check(b.motion.Key=="Recoil","Generic hit animation is used");float heroHP=h.health;yield return 1.5f;Check(h.health==heroHP,"Interrupted bite cannot emit stale damage");
yield return .5f;Pair();b.BeginAttack(A("claws"));yield return .12f;h.stamina=100;h.Request(CombatCommand.Guard);yield return .6f;
Check(h.Blocks>0,"Timed guard parries Beast animated claw");Check(b.State==CombatState.Hurt || b.motion.Key=="Recoil","Parry staggers Beast");yield return 1.2f;
Pair(3.7f);heroHP=h.health;b.BeginAttack(A("pounce"));yield return .52f;h.stamina=100;h.moveInput=Vector3.right;h.Request(CombatCommand.Roll);yield return 1.2f;
Check(h.health==heroHP,"Dodge escapes committed pounce without damage");yield return .8f;
Pair(6);heroHP=h.health;b.BeginAttack(A("bite"));yield return 1.9f;Check(h.health==heroHP,"Out-of-range bite misses");
Pair();var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=8;wall.transform.position=new Vector3(0,1,-5.43f);wall.transform.localScale=new Vector3(3,3,.15f);Physics.SyncTransforms();heroHP=h.health;b.BeginAttack(A("claws"));yield return 1.7f;Check(h.health==heroHP,"Wall blocks Beast contact");Object.Destroy(wall);yield return .2f;
Pair(4);b.BeginAttack(A("pounce"));yield return .4f;var saved=b.transform.position;var phase=b.motion.Phase;arena.SetPause(true);yield return 0;
// Use editor frames while scaled game time is stopped.
for(int i=0;i<8;i++)yield return 0;
Check(b.transform.position==saved && b.motion.Phase==phase,"Pause freezes pounce translation and animation");arena.SetPause(false);yield return 1.6f;
Pair();brain.autonomous=true;h.health=1000;var count=b.ActionsStarted;yield return 12f;
Check(b.ActionsStarted>count,"Independent Beast AI starts distance-based attacks");Check(h.health<1000,"Autonomous Beast can damage live Hunter");brain.autonomous=false;yield return 2;
b.Receive(h,9999,true,true);yield return 2.8f;Check(!b.Alive && b.State==CombatState.Dead,"Lethal damage uses Beast death");Check(b.motion.Key=="Death_Action" && b.motion.Finished,"Complete original death reaches terminal pose");Check(!b.Request(CombatCommand.Light),"Dead Beast rejects commands");
float corpseY=b.transform.position.y;yield return .5f;Check(Mathf.Abs(b.transform.position.y-corpseY)<.01f,"Generic corpse stays grounded without Humanoid floor correction");
}
static IEnumerator ShowMotions(){
capturing=true;File.WriteAllText(directory+"/captions.csv","");Position(h,new Vector3(12,0,12),Quaternion.identity);h.hasControl=false;Pair();Position(h,new Vector3(12,0,12),Quaternion.identity);Position(b,Vector3.zero,Quaternion.identity);h.gameObject.SetActive(false);
b.health=1000;b.hasControl=false;
var names=new[]{"Eating_Action","Sniff_Action","Crouch_Action","Idle2_Action","Idle1_Action","Roar_Action","Walk1_Action","Walk2_Action","Punch_Action","Bite_Action","Pounce","Recoil","Death_Action"};
foreach(string key in names){stage=key;b.motion.Play(key,.28f,0,key=="Punch_Action"?.25f:key=="Bite_Action"?1f/3:key=="Crouch_Action"?.5f:1,key=="Roar_Action"?1.6f:1,false);yield return key=="Punch_Action"?1.5f:key=="Bite_Action"?1.9f:key=="Pounce"?1.7f:key=="Recoil"?.9f:key=="Death_Action"?2.9f:key=="Roar_Action"?3.3f:key=="Eating_Action"||key=="Sniff_Action"?5.1f:key=="Crouch_Action"?2.7f:2.1f;}
Check(frame>100,"Complete motion montage rendered in actual Play Mode");}
static IEnumerator ShowInteractions(){capturing=true;File.WriteAllText(directory+"/captions.csv","");Pair();h.health=100;b.health=136;
stage="Beast claws hit Hunter / interrupted attack";b.BeginAttack(A("claws"));yield return .12f;h.Request(CombatCommand.Light);yield return 1.53f;
stage="Hunter blade hit / Beast recoil";h.stamina=100;h.Request(CombatCommand.Light);yield return 1.9f;
stage="Bite hits Hunter";b.BeginAttack(A("bite"));yield return 2;
stage="Timed guard / Beast stagger";b.BeginAttack(A("claws"));yield return .12f;h.stamina=100;h.Request(CombatCommand.Guard);yield return 1.6f;
stage="Pounce wind-up";h.moveInput=Vector3.back;yield return 1.1f;h.moveInput=Vector3.zero;b.Gesture("Crouch_Action",.25f,0,.135f);yield return .7f;
stage="Committed pounce / Hunter dodge";b.BeginAttack(A("pounce"));yield return .50f;h.moveInput=Vector3.right;h.stamina=100;h.Request(CombatCommand.Roll);yield return 1.25f;h.moveInput=Vector3.zero;yield return .6f;
stage="Closing distance";h.moveInput=(b.transform.position-h.transform.position).normalized;yield return .7f;h.moveInput=Vector3.zero;h.target=b;yield return .4f;
stage="Hunter combo / Beast hit reactions";h.stamina=100;h.Request(CombatCommand.Special);yield return 4.0f;
stage="Hunter finishing strike / Beast death";h.moveInput=(b.transform.position-h.transform.position).normalized;yield return .4f;h.moveInput=Vector3.zero;h.stamina=100;h.Request(CombatCommand.Light);yield return 4;
Check(h.HitsDealt>0 && b.HitsDealt>0,"Both sides dealt contact damage in recorded scene");Check(h.Blocks>0,"Recorded guard parry");Check(!b.Alive,"Recorded Beast death from Hunter contact");}
static void Capture(){if(!rt){rt=new RenderTexture(880,660,24);pixels=new Texture2D(880,660,TextureFormat.RGB24,false);Directory.CreateDirectory(directory+"/frames");}
Vector3 focus=mode=="motions"?b.transform.position+Vector3.up*1.1f:(h.transform.position+b.transform.position)*.5f+Vector3.up;
var cam=arena.view;cam.transform.position=focus+(mode=="motions"?new Vector3(3.4f,1.1f,5.2f):new Vector3(5.5f,2.4f,1.5f));cam.transform.LookAt(focus);cam.fieldOfView=mode=="motions"?37:49;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,880,660),0,0);pixels.Apply();File.WriteAllBytes(directory+"/frames/frame-"+frame.ToString("D4")+".png",pixels.EncodeToPNG());
File.AppendAllText(directory+"/captions.csv",frame+","+stage+","+Mathf.CeilToInt(h.health)+","+Mathf.CeilToInt(b.health)+"\n");frame++;cam.targetTexture=null;RenderTexture.active=null;}
static void Finish(){SessionState.EraseString(Pending);Time.captureFramerate=0;Time.timeScale=1;report.AppendLine("RESULT passed="+passed+" failed="+failed);File.WriteAllText(directory+"/result.txt",report.ToString());File.WriteAllText(directory+"/trace.csv",trace.ToString());if(arena)arena.view.targetTexture=null;RenderTexture.active=null;if(rt){rt.Release();Object.DestroyImmediate(rt);}if(pixels)Object.DestroyImmediate(pixels);routine=null;arena=null;capturing=false;frame=0;EditorApplication.ExitPlaymode();}
}}
