using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
// Opt-in by scene name: adds an actual doorway link without rewriting the existing prologue scene.
public sealed class CourtyardRegionLink : MonoBehaviour
{
    public const string DeliveryScene = "Courtyard_Presentation_PrologueLighting";
    public const string PrologueScene="PrologueSettlement_TerracedInteriors";
    public const string OrbitPrologueScene = "Prologue_CastleVista";
    public const string OrbitCourtyardScene = "Courtyard_Orbit";
    public static bool IsPrologue(string scene) => scene == PrologueScene || scene == OrbitPrologueScene;
    public static bool IsCourtyard(string scene) => scene == DeliveryScene || IsOrbitCourtyard(scene);
    public static bool IsOrbitCourtyard(string scene) =>
        scene == OrbitCourtyardScene || scene == CourtyardLibraryConnection.FormalScene;

    public Transform overlookExit;
    string Destination => gameObject.scene.name == OrbitPrologueScene ? CourtyardLibraryConnection.FormalScene : DeliveryScene;
    public bool IsAvailable => flow && flow.Current==DemoPrologueFlow.Stage.Complete;
    static bool returningFromCourtyard;
    DemoPrologueFlow flow;bool loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetReturnState() => returningFromCourtyard = false;

    public static void PreparePrologueReturn() => returningFromCourtyard = true;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install() {SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode) {
        if(!IsPrologue(scene.name))return;
        var flow=FindObjectOfType<DemoPrologueFlow>();
        if (!flow) return;
        var link = flow.GetComponent<CourtyardRegionLink>();
        if (!link) link = flow.gameObject.AddComponent<CourtyardRegionLink>();
        link.Initialize();
    }
    void Initialize() {
        flow=GetComponent<DemoPrologueFlow>();
        if(!returningFromCourtyard)
        {
            // Starting from the prologue is a fresh run. Keep previous runs on disk.
            CourtyardSave.Slot = CourtyardSave.NewRunSlot();
            FieldNotesJournal.Ensure().NewGame();
            return;
        }
        returningFromCourtyard=false;
        var state=CourtyardSave.Read();
        if(!state.prologueComplete)return;
        flow.ResumeCompletedRegion(state.hp);FieldNotesJournal.Ensure().RestoreRecords(state.fieldNotes);
        var reveal=GetComponent<CinematicChapterReveal>();if(reveal){reveal.enabled=false;Destroy(reveal);}
        if(Exit && NavMesh.SamplePosition(Exit.position,out var point,4,NavMesh.AllAreas))GetComponent<NavMeshAgent>().Warp(point.position);
    }
    void Update() {
        if(IsAvailable && !loading && !PrologueNarrative.BlocksInput && !EvidenceInspection.IsOpen && Time.frameCount > EvidenceInspection.BlockWorldInputThroughFrame && NearDoor() && Input.GetKeyDown(KeyCode.E))EnterCourtyard();
    }
    Transform Exit => overlookExit ? overlookExit : flow.mentorClue ? flow.mentorClue.transform : null;
    bool NearDoor() => Exit && Vector3.Distance(transform.position, Exit.position) < (overlookExit ? 3f : 5f);
    public bool EnterCourtyard() {
        if(!IsAvailable||loading||(overlookExit && !NearDoor())||!Application.CanStreamedLevelBeLoaded(Destination))return false;
        var state=CourtyardSave.Read();state.prologueComplete=true;state.hp=GetComponent<DemoHealth>().Health;state.fieldNotes=FieldNotesJournal.Ensure().ExportRecords();state.Write();
        if (Destination == CourtyardLibraryConnection.FormalScene) CourtyardSave.RememberRun();
        LoadCourtyard();
        return true;
    }
    internal bool HasSavedRun => Destination == CourtyardLibraryConnection.FormalScene &&
        CourtyardSave.TryReadLatestRun(out _, out _);

    internal bool ContinueSavedRun()
    {
        if (loading || Destination != CourtyardLibraryConnection.FormalScene ||
            !Application.CanStreamedLevelBeLoaded(Destination) ||
            !CourtyardSave.TryReadLatestRun(out var slot, out _)) return false;
        CourtyardSave.Slot = slot;
        LoadCourtyard();
        return true;
    }

    void LoadCourtyard()
    {
        GetComponent<DemoMovement>().TakeManualControl();
        loading = true;
        SceneManager.LoadSceneAsync(Destination);
    }

    void OnGUI(){if(IsAvailable && !PrologueNarrative.BlocksInput && !EvidenceInspection.IsOpen && NearDoor())GUI.Box(new Rect(Screen.width/2-170,Screen.height-115,340,35),overlookExit ? "E — Enter the castle courtyard" : "E — Follow the trail into the castle courtyard");}
}
