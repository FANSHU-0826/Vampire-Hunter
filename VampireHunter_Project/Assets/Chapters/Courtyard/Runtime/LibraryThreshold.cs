using UnityEngine;
using UnityEngine.SceneManagement;
// Explicit integration fixture, not the finished Room 02.
public sealed class LibraryThreshold : MonoBehaviour
{
    public string courtyardScene="Courtyard_Graybox";
    bool loading;
    void Start() { foreach(var listener in FindObjectOfType<DemoHealth>().GetComponentsInChildren<AudioListener>(true))listener.enabled=false; foreach(var c in FindObjectOfType<DemoHealth>().GetComponentsInChildren<Camera>(true)){c.enabled=false;c.tag="Untagged";} FindObjectOfType<SharedPlayerChapterBinding>().Bind(Camera.main); var state=CourtyardSave.Read();FindObjectOfType<DemoHealth>().RestoreHealth(state.hp); }
    void Update() {
        var p=FindObjectOfType<DemoHealth>();
        if(!loading && p && p.transform.position.z < -7 && Input.GetKeyDown(KeyCode.E)) {
            var state=CourtyardSave.Read();state.hp=p.Health;state.destination="Courtyard";state.Write();
            loading=true;SceneManager.LoadSceneAsync(state.returnScene);
        }
    }
    void OnGUI() {GUI.Box(new Rect(18,18,680,75),"LIBRARY HALL — INTEGRATION FIXTURE\nRoom 02 environment and rotating shelves are pending.\nReturn to the southern doorway and press E to revisit the courtyard.");}
}
