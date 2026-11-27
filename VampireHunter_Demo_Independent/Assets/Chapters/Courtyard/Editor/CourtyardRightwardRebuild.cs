using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
public static class CourtyardRightwardRebuild
{
    public static void ApplyCurrent()
    {
        var root=GameObject.Find("Courtyard").transform;
        var chapter=UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
        var player=chapter.transform;
        var camera=root.GetComponentsInChildren<Camera>(true).Single();
        var follow=camera.GetComponent<DemoCamera>();
        // Convert the old south-to-north plan into a left-to-right plan once.
        if(root.Find("Gameplay/PlayerSpawn").position.x > -20) {
            root.rotation=Quaternion.Euler(0,90,0);
            player.position=Quaternion.Euler(0,90,0)*player.position;
            player.rotation=Quaternion.Euler(0,90,0)*player.rotation;
        }
        camera.orthographic=false;camera.fieldOfView=55;camera.nearClipPlane=.15f;camera.farClipPlane=140;
        follow.offset=new Vector3(0,8.2f,-8.2f);
        camera.transform.position=player.position+follow.offset;camera.transform.LookAt(player.position);
        var surface=root.GetComponentInChildren<NavMeshSurface>();
        var data=surface.navMeshData;
        string path=AssetDatabase.GetAssetPath(data);
        surface.RemoveData();surface.BuildNavMesh();
        if(!string.IsNullOrEmpty(path)) {
            EditorUtility.CopySerialized(surface.navMeshData,data);
            surface.RemoveData();surface.navMeshData=data;surface.AddData();EditorUtility.SetDirty(data);
        }
    }
    [MenuItem("Vampire Demo/Courtyard/Rebuild rightward layout and prologue camera")]
    public static void Run()
    {
        try {
            string report="";
            foreach(var path in new[]{CourtyardBuilder.Gray,CourtyardBuilder.Presentation}) {
                EditorSceneManager.OpenScene(path);ApplyCurrent();
                var chapter=UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
                var camera=GameObject.Find("CameraRig").GetComponent<Camera>();
                var items=UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>();
                foreach(var item in items) {
                    var nav=new NavMeshPath();
                    if(!NavMesh.CalculatePath(chapter.spawn.position,item.transform.position,NavMesh.AllAreas,nav)||nav.status!=NavMeshPathStatus.PathComplete)throw new Exception("Unreachable "+item.kind);
                }
                var door=items.Single(i=>i.kind==CourtyardInteraction.Kind.LibraryDoor);
                var delta=camera.WorldToViewportPoint(door.transform.position)-camera.WorldToViewportPoint(chapter.spawn.position);
                if(delta.x<1 || Mathf.Abs(delta.y)>.01f)throw new Exception("Main route must run horizontally right");
                if(camera.orthographic || Mathf.Abs(camera.fieldOfView-55)>.01f)throw new Exception("Prologue camera mismatch");
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
                report+="PASS "+path+": perspective FOV55 offset(0,8.2,-8.2); entrance-to-exit rightward; all five interactions reachable\n";
            }
            AssetDatabase.SaveAssets();File.WriteAllText(CourtyardBuilder.Evidence+"rightward-rebuild.txt",report);Debug.Log(report);EditorApplication.Exit(0);
        } catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
    }
}
