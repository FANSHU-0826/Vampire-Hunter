using System.Collections;
using UnityEngine;

public static class CourtyardText
{
    static Font chineseFont;
    public static Font ChineseFont => chineseFont ? chineseFont : (chineseFont =
        Font.CreateDynamicFontFromOSFont(new[] {"PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC"}, 28));
    static bool chinese = true;
    public static bool Chinese => chinese;
    public static void ToggleLanguage() => chinese = !chinese;
    public static string Get(string english, string chinese) => Chinese ? chinese : english;
    public static string Silver => Get("Three clean gouges in the limestone, spaced a hand's breadth apart. Only an Order silver blade bites stone like that without rolling its edge. Elias fought something inside this chapel.",
        "石灰岩上三道利落的刻痕，间距正好一掌宽。只有教团的银刃能咬进石面而不卷刃。埃利亚斯曾在这座礼拜堂里交过手。");
    public static string Runes => Get("Right beside the silver cuts, someone scored crooked sigils into the mortar and filled them with blood. Not dry enough to be old. Not hunter's work.",
        "紧挨着银痕的地方，有人在灰浆里刻出扭曲的纹路，还往槽里灌了血。血色未彻底发黑，绝不是旧年留下的——也不是猎人的手笔。");
    public static string Warning => Get("\"If you reach this place, do not trust everything you see.\" — Elias Voss",
        "“如果你走到了这里，别轻信眼前所见。”——埃利亚斯·沃斯");
    public static string Tally => Get("Three villagers stacked beside an empty handcart, still wearing their wool coats. A carved oak watch-token hangs from one cold wrist; twine-tied bone tags dangle from every belt.\n\nThe slate beside them reads: \"Three bodies. Tags kept. Ledger carried back to the Library.\"",
        "三名村民叠在空手推车旁，身上还穿着粗呢衣。一只僵冷的手腕上挂着村里的橡木巡夜牌；每人的腰带上都用麻绳拴着编号牌。\n\n石台上的登记板写着：“三具遗体。身份牌留存。总簿已送回图书馆。”");
    public static string TrailMark => Get("Beneath the lettering, a single blade-notch points east across the ravine toward the bridge.",
        "字迹下方另有一道短刃刻记，斜指东面跨过峡谷的石桥。");
    public static string EarlierConclusion => Get("Elias left his warning facing the inner keep. The trail leads into the library.",
        "埃利亚斯的警告面向内城。线索通往图书馆。");
    public static string Conclusion => Get("The dead were logged and the register carried into the Library. Elias's notch points across the same bridge. Whatever he is hiding from—or guarding—it waits inside.",
        "死者已被编录，总簿送进了图书馆；埃利亚斯的刻记也指着同一座桥。无论他在躲什么、又或者在守什么，答案都在里面。");
}


[DefaultExecutionOrder(-20)]
public sealed class CourtyardPresentation : MonoBehaviour
{
    enum Panel { None, Evidence, Runes, Tally, Warning, Complete }
    static CourtyardPresentation active;
    static int releasedFrame = -1;
    public static bool BlocksInput => DemoPauseMenu.BlocksInput || CinematicChapterReveal.BlocksInput ||
        (active && active.panel != Panel.None) || Time.frameCount <= releasedFrame;

    CourtyardChapter chapter;
    DemoMovement movement;
    CourtyardEffects effects;
    Panel panel;
    bool wrong, paused, taughtHoly;
    float savedTime, noticeUntil;
    string notice;

    static string T(string english, string chinese) => CourtyardText.Get(english, chinese);
    bool InHall => chapter.libraryConnection && chapter.libraryConnection.ContainsHallPosition(transform.position);
    internal bool ShowsHud => panel == Panel.None && !InHall;

    public void Initialize(CourtyardChapter owner)
    {
        active = this;
        chapter = owner;
        movement = GetComponent<DemoMovement>();
        effects = gameObject.AddComponent<CourtyardEffects>();
        effects.Initialize(owner);
        if (!owner.StoryOnly && !movement.UsesChapterCombat) gameObject.AddComponent<CourtyardGuard>().Initialize(owner,effects);
        gameObject.AddComponent<PrologueHud>().UseCourtyardCopy(this);
        if (!chapter.State.courtyardIntroSeen)
        {
            bool playMontage = owner.libraryConnection && owner.libraryConnection.IsFormal &&
                !chapter.State.cleared && PlayerPrefs.GetInt("Room01.ReduceMotion") == 0;
            CinematicChapterReveal.Begin(gameObject, "THE ABANDONED COURTYARD", "CHAPTER I", CompleteIntro,
                playMontage ? chapter : null);
        }
    }

    void CompleteIntro()
    {
        chapter.State.courtyardIntroSeen = true;
        chapter.Save();
    }

    internal string ObjectiveText
    {
        get
        {
            var state = chapter.State;
            if (!state.cleared) return T("Clear the courtyard", "清理庭院");
            if (!state.evidence) return T("Examine the marks inside the chapel", "查看礼拜堂内的痕迹");
            if (chapter.LibraryOpen) return T("Cross the east bridge into the library", "过东桥进入图书馆");
            if (chapter.UsesThreeClues && !state.tally) return T("Check the bodies under the west arcade", "查看西侧回廊下的遗体");
            if (!state.inscription) return T("Read the warning atop the mausoleum", "阅读陵墓顶层的警告");
            return T("Review the clues in Field Notes [J]", "按 J 在调查日志中核对线索");
        }
    }

    internal string ControlText
    {
        get
        {
            if (chapter.PlayerHealth.IsDead) return T("R  Retry checkpoint", "R  从检查点重试");
            if (chapter.StoryOnly) return T("WASD  Move     E  Interact     J  Field Notes     Esc  Pause",
                "WASD  移动     E  交互     J  调查日志     Esc  暂停");
            string keys = movement.MouseLookActive
                ? T("LMB Strike   Hold RMB Guard   Space Dodge   R Combo   F Sword   T Torch   MMB Lock   E Interact",
                    "左键 攻击   按住右键 格挡   空格 闪避   R 连招   F 拔收剑   T 火把   中键 锁定   E 交互")
                : T("Click or Tab to look     WASD  Move     E  Interact     T  Torch     J  Field Notes     Esc  Pause",
                    "点击或 Tab 转向     WASD  移动     E  交互     T  火把     J  调查日志     Esc  暂停");
            if (chapter.HolyWaterUnlocked)
                keys += T("     Q  Holy Water", "     Q  圣水") +
                    (chapter.HolyCooldown > 0 ? $"  {chapter.HolyCooldown:0.0} s" : "");
            if (chapter.SilverDashUnlocked)
                keys += T("     C  Silver Dash", "     C  银光冲刺") +
                    (chapter.SilverCooldown > 0 ? $"  {chapter.SilverCooldown:0.0} s" : "");
            return keys;
        }
    }

    internal GUIStyle TextStyle(GUIStyle style) =>
        CourtyardText.Chinese && CourtyardText.ChineseFont ? new GUIStyle(style) { font = CourtyardText.ChineseFont } : style;

    void Update()
    {
        if (!chapter || CinematicChapterReveal.BlocksInput || InHall || FieldNotesJournal.IsOpen) return;
        if (Input.GetKeyDown(KeyCode.F8)) CourtyardText.ToggleLanguage();
        if (Input.GetKeyDown(KeyCode.F9))
        {
            PlayerPrefs.SetInt("Room01.LargeText", 1 - PlayerPrefs.GetInt("Room01.LargeText"));
            Notify("Text size changed", "文字大小已调整", 2f);
        }
        if (Input.GetKeyDown(KeyCode.F10))
        {
            PlayerPrefs.SetInt("Room01.ReduceMotion", 1 - PlayerPrefs.GetInt("Room01.ReduceMotion"));
            Notify("Camera motion preference saved", "镜头动态设置已保存", 2f);
        }
        if (!taughtHoly && chapter.CombatActive && chapter.thrall && !chapter.thrall.IsAlive && chapter.beast.IsAlive)
        {
            taughtHoly = true;
            Notify("Wait out its crouch and dodge, or break the pounce with Holy Water [Q].",
                "看准血兽伏身扑击闪避，或用圣水 [Q] 打断。", 8f);
        }
        if (panel == Panel.Warning && !chapter.UsesThreeClues && !chapter.State.courtyardConclusion)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Resolve(true);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) Resolve(false);
        }
        else if (panel != Panel.None && panel != Panel.Complete && Next()) ContinueReading();
        if (paused && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    static bool Next() => Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) ||
        Input.GetKeyDown(KeyCode.KeypadEnter);

    void ContinueReading()
    {
        if (panel == Panel.Evidence) Open(Panel.Runes);
        else Close();
    }

    void Open(Panel next)
    {
        FieldNotesJournal.Ensure().Close();
        movement.TakeManualControl();
        if (!paused)
        {
            savedTime = Time.timeScale;
            paused = true;
            Time.timeScale = 0;
        }
        panel = next;
    }

    void Close()
    {
        if (paused) Time.timeScale = savedTime;
        paused = false;
        panel = Panel.None;
        releasedFrame = Time.frameCount;
    }

    void OnDestroy()
    {
        if (active != this) return;
        Close();
        active = null;
    }

    public void ReadEvidence()
    {
        var journal = FieldNotesJournal.Ensure();
        journal.Record("room01.silver");
        journal.Record("room01.runes");
        Open(Panel.Evidence);
    }

    public void ReadTally() => Open(Panel.Tally);

    public void ReadWarning()
    {
        FieldNotesJournal.Ensure().Record("room01.warning");
        wrong = false;
        Open(Panel.Warning);
    }

    public void DismissReading()
    {
        if (paused) Close();
    }

    public bool Resolve(bool followTrail)
    {
        if (chapter.UsesThreeClues || panel != Panel.Warning || !chapter.State.inscription || !chapter.State.evidence) return false;
        wrong = !followTrail;
        if (!followTrail) return false;
        chapter.ConfirmInvestigation();
        return true;
    }

    public IEnumerator Complete()
    {
        Close();
        panel = Panel.Complete;
        for (float elapsed = 0; elapsed < 4f && panel == Panel.Complete; elapsed += Time.unscaledDeltaTime)
        {
            if (elapsed > 1f && Next()) break;
            yield return null;
        }
        if (panel == Panel.Complete) Close();
    }

    public void HolyImpact(Vector3 point) => effects.HolyImpact(point);

    public void Notify(string english, string chinese, float seconds = 4)
    {
        notice = T(english, chinese);
        noticeUntil = Time.unscaledTime + seconds;
    }

    string InteractionLabel(CourtyardInteraction.Kind kind)
    {
        switch (kind)
        {
            case CourtyardInteraction.Kind.Checkpoint: return T("Mark checkpoint", "标记检查点");
            case CourtyardInteraction.Kind.Evidence: return T("Examine cuts and sigils", "查看划痕与刻纹");
            case CourtyardInteraction.Kind.Tally: return T("Inspect bodies and tally", "查看遗体与登记牌");
            case CourtyardInteraction.Kind.Inscription: return T("Read the stone warning", "阅读石碑警告");
            case CourtyardInteraction.Kind.LibraryDoor:
                if (!chapter.LibraryOpen) return T("Try the library doors", "查看图书馆大门");
                return T("Open the library doors", "推开图书馆大门");
            default: return T("Return to the ridge road", "返回山脊林路");
        }
    }

    void OnGUI()
    {
        if (!chapter || CinematicChapterReveal.IsPlaying || InHall || FieldNotesJournal.IsOpen || DemoPauseMenu.IsOpen) return;
        var matrix = GUI.matrix;
        int depth = GUI.depth;
        float scale = Screen.width / 2048f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUI.depth = -20;
        if (panel != Panel.None) DrawReading();
        else if (chapter.Nearby && !chapter.CombatActive && !chapter.PlayerHealth.IsDead)
        {
            var kind = chapter.Nearby.kind;
            string label = kind == CourtyardInteraction.Kind.LibraryDoor && chapter.LibraryOpen &&
                chapter.libraryConnection && chapter.libraryConnection.IsContinuous && !chapter.RequiresLibraryDoorInteraction
                ? T("Walk into the library", "走进图书馆")
                : "[ E ]  " + InteractionLabel(kind);
            StoryUi.InteractionPrompt(movement.viewCamera, chapter.Nearby.transform.position + Vector3.up * .6f, label,
                290f, CourtyardText.Chinese ? CourtyardText.ChineseFont : null);
        }
        if (panel == Panel.None && Time.unscaledTime < noticeUntil)
            GUI.Label(new Rect(324, Screen.height / scale - 125, 1400, 48), notice, TextStyle(StoryUi.Text(24, true)));
        GUI.matrix = matrix;
        GUI.depth = depth;
    }

    void DrawReading()
    {
        string title, body;
        switch (panel)
        {
            case Panel.Evidence:
                title = T("Silver Cuts", "银刃划痕");
                body = CourtyardText.Silver;
                break;
            case Panel.Runes:
                title = T("Stained Grooves", "暗红刻纹");
                body = CourtyardText.Runes;
                break;
            case Panel.Tally:
                title = T("Numbered Dead", "编号遗体");
                body = CourtyardText.Tally;
                break;
            case Panel.Warning:
                title = T("Elias's Warning", "埃利亚斯的警告");
                body = CourtyardText.Warning + "\n\n" + (chapter.UsesThreeClues ? CourtyardText.TrailMark :
                    chapter.State.courtyardConclusion ? CourtyardText.EarlierConclusion : wrong ?
                    T("He carved the warning facing inward. Look to the library.", "他把警告刻在朝向内城的一侧。答案在图书馆。") :
                    T("The bridge to the library lies ahead. Or did Elias double back?", "图书馆就在东桥那头。还是说埃利亚斯已经折返？"));
                break;
            default:
                title = T("The Trail Crosses the Bridge", "线索指向东桥");
                body = chapter.StoryOnly ? T("Three signs pieced together. Next, the Library Hall.", "三处线索已核对。下一站，藏书大厅。") :
                    T("The courtyard is clear and all three traces are recorded. Next, the Library Hall.",
                        "庭院威胁已清除，三处线索已记录。下一站，藏书大厅。");
                break;
        }

        Rect box = StoryUi.ConversationPanel();
        float x = box.x + 36, optionsX = box.xMax - 610, textWidth = optionsX - x - 55;
        GUI.Label(new Rect(x, box.y + 23, textWidth, 26), title, TextStyle(StoryUi.Text(20, false, true)));
        StoryUi.Rule(new Rect(x, box.y + 54, 125, 1));
        int size = PlayerPrefs.GetInt("Room01.LargeText") == 0 ? 31 : 35;
        var text = TextStyle(StoryUi.Text(size));
        while (text.fontSize > 19 && text.CalcHeight(new GUIContent(body), textWidth) > 124) text.fontSize--;
        GUI.Label(new Rect(x, box.y + 66, textWidth, 124), body, text);
        StoryUi.Rule(new Rect(optionsX - 25, box.y + 23, 1, 158));

        var choice = new Rect(optionsX, box.y + 19, 550, 46);
        Font font = CourtyardText.Chinese ? CourtyardText.ChineseFont : null;
        if (panel == Panel.Warning && !chapter.UsesThreeClues && !chapter.State.courtyardConclusion)
        {
            if (StoryUi.Choice(choice, T("1   Cross toward the library", "1   过桥前往图书馆"), font: font)) Resolve(true);
            choice.y += 53;
            if (StoryUi.Choice(choice, T("2   Return to the west gate", "2   返回西门"), font: font)) Resolve(false);
        }
        else if (StoryUi.Choice(choice, T("Continue    [ E ]", "继续    [ E ]"), true, font: font)) ContinueReading();
        choice.y += 53;
        if (StoryUi.Choice(choice, T("Step back    [ Esc ]", "离开    [ Esc ]"), font: font)) Close();
        if (GUI.Button(new Rect(box.xMax - 48, box.y + 10, 35, 28), "×", StoryUi.Text(27, true))) Close();
    }
}
