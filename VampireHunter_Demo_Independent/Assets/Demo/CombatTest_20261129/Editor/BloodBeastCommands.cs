using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
namespace VampireCombatTest.Editor {
[InitializeOnLoad] public static class BloodBeastCommands {
public const string Output="Evidence/blood-beast-20261130";
static BloodBeastCommands(){EditorApplication.update+=Tick;}
static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/beast.command"))return;
var cmd=File.ReadAllText("Temp/beast.command").Trim();File.Delete("Temp/beast.command");
try { if(cmd=="guard-verify")HeldGuardVerification.Verify(); else if(cmd=="guard-audit")HeldGuardVerification.Audit(); else if(cmd=="attack-move")AttackMoveVerification.Begin(); else if(cmd=="combo-aim")ComboAimVerification.Begin(); else if(cmd=="audit")Audit(); else if(cmd=="sample")BloodBeastBuilder.Sample(); else if(cmd=="build")BloodBeastBuilder.Build(); else if(cmd=="refresh")AssetDatabase.Refresh(); else if(cmd=="verify"||cmd=="motions"||cmd=="interactions")BloodBeastVerification.Begin(cmd);
File.WriteAllText(Output+"/command.txt","OK "+cmd+" "+DateTime.Now.ToString("O")); }
catch(Exception e){File.WriteAllText(Output+"/command.txt",e.ToString());Debug.LogException(e);}}
public static void Audit(){Directory.CreateDirectory(Output);var b=new StringBuilder("Unity "+Application.unityVersion+"\n");
foreach(var path in AssetDatabase.FindAssets("t:Model",new[]{"Assets/Creep Horror Creature"}).Select(AssetDatabase.GUIDToAssetPath)){
b.AppendLine(path);foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())b.AppendLine(clip.name+" duration="+clip.length+" frames="+clip.frameRate+" human="+clip.humanMotion);
var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);var instance=UnityEngine.Object.Instantiate(model);foreach(var t in instance.GetComponentsInChildren<Transform>())b.AppendLine("BONE "+AnimationUtility.CalculateTransformPath(t,instance.transform)+" pos="+t.position);
foreach(var r in instance.GetComponentsInChildren<SkinnedMeshRenderer>())b.AppendLine("MESH "+r.name+" verts="+r.sharedMesh.vertexCount+" bones="+r.bones.Length+" bounds="+r.bounds);
UnityEngine.Object.DestroyImmediate(instance);}
File.WriteAllText(Output+"/asset-audit.txt",b.ToString());}}
}
