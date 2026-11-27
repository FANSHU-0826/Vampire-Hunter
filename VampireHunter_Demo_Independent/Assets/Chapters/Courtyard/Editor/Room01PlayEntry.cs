using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class Room01PlayEntry
{
    const string Prologue = "Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity";
    const string Courtyard = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";

    const string OrbitPrologue = "Assets/Demo/Scenes/Prologue_CastleVista.unity";
    const string OrbitCourtyard = "Assets/Chapters/Courtyard/Scenes/Courtyard_Orbit.unity";

    static Room01PlayEntry()
    {
        EditorApplication.delayCall += SetPlayEntry;
        EditorSceneManager.activeSceneChangedInEditMode += (_, _) => SetPlayEntry();
    }

    static void SetPlayEntry()
    {
        var active = SceneManager.GetActiveScene().path;
        EditorSceneManager.playModeStartScene = active == Courtyard || active == OrbitPrologue || active == OrbitCourtyard
            ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(Prologue);
    }

    [MenuItem("Vampire Demo/Open Prologue for Full Playthrough")]
    static void OpenPrologue() => OpenScene(OrbitPrologue);

    [MenuItem("Vampire Demo/Open Courtyard with Mouse Look")]
    static void OpenCourtyard() => OpenScene(OrbitCourtyard);

    [MenuItem("Vampire Demo/Open Original Prologue")]
    static void OpenOriginalPrologue() => OpenScene(Prologue);

    static void OpenScene(string path)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path);
    }
}
