using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public sealed class DemoChapterLauncher : MonoBehaviour
{
    public const string SceneName = "DemoChapterMenu";
    public const string ScenePath = "Assets/Demo/Scenes/" + SceneName + ".unity";
    public static bool IsOpen { get; private set; }
    static bool shown;
    bool open, firstRepaint;
    bool hasSavedRun;
    string unavailable;
    GUIStyle heading, label, caption;

    static readonly int[] Chapters = { 1, 2, 4, 5, 6, 8 };
    static readonly string[] English = { "Courtyard", "Library Hall", "Crypt Entrance", "Blood Ritual Hall", "Ruined Chapel", "Throne Room" };
    static readonly string[] Chinese = { "庭院", "藏书大厅", "墓穴入口", "血祭大厅", "破败礼拜堂", "王座厅" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        shown = false;
        IsOpen = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        bool boot = scene.name == SceneName;
        if (shown || Application.isBatchMode ||
            (!boot && scene.name != CourtyardRegionLink.OrbitPrologueScene)) return;
        shown = true;
        if (boot)
        {
            var camera = new GameObject("Menu camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.012f, .009f, .008f);
            camera.cullingMask = 0;
        }
        var launcher = new GameObject("Demo chapter launcher").AddComponent<DemoChapterLauncher>();
        launcher.Open();
        DemoChapterStartupProbe.AttachIfRequested(launcher);
    }

    internal void Open()
    {
        open = IsOpen = true;
        if (gameObject.scene.name != SceneName)
        {
            Time.timeScale = 0;
            AudioListener.pause = true;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        hasSavedRun = CourtyardSave.TryReadLatestRun(out _, out _);
    }

    void Close()
    {
        if (!open) return;
        IsOpen = open = false;
        Time.timeScale = 1;
        AudioListener.pause = false;
        DemoGameplayGate.DrainInput();
    }

    void OnDestroy() => Close();

    internal bool Choose(int chapter)
    {
        if (chapter == 0 && gameObject.scene.name != SceneName)
        {
            Close();
            return true;
        }
        bool started;
        if (chapter == 0) started = DemoChapterRun.StartPrologue();
        else if (chapter < 0) started = DemoChapterRun.Continue();
        else started = DemoChapterRun.StartTest(chapter);
        if (started) Close();
        else unavailable = T("This chapter could not be opened.", "无法打开这一章节。");
        return started;
    }

    void Update()
    {
        if (!open) return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Choose(0); return; }
        foreach (int chapter in Chapters)
        {
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + chapter)) ||
                Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0 + chapter)))
            {
                Choose(chapter);
                return;
            }
        }
    }

    void OnGUI()
    {
        if (!open) return;
        heading ??= MakeLabel(45, true);
        label ??= MakeLabel(23, false);
        caption ??= MakeLabel(17, false);

        var matrix = GUI.matrix;
        int depth = GUI.depth;
        GUI.depth = -1000;
        StoryUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.012f, .009f, .008f, .94f));
        float scale = Mathf.Min(1.45f, Screen.width / 830f, Screen.height / 565f);
        GUI.matrix = matrix * Matrix4x4.TRS(new Vector3((Screen.width - 780 * scale) * .5f,
            (Screen.height - 518 * scale) * .5f, 0), Quaternion.identity, Vector3.one * scale);
        StoryUi.Panel(new Rect(0, 0, 780, 518));
        GUI.Label(new Rect(44, 24, 692, 66), T("VAMPIRE HUNTER", "吸血鬼猎人"), heading);
        StoryUi.GoldLine(new Rect(313, 94, 154, 7));

        if (DrawButton(new Rect(44, 120, 338, 52), T("New playthrough · Prologue", "开始新游戏 · 序章"), true)) Choose(0);
        if (hasSavedRun && DrawButton(new Rect(398, 120, 338, 52), T("Continue playthrough", "继续正式进度"), false)) Choose(-1);
        GUI.Label(new Rect(44, 187, 692, 35), T("CHAPTER TESTS", "章节试玩"), label);

        for (int i = 0; i < Chapters.Length; i++)
        {
            var rect = new Rect(44 + 354 * (i % 2), 231 + 66 * (i / 2), 338, 52);
            if (DrawButton(rect, Chapters[i].ToString("00") + "  " + T(English[i], Chinese[i]), false))
                Choose(Chapters[i]);
        }
        GUI.Label(new Rect(44, 440, 692, 43), unavailable ??
            T("Chapter tests use separate saves.  •  Press Enter to start the prologue.", "章节试玩使用独立存档。按回车从序章开始。"), caption);

        GUI.matrix = matrix;
        GUI.depth = depth;
        if (!firstRepaint && Event.current.type == EventType.Repaint)
        {
            firstRepaint = true;
            Debug.Log("DEMO LAUNCHER READY");
        }
    }

    bool DrawButton(Rect rect, string title, bool primary)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        StoryUi.Fill(rect, hover || primary ? StoryUi.Gold : new Color(.28f, .22f, .16f));
        StoryUi.Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
            hover ? new Color(.26f, .15f, .07f) : primary ? new Color(.14f, .087f, .045f) : new Color(.064f, .045f, .033f));
        GUI.Label(rect, title, label);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    static GUIStyle MakeLabel(int size, bool gold)
    {
        var style = StoryUi.Text(size, true, gold);
        style.alignment = TextAnchor.MiddleCenter;
        if (CourtyardText.Chinese) style.font = CourtyardText.ChineseFont;
        return style;
    }

    static string T(string english, string chinese) => CourtyardText.Get(english, chinese);
}
