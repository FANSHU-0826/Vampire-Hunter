using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class ChapterEntranceVerification
{
    const string Pending = "Vampire.ChapterEntranceVerification";
    const string Evidence = "Evidence/chapter-entrance-20261207";
    static string report, savePath;
    static int passed, failed, stage;
    static double deadline;
    static int reducedMotion;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Demo/Scenes/Prologue_CastleVista.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Arm()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        Directory.CreateDirectory(Evidence);
        report = $"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceType} / {DateTimeOffset.Now:O}\n";
        deadline = EditorApplication.timeSinceStartup + 115;
        reducedMotion = PlayerPrefs.GetInt("Room01.ReduceMotion", -1);
        PlayerPrefs.SetInt("Room01.ReduceMotion", 0);
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > deadline)
        {
            Check(false, "Timed out at stage " + stage);
            Finish();
        }
        if (!EditorApplication.isPlaying) return;
        if (stage == 0 && UnityEngine.Object.FindObjectOfType<DemoPrologueFlow>() is DemoPrologueFlow prologue)
        {
            stage = 1;
            prologue.StartCoroutine(Prologue(prologue));
        }
        else if (stage == 2 && UnityEngine.Object.FindObjectOfType<CourtyardChapter>() is CourtyardChapter courtyard &&
            courtyard.State != null)
        {
            stage = 3;
            courtyard.StartCoroutine(Courtyard(courtyard));
        }
    }

    static IEnumerator Prologue(DemoPrologueFlow prologue)
    {
        var reveal = prologue.GetComponent<CinematicChapterReveal>();
        Vector3 start = prologue.transform.position;
        yield return WalkAndStop(reveal, prologue.transform, start, "prologue");
        yield return new WaitUntil(() => !CinematicChapterReveal.IsPlaying);
        Check(FieldNotesJournal.Ensure().Has("prologue-reveal"), "Prologue reveal still records completion");
        var link = prologue.GetComponent<CourtyardRegionLink>();
        var agent = prologue.GetComponent<NavMeshAgent>();
        prologue.BeginHunt();
        prologue.EnemyDefeated();
        prologue.FinishMentorStory();
        Check(NavMesh.SamplePosition(link.overlookExit.position, out var point, 2f, agent.areaMask) && agent.Warp(point.position),
            "Test reaches the physical prologue gate");
        // A disposable slot that cannot replace the user's Continue entry.
        CourtyardSave.Slot = "chapter-entrance-verification-" + Guid.NewGuid().ToString("N");
        savePath = CourtyardSave.PathName;
        stage = 2;
        Check(link.EnterCourtyard(), "Real gate interaction initiates the courtyard transition");
    }

    static IEnumerator Courtyard(CourtyardChapter chapter)
    {
        var reveal = CinematicChapterReveal.Active;
        Vector3 start = chapter.transform.position;
        Check(reveal && chapter.GetComponent<PrologueHud>(), "Courtyard starts the shared reveal and uses the prologue HUD");
        if (!reveal) { Finish(); yield break; }
        yield return WalkAndStop(reveal, chapter.transform, start, "courtyard");
        var camera = Camera.main;
        var follow = camera.GetComponent<DemoCamera>();
        var thrall = chapter.thrall.GetComponentInChildren<VampireCombatTest.CombatFighter>();
        var beast = chapter.beast.GetComponentInChildren<VampireCombatTest.CombatFighter>();
        float hp = chapter.PlayerHealth.Health, thrallHp = thrall.health, beastHp = beast.health;
        Vector3 held = chapter.transform.position;
        yield return new WaitUntil(() => reveal.Elapsed >= 6.4f);
        Check(reveal.TitleAlpha == 0 && !follow.enabled && CinematicChapterReveal.BlocksInput,
            "Courtyard montage starts after the shared title fades and holds the camera");
        FieldNotesJournal.Ensure().Open();
        Check(!FieldNotesJournal.IsOpen, "Field Notes stay closed during the montage");
        ScreenCapture.CaptureScreenshot(Evidence + "/03-courtyard-rise.png");
        yield return new WaitUntil(() => reveal.Elapsed >= 8.7f);
        Check(thrall.motion.Key == "zombie scratch idle", "The actual courtyard thrall animates in the insert");
        ScreenCapture.CaptureScreenshot(Evidence + "/04-blood-thrall.png");
        yield return new WaitUntil(() => reveal.Elapsed >= 10.55f);
        Check(beast.motion.Key == "Roar_Action", "The actual courtyard beast plays its roar");
        Check(!chapter.CombatActive && thrall.health == thrallHp && beast.health == beastHp &&
            chapter.PlayerHealth.Health == hp && Vector3.Distance(held, chapter.transform.position) < .05f,
            "The montage holds the player in place and changes neither encounter state nor health");
        ScreenCapture.CaptureScreenshot(Evidence + "/05-blood-beast.png");
        yield return new WaitUntil(() => !CinematicChapterReveal.BlocksInput);
        Check(chapter.State.courtyardIntroSeen && follow.enabled && chapter.GetComponent<NavMeshAgent>().isOnNavMesh,
            "The montage returns the orbit camera and records the intro");
        FieldNotesJournal.Ensure().Open();
        Check(FieldNotesJournal.IsOpen, "The shared Field Notes open after control returns");
        FieldNotesJournal.Ensure().Close();
        yield return new WaitForSecondsRealtime(.2f);
        ScreenCapture.CaptureScreenshot(Evidence + "/06-courtyard-hud.png");
        yield return new WaitForSecondsRealtime(.2f);

        var presentation = chapter.GetComponent<CourtyardPresentation>();
        presentation.ReadEvidence();
        Check(CourtyardPresentation.BlocksInput && Time.timeScale == 0, "Courtyard evidence uses a modal reading panel");
        ScreenCapture.CaptureScreenshot(Evidence + "/07-courtyard-evidence.png");
        yield return new WaitForSecondsRealtime(.3f);
        presentation.DismissReading();
        Check(Time.timeScale == 1f, "Dismissed evidence restores time");

        var state = chapter.State;
        state.cleared = state.evidence = state.tally = state.inscription = state.courtyardConclusion = true;
        var agent = chapter.GetComponent<NavMeshAgent>();
        var door = Array.Find(UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>(),
            interaction => interaction.kind == CourtyardInteraction.Kind.LibraryDoor);
        Check(door && NavMesh.SamplePosition(door.transform.position, out var doorPoint, 2f, agent.areaMask) && agent.Warp(doorPoint.position),
            "Test reaches the courtyard side of the library door");
        Check(chapter.Interact(CourtyardInteraction.Kind.LibraryDoor) && state.libraryEntranceOpened,
            "The normal courtyard door action opens the library");
        var hall = chapter.libraryConnection.continuousHall;
        yield return null;
        bool navigable = NavMesh.SamplePosition(hall.TransformPoint(new Vector3(21f, 0f, 1.4f)),
            out var threshold, .6f, agent.areaMask) && agent.Warp(threshold.position);
        Check(navigable, "Library threshold is on the live NavMesh");
        if (!navigable) { Finish(); yield break; }
        yield return new WaitUntil(() => CinematicChapterReveal.IsPlaying);
        var libraryReveal = CinematicChapterReveal.Active;
        yield return WalkAndStop(libraryReveal, chapter.transform, threshold.position, "library");
        yield return new WaitUntil(() => !CinematicChapterReveal.BlocksInput);
        Check(state.libraryIntroSeen && follow.enabled && chapter.libraryConnection.ContainsHallPosition(chapter.transform.position),
            "Library handoff remains inside the hall, restores the camera and records first entry");
        yield return new WaitForSecondsRealtime(.25f);
        Finish();
    }

    static IEnumerator WalkAndStop(CinematicChapterReveal reveal, Transform player, Vector3 start, string chapter)
    {
        yield return new WaitUntil(() => reveal.CameraOverridden && reveal.Elapsed >= .85f);
        var combat = player.GetComponent<VampireCombatTest.FormalCombat>();
        Check(combat && combat.Hunter.motion.Key == "Walk",
            $"{chapter} uses the walk animation under the title at {reveal.Elapsed:F2} s (clip: {combat.Hunter.motion.Key})");
        ScreenCapture.CaptureScreenshot(Evidence + "/walk-" + chapter + ".png");
        yield return new WaitUntil(() => reveal.Elapsed >= 2.35f);
        Vector3 stop = player.position;
        float walked = Vector3.Distance(start, stop);
        Check(walked > .8f && walked < 3.1f && combat.Hunter.motion.Key == "Idle", $"{chapter} walks {walked:F2} m and settles to idle");
        Check(reveal.TitleAlpha > .98f, chapter + " uses the shared title hold");
        ScreenCapture.CaptureScreenshot(Evidence + "/title-" + chapter + ".png");
        yield return new WaitUntil(() => reveal.Elapsed >= 3.2f);
        Check(Vector3.Distance(stop, player.position) < .04f, chapter + " stays still until control returns");
    }

    static void Check(bool value, string description)
    {
        if (value) passed++; else failed++;
        string line = (value ? "PASS " : "FAIL ") + description;
        report += line + "\n";
        Debug.Log("CHAPTER_ENTRANCE " + line);
    }

    static void Finish()
    {
        SessionState.EraseBool(Pending);
        EditorApplication.update -= Tick;
        if (reducedMotion < 0) PlayerPrefs.DeleteKey("Room01.ReduceMotion");
        else PlayerPrefs.SetInt("Room01.ReduceMotion", reducedMotion);
        if (savePath != null)
        {
            if (UnityEngine.Object.FindObjectOfType<CourtyardChapter>() is CourtyardChapter chapter && chapter.State != null)
                chapter.State.prologueComplete = false;
            File.Delete(savePath);
            File.Delete(savePath + ".bak");
        }
        File.WriteAllText(Evidence + "/verification.txt", report + $"RESULT {passed}/{passed + failed}\n");
        EditorApplication.Exit(failed == 0 ? 0 : 1);
    }
}
