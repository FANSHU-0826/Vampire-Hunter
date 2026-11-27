using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class Room01MapOutput {
 public static void Run() {
  const string output="/tmp/room01-map/";
  EditorSceneManager.OpenScene("Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity");
  var cam=Camera.main;
  cam.orthographic=false; cam.fieldOfView=49;
  cam.transform.position=new Vector3(-9,58,-74);
  cam.transform.LookAt(new Vector3(1,2,4));
  cam.farClipPlane=280;
  cam.aspect=1.6f;
  var rt=new RenderTexture(2560,1600,24);
  cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
  var tex=new Texture2D(2560,1600,TextureFormat.RGB24,false);
  tex.ReadPixels(new Rect(0,0,2560,1600),0,0);
  tex.Apply();
  File.WriteAllBytes(output+"panorama.png",tex.EncodeToPNG());
  cam.targetTexture=null; RenderTexture.active=null;
 }
}
