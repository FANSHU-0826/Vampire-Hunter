using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class CourtyardAssetImport
{
 const string Root="Assets/Chapters/Courtyard/ThirdParty/CourtyardAssets";
 public static void Run() {
  try {
   string output="Evidence/courtyard-assets-20261109";Directory.CreateDirectory(output);
   string report="Unity "+Application.unityVersion+" / URP; independent import inspection; courtyard scenes untouched.\n";
   foreach(var folder in Directory.GetDirectories(Root)) {
    string fbx=Directory.GetFiles(folder,"*.fbx").Single().Replace('\\','/');
    var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importCameras=false;importer.importLights=false;importer.isReadable=false;importer.SaveAndReimport();
    string[] textures=Directory.GetFiles(folder,"*.JPEG",SearchOption.AllDirectories);
    Func<string,Texture2D> texture=kind=> {
     string path=textures.Single(p=>p.EndsWith("_"+kind+".JPEG")).Replace('\\','/');
     var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.maxTextureSize=2048;ti.sRGBTexture=kind=="basecolor";ti.isReadable=kind=="roughness"||kind=="metallic";
     if(kind=="normal")ti.textureType=TextureImporterType.NormalMap;
     ti.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    };
    var material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.name=Path.GetFileName(folder);
    material.SetTexture("_BaseMap",texture("basecolor"));material.SetTexture("_BumpMap",texture("normal"));material.EnableKeyword("_NORMALMAP");
    var rough=texture("roughness");var metal=texture("metallic");var pixels=metal.GetPixels32();
    for(int i=0;i<pixels.Length;i++){int x=i%metal.width,y=i/metal.width;pixels[i].a=(byte)Mathf.RoundToInt(255*(1-rough.GetPixelBilinear((x+.5f)/metal.width,(y+.5f)/metal.height).r));}
    var packed=new Texture2D(metal.width,metal.height,TextureFormat.RGBA32,false,true);packed.SetPixels32(pixels);packed.Apply();
    string packedPath=folder+"/MetallicSmoothness.png";File.WriteAllBytes(packedPath,packed.EncodeToPNG());UnityEngine.Object.DestroyImmediate(packed);AssetDatabase.ImportAsset(packedPath);
    var pi=(TextureImporter)AssetImporter.GetAtPath(packedPath);pi.sRGBTexture=false;pi.maxTextureSize=2048;pi.SaveAndReimport();
    material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(packedPath));material.SetFloat("_Smoothness",1);material.EnableKeyword("_METALLICSPECGLOSSMAP");
    string matPath=folder+"/Courtyard_URP.mat";AssetDatabase.CreateAsset(material,matPath);
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));model.name=Path.GetFileName(folder);
    var renderers=model.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new Exception("No renderers: "+fbx);
    foreach(var renderer in renderers)renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>material).ToArray();
    var meshes=model.GetComponentsInChildren<MeshFilter>().Select(m=>m.sharedMesh).Where(m=>m).Distinct().ToArray();
    var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
    PrefabUtility.SaveAsPrefabAsset(model,folder+"/"+model.name+"_URP.prefab");
    var camera=new GameObject("PreviewCamera").AddComponent<Camera>();camera.backgroundColor=new Color(.11f,.13f,.16f);camera.clearFlags=CameraClearFlags.SolidColor;
    float radius=bounds.extents.magnitude;camera.nearClipPlane=Mathf.Max(.001f,radius*.001f);camera.farClipPlane=radius*20;camera.fieldOfView=38;
    camera.transform.position=bounds.center+new Vector3(1,.75f,-1).normalized*radius*3.3f;camera.transform.LookAt(bounds.center);
    RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.65f,.65f,.65f);RenderSettings.fog=false;
    var light=new GameObject("PreviewLight").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.3f;light.transform.rotation=Quaternion.Euler(40,-35,0);
    var rt=new RenderTexture(1000,800,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
    var screenshot=new Texture2D(1000,800,TextureFormat.RGB24,false);screenshot.ReadPixels(new Rect(0,0,1000,800),0,0);screenshot.Apply();File.WriteAllBytes(output+"/"+model.name+".png",screenshot.EncodeToPNG());
    camera.targetTexture=null;RenderTexture.active=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(screenshot);
    report+="PASS "+model.name+" | meshes="+meshes.Length+" vertices="+meshes.Sum(m=>(long)m.vertexCount)+" triangles="+meshes.Sum(m=>(long)m.triangles.Length/3)+" bounds="+bounds.size.ToString("F3")+" | URP material + prefab + rendered preview\n";
   }
   AssetDatabase.SaveAssets();File.WriteAllText(output+"/import-report.txt",report);Debug.Log(report);EditorApplication.Exit(0);
  }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
 }
}
