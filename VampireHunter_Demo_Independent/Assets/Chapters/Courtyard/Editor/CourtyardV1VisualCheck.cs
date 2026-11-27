using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
public static class CourtyardV1VisualCheck {
 public static void Run(){try{
  EditorSceneManager.OpenScene(CourtyardBuilder.Presentation);var chapter=UnityEngine.Object.FindObjectOfType<CourtyardChapter>();var camera=GameObject.Find("CameraRig").GetComponent<Camera>();
  foreach(var c in chapter.GetComponentsInChildren<Camera>(true)){c.enabled=false;c.tag="Untagged";}
  string report="Unity "+Application.unityVersion+"; editor camera renders, HUD not included.\n";
  var positions=new[]{new Vector3(-29,0,0),new Vector3(-15,0,10),new Vector3(4,0,-12),new Vector3(18,0,-18),new Vector3(21,0,9),new Vector3(31,0,3),new Vector3(32,0,0)};
  var names=new[]{"entrance","camp","beast","bridge","evidence","inscription","exit"};
  for(int i=0;i<positions.Length;i++){
   chapter.transform.position=positions[i];camera.transform.position=positions[i]+new Vector3(0,8.2f,-8.2f);camera.transform.LookAt(positions[i]);camera.orthographic=false;camera.fieldOfView=55;Physics.SyncTransforms();
   CourtyardRedesignV1.Capture(camera,CourtyardRedesignV1.Evidence+"game-"+names[i]+".png");
   var path=new NavMeshPath();bool reachable=NavMesh.SamplePosition(positions[i],out var point,2,NavMesh.AllAreas)&&NavMesh.CalculatePath(chapter.spawn.position,point.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
   report+=(reachable?"PASS ":"FAIL ")+names[i]+" nav reachable at "+positions[i]+"\n";
   var target=positions[i]+Vector3.up;var hits=Physics.RaycastAll(camera.transform.position,(target-camera.transform.position).normalized,Vector3.Distance(target,camera.transform.position)).Where(h=>!h.transform.IsChildOf(chapter.transform)&&!h.transform.GetComponentInParent<DemoEnemy>()).ToArray();
   report+="Camera collision occluders "+names[i]+": "+string.Join(",",hits.Select(h=>h.collider.name))+"\n";
  }
  chapter.transform.position=new Vector3(18,0,-18);camera.transform.position=new Vector3(18,10,-34);camera.transform.LookAt(new Vector3(18,-2.5f,-18));camera.fieldOfView=55;Physics.SyncTransforms();CourtyardRedesignV1.Capture(camera,CourtyardRedesignV1.Evidence+"game-ravine.png");
  chapter.transform.position=new Vector3(0,0,-2);camera.transform.position=new Vector3(0,23,-36);camera.transform.LookAt(new Vector3(0,2,0));camera.fieldOfView=55;Physics.SyncTransforms();CourtyardRedesignV1.Capture(camera,CourtyardRedesignV1.Evidence+"game-overview.png",1400,900);
  long triangles=0;foreach(var group in UnityEngine.Object.FindObjectsOfType<LODGroup>()){var lod=group.GetLODs();if(lod.Length==0)continue;foreach(var renderer in lod[0].renderers){var filter=renderer.GetComponent<MeshFilter>();if(filter && filter.sharedMesh)triangles+=(long)filter.sharedMesh.GetIndexCount(0)/3;}}
  report+="LOD0 group total triangles="+triangles+"\n";
  File.WriteAllText(CourtyardRedesignV1.Evidence+"visual-navigation.txt",report);Debug.Log(report);EditorApplication.Exit(report.Contains("FAIL")?1:0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
}
