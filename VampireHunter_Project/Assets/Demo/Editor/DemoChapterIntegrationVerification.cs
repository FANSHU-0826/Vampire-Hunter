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
using VampireHunter.Crypt;
using VampireHunter.Finale;

[InitializeOnLoad]
static class DemoChapterIntegrationVerification
{
    const string Pending = "DemoChapterIntegrationVerification";
    const string Evidence = "Evidence/chapter-integration-20261208";
    static bool started;

    static DemoChapterIntegrationVerification()
    {
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(Pending, false) || started) return;
            if (!UnityEngine.Object.FindObjectOfType<DemoPrologueFlow>()) return;
            started = true;
            var runner = new GameObject("Chapter integration verification");
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<DemoChapterIntegrationRunner>();
        };
    }

    public static void Run()
    {
        Directory.CreateDirectory(Evidence);
        SessionState.SetBool(Pending, true);
        EditorSceneManager.OpenScene(Room01PlayEntry.OrbitPrologue);
        EditorApplication.EnterPlaymode();
    }

    internal static void Finish(IEnumerable<string> report, int failures)
    {
        File.WriteAllLines(Evidence + "/play-mode.txt", report);
        SessionState.EraseBool(Pending);
        EditorApplication.Exit(failures == 0 ? 0 : 1);
    }
}

sealed class DemoChapterIntegrationRunner : MonoBehaviour
{
    const string Evidence = "Evidence/chapter-integration-20261208";
    readonly List<string> report = new List<string>();
    readonly HashSet<string> scratchSlots = new HashSet<string>();
    readonly List<string> runtimeErrors = new List<string>();
    int passes, failures;
    float deadline;

    IEnumerator Start()
    {
        report.Add($"Unity {Application.unityVersion} / {SystemInfo.graphicsDeviceType} / {DateTime.Now:O}");
        Application.logMessageReceived += RecordError;
        deadline = Time.realtimeSinceStartup + 230;
        var steps = new Stack<IEnumerator>();
        steps.Push(Verify());
        while (steps.Count > 0 && Time.realtimeSinceStartup < deadline)
        {
            IEnumerator step = steps.Peek();
            object next;
            try
            {
                if (!step.MoveNext()) { steps.Pop(); continue; }
                next = step.Current;
            }
            catch (Exception ex)
            {
                Check(false, ex.ToString());
                break;
            }
            if (next is IEnumerator nested) steps.Push(nested);
            else yield return next;
        }
        if (Time.realtimeSinceStartup >= deadline) Check(false, "Verification met the time limit.");
        foreach (string err in runtimeErrors) report.Add("UNITY ERROR " + err);
        Check(runtimeErrors.Count == 0, "Scenes produce no Unity errors or exceptions during verification");
        foreach (string slot in scratchSlots)
        {
            if (!slot.StartsWith("courtyard-run-", StringComparison.Ordinal)) continue;
            foreach (string tail in new[] { ".json", ".json.bak" })
            {
                var file = Path.Combine(Application.persistentDataPath, slot + tail);
                if (File.Exists(file)) File.Delete(file);
            }
            var dir = Path.Combine(Application.persistentDataPath, "DemoChapterRuns", slot);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
        report.Add($"RESULT {passes}/{passes + failures}");
        DemoChapterIntegrationVerification.Finish(report, failures);
    }

    void RecordError(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            runtimeErrors.Add(message + "\n" + stack);
    }

    IEnumerator Verify()
    {
        string latest = PlayerPrefs.GetString("Demo.LatestCourtyardRun");
        foreach (int chapter in new[] { 0, 1, 2, 4, 5, 6, 8 })
            Check(DemoChapterRun.CanTravel(chapter), $"{chapter:00} is registered in the build scenes");

        var menu = new GameObject("Verification launcher").AddComponent<DemoChapterLauncher>();
        Invoke(menu, "Open");
        Check(DemoChapterLauncher.IsOpen && Time.timeScale == 0f, "Opening launcher pauses gameplay");
        yield return null;
        Check((bool)Invoke(menu, "Choose", 1), "Launcher selects Room 01");
        scratchSlots.Add(CourtyardSave.Slot);
        yield return SceneReady<CourtyardChapter>(CourtyardLibraryConnection.FormalScene);
        var cour = FindObjectOfType<CourtyardChapter>();
        Check(cour && !cour.State.cleared, "Chapter 01 starts before the courtyard encounter");

        yield return Launch(2);
        var library = FindObjectOfType<CourtyardLibraryArrival>();
        var hall = FindObjectOfType<CourtyardChapter>();
        Check(library && library.UsesFormalHallControls && hall.State.hiddenCommittedC == 10,
            "02 shortcut spawns inside the hall without completing the library puzzle");
        if (!library || !hall) yield break;
        Check(!library.Inspect(CourtyardLibraryArrival.Station.Crypt), "Locked library exit rejects departure");
        hall.State.libraryMap = hall.State.libraryDiary = hall.State.libraryUnlocked = true;
        hall.Save();
        var puzzle = FindObjectOfType<LibraryHallPuzzle>();
        if (puzzle) puzzle.Unlock();
        library.ClosePage();
        Check(library.Inspect(CourtyardLibraryArrival.Station.Crypt), "Unlocked library exit loads the Crypt");
        yield return SceneReady<CryptChapter>(DemoChapterRun.CryptScene);
        var crypt = FindObjectOfType<CryptChapter>();
        Check(crypt && !crypt.progress.infected && crypt.progress.committedC == 10, "04 receives the Human hidden corruption without infecting early");
        if (!crypt) yield break;
        Check(crypt.GetComponent<NavMeshAgent>().isOnNavMesh, "04 has a live navigation surface");
        yield return Capture("04-crypt");

        yield return Launch(4);
        crypt = FindObjectOfType<CryptChapter>();
        Check(crypt && !crypt.progress.infected && crypt.progress.resumeRoom == 4, "04 shortcut starts before infection");
        yield return Launch(5);
        crypt = FindObjectOfType<CryptChapter>();
        Check(crypt && crypt.progress.infected && crypt.progress.echoAttuned && crypt.progress.burstEquipped && crypt.progress.resumeRoom == 5,
            "05 shortcut starts in the Blood Burst preparation area");
        if (!crypt) yield break;
        var presentation = Camera.main.GetComponent<DemoPresentation>();
        if (presentation && presentation.IsPlaying) presentation.Skip();
        yield return new WaitForSecondsRealtime(.15f);
        yield return Capture("05-ritual-hall");
        crypt.Interact("exit");
        Check(SceneManager.GetActiveScene().name == DemoChapterRun.CryptScene && !DemoGameplayGate.Traveling,
            "05 exit remains gated before guardian, fragment and testimony");
        crypt.progress.cleared = crypt.progress.fragment = crypt.progress.survivorHeard = true;
        crypt.progress.phase = "Cleared";
        crypt.progress.committedC = 42;
        crypt.progress.bp = 16;
        crypt.progress.potions = 1;
        crypt.GetComponent<DemoHealth>().RestoreChapterHealth(73);
        Check(crypt.CanBeginAction, $"05 is interactive before testing transfer ({crypt.Action}, {DemoPresentation.Active}, {crypt.SessionBlocked})");
        crypt.Interact("exit");
        yield return SceneReady<Room06Chapter>(DemoChapterRun.ChapelScene);
        var chapel = FindObjectOfType<Room06Chapter>();
        Check(chapel && chapel.Story.State.committedC == 42 && chapel.Story.State.bp == 16 &&
            chapel.Story.State.hp == 73 && chapel.Story.State.potions == 1 && CourtyardSave.Read().ritualFragment,
            "05 exit passes HP, BP, committed corruption, potions and fragment to Room 06");
        if (!chapel) yield break;
        Check(NavMesh.SamplePosition(chapel.Hunter.position, out _, 2f, NavMesh.AllAreas),
            "Room 06 runtime navigation reaches the hunter spawn");
        yield return Capture("06-chapel");

        yield return Launch(6);
        chapel = FindObjectOfType<Room06Chapter>();
        Check(chapel && chapel.Story.State.committedC == 30 && !chapel.Story.State.mistUnlocked,
            "06 shortcut starts with infected stats before the Blood Mist lesson");
        if (!chapel) yield break;
        chapel.Story.Close();
        chapel.Story.Interact("throne");
        Check(!DemoGameplayGate.Traveling, "06 north exit requires its seal and guardian");
        var state = chapel.Story.State;
        state.mistUnlocked = state.bloodB = state.sealBroken = true;
        state.clearedEncounters = Room06StoryState.AllEncounters;
        state.committedC = 36;
        state.hp = 68;
        state.bp = 14;
        chapel.Story.Interact("throne");
        chapel.Story.Choose(0);
        yield return SceneReady<ThroneRoomDirector>(DemoChapterRun.FinaleScene);
        var finale = FindObjectOfType<ThroneRoomDirector>();
        Check(finale && finale.startingCorruption == 36 && finale.player.health == 68 && finale.player.blood == 14 &&
            finale.fragmentsCollected == 1, "06 exit passes live state and one legitimate fragment to the finale");
        if (!finale) yield break;
        yield return Capture("08-throne-room");
        Invoke(finale, "EndOpeningDialogue");
        Invoke(finale, "TryReturnToChapel");
        yield return SceneReady<Room06Chapter>(DemoChapterRun.ChapelScene);
        chapel = FindObjectOfType<Room06Chapter>();
        Check(chapel && chapel.Story.State.sealBroken && chapel.Story.State.committedC == 36 &&
            chapel.Hunter.position.z > 35f, "08 return preserves chapel progress and arrives at its north exit");

        yield return Launch(8);
        finale = FindObjectOfType<ThroneRoomDirector>();
        Check(finale && finale.startingCorruption == 22 && finale.fragmentsCollected == 1 &&
            !finale.FinalArenaLocked, "08 shortcut starts in preparation with an isolated run");
        Check(PlayerPrefs.GetString("Demo.LatestCourtyardRun") == latest, "Test launches do not overwrite the formal Continue slot");
        if (!finale) yield break;
        Invoke(finale, "EndOpeningDialogue");
        var body = finale.player.GetComponent<CharacterController>();
        body.enabled = false;
        finale.player.transform.position = finale.preparationAltar.position + Vector3.back * 1.5f;
        body.enabled = true;
        finale.TryBeginFinale(finale.player);
        float until = Time.realtimeSinceStartup + 6;
        while (Camera.main.GetComponent<ThroneRoomCamera>().IsTransitioning && Time.realtimeSinceStartup < until)
            yield return null;
        yield return null;
        finale.TryBeginFinale(finale.player);
        Check(finale.FinalArenaLocked, "08 preparation confirmation saves the arena lock");
        SceneManager.LoadSceneAsync(DemoChapterRun.FinaleScene);
        yield return null;
        yield return SceneReady<ThroneRoomDirector>(DemoChapterRun.FinaleScene);
        finale = FindObjectOfType<ThroneRoomDirector>();
        Check(finale && finale.FinalArenaLocked && !finale.StanceChosen,
            "Reload after sealing the arena resumes the unfinished stance dialogue");
    }

    IEnumerator Launch(int chapter)
    {
        Check(DemoChapterRun.StartTest(chapter), $"Launch chapter {chapter:00}");
        scratchSlots.Add(CourtyardSave.Slot);
        var target = DemoChapterRun.SceneFor(chapter);
        float until = Time.realtimeSinceStartup + 23;
        while ((DemoGameplayGate.Traveling || SceneManager.GetActiveScene().name != target) && Time.realtimeSinceStartup < until)
            yield return null;
        for (int i = 0; i < 4; i++) yield return null;
        Check(SceneManager.GetActiveScene().name == target, $"Scene loaded for {chapter:00}");
    }

    IEnumerator SceneReady<T>(string scene) where T : Component
    {
        float until = Time.realtimeSinceStartup + 28;
        while ((DemoGameplayGate.Traveling || SceneManager.GetActiveScene().name != scene || !FindObjectOfType<T>()) &&
               Time.realtimeSinceStartup < until) yield return null;
        for (int i = 0; i < 4; i++) yield return null;
        Check(SceneManager.GetActiveScene().name == scene && FindObjectOfType<T>(), $"Scene ready: {scene}");
        if (scene == DemoChapterRun.ChapelScene || scene == DemoChapterRun.CryptScene || scene == DemoChapterRun.FinaleScene)
        {
            int missing = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<Transform>(true))
                .Sum(x => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(x.gameObject));
            Check(missing == 0, $"{scene}: serialized components have scripts ({missing} missing)");
        }
    }

    IEnumerator Capture(string name)
    {
        int end = Time.frameCount + 4;
        while (Time.frameCount < end) yield return null;
        Camera camera = Camera.main;
        if (!camera) yield break;
        var saved = camera.targetTexture;
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(960, 600, 24);
        var pixels = new Texture2D(960, 600, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(Evidence + "/" + name + ".png", pixels.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = saved;
            RenderTexture.ReleaseTemporary(target);
            Destroy(pixels);
        }
    }

    static object Invoke(object target, string method, params object[] args)
    {
        return target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, args);
    }

    void Check(bool value, string description)
    {
        if (value) passes++; else failures++;
        string line = (value ? "PASS " : "FAIL ") + description;
        report.Add(line);
        Debug.Log("CHAPTER INTEGRATION " + line);
    }
}
