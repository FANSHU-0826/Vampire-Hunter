using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Room01PlayEntry
{
    const string Prologue = "Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity";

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
        EditorSceneManager.playModeStartScene = active == OrbitPrologue || active == OrbitCourtyard || active == HoodedRogueReviewTools.ScenePath || active.StartsWith("Assets/Demo/CombatTest_20261129/")
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(OrbitPrologue);
    }

    [MenuItem("Vampire Demo/Open Prologue for Full Playthrough")]
    static void OpenPrologue() => OpenScene(OrbitPrologue);

    [MenuItem("Vampire Demo/Open Courtyard with Mouse Look")]
    static void OpenCourtyard() => OpenScene(OrbitCourtyard);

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
