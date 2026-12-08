using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class JournalReworkVerification
{
    const string Pending = "Vampire.JournalReworkVerification";
    const string Evidence = "Evidence/journal-rework-20261208";
    static readonly Stack<IEnumerator> Steps = new Stack<IEnumerator>();
    static int passed, failed;
    static double deadline, waitUntil;
    static string report = "";
    static string testSlot;
    static bool started;

    static JournalReworkVerification() => EditorApplication.update += Tick;

    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(Evidence);
        EditorSceneManager.OpenScene("Assets/Demo/Scenes/Prologue_CastleVista.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Pending, false) || !EditorApplication.isPlaying) return;
        if (!started)
        {
            var flow = UnityEngine.Object.FindObjectOfType<DemoPrologueFlow>();
            if (!flow) return;
            started = true;
            passed = failed = 0;
            Steps.Clear();
            Steps.Push(Verify(flow));
            report = $"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceType} / {DateTime.Now:O}\n";
            deadline = EditorApplication.timeSinceStartup + 180;
            waitUntil = 0;
            return;
        }
        try
        {
            if (EditorApplication.timeSinceStartup > deadline)
            {
                Check(false, "Verification timed out");
                Finish();
                return;
            }
            if (Time.realtimeSinceStartup < waitUntil) return;
            while (Steps.Count > 0)
            {
                var top = Steps.Peek();
                if (top.MoveNext())
                {
                    if (top.Current is WaitForSeconds w)
                    {
                        var field = typeof(WaitForSeconds).GetField("m_Seconds",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        float sec = field != null ? (float)field.GetValue(w) : .1f;
                        waitUntil = Time.realtimeSinceStartup + sec;
                    }
                    else if (top.Current is IEnumerator nested)
                    {
                        Steps.Push(nested);
                        continue;
                    }
                    return;
                }
                Steps.Pop();
            }
            Finish();
        }
        catch (Exception ex)
        {
            failed++;
            report += "FAIL Exception: " + ex + "\n";
            Debug.LogException(ex);
            Finish();
        }
    }

    static void Check(bool value, string description)
    {
        if (value) passed++; else failed++;
        string line = (value ? "PASS " : "FAIL ") + description;
        report += line + "\n";
        Debug.Log("JOURNAL_REWORK " + line);
    }

    static void Finish()
    {
        SessionState.EraseBool(Pending);
        started = false;
        Steps.Clear();
        if (!string.IsNullOrEmpty(testSlot))
        {
            string path = Path.Combine(Application.persistentDataPath, testSlot + ".json");
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
        }
        File.WriteAllText(Evidence + "/verification.txt", report + $"RESULT {passed}/{passed + failed}\n");
        EditorApplication.Exit(failed == 0 ? 0 : 1);
    }

    static IEnumerator WaitUntil(Func<bool> predicate, float timeout = 15f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!predicate() && Time.realtimeSinceStartup < end) yield return null;
    }

    static string Selected(FieldNotesJournal journal) =>
        (string)typeof(FieldNotesJournal).GetField("selected", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(journal);

    static void SetSelected(FieldNotesJournal journal, string id) =>
        typeof(FieldNotesJournal).GetField("selected", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(journal, id);

    static IEnumerator Verify(DemoPrologueFlow flow)
    {
        yield return null;
        yield return null;
        testSlot = "journal-rework-qa-" + DateTime.UtcNow.Ticks;
        CourtyardSave.Slot = testSlot;

        yield return WaitUntil(() => !CinematicChapterReveal.IsPlaying);
        var journal = FieldNotesJournal.Ensure();
        var inv = flow.GetComponent<DemoInvestigation>();
        var agent = flow.GetComponent<NavMeshAgent>();
        var link = flow.GetComponent<CourtyardRegionLink>();

        Check(journal.Has("mission") && journal.UnreadCount == 0 && !journal.HasAnyDeductionReady,
            "Fresh prologue journal starts with mission, zero unread, and no deduction ready");

        inv.Record("emblem");
        inv.Record("trail");
        inv.Record("witness");
        Check(journal.UnreadCount == 3 && journal.HasAnyDeductionReady,
            "Collecting 3 prologue clues marks 3 unread entries and readies deduction");

        journal.Open();
        yield return new WaitForSeconds(.36f);
        Check(UnityEngine.GameObject.Find("HunterPropGrimoire") != null,
            "Opening journal spawns 3D grimoire prop during hunter head-bow beat");
        ScreenCapture.CaptureScreenshot(Evidence + "/00a-hunter-bow-head.png");
        yield return new WaitForSeconds(.32f);
        ScreenCapture.CaptureScreenshot(Evidence + "/00b-tome-opening.png");
        yield return new WaitForSeconds(.42f);
        Check(FieldNotesJournal.IsOpen && Selected(journal) == "mission" && Time.timeScale == 0f,
            "Journal plays head-bow intro, swings open to mission deduction, and pauses game");
        ScreenCapture.CaptureScreenshot(Evidence + "/01-journal-prologue.png");
        yield return null;

        Check(!journal.Resolve(false) && journal.WrongAttempt && !journal.Concluded,
            "Prologue wrong deduction retains retry state");
        Check(journal.Resolve(true) && journal.Concluded && journal.Has("forest"),
            "Prologue correct deduction concludes and triggers forest hunt");
        journal.Close();
        yield return new WaitForSeconds(.08f);
        Check(!FieldNotesJournal.IsOpen && FieldNotesJournal.IsClosing,
            "Closing journal plays exit animation before restoring control");
        ScreenCapture.CaptureScreenshot(Evidence + "/01b-tome-closing.png");
        yield return new WaitForSeconds(.32f);
        ScreenCapture.CaptureScreenshot(Evidence + "/01c-hunter-raise-head.png");
        yield return WaitUntil(() => !FieldNotesJournal.IsClosing, 2f);
        yield return null;
        Check(!FieldNotesJournal.IsOpen && !FieldNotesJournal.IsClosing && Time.timeScale == 1f &&
              UnityEngine.GameObject.Find("HunterPropGrimoire") == null,
            $"Closing animation finishes, restores world time, and destroys 3D grimoire prop (open={FieldNotesJournal.IsOpen} closing={FieldNotesJournal.IsClosing} ts={Time.timeScale})");

        flow.enemy.GetComponent<DemoEnemy>().TakeDamage(9999);
        yield return null;
        flow.FinishMentorStory();
        var prepSave = CourtyardSave.Read();
        prepSave.courtyardIntroSeen = true;
        prepSave.Write();
        NavMesh.SamplePosition(link.overlookExit.position, out var gatePt, 2f, NavMesh.AllAreas);
        agent.Warp(gatePt.position);
        Check(link.EnterCourtyard(), "Transition from prologue to Courtyard_LibraryHall succeeds");

        yield return WaitUntil(() => SceneManager.GetActiveScene().name == CourtyardLibraryConnection.FormalScene, 20f);
        yield return null;
        yield return null;

        var chapter = UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
        agent = chapter.GetComponent<NavMeshAgent>();
        NavMesh.SamplePosition(chapter.thrall.transform.position + Vector3.forward * 2f, out var thrallPt, 2.5f, NavMesh.AllAreas);
        agent.Warp(thrallPt.position);
        yield return new WaitForSeconds(.25f);
        chapter.thrall.TakeDamage(9999);
        yield return null;
        chapter.beast.TakeDamage(9999);
        yield return null;
        Check(chapter.State.cleared && chapter.SilverDashUnlocked,
            "Clearing courtyard unlocks Silver Dash and records arsenal skill");

        foreach (var kind in new[] { CourtyardInteraction.Kind.Evidence, CourtyardInteraction.Kind.Tally, CourtyardInteraction.Kind.Inscription })
        {
            var item = UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>().First(x => x.kind == kind);
            NavMesh.SamplePosition(item.transform.position, out var pt, 2.5f, NavMesh.AllAreas);
            agent.Warp(pt.position);
            yield return null;
            Check(chapter.Interact(kind), $"Courtyard {kind} interaction recorded");
            chapter.GetComponent<CourtyardPresentation>().DismissReading();
            yield return null;
        }
        Check(journal.HasAnyDeductionReady && journal.HasUnreadIn("courtyard"),
            "Courtyard 3 clues mark unread courtyard entry and deduction ready");

        journal.Open();
        yield return new WaitForSeconds(1.05f);
        Check(Selected(journal) == "courtyard" && !journal.HasUnreadIn("courtyard"),
            "Opening journal in courtyard auto-selects courtyard schematic and clears unread");
        ScreenCapture.CaptureScreenshot(Evidence + "/02-journal-courtyard.png");
        yield return null;

        Check(!journal.ResolveCourtyard(false) && journal.ResolveCourtyard(true) && chapter.LibraryOpen,
            "Courtyard deduction via reworked journal unlocks Library doors");

        SetSelected(journal, "arsenal");
        yield return new WaitForSeconds(.12f);
        ScreenCapture.CaptureScreenshot(Evidence + "/02b-tome-page-flip.png");
        yield return new WaitForSeconds(.26f);
        Check(!journal.HasUnreadIn("arsenal"), "Selecting Arsenal clears skill unread indicators");
        ScreenCapture.CaptureScreenshot(Evidence + "/03-journal-arsenal.png");
        yield return null;
        journal.Close();
        yield return new WaitForSeconds(.72f);

        var door = UnityEngine.Object.FindObjectsOfType<CourtyardInteraction>().First(x => x.kind == CourtyardInteraction.Kind.LibraryDoor);
        NavMesh.SamplePosition(door.transform.position, out var doorPt, 2.5f, NavMesh.AllAreas);
        agent.Warp(doorPt.position);
        yield return null;
        Check(chapter.Interact(CourtyardInteraction.Kind.LibraryDoor), "Library double doors open");
        yield return new WaitForSeconds(.35f);

        var arrival = chapter.GetComponent<CourtyardLibraryArrival>();
        var puzzle = LibraryHallPuzzle.Instance;
        Vector3 r1Front = chapter.libraryConnection.continuousHall.TransformPoint(new Vector3(10.6f, 0f, 5.55f));
        NavMesh.SamplePosition(r1Front, out var r1Nav, 3f, NavMesh.AllAreas);
        agent.Warp(r1Nav.position);
        yield return null;
        yield return WaitUntil(() => !CinematicChapterReveal.IsPlaying, 12f);

        Check(arrival.Inspect(CourtyardLibraryArrival.Station.Map), "Inspect Library Map");
        arrival.ClosePage();
        Check(arrival.Inspect(CourtyardLibraryArrival.Station.Diary), "Inspect Elias's Diary");
        arrival.ClosePage();
        Check(!arrival.Inspect(CourtyardLibraryArrival.Station.Seal) && journal.Has("room02.seal"),
            "Inspecting East Blood Seal records room02.seal in journal while keeping seal locked");
        arrival.ClosePage();
        Check(arrival.TryRotateNearby(), "Rotate R1 open for live Library schematic check");
        yield return new WaitForSeconds(puzzle.r1.duration + .2f);

        Check(journal.HasAnyDeductionReady && journal.HasUnreadIn("library"),
            "Library map + diary + seal mark unread library entry and enable archive synthesis");

        journal.Open();
        yield return new WaitForSeconds(1.05f);
        Check(Selected(journal) == "library" && !journal.HasUnreadIn("library"),
            "Opening journal inside Library Hall auto-selects library live schematic and clears unread");
        ScreenCapture.CaptureScreenshot(Evidence + "/04-journal-library-deduce.png");
        yield return null;

        Check(!journal.ResolveLibrary(false) && journal.LibraryWrongAttempt && !journal.LibraryConcluded,
            "Library wrong synthesis retains retry feedback");
        Check(journal.ResolveLibrary(true) && journal.LibraryConcluded && journal.Has("room02.conclusion"),
            "Library synthesis concludes and records room02.conclusion");
        ScreenCapture.CaptureScreenshot(Evidence + "/05-journal-library-concluded.png");
        yield return null;

        journal.Close();
        yield return WaitUntil(() => !FieldNotesJournal.IsClosing && !FieldNotesJournal.BlocksInput, 2f);
        Check(!FieldNotesJournal.IsOpen && !FieldNotesJournal.IsClosing && Time.timeScale == 1f && !FieldNotesJournal.BlocksInput,
            "Journal closes cleanly after exit animation and restores gameplay input");
    }
}
