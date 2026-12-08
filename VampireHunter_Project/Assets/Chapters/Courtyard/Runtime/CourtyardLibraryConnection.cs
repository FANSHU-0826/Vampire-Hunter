using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

[DefaultExecutionOrder(-120)]
public sealed class CourtyardLibraryConnection : MonoBehaviour
{
    public const string CourtyardPath = "Assets/Demo/LibraryConnection/Courtyard_LibraryConnection_Test.unity";
    public const string FormalScene = "Courtyard_LibraryHall";
    public const string FormalPath = "Assets/Demo/LibraryConnection/" + FormalScene + ".unity";
    public const string HallCheckpoint = "room02.entrance";
    public const string HallPath = "Assets/Demo/LibraryConnection/LibraryHall_Cathedral_Connected_Test.unity";
    public bool inside;
    public bool needsBake;
    public Transform continuousHall;
    public bool IsContinuous => continuousHall;
    public bool IsFormal { get; private set; }

    void Awake() => IsFormal = IsContinuous && gameObject.scene.name == FormalScene;

    public bool ContainsHallPosition(Vector3 worldPosition)
    {
        if (!continuousHall) return false;
        Vector3 local = continuousHall.InverseTransformPoint(worldPosition);
        return local.x >= 0 && local.x <= 42 && local.z >= 0 && local.z <= 30 &&
               local.y >= -.5f && local.y <= 12;
    }
    public const float Seam = 5.6f;
    public const float HallEnd = 11.2f;
    static CourtyardSave progress;
    static Pose? arrival;
    static Vector2 view;
    static bool captured;
    CourtyardSave savedProgress;
    public CourtyardSave RunProgress => IsFormal
        ? (savedProgress ?? (savedProgress = CourtyardSave.HasSelectedRun ? CourtyardSave.Read() : new CourtyardSave()))
        : Progress;
#if UNITY_EDITOR
    public const string EastBridgeTestPreference = "Vampire.Demo.EastBridgeTest";
    public bool StartsAtEastBridge => IsFormal && !CourtyardSave.HasSelectedRun &&
        UnityEditor.EditorPrefs.GetBool(EastBridgeTestPreference);
#endif
    public bool CanWriteRun => IsFormal && CourtyardSave.HasSelectedRun && RunProgress.prologueComplete;

    DemoMovement player;
    bool changing;
    static NavMeshData outsideNavigation, insideNavigation;

    public static CourtyardSave Progress => progress ?? (progress = new CourtyardSave {
        cleared = true, evidence = true, tally = true, inscription = true, courtyardConclusion = true, courtyardIntroSeen = true
    });

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRun()
    {
        progress = null;
        arrival = null;
        outsideNavigation = null;
        insideNavigation = null;
    }

    void Start()
    {
        if (IsFormal) return; // The chapter owns the spawn and saved checkpoints.
        player = FindObjectOfType<DemoMovement>();
        var agent = player.GetComponent<NavMeshAgent>();
        var travel = arrival.HasValue;
        var pose = arrival ?? new Pose(inside ? new Vector3(0, 0, 6.05f) : new Vector3(0, 0, -2.2f),
            Quaternion.identity);
        arrival = null;
        if (needsBake)
        {
            agent.enabled = false;
            PrepareNavigation();
        }
        if (NavMesh.SamplePosition(transform.TransformPoint(pose.position), out var hit, travel ? .75f : 1.85f, agent.areaMask))
        {
            if (!agent.enabled)
            {
                player.transform.position = hit.position;
                agent.enabled = true;
            }
            else agent.Warp(hit.position);
        }
        else Debug.LogError("Library connection arrival is outside the NavMesh.");
        player.transform.rotation = transform.rotation * pose.rotation;
        if (travel)
        {
            var orbit = Camera.main.GetComponent<DemoCamera>();
            orbit.RestoreConnectionView(view.x + transform.eulerAngles.y, view.y, captured);
        }
    }

    void PrepareNavigation()
    {
        var surface = GetComponentInParent<NavMeshSurface>();
        var cached = inside ? insideNavigation : outsideNavigation;
        surface.RemoveData();
        if (cached)
        {
            surface.navMeshData = cached;
            surface.AddData();
            return;
        }
        var puzzle = FindObjectOfType<LibraryHallPuzzle>();
        var excluded = new System.Collections.Generic.List<Collider>();
        if (puzzle)
            foreach (var pivot in new[] { puzzle.r1.transform, puzzle.r2.transform, puzzle.r3.transform, puzzle.doorLeft, puzzle.doorRight })
                foreach (var collider in pivot.GetComponentsInChildren<Collider>())
                    if (collider.enabled)
                    {
                        excluded.Add(collider);
                        collider.enabled = false;
                    }
        try { surface.BuildNavMesh(); }
        finally { foreach (var collider in excluded) collider.enabled = true; }
        if (inside) insideNavigation = surface.navMeshData;
        else outsideNavigation = surface.navMeshData;
    }

    void LateUpdate()
    {
        if (IsContinuous || !player || changing || FieldNotesJournal.BlocksInput ||
            EvidenceInspection.IsOpen || CourtyardPresentation.BlocksInput || DemoPauseMenu.IsOpen) return;
        Vector3 local = transform.InverseTransformPoint(player.transform.position);
        if (Mathf.Abs(local.x) > 2.1f || Mathf.Abs(local.y) > .8f) return;
        if (inside ? (local.z <= Seam && local.z >= Seam - 1.1f) : (local.z >= Seam && local.z <= Seam + 1.1f))
            Cross(local);
    }

    void Cross(Vector3 local)
    {
        changing = true;
        var camera = Camera.main.GetComponent<DemoCamera>();
        view = camera.ConnectionView;
        view.x -= transform.eulerAngles.y;
        captured = camera.MouseLookActive;
        local.z = Seam + (inside ? -.32f : .32f);
        arrival = new Pose(local, Quaternion.Inverse(transform.rotation) * player.transform.rotation);
        player.TakeManualControl();
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            inside ? CourtyardPath : HallPath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadSceneAsync(inside ? CourtyardPath : HallPath, LoadSceneMode.Single);
#endif
    }
}
