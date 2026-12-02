using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
public sealed class CourtyardChapter : MonoBehaviour, IDemoChapterHealthHandler
{
    public DemoEnemy thrall, beast;
    public Transform spawn;
    public Collider entranceBarrier, libraryBarrier;
    public string libraryScene = "LibraryHall_IntegrationStub";
    public CourtyardSave State {get; private set;}
    public bool CombatActive {get; private set;}
    public string message="The castle is silent. Find Elias's trail.";
    CourtyardPresentation presentation;
    public DemoHealth PlayerHealth => health;
    public CourtyardInteraction Nearby => nearby;
    public CourtyardLibraryConnection libraryConnection;
    bool openedContinuousLibrary;
    bool IsFormalConnection => libraryConnection && libraryConnection.IsFormal;
    bool UsesPersistentSave => !libraryConnection || libraryConnection.CanWriteRun;
    public bool RequiresLibraryDoorInteraction => libraryConnection && libraryConnection.IsContinuous && !openedContinuousLibrary;
    bool IsDelivery => libraryConnection || CourtyardRegionLink.IsCourtyard(gameObject.scene.name);
    public Transform Objective { get; private set; }
    [SerializeField] GameObject courtyardVillagerModel;
    internal GameObject CourtyardVillagerModel => courtyardVillagerModel;
    public bool UsesThreeClues => libraryConnection || gameObject.scene.name == CourtyardRegionLink.OrbitCourtyardScene;
    public bool StoryOnly => UsesThreeClues;
    public bool CanConfirmInvestigation => UsesThreeClues && State != null && State.cleared &&
        State.evidence && State.tally && State.inscription && !State.courtyardConclusion && !loading && !health.IsDead;
    public bool LibraryOpen => State != null && State.inscription && (!IsDelivery || State.courtyardConclusion);
    CourtyardInvestigationScene investigation;
    public bool HolyWaterUnlocked => !StoryOnly && (!IsDelivery || (State!=null && (State.holyWaterUnlocked || State.cleared)));
    public float HolyCooldown => Mathf.Max(0, holyReady-Time.time);
    CourtyardInteraction[] interactions;
    bool hasChapel;
    Vector3 chapel;
    Vector3 thrallStart,beastStart; DemoHealth health; DemoMovement movement;
    CourtyardInteraction nearby; bool loading; float holyReady;
    void Start() {
        health=GetComponent<DemoHealth>(); movement=GetComponent<DemoMovement>();
        State = libraryConnection ? libraryConnection.RunProgress : CourtyardSave.Read();
        openedContinuousLibrary = IsFormalConnection && State.libraryEntranceOpened;
        health.RestoreHealth(State.hp);
        FieldNotesJournal.Ensure().RestoreRecords(State.fieldNotes);
        thrall.Died+=EnemyDefeated; beast.Died+=EnemyDefeated;
        foreach(var listener in GetComponentsInChildren<AudioListener>(true)) listener.enabled=false;
        foreach(var camera in GetComponentsInChildren<Camera>(true)) { camera.enabled=false; camera.tag="Untagged"; }
        var sceneCamera=Camera.main;
        GetComponent<SharedPlayerChapterBinding>().Bind(sceneCamera);
        if(IsDelivery && sceneCamera) {
            var sceneListener=sceneCamera.GetComponent<AudioListener>();
            if(!sceneListener)sceneListener=sceneCamera.gameObject.AddComponent<AudioListener>();
            sceneListener.enabled=true;
        }
        thrallStart=thrall.transform.position; beastStart=beast.transform.position;
        if (StoryOnly)
        {
            State.cleared = true;
            message = "Investigate the silver marks at the chapel.";
            investigation = CourtyardInvestigationScene.Install(this);
        }
        ConfigureEnemies(); SetLocks(false);
        interactions=FindObjectsOfType<CourtyardInteraction>();
        if(IsDelivery) {
            libraryScene=CourtyardLibraryArrival.SceneName;
            hasChapel=TryChapel(out chapel);
            if(hasChapel) InstallCheckpointTrigger();
            var agent = GetComponent<NavMeshAgent>();
            bool restoredHall = IsFormalConnection && State.destination == CourtyardLibraryConnection.HallCheckpoint &&
                LibraryOpen && openedContinuousLibrary && TryRestoreHallCheckpoint(agent);
            if (!restoredHall && UsesPersistentSave && State.checkpoint == "room01.chapel" && hasChapel)
                agent.Warp(chapel);
            if (!libraryConnection && investigation != null && State.destination == gameObject.scene.name && LibraryOpen &&
                GetComponent<NavMeshAgent>().Warp(investigation.LibraryArrival))
            {
                State.destination = "";
                Save();
            }
            presentation=gameObject.AddComponent<CourtyardPresentation>();
            presentation.Initialize(this);
        }
    }
    bool TryRestoreHallCheckpoint(NavMeshAgent agent)
    {
        var hall = libraryConnection.continuousHall;
        var entrance = hall.TransformPoint(new Vector3(21f, 0f, 1.5f));
        if (!NavMesh.SamplePosition(entrance, out var point, .65f, agent.areaMask) || !agent.Warp(point.position))
            return false;
        transform.rotation = hall.rotation;
        var camera = Camera.main;
        if (camera && camera.TryGetComponent(out DemoCamera orbit))
            orbit.RestoreConnectionView(hall.eulerAngles.y, orbit.startPitch, false);
        return true;
    }

    void ConfigureEnemies() {
        foreach(var e in new[]{thrall,beast}) {
            e.gameObject.SetActive(!State.cleared); e.enabled=false;
            e.GetComponent<CourtyardEnemyAttack>().ResetAttack();
            if(e==beast)e.GetComponent<Collider>().enabled=false;
        }
    }
    void SetLocks(bool locked) {
        CombatActive=locked;
        entranceBarrier.enabled=locked;
        libraryBarrier.enabled = locked || !LibraryOpen || RequiresLibraryDoorInteraction;
        if (libraryConnection && libraryConnection.IsContinuous &&
            libraryBarrier.TryGetComponent(out NavMeshObstacle doorObstacle))
            doorObstacle.enabled = libraryBarrier.enabled;
        investigation?.SetLibraryOpen(!libraryBarrier.enabled);
    }
    void Update() {
        bool inHall = libraryConnection && libraryConnection.ContainsHallPosition(transform.position);
        if (IsFormalConnection && State != null && !loading && !health.IsDead)
        {
            bool atHallCheckpoint = State.destination == CourtyardLibraryConnection.HallCheckpoint;
            if (inHall != atHallCheckpoint)
            {
                State.destination = inHall ? CourtyardLibraryConnection.HallCheckpoint : "";
                Save();
            }
        }
        if (inHall)
        {
            nearby = null;
            return;
        }
        if(State==null || loading || DemoPauseMenu.BlocksInput || CourtyardPresentation.BlocksInput || health.IsDead || EvidenceInspection.IsOpen || FieldNotesJournal.BlocksInput) return;
        if(!State.cleared) {
            if(!CombatActive && Vector3.Distance(transform.position,thrallStart)<9) {
                SetLocks(true); thrall.enabled=true;thrall.GetComponent<CourtyardEnemyAttack>().active=true;
                message="Blood Thrall — click to attack; WASD to reposition; Space to dodge.";
            }
            if(CombatActive && (movement.IsDodging || !thrall.IsAlive) && !HolyWaterUnlocked) {
                State.holyWaterUnlocked=true;
                FieldNotesJournal.Ensure().Record("room01.holywater");
                Save();
                if(presentation)presentation.Notify("Holy Water unlocked  ·  Aim at nearby ground and press Q.",
                    "已习得圣水 · 将光标瞄准附近地面，按 Q 投掷。",8);
            }
            if(CombatActive && !thrall.IsAlive && beast.IsAlive) {
                beast.GetComponent<CourtyardEnemyAttack>().active=true;beast.GetComponent<Collider>().enabled=true;
                message="Blood Beast — watch the lunge warning and dodge.";
            }
        }
        nearby=null;float best=float.MaxValue;
        Objective=State.cleared ? null : thrall.IsAlive ? thrall.transform : beast.transform;
        foreach(var item in interactions) {
            if (State.cleared && item.kind == ObjectiveKind())
                Objective=item.transform;
            float d=Vector3.Distance(transform.position,item.transform.position);
            if(d<item.range && d<best) {nearby=item;best=d;}
        }
        if(presentation && hasChapel && State.cleared && State.checkpoint!="room01.chapel" &&
            (transform.position-chapel).sqrMagnitude<2.4f*2.4f) {
            ActivateChapelCheckpoint();
        }
        if(nearby && Input.GetKeyDown(KeyCode.E)) Interact(nearby.kind);
        if(Input.GetKeyDown(KeyCode.Q)) UseHolyWater();
    }
    CourtyardInteraction.Kind? ObjectiveKind()
    {
        if (!State.evidence) return CourtyardInteraction.Kind.Evidence;
        if (LibraryOpen) return CourtyardInteraction.Kind.LibraryDoor;
        if (UsesThreeClues && !State.tally) return CourtyardInteraction.Kind.Tally;
        if (!State.inscription) return CourtyardInteraction.Kind.Inscription;
        return UsesThreeClues ? (CourtyardInteraction.Kind?)null : CourtyardInteraction.Kind.LibraryDoor;
    }

    bool IsNear(CourtyardInteraction.Kind kind) => System.Array.Exists(interactions, item =>
        item.kind == kind && Vector3.Distance(transform.position, item.transform.position) < item.range);

    public void EnemyDefeated() {
        // DemoEnemy sends this before disabling its GameObject; Health is already zero.
        if(State.cleared || thrall.IsAlive || beast.IsAlive) return;
        State.cleared=true;SetLocks(false);Save();
        message="The courtyard is clear. Inspect the silver marks near the ruined chapel.";
    }
    public bool Interact(CourtyardInteraction.Kind kind) {
        if(State==null || CombatActive || loading || health.IsDead) {return Tell("Finish the encounter first.","请先结束当前战斗。");}
        if (UsesThreeClues && (kind != CourtyardInteraction.Kind.ReturnDoor || IsFormalConnection) &&
            !IsNear(kind)) return false;
        switch(kind) {
            case CourtyardInteraction.Kind.Checkpoint:
                if(State.checkpoint!="room01.chapel")State.checkpoint="room01.entrance"; Save(); message="Entrance checkpoint saved."; return true;
            case CourtyardInteraction.Kind.Evidence:
                if(!State.cleared) {return Tell("Defeat both creatures before inspecting the evidence.","击败两只怪物后再调查。");}
                State.evidence=true;
                if(presentation)presentation.ReadEvidence();
                Save();message="Elias's silver blade left these marks.";return true;
            case CourtyardInteraction.Kind.Tally:
                if (!UsesThreeClues || !State.cleared || !State.evidence)
                    return Tell("Inspect the silver marks at the chapel first.", "先查看礼拜堂的银痕。");
                State.tally = true;
                FieldNotesJournal.Ensure().Record("room01.tally");
                presentation.ReadTally();
                Save();
                return true;
            case CourtyardInteraction.Kind.Inscription:
                if(IsDelivery && !System.Array.Exists(interactions,item=>item.kind==kind &&
                    Vector3.Distance(transform.position,item.transform.position)<=item.range))
                    return Tell("Climb the main stairs to read the mausoleum inscription.","沿主楼梯走上陵墓平台，再阅读铭文。");
                if(!State.evidence) {return Tell("Investigate Elias's combat traces first.","先调查埃利亚斯留下的战斗痕迹。");}
                State.inscription=true;SetLocks(false);
                if (UsesThreeClues) FieldNotesJournal.Ensure().Record("room01.trailmark");
                if(presentation)presentation.ReadWarning();
                Save();message="If you reach this place, do not trust everything you see. — Elias Voss";return true;
            case CourtyardInteraction.Kind.LibraryDoor:
                if (libraryConnection && LibraryOpen)
                {
                    if (RequiresLibraryDoorInteraction)
                    {
                        openedContinuousLibrary = true;
                        SetLocks(false);
                        if (IsFormalConnection)
                        {
                            State.libraryEntranceOpened = true;
                            Save();
                        }
                    }
                    return true;
                }
                if (UsesThreeClues && !LibraryOpen)
                {
                    if (!State.cleared) return Tell("Clear the courtyard.", "清理庭院。");
                    if (!State.evidence) return Tell("Inspect the silver marks at the chapel.", "查看礼拜堂的银痕。");
                    if (!State.tally) return Tell("Inspect the bodies in the upper arcade.", "查看楼上拱廊内的遗体。");
                    if (!State.inscription) return Tell("Read the warning at the top of the mausoleum.", "到陵墓顶层阅读警告。");
                    return Tell("J — Review the clues in Field Notes.", "按 J 在调查日志里确认线索。");
                }
                if(!State.inscription) {return Tell("Read the warning after investigating the silver marks.","调查银痕后，再读铭文上的警告。");}
                if(presentation && !State.courtyardConclusion) {presentation.ReadWarning(); return false;}
                if(!Application.CanStreamedLevelBeLoaded(libraryScene)) {message="Library scene is not installed in this build.";return false;}
                State.returnScene=SceneManager.GetActiveScene().name;State.destination=libraryScene; Save(); StartCoroutine(Transition());return true;
            case CourtyardInteraction.Kind.ReturnDoor:
                if (!UsesPersistentSave) return false;
                string prologue = CourtyardRegionLink.IsOrbitCourtyard(gameObject.scene.name)
                    ? CourtyardRegionLink.OrbitPrologueScene : CourtyardRegionLink.PrologueScene;
                if(!Application.CanStreamedLevelBeLoaded(prologue)) {message="Prologue scene is not installed in this build.";return false;}
                State.prologueComplete=true;State.returnScene=SceneManager.GetActiveScene().name;Save();loading=true;movement.TakeManualControl();movement.enabled=false;CourtyardRegionLink.PreparePrologueReturn();SceneManager.LoadSceneAsync(prologue);return true;
        }
        return false;
    }
    bool Tell(string english,string chinese) {
        message=english;
        if(presentation)presentation.Notify(english,chinese);
        return false;
    }
    IEnumerator Transition() {
        loading=true;movement.TakeManualControl();movement.enabled=false;
        if(presentation)yield return presentation.Complete();
        var operation=SceneManager.LoadSceneAsync(libraryScene);
        while(!operation.isDone) yield return null;
    }
    public bool UseHolyWater() => AimHolyWater(Cursor.lockState == CursorLockMode.Locked
        ? new Vector2(Screen.width * .5f, Screen.height * .5f) : (Vector2)Input.mousePosition);
    public bool AimHolyWater(Vector2 position) {
        if(!HolyWaterUnlocked)return Tell("Dodge during the Thrall encounter to unlock Holy Water.","在血仆战中闪避一次以习得圣水。");
        if(Time.time<holyReady || health.IsDead || movement.IsDodging || !movement.viewCamera) return false;
        if(!Physics.Raycast(movement.viewCamera.ScreenPointToRay(position),out var hit,200,movement.groundMask,
                QueryTriggerInteraction.Ignore))
            return Tell("Aim Holy Water at the ground.","将圣水瞄准地面。");
        if(Vector3.Distance(transform.position,hit.point)>8)
            return Tell("Holy Water is out of range.","目标超出圣水投掷范围。");
        return CastHolyWater(hit.point);
    }
    public bool CastHolyWater(Vector3 point) {
        if(!HolyWaterUnlocked || Time.time<holyReady || health.IsDead || movement.IsDodging || Vector3.Distance(transform.position,point)>8) return false;
        // Human Skill A prototype: mouse-ground target, no BP or C. Numeric balance remains tunable.
        holyReady=Time.time+6;
        if(presentation) {
            presentation.HolyImpact(point);
            if(!State.holyWaterPracticed) {
                State.holyWaterPracticed=true;
                Save();
                presentation.Notify("Holy Water cast  ·  It interrupts an enemy in the splash.","圣水已投出 · 溅射可打断范围内的敌人。",5);
            }
        }
        foreach(var e in new[]{thrall,beast}) if(e && e.IsAlive && e.GetComponent<CourtyardEnemyAttack>().active && e.gameObject.activeInHierarchy && Vector3.Distance(e.transform.position,point)<2.5f &&
            (!Physics.Linecast(point+Vector3.up*.5f,e.transform.position+Vector3.up*.5f,out var hit) || hit.collider.GetComponent<DemoEnemy>()==e)) {e.GetComponent<CourtyardEnemyAttack>().Stun(.75f);e.TakeDamage(15);}
        message="Holy Water — 6 second cooldown."; return true;
    }
    public bool RetryAtCheckpoint() {
        if(State==null || loading) return false;
        Vector3 position=spawn.position;
        if(State.checkpoint=="room01.chapel" && hasChapel)position=chapel;
        if(!GetComponent<NavMeshAgent>().Warp(position)) return false;
        holyReady=0;
        var guard=GetComponent<CourtyardGuard>();
        if(guard)guard.ResetGuard();
        health.RestoreForRetry(); movement.ResetAfterFailure();
        if(!State.cleared) {
            thrall.gameObject.SetActive(true);beast.gameObject.SetActive(true);
            thrall.ResetForRetry(thrallStart);beast.ResetForRetry(beastStart);
            ConfigureEnemies();
        }
        SetLocks(false);
        Save();
        message=State.checkpoint=="room01.chapel" ? "Returned to the chapel checkpoint." : "Returned to the entrance checkpoint.";
        if(presentation)presentation.Notify("Returned to checkpoint","已返回检查点");
        return true;
    }
    void InstallCheckpointTrigger() {
        var beacon=new GameObject("Chapel checkpoint trigger");
        beacon.layer=2; // Ignore Raycast keeps the trigger out of click-to-move and holy-water targeting.
        beacon.transform.position=chapel+Vector3.up*.55f;
        var sphere=beacon.AddComponent<SphereCollider>();
        sphere.radius=2.4f;
        sphere.isTrigger=true;
        var body=beacon.AddComponent<Rigidbody>();
        body.isKinematic=true;
        body.useGravity=false;
        beacon.AddComponent<CourtyardCheckpoint>().Chapter=this;
    }
    public bool ConfirmInvestigation() {
        if (State == null || !State.inscription || !State.evidence || (UsesThreeClues && !CanConfirmInvestigation)) return false;
        State.courtyardConclusion=true;
        FieldNotesJournal.Ensure().Record("room01.conclusion");
        SetLocks(CombatActive);
        Save();
        return true;
    }
    public void ActivateChapelCheckpoint() {
        if(State==null || !State.cleared || health.IsDead || State.checkpoint=="room01.chapel")return;
        State.checkpoint="room01.chapel";
        Save();
        if(presentation)presentation.Notify("Chapel checkpoint saved","礼拜堂检查点已保存");
    }
    bool TryChapel(out Vector3 position) {
        foreach(var item in interactions) {
            if(item.kind==CourtyardInteraction.Kind.Evidence &&
                NavMesh.SamplePosition(item.transform.position,out var hit,3,NavMesh.AllAreas)) {
                position=hit.position;
                return true;
            }
        }
        position=spawn.position;
        return false;
    }
    public void Save() {State.hp=Mathf.Max(1,health.Health);State.fieldNotes=FieldNotesJournal.Ensure().ExportRecords();if(UsesPersistentSave)State.Write();}
    void OnApplicationQuit() {if(State!=null && health && !health.IsDead) Save();}
    void OnGUI() {
        if(State==null || presentation) return;
        GUI.Box(new Rect(18,18,Mathf.Min(760,Screen.width-36),95),"CHAPTER I · THE ABANDONED COURTYARD\nHP "+(health?health.Health:0)+" / 100     HUMAN\n"+message+"\nWASD / click · Space: Dodge · Q: Holy Water · E: Inspect");
        if(nearby) GUI.Box(new Rect(Screen.width/2-180,Screen.height-65,360,36),"E — "+nearby.prompt);
    }
}
