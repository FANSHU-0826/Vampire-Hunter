using System;
using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Explicit QA entry point. Its unique slot never reads or overwrites a player's game.
public sealed class Room01Probe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        var args=Environment.GetCommandLineArgs();
        bool interactive=args.Contains("-room01-input");
        if(!interactive && !args.Contains("-room01-probe")) return;
        CourtyardSave.Slot="room01-probe-"+DateTime.UtcNow.Ticks;
        var root=new GameObject("Room 01 verification");
        DontDestroyOnLoad(root);
        root.AddComponent<Room01Probe>().interactive=interactive;
    }

    bool failed, interactive;
    bool Check(bool condition, string label)
    {
        Debug.Log("ROOM01 "+(condition ? "PASS " : "FAIL ")+label);
        if(!condition) failed=true;
        return condition;
    }

    IEnumerator Start()
    {
        Application.runInBackground=true;
        if(!interactive)StartCoroutine(Deadline());
        yield return null;
        var flow=FindObjectOfType<DemoPrologueFlow>();
        var link=FindObjectOfType<CourtyardRegionLink>();
        if(!Check(flow && link,"standalone starts in playable prologue")) { Finish(); yield break; }
        if(interactive) {
            flow.ResumeCompletedRegion(100);
            link.EnterCourtyard();
            yield break;
        }
        Check(flow.GetComponent<DemoRegionalAudio>(),"prologue initializes shared regional audio");
        var investigation=flow.GetComponent<DemoInvestigation>();
        if(!Check(investigation,"prologue investigation is available")) { Finish(); yield break; }
        investigation.Record("trail");
        investigation.Record("emblem");
        investigation.Record("witness");
        Check(!investigation.Resolve(false) && investigation.WrongAttempt,"prologue rejects an unsupported inference");
        Check(investigation.Resolve(true) && flow.Current==DemoPrologueFlow.Stage.Hunt,"prologue inference starts the hunt");
        yield return null;
        flow.enemy.GetComponent<DemoEnemy>().TakeDamage(1000);
        Check(flow.Current==DemoPrologueFlow.Stage.MentorClue,"prologue enemy defeat enables mentor clue");
        flow.FinishMentorStory();
        if(!Check(link.EnterCourtyard(),"completed prologue loads courtyard via real region link")) { Finish(); yield break; }
        while(SceneManager.GetActiveScene().name!=CourtyardRegionLink.DeliveryScene)yield return null;
        yield return null;
        var chapter=FindObjectOfType<CourtyardChapter>();
        var presentation=FindObjectOfType<CourtyardPresentation>();
        if(!Check(chapter && presentation && chapter.State!=null,"fog delivery scene initializes chapter and Canvas")) { Finish(); yield break; }
        yield return new WaitForSecondsRealtime(4.8f);
        yield return MeasureResolutions();
        if(CourtyardPresentation.BlocksInput)yield return null;
        var agent=chapter.GetComponent<NavMeshAgent>();
        if(!Check(agent.isOnNavMesh && Camera.main,"player enters on baked navigation with main camera")) { Finish(); yield break; }
        Check(FindObjectsOfType<AudioSource>().Length>=3,"chapter score, ambient loop and SFX sources exist");
        if(AudioListener.volume>0) {
            var samples=new float[1024];
            var beds=chapter.GetComponents<AudioSource>().Where(source=>source.loop).ToArray();
            float peak=0;
            for(int attempt=0;attempt<6;attempt++) {
                AudioListener.GetOutputData(samples,0);
                peak=Mathf.Max(peak,Mathf.Sqrt(samples.Sum(value=>value*value)/samples.Length));
                yield return new WaitForSecondsRealtime(.16f);
            }
            int listeners=FindObjectsOfType<AudioListener>().Count(item=>item.isActiveAndEnabled);
            Debug.Log("ROOM01 AUDIO listener RMS="+peak.ToString("0.000000")+" listeners="+listeners+
                " beds="+string.Join(",",beds.Select(source=>source.isPlaying+"@"+source.timeSamples)));
            Check(listeners==1 && beds.Length==2 && beds.All(source=>source.isPlaying),
                "one active listener and both courtyard audio loops are playing");
            Check(peak>.00001f,"courtyard atmosphere reaches the active listener");
        }
        Check(GameObject.Find("Ravine waterfall ribbons") && GameObject.Find("Waterfall main veil") &&
            GameObject.Find("Ravine reflective channel"),"ravine particles, translucent fall and reflective channel initialize");
        var camera=Camera.main;
        var follow=camera.GetComponent<DemoCamera>();
        var position=camera.transform.position;
        var rotation=camera.transform.rotation;
        if(follow)follow.enabled=false;
        camera.transform.SetPositionAndRotation(new Vector3(-28,12,-30),
            Quaternion.LookRotation(new Vector3(4,6,14)-new Vector3(-28,12,-30)));
        yield return new WaitForSecondsRealtime(.35f);
        Capture("courtyard-reference-angle");
        yield return null;
        camera.transform.SetPositionAndRotation(new Vector3(15,3,-28),
            Quaternion.LookRotation(new Vector3(4,-4.4f,-15)-new Vector3(15,3,-28)));
        yield return new WaitForSecondsRealtime(.35f);
        Capture("courtyard-ravine");
        yield return null;
        camera.transform.SetPositionAndRotation(position,rotation);
        if(follow)follow.enabled=true;
        var player=chapter.PlayerHealth;
        Check(!chapter.Interact(CourtyardInteraction.Kind.LibraryDoor),"door rejects incomplete investigation");
        Check(!chapter.HolyWaterUnlocked && !chapter.CastHolyWater(agent.transform.position),"Holy Water starts locked on a fresh run");
        var beastRig=chapter.beast.GetComponent<CourtyardBeastRig>();
        Check(beastRig && beastRig.Ready && chapter.beast.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0,
            "Blood Beast loads a weighted skin in the standalone player");
        if(beastRig && beastRig.Ready) {
            beastRig.Pose(0,0,.65f,.1f,0);
            Check(beastRig.StrideDegrees>4,"Blood Beast poses an independent foreleg");
            beastRig.Pose(0,0,0,0,0);
        }
        player.TakeDamage(1000);
        Check(player.IsDead && chapter.RetryAtCheckpoint() && player.Health==player.maxHealth,"entrance death and retry");
        Check(Warp(agent,chapter.thrall.transform.position+Vector3.forward*2),"thrall encounter position on mesh");
        yield return new WaitForSeconds(.3f);
        Check(chapter.CombatActive,"encounter gates lock");
        var model=chapter.thrall.transform.Find("Blood thrall animated visual");
        var capsule=chapter.thrall.GetComponent<Collider>();
        Vector3 modelOffset=model.position-capsule.bounds.center;
        modelOffset.y=0;
        Check(modelOffset.magnitude<.18f,"visible Thrall and clickable capsule share a horizontal center");
        var torso=model.position+Vector3.up*1.15f;
        var ray=Camera.main.ScreenPointToRay(Camera.main.WorldToScreenPoint(torso));
        Check(capsule.Raycast(ray,out _,200),"ray aimed at the visible Thrall torso intersects its attack target");
        var guard=chapter.GetComponent<CourtyardGuard>();
        int guardHp=player.Health;
        Check(guard && guard.Raise(),"Room 01 right-click guard opens a timing window");
        player.TakeDamage(8,chapter.transform.position+chapter.transform.forward);
        Check(player.Health==guardHp && !guard.IsGuarding,"frontal hit is deflected and consumes the guard window");
        player.TakeDamage(8,chapter.transform.position-chapter.transform.forward);
        Check(player.Health==guardHp-8,"unguarded hit still damages the player");
        var movement=chapter.GetComponent<DemoMovement>();
        int thrallHp=chapter.thrall.Health;
        movement.SelectEnemy(chapter.thrall);
        yield return new WaitForSeconds(1.6f);
        Check(chapter.thrall.Health<thrallHp,"normal player weapon reduces thrall HP");
        movement.TakeManualControl();
        int healthBefore=player.Health;
        float dodgeStarted=Time.time;
        if(movement.TryDodge(Vector3.back)) {
            Check(movement.IsDodging && movement.IsInvulnerable,"dodge starts its invulnerability window");
            player.TakeDamage(1000);
            Check(player.Health==healthBefore,"damage cannot land during dodge invulnerability");
            while(movement.IsDodging && Time.time-dodgeStarted<1)yield return null;
        } else Check(false,"dodge starts near the encounter");
        Warp(agent,chapter.thrall.transform.position+Vector3.forward*1.7f);
        Check(chapter.HolyWaterUnlocked && CourtyardSave.Read().holyWaterUnlocked,"combat dodge unlocks and saves Holy Water");
        bool aimed=false;
        foreach(var offset in new[] {Vector3.forward*2,Vector3.right*2,Vector3.back*2,Vector3.left*2}) {
            Vector3 candidate=agent.transform.position+offset;
            if(!NavMesh.SamplePosition(candidate,out var ground,1,NavMesh.AllAreas))continue;
            var screen=Camera.main.WorldToScreenPoint(ground.position);
            if(screen.z>0 && chapter.AimHolyWater(screen)) {aimed=true; break;}
        }
        Check(aimed,"screen-space aim ray finds valid courtyard ground and casts holy water");
        Check(chapter.State.holyWaterPracticed && CourtyardSave.Read().holyWaterPracticed,"first successful cast completes and saves practice");
        Check(!chapter.CastHolyWater(chapter.thrall.transform.position),"holy cooldown rejects second cast");
        chapter.thrall.TakeDamage(1000);
        yield return null;
        var beastAttack=chapter.beast.GetComponent<CourtyardEnemyAttack>();
        bool approach=false;
        foreach(var direction in new[] {Vector3.back,Vector3.left,Vector3.right,Vector3.forward}) {
            Vector3 start=chapter.beast.transform.position;
            if(!NavMesh.SamplePosition(start+direction*5,out var point,1,NavMesh.AllAreas))continue;
            if(NavMesh.Raycast(start,point.position,out _,NavMesh.AllAreas))continue;
            if(!agent.Warp(point.position))continue;
            approach=true;
            break;
        }
        if(Check(approach,"pounce regression starts outside melee on an unobstructed approach")) {
            int beastHp=chapter.beast.Health;
            movement.SelectEnemy(chapter.beast);
            yield return new WaitForSeconds(2.3f);
            Check(chapter.beast.Health<beastHp,"click-lock pursues and damages the moving Beast");
            Check(!beastAttack.Telegraphing || DemoMelee.HorizontalDistance(chapter.transform,chapter.beast.transform)<=movement.attackRange,
                "the Beast pauses in counterattack range after contact");
            movement.TakeManualControl();
        }
        chapter.beast.TakeDamage(1000);
        Check(chapter.State.cleared && !chapter.CombatActive,"both kills clear the arena");
        if(Environment.GetCommandLineArgs().Contains("-room01-soak"))yield return Soak(chapter,agent);
        Check(CourtyardSave.Read().holyWaterUnlocked,"Holy Water remains unlocked after encounter clear");
        var evidence=FindObjectsOfType<CourtyardInteraction>().FirstOrDefault(item=>item.kind==CourtyardInteraction.Kind.Evidence);
        if(evidence) Warp(agent,evidence.transform.position);
        yield return null;
        yield return null;
        Check(chapter.State.checkpoint=="room01.chapel","chapel checkpoint activates on proximity");
        Check(chapter.Interact(CourtyardInteraction.Kind.Evidence),"silver marks and runes enter the journal");
        presentation.DismissReading();
        Check(!chapter.Interact(CourtyardInteraction.Kind.Inscription),"the warning cannot be read from the lower courtyard");
        var tombMarker=FindObjectsOfType<CourtyardInteraction>().First(item=>item.kind==CourtyardInteraction.Kind.Inscription);
        var ascent=new NavMeshPath();
        bool canClimb=NavMesh.SamplePosition(tombMarker.transform.position,out var upper,.6f,agent.areaMask) &&
            agent.CalculatePath(upper.position,ascent) && ascent.status==NavMeshPathStatus.PathComplete && agent.SetPath(ascent);
        if(Check(canClimb,"complete walkable path from chapel evidence to mausoleum")) {
            float deadline=Time.time+34;
            while(Time.time<deadline && Vector3.Distance(agent.transform.position,tombMarker.transform.position)>1.6f)yield return null;
        }
        Check(agent.transform.position.y>=6.8f,"player walks up the stairs onto the mausoleum terrace");
        Check(chapter.Interact(CourtyardInteraction.Kind.Inscription),"mentor warning opens only at the mausoleum");
        Check(!presentation.Resolve(false) && chapter.libraryBarrier.enabled,"unsupported inference rejected and physical gate stays locked");
        yield return null;
        Capture("courtyard-reading-wrong");
        Check(presentation.Resolve(true) && !chapter.libraryBarrier.enabled,"correct inference records conclusion and unlocks physical gate");
        yield return null;
        Capture("courtyard-reading");
        yield return new WaitForSecondsRealtime(.25f);
        presentation.DismissReading();
        Check(FieldNotesJournal.Ensure().Has("room01.silver") && FieldNotesJournal.Ensure().Has("room01.runes") &&
            FieldNotesJournal.Ensure().Has("room01.warning") && FieldNotesJournal.Ensure().Has("room01.conclusion"),"all four room notes persist");
        player.TakeDamage(1000);
        Check(chapter.RetryAtCheckpoint() && chapter.State.cleared && !chapter.thrall.gameObject.activeSelf &&
            !chapter.beast.gameObject.activeSelf,"chapel death and retry preserve cleared encounter");
        if(evidence)Check(Vector3.Distance(evidence.transform.position,agent.transform.position)<3.1f,"retry lands near chapel evidence");
        Check(chapter.Interact(CourtyardInteraction.Kind.LibraryDoor),"investigated door starts completion and transition");
        yield return new WaitForSecondsRealtime(.4f);
        Capture("courtyard-complete");
        while(SceneManager.GetActiveScene().name!=CourtyardLibraryArrival.SceneName)yield return null;
        yield return null;
        var room=FindObjectOfType<CourtyardLibraryArrival>();
        Check(room && FindObjectOfType<LibraryHallPuzzle>(),"detailed Room 02, player and puzzle initialize");
        Check(FieldNotesJournal.Ensure().Has("room01.conclusion"),"journal persists into Room 02");
        if(room) {
            var puzzle=FindObjectOfType<LibraryHallPuzzle>();
            var libraryAgent=room.GetComponent<NavMeshAgent>();
            Check(room.GetComponent<DemoRegionalAudio>(), "Room 02 initializes shared regional audio");
            Check(libraryAgent.isOnNavMesh,"Room 02 player starts on the rebaked floor");
            Check(!room.Inspect(CourtyardLibraryArrival.Station.Drive),"archive drive rejects missing investigation");
            room.ClosePage();
            Check(room.Inspect(CourtyardLibraryArrival.Station.Map),"Room 02 layout goes into Field Notes");
            room.ClosePage();
            Check(room.Inspect(CourtyardLibraryArrival.Station.Diary),"Room 02 diary goes into Field Notes");
            room.ClosePage();
            puzzle.r1.Toggle();
            yield return new WaitForSeconds(1.45f);
            Check(room.Inspect(CourtyardLibraryArrival.Station.Reset),"Room 02 reset lever returns shelf to initial bay");
            room.ClosePage();
            yield return new WaitForSeconds(1.45f);
            Check(!puzzle.r1.isOpen && !puzzle.r1.IsAnimating,"reset shelf finishes");
            foreach(var shelf in new[] {puzzle.r1,puzzle.r2,puzzle.r3}) shelf.Toggle();
            yield return new WaitForSeconds(1.5f);
            Check(puzzle.ShelvesInPosition && !puzzle.solved,"three shelves rotate without prematurely opening crypt");
            Check(room.Inspect(CourtyardLibraryArrival.Station.Drive),"archive drive opens crypt after investigation and rotation");
            room.ClosePage();
            yield return new WaitForSeconds(2);
            var door=room.Anchor(CourtyardLibraryArrival.Station.Crypt);
            var route=new NavMeshPath();
            Check(door && NavMesh.SamplePosition(door.position,out var end,2.5f,NavMesh.AllAreas) &&
                libraryAgent.CalculatePath(end.position,route) && route.status==NavMeshPathStatus.PathComplete,
                "crypt threshold has a complete navigable path");
            Check(room.Inspect(CourtyardLibraryArrival.Station.Crypt) && CourtyardSave.Read().libraryComplete,
                "Room 02 completion is saved at crypt threshold");
            yield return null;
            Capture("library-complete");
            yield return null;
            room.ClosePage();
        }
        Capture("library-arrival");
        yield return new WaitForSecondsRealtime(.35f);
        if(room && Check(room.ReturnToCourtyard(),"Room 02 entrance returns through the actual courtyard link")) {
            while(SceneManager.GetActiveScene().name!=CourtyardRegionLink.DeliveryScene)yield return null;
            yield return null;
            var returned=FindObjectOfType<CourtyardChapter>();
            Check(returned && returned.State.cleared && returned.State.courtyardConclusion,
                "return preserves cleared encounter, checkpoint and conclusion");
        }
        Finish();
    }

    IEnumerator Soak(CourtyardChapter chapter,NavMeshAgent agent)
    {
        var frameTimes=new System.Collections.Generic.List<float>();
        var anchors=new[] {new Vector3(8.5f,.6f,-11),new Vector3(2.5f,7,24),new Vector3(-11,0,-8)};
        int next=0, reached=0;
        float before=Time.realtimeSinceStartup;
        while(Time.realtimeSinceStartup-before<65) {
            if(!agent.pathPending && (!agent.hasPath || agent.remainingDistance<1)) {
                if(agent.hasPath)reached++;
                var point=anchors[next++%anchors.Length];
                if(NavMesh.SamplePosition(point,out var hit,3,NavMesh.AllAreas))agent.SetDestination(hit.position);
            }
            yield return null;
            frameTimes.Add(Time.unscaledDeltaTime*1000);
        }
        frameTimes.Sort();
        Debug.Log("ROOM01 SOAK elapsed="+(Time.realtimeSinceStartup-before).ToString("0.0")+"s frames="+frameTimes.Count+
            " p95Ms="+frameTimes[Mathf.FloorToInt((frameTimes.Count-1)*.95f)].ToString("0.0")+" arrivals="+reached);
        Check(reached>=3,"continuous courtyard route completes bridge, stairs and courtyard waypoints");
        chapter.GetComponent<DemoMovement>().TakeManualControl();
    }

    IEnumerator MeasureResolutions()
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) {
            Debug.Log("ROOM01 SKIP graphical performance: running without graphics");
            yield break;
        }
        foreach(var size in new[] {new Vector2Int(960,540),new Vector2Int(1280,720),new Vector2Int(1152,864)}) {
            Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.6f);
            float started=Time.realtimeSinceStartup;
            var durations = new float[90];
            for(int i=0;i<durations.Length;i++) {
                yield return null;
                durations[i]=Time.unscaledDeltaTime*1000;
            }
            Array.Sort(durations);
            Debug.Log("ROOM01 PERF requested="+size+" actual="+Screen.width+"x"+Screen.height+
                " sample=90 averageFPS="+(90/(Time.realtimeSinceStartup-started)).ToString("0.0")+
                " medianMs="+durations[45].ToString("0.0")+" p95Ms="+durations[85].ToString("0.0"));
            Capture("courtyard-"+size.x+"x"+size.y);
        }
    }

    void Capture(string name)
    {
        var folder=Environment.GetCommandLineArgs().SkipWhile(value=>value!="-room01-output").Skip(1).FirstOrDefault();
        if(!string.IsNullOrEmpty(folder) && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null) {
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
        }
    }

    bool Warp(NavMeshAgent agent, Vector3 point)
    {
        return NavMesh.SamplePosition(point,out var hit,3,NavMesh.AllAreas) && agent.Warp(hit.position);
    }

    IEnumerator Deadline()
    {
        yield return new WaitForSecondsRealtime(155);
        Check(false,"verification timed out in "+SceneManager.GetActiveScene().name);
        Finish();
    }

    void Finish()
    {
        Debug.Log("ROOM01 FINAL "+(failed ? "FAIL" : "PASS"));
        Application.Quit(failed ? 1 : 0);
    }
}
