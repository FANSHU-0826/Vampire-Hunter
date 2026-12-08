using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace VampireCombatTest.Editor {
public static class BloodBeastBuilder {
public const string Source="Assets/Creep Horror Creature";
public const string Root=CombatTestBuilder.Root+"/BloodBeast";
public static MotionEntry[] Library()=>AssetDatabase.LoadAllAssetsAtPath(Source+"/Meshes/Creep_mesh.fbx").OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).Select(c=>new MotionEntry{key=c.name.Replace("Creep|",""),clip=c,loop=c.name.Contains("Idle")||c.name.Contains("Walk")||c.name.Contains("Eating")||c.name.Contains("Crouch_Action")}).ToArray();
public static Material Material(){Directory.CreateDirectory(Root);var path=Root+"/BloodBeast_URP.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);bool create=!m;
if(!m)m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"/Textures/tex2/Creep_BaseColor.png"));m.SetColor("_BaseColor",new Color(.72f,.63f,.62f));var normalPath=Root+"/BloodBeast_Normal.png";if(!File.Exists(normalPath))AssetDatabase.CopyAsset(Source+"/Textures/tex2/Creep_Normal_OpenGL.png",normalPath);var normalImporter=(TextureImporter)AssetImporter.GetAtPath(normalPath);if(normalImporter.textureType!=TextureImporterType.NormalMap){normalImporter.textureType=TextureImporterType.NormalMap;normalImporter.SaveAndReimport();}m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.85f);m.SetFloat("_Smoothness",.32f);m.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"/Textures/tex2/occlusion.png"));m.SetFloat("_OcclusionStrength",.65f);if(create)AssetDatabase.CreateAsset(m,path);else EditorUtility.SetDirty(m);return m;}
public static GameObject Model(){var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source+"/Meshes/Creep_mesh.fbx"));go.name="Blood Beast Visual";go.transform.localScale=Vector3.one*.4f;foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=Material();return go;}
public static void Sample(){EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);var arena=Object.FindObjectOfType<CombatArena>();foreach(var f in arena.enemies.Append(arena.hero))f.gameObject.SetActive(false);
var go=Model();go.transform.position=Vector3.zero;var lib=Library();var cam=arena.view;cam.transform.position=new Vector3(3,2.2f,4.8f);cam.transform.LookAt(new Vector3(0,1.05f,0));cam.fieldOfView=38;var rt=new RenderTexture(480,400,24);var tex=new Texture2D(480,400,TextureFormat.RGB24,false);cam.targetTexture=rt;
var b=new StringBuilder("clip,phase,head_x,head_y,head_z,right_x,right_y,right_z,left_x,left_y,left_z,torso_y\n");Directory.CreateDirectory(BloodBeastCommands.Output+"/samples");
foreach(var entry in lib.Where(e=>e.clip.length>.1f))for(int i=0;i<=24;i++){float phase=i/24f;entry.clip.SampleAnimation(go,Mathf.Min(entry.clip.length-.001f,entry.clip.length*phase));var ts=go.GetComponentsInChildren<Transform>();var h=ts.Single(t=>t.name=="Head").position;var r=ts.Single(t=>t.name=="Hand.R").position;var l=ts.Single(t=>t.name=="Hand.L").position;var torso=ts.Single(t=>t.name=="Torso").position;b.AppendLine(entry.key+","+phase+","+h.x+","+h.y+","+h.z+","+r.x+","+r.y+","+r.z+","+l.x+","+l.y+","+l.z+","+torso.y);
if(i%4==0){cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,480,400),0,0);tex.Apply();File.WriteAllBytes(BloodBeastCommands.Output+"/samples/"+entry.key+"-"+i+".png",tex.EncodeToPNG());}}
File.WriteAllText(BloodBeastCommands.Output+"/pose-samples.csv",b.ToString());cam.targetTexture=null;RenderTexture.active=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);AssetDatabase.SaveAssets();}
[MenuItem("Vampire Demo/Combat Test/Blood Beast/Install or Refresh Beast")]
public static void Build(){
if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
Directory.CreateDirectory(Root);var lib=Library().ToList();
var preview=Model();Library().Single(e=>e.key=="Idle1_Action").clip.SampleAnimation(preview,0);
var recoil=new AnimationClip{name="Blood Beast Recoil",frameRate=30};
foreach(var t in preview.GetComponentsInChildren<Transform>().Where(t=>t!=preview.transform)){
 string path=AnimationUtility.CalculateTransformPath(t,preview.transform);var q=t.localRotation;var pos=t.localPosition;var scale=t.localScale;
 var recoilOffset=t.name=="Torso"?t.parent.InverseTransformVector(preview.transform.TransformDirection(new Vector3(0,-.045f,-.14f))):Vector3.zero;
 float[] times={0,.09f,.21f,.48f,.62f};float[] amount={0,1,.72f,.08f,0};
 for(int axis=0;axis<4;axis++){
  var keys=times.Select((time,i)=>{var rot=q*Quaternion.Euler(t.name=="Torso"?-14*amount[i]:t.name=="Chest"?-10*amount[i]:t.name=="Head"?12*amount[i]:0,0,t.name=="Chest"?9*amount[i]:0);return new Keyframe(time,rot[axis]);}).ToArray();
  recoil.SetCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[axis],new AnimationCurve(keys));
 }
 for(int axis=0;axis<3;axis++){
  var keys=times.Select((time,i)=>new Keyframe(time,pos[axis]+recoilOffset[axis]*amount[i])).ToArray();
  recoil.SetCurve(path,typeof(Transform),"m_LocalPosition."+"xyz"[axis],new AnimationCurve(keys));
  recoil.SetCurve(path,typeof(Transform),"m_LocalScale."+"xyz"[axis],AnimationCurve.Constant(0,.62f,scale[axis]));
 }
}
recoil.EnsureQuaternionContinuity();SaveClip(recoil,Root+"/Beast_Recoil.anim");lib.Add(new MotionEntry{key="Recoil",clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"/Beast_Recoil.anim")});Object.DestroyImmediate(preview);
var up=lib.Single(e=>e.key=="JumpOut_Action").clip;var down=lib.Single(e=>e.key=="JumpIn_Action").clip;
float half=up.length*.54f;var pounce=new AnimationClip{name="Blood Beast Pounce",frameRate=60};
foreach(var binding in AnimationUtility.GetCurveBindings(up)){
 var a=AnimationUtility.GetEditorCurve(up,binding);var b=AnimationUtility.GetEditorCurve(down,binding);if(a==null||b==null)continue;
 int count=Mathf.CeilToInt(half*2*60);var keys=new Keyframe[count+1];
 for(int i=0;i<=count;i++){float time=half*2*i/count;float u=time<=half?time/half:(time-half)/half; float eased;
 if(time<=half){float t=Mathf.Clamp01((u-.65f)/.35f);eased=u<=.65f?u:.65f+.35f*(t+t*t-t*t*t);}
 else {float t=Mathf.Clamp01(u/.35f);eased=u>=.35f?u:.35f*(2*t*t-t*t*t);}
 float value=time<=half?a.Evaluate(eased*half):b.Evaluate(down.length*.46f+eased*half);keys[i]=new Keyframe(time,value);}
 AnimationUtility.SetEditorCurve(pounce,binding,new AnimationCurve(keys));
}
pounce.EnsureQuaternionContinuity();SaveClip(pounce,Root+"/Beast_Pounce.anim");lib.Add(new MotionEntry{key="Pounce",clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Root+"/Beast_Pounce.anim")});
var scene=EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath);var arena=Object.FindObjectOfType<CombatArena>();
foreach(var old in Object.FindObjectsOfType<BloodBeastBrain>())Object.DestroyImmediate(old.gameObject);
var root=new GameObject("Blood Beast - Creep");root.layer=9;var model=Model();model.transform.SetParent(root.transform,false);
foreach(var t in model.GetComponentsInChildren<Transform>())t.gameObject.layer=9;
var animator=model.GetComponent<Animator>();if(!animator)animator=model.AddComponent<Animator>();animator.applyRootMotion=false;
var motion=root.AddComponent<CombatMotion>();motion.actor=animator;motion.library=lib.ToArray();
var f=root.AddComponent<CombatFighter>();f.label="Blood Beast";f.motion=motion;f.maxHealth=180;f.idle="Idle1_Action";f.walk="Walk1_Action";f.run="Walk2_Action";f.hit="Recoil";f.stagger="Recoil";f.death="Death_Action";
var cc=root.AddComponent<CharacterController>();cc.height=1.9f;cc.center=Vector3.up*.95f;cc.radius=.42f;cc.skinWidth=.025f;cc.stepOffset=.22f;f.body=cc;
var brain=root.AddComponent<BloodBeastBrain>();f.beast=brain;brain.fighter=f;
var bones=model.GetComponentsInChildren<Transform>();Transform Bone(string n)=>bones.Single(t=>t.name==n);
f.attacks=new[]{
 new AttackDefinition{id="beast-claws",motion="Punch_Action",from=0,to=.25f,speed=1,damage=14,heavy=true,reach=1.65f,windows=new[]{new StrikeWindow{from=.22f,to=.40f,contact=Bone("Hand.R")},new StrikeWindow{from=.46f,to=.64f,contact=Bone("Hand.L")}}},
 new AttackDefinition{id="beast-bite",motion="Bite_Action",from=0,to=1f/3,speed=1,damage=20,heavy=true,reach=1.55f,windows=new[]{new StrikeWindow{from=.55f,to=.77f,contact=Bone("Head")}}},
 new AttackDefinition{id="beast-pounce",motion="Pounce",speed=1,damage=26,heavy=true,reach=5.2f,cooldown=5.5f,windows=new[]{new StrikeWindow{from=.57f,to=.84f,contact=Bone("Head")}}}
};
PrefabUtility.SaveAsPrefabAsset(root,Root+"/BloodBeast.prefab");f.arena=arena;root.transform.position=new Vector3(0,0,1);
var zombies=arena.enemies.Where(e=>e&&!e.beast).ToArray();for(int i=0;i<zombies.Length;i++)zombies[i].transform.position=new Vector3(i%2==0?-6:6,0,3+i*1.5f);
arena.enemies=zombies.Concat(new[]{f}).ToArray();
if(!GameObject.Find("Beast Fill")){var light=new GameObject("Beast Fill").AddComponent<Light>();light.type=LightType.Directional;light.intensity=.95f;light.color=new Color(.78f,.85f,1);light.transform.rotation=Quaternion.Euler(28,155,0);light.shadows=LightShadows.None;}
RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.42f,.45f,.5f);
EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
File.WriteAllText(BloodBeastCommands.Output+"/build.txt","Blood Beast added to existing CombatTest. 13 original dynamic clips, 5 static poses, authored Pounce and Recoil; 55 skin bones. "+DateTime.Now.ToString("O"));
}
static void SaveClip(AnimationClip clip,string path){var existing=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(existing){EditorUtility.CopySerialized(clip,existing);Object.DestroyImmediate(clip);}else AssetDatabase.CreateAsset(clip,path);}

}}
