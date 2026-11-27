using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class Room01Build
{
    public static void Mac() => Build(BuildTarget.StandaloneOSX, "Vampire Hunter Room 01.app");
    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Windows/Vampire Hunter Room 01.exe");

    const string Library = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_Presentation_Detail.unity";
    const string LibraryNav = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_DynamicNavigation.asset";

    [MenuItem("Vampire Demo/Bake Room 02 dynamic navigation")]
    public static void BakeLibrary()
    {
        var scene=EditorSceneManager.OpenScene(Library);
        var surface=UnityEngine.Object.FindObjectOfType<NavMeshSurface>();
        var puzzle=UnityEngine.Object.FindObjectOfType<LibraryHallPuzzle>();
        if(!surface || !puzzle)throw new InvalidOperationException("Room 02 navigation and puzzle are required.");
        var dynamicObjects=new[] {puzzle.r1.transform,puzzle.r2.transform,puzzle.r3.transform,puzzle.doorLeft,puzzle.doorRight};
        var moving=dynamicObjects.SelectMany(item=>item.GetComponentsInChildren<Collider>()).Where(item=>item.enabled).ToArray();
        var current=AssetDatabase.LoadAssetAtPath<UnityEngine.AI.NavMeshData>(LibraryNav);
        try {
            foreach(var collider in moving)collider.enabled=false;
            surface.BuildNavMesh();
            if(!surface.navMeshData)throw new InvalidOperationException("Room 02 navigation bake failed.");
            if(current) {
                EditorUtility.CopySerialized(surface.navMeshData,current);
                surface.navMeshData=current;
            } else AssetDatabase.CreateAsset(surface.navMeshData,LibraryNav);
        } finally {
            foreach(var collider in moving)collider.enabled=true;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save Room 02 navigation.");
        AssetDatabase.SaveAssets();
    }

    static void Build(BuildTarget target, string filename)
    {
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target))
            throw new InvalidOperationException("Unity platform support is not installed for "+target);
        if(!File.Exists(LibraryNav))BakeLibrary();
        string output=Path.GetFullPath(Path.Combine("Builds","Room01",filename));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var result=BuildPipeline.BuildPlayer(new[] {
            "Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity",
            "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity",
            Library
        },output,target,BuildOptions.None);
        if(result.summary.result!=BuildResult.Succeeded)
            throw new InvalidOperationException("Room 01 build failed: "+result.summary.result);
        UnityEngine.Debug.Log("ROOM01 BUILD PASS "+result.summary.totalSize+" bytes");
    }
}
