using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Room01PlayEntry
{
    const string Prologue = "Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity";

    const string OriginalLibrary = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_Presentation_Detail.unity";
    const string CathedralLibrary = "Assets/Chapters/LibraryHall/Scenes/LibraryHall_Cathedral_Preview.unity";

    internal const string OrbitPrologue = "Assets/Demo/Scenes/Prologue_CastleVista.unity";
    internal const string OrbitCourtyard = "Assets/Chapters/Courtyard/Scenes/Courtyard_Orbit.unity";

    static Room01PlayEntry()
    {
        EditorApplication.delayCall += SetPlayEntry;
        EditorSceneManager.activeSceneChangedInEditMode += (_, _) => SetPlayEntry();
    }

    static void SetPlayEntry()
    {
        var active = SceneManager.GetActiveScene().path;
        EditorSceneManager.playModeStartScene = active == OrbitPrologue || active == OrbitCourtyard ||
            active == CourtyardLibraryConnection.FormalPath || active == CourtyardLibraryConnection.CourtyardPath || active == CourtyardLibraryConnection.HallPath ||
            active == DemoChapterLauncher.ScenePath || active == DemoChapterRun.CryptPath || active == DemoChapterRun.ChapelPath || active == DemoChapterRun.FinalePath ||
            active == CathedralLibrary || active == OriginalLibrary || active == HoodedRogueReviewTools.ScenePath || active == CathedralTestBuilder.ScenePath ||
            active.StartsWith("Assets/Demo/CombatTest_20261129/") ||
            active == "Assets/Demo/Characters/VampireRetargetTest/VampireRetargetPreview.unity"
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(OrbitPrologue);
    }

    const string EastBridgeMenu = "Vampire Demo/Start formal scene tests at East Bridge";

    [MenuItem(EastBridgeMenu)]
    static void ToggleEastBridgeTest()
    {
        bool enabled = !EditorPrefs.GetBool(CourtyardLibraryConnection.EastBridgeTestPreference);
        EditorPrefs.SetBool(CourtyardLibraryConnection.EastBridgeTestPreference, enabled);
        if (enabled) OpenScene(CourtyardLibraryConnection.FormalPath);
    }

    [MenuItem(EastBridgeMenu, true)]
    static bool ValidateEastBridgeTest()
    {
        Menu.SetChecked(EastBridgeMenu, EditorPrefs.GetBool(CourtyardLibraryConnection.EastBridgeTestPreference));
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem("Vampire Demo/Open Prologue for Full Playthrough")]
    static void OpenPrologue() => OpenScene(OrbitPrologue);

    [MenuItem("Vampire Demo/Open Courtyard with Mouse Look")]
    static void OpenCourtyard() => OpenScene(CourtyardLibraryConnection.FormalPath);

    [MenuItem("Vampire Demo/Backups/Open Original Courtyard")]
    static void OpenOriginalCourtyard() => OpenScene(OrbitCourtyard);

    [MenuItem("Vampire Demo/Backups/Open Original Library Hall")]
    static void OpenOriginalLibrary() => OpenScene(OriginalLibrary);

    [MenuItem("Vampire Demo/Open Cathedral Library Preview")]
    static void OpenCathedralLibrary() => OpenScene(CathedralLibrary);

    [MenuItem("Vampire Demo/Open Original Prologue")]
    static void OpenOriginalPrologue()
    {
        OpenScene(Prologue);
        if (SceneManager.GetActiveScene().path == Prologue)
            EditorSceneManager.playModeStartScene = null;
    }

    static void OpenScene(string path)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path);
    }
}
