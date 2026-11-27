using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class CourtyardMapExport {
 public static void Run(){try{
  EditorSceneManager.OpenScene(CourtyardBuilder.Presentation);
  string dir="/Users/dorimiah/Documents/ChatGPT/ECE3200期末project/庭院设计资料_20261109";Directory.CreateDirectory(dir);
  foreach(var c in UnityEngine.Object.FindObjectsOfType<Camera>())c.enabled=false;
  RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.65f,.65f);
  foreach(var light in UnityEngine.Object.FindObjectsOfType<Light>())if(light.type==LightType.Directional){light.intensity=1.2f;light.shadows=LightShadows.None;}
  var camera=new GameObject("ExportCamera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.14f,.17f);camera.orthographic=true;camera.farClipPlane=300;camera.nearClipPlane=.1f;
  camera.orthographicSize=40;camera.transform.position=new Vector3(0,100,0);camera.transform.rotation=Quaternion.Euler(90,0,0);Capture(camera,dir+"/06_当前地图_真实场景俯视.png");
  camera.orthographicSize=44;camera.transform.position=new Vector3(0,75,-75);camera.transform.LookAt(Vector3.zero);Capture(camera,dir+"/07_当前地图_整体斜视.png");
  EditorApplication.Exit(0);
 }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
 static void Capture(Camera c,string path){var rt=new RenderTexture(1800,1600,24);c.targetTexture=rt;c.Render();RenderTexture.active=rt;var tex=new Texture2D(1800,1600,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1800,1600),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());c.targetTexture=null;RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
}
