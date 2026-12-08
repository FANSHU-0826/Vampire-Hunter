using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-500)]
public sealed class DemoPauseMenu : MonoBehaviour
{
    static DemoPauseMenu active;
    static int releasedFrame = -1;
    public static bool IsOpen => active && active.open;
    public static bool BlocksInput => IsOpen || releasedFrame == Time.frameCount;

    DemoMovement movement;
    VampireHunter.Finale.ThroneRoomDirector finale;
    bool open, hasSavedRun;
    CourtyardRegionLink prologueLink;
    float previousScale;
    bool previousAudioPause;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        active = null;
        releasedFrame = -1;
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != CourtyardRegionLink.OrbitPrologueScene && !CourtyardRegionLink.IsOrbitCourtyard(scene.name) &&
            scene.name != "Crypt_04_05")
            return;
        var player = FindObjectOfType<DemoMovement>();
        if (player && player.gameObject.scene == scene && !player.GetComponent<DemoPauseMenu>())
            player.gameObject.AddComponent<DemoPauseMenu>();
    }

    void Awake()
    {
        movement = GetComponent<DemoMovement>();
        finale = GetComponent<VampireHunter.Finale.ThroneRoomDirector>();
    }

    void Update()
    {
        if (open)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter))
                Resume();
        }
        else if (Input.GetKeyDown(KeyCode.Escape)) TryPause();
    }

    internal bool TryPause()
    {
        var crypt = GetComponent<VampireHunter.Crypt.CryptChapter>();
        if (crypt && (crypt.ModalOpen || crypt.PreparationOpen || crypt.SessionBlocked)) return false;
        if (finale && finale.InteractionLocksPlayer) return false;
        if (open || BlocksInput || FieldNotesJournal.BlocksInput || PrologueNarrative.BlocksInput || CourtyardPresentation.BlocksInput ||
            EvidenceInspection.IsOpen || Time.frameCount <= EvidenceInspection.BlockWorldInputThroughFrame ||
            (!finale && !crypt && (!movement || !movement.isActiveAndEnabled)))
            return false;

        if (finale && finale.boss) finale.boss.EndParryFocus();
        prologueLink = GetComponent<CourtyardRegionLink>();
        hasSavedRun = prologueLink && prologueLink.HasSavedRun;
        previousScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        active = this;
        open = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (movement && movement.viewCamera && movement.viewCamera.TryGetComponent(out DemoCamera follow))
            follow.ReleaseMouse(true);
        return true;
    }

    internal void Resume()
    {
        if (!open) return;
        open = false;
        active = null;
        Time.timeScale = previousScale;
        AudioListener.pause = previousAudioPause;
        releasedFrame = Time.frameCount;
    }

    void OnDisable() => Resume();

    void OnGUI()
    {
        if (!open) return;

        Matrix4x4 matrix = GUI.matrix;
        int depth = GUI.depth;
        GUI.depth = -100;
        StoryUi.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.016f, .012f, .01f, .73f));
        float scale = Mathf.Min(1.55f, Mathf.Min(Screen.width / 640f, Screen.height / 420f));
        GUI.matrix = matrix * Matrix4x4.TRS(
            new Vector3((Screen.width - 440f * scale) * .5f, (Screen.height - 320f * scale) * .5f, 0),
            Quaternion.identity, new Vector3(scale, scale, 1));

        StoryUi.Panel(new Rect(0, 0, 440, 320));
        GUI.Label(new Rect(24, 27, 392, 52), Text("Paused", "游戏暂停"), Label(38, true));
        StoryUi.GoldLine(new Rect(174, 83, 92, 8));
        if (Button(new Rect(39, 106, 362, 50), Text("Resume", "继续游戏"), true)) Resume();
        string sound = AudioListener.volume > 0.5f ? Text("Mute audio", "关闭声音") : Text("Enable audio", "开启声音");
        if (Button(new Rect(39, 168, 362, 50), sound, false)) DemoAudioControl.ToggleMute();
        if (hasSavedRun && prologueLink &&
            Button(new Rect(39, 221, 362, 37), Text("Load saved checkpoint", "读取存档检查点"), false) &&
            prologueLink.ContinueSavedRun()) Resume();
        GUI.Label(new Rect(34, 259, 372, 26),
            Text("Esc / Enter  Resume", "Esc / 回车  继续"), Label(17, false));
        GUI.Label(new Rect(24, 285, 392, 25),
            Text("WASD  Move  ·  Mouse  Look  ·  J  Field Notes", "WASD 移动 · 鼠标 转向 · J 日志"), Label(15, false));

        GUI.matrix = matrix;
        GUI.depth = depth;
    }

    static bool Button(Rect rect, string title, bool primary)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Color border = hover ? new Color(.83f, .66f, .36f) : primary ? StoryUi.Gold : new Color(.27f, .21f, .15f);
        StoryUi.Fill(rect, border);
        var fill = new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2);
        StoryUi.Fill(fill, hover ? new Color(.20f, .13f, .066f) : primary ? new Color(.123f, .077f, .038f) : new Color(.045f, .034f, .026f));
        GUI.Label(rect, title, Label(22, false));
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    static string Text(string english, string chinese) => CourtyardText.Get(english, chinese);

    static GUIStyle Label(int size, bool gold)
    {
        GUIStyle style = StoryUi.Text(size, true, gold);
        style.alignment = TextAnchor.MiddleCenter;
        if (CourtyardText.Chinese) style.font = CourtyardText.ChineseFont;
        return style;
    }
}
