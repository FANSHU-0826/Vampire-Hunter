using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;

public static class CourtyardText
{
    static Font chineseFont;
    public static Font ChineseFont => chineseFont ? chineseFont : (chineseFont =
        Font.CreateDynamicFontFromOSFont(new[] {"PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC"}, 28));
    public static bool Chinese => PlayerPrefs.GetInt("Room01.Chinese") != 0;
    public static string Get(string english, string chinese) => Chinese ? chinese : english;
    public static string Silver => Get("Three fresh cuts bite into the stone. The spacing matches Elias's silver blade. Elias fought here.",
        "石面上有三道新划痕，间距与埃利亚斯的银刃吻合。埃利亚斯在这里交过手。");
    public static string Runes => Get("Dark-red lines run across the stone beside the cuts. The grooves are still stained.",
        "暗红线条与划痕相邻，凹槽里还留着颜色。");
    public static string Warning => Get("If you reach this place, do not trust everything you see. — Elias Voss",
        "如果你走到了这里，别轻信眼前所见。——埃利亚斯·沃斯");
    public static string Tally => Get("A village token hangs from one wrist. A numbered tag is tied to each belt.\n\nThree bodies. Tags retained. Register returned to the Library.",
        "一只手腕上还系着村里的木牌。每个人的腰带上都系着编号牌。\n\n三具遗体。保留身份牌。登记簿已送回图书馆。");
    public static string TrailMark => Get("Elias cut his trail mark into the stone. It points toward the east bridge.",
        "埃利亚斯把猎人刻记刻在石上，方向朝向东桥。");
    public static string EarlierConclusion => Get("Elias left a warning. His trail leads to the library.",
        "埃利亚斯留下了警告。他的踪迹通往图书馆。");
    public static string Conclusion => Get("The register went to the library. Elias marked the east bridge. I'll follow his trail across.",
        "登记簿送去了图书馆。埃利亚斯标出了东桥。我沿他的刻记过桥。");
}

[DefaultExecutionOrder(-20)]
public sealed class CourtyardPresentation : MonoBehaviour
{
    enum Panel { None, Intro, Evidence, Runes, Tally, Warning, Complete }
    static CourtyardPresentation active;
    static int releasedFrame = -1;
    public static bool BlocksInput => DemoPauseMenu.BlocksInput || (active && active.panel != Panel.None) || Time.frameCount <= releasedFrame;
    CourtyardChapter chapter;
    DemoMovement movement;
    CourtyardEffects effects;
    Text hp, target, compass, prompt, title, body, keys, options;
    Image healthFill, panelShade;
    Canvas canvas;
    CanvasScaler viewport;
    Font font;
    Panel panel;
    bool wrong, paused, taughtHoly;
    float savedTime, noticeUntil;
    string noticeEn, noticeZh;

    string T(string english, string chinese) => CourtyardText.Get(english, chinese);

    public void Initialize(CourtyardChapter owner)
    {
        active = this;
        chapter = owner;
        movement = GetComponent<DemoMovement>();
        effects = gameObject.AddComponent<CourtyardEffects>();
        effects.Initialize(owner);
        if (!owner.StoryOnly) gameObject.AddComponent<CourtyardGuard>().Initialize(owner,effects);
        BuildCanvas();
        if (!chapter.State.courtyardIntroSeen) StartCoroutine(Intro());
    }

    void BuildCanvas()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var root = new GameObject("Room 01 HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8;
        viewport = root.GetComponent<CanvasScaler>();
        viewport.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        viewport.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        SetTextScale();
        Box(root.transform, "HUD backing", new Vector2(0, 1), new Vector2(400, 118), new Vector2(20, -20), new Color(.033f,.035f,.043f,.92f));
        hp = Label(root.transform, "Health", new Vector2(0,1), new Vector2(360,25), new Vector2(38,-34), 18);
        Box(root.transform, "HP track", new Vector2(0,1),new Vector2(360,9),new Vector2(38,-66),new Color(.24f,.18f,.18f));
        healthFill = Box(root.transform, "HP fill", new Vector2(0,1),new Vector2(360,9),new Vector2(38,-66),new Color(.76f,.22f,.25f));
        target = Label(root.transform, "Objective", new Vector2(0,1), new Vector2(360,48), new Vector2(38,-81), 17);
        compass = Label(root.transform,"Compass",new Vector2(1,1),new Vector2(300,48),new Vector2(-20,-20),21,TextAnchor.MiddleRight);
        prompt = Label(root.transform,"Prompt",new Vector2(.5f,0),new Vector2(960,88),new Vector2(0,32),22,TextAnchor.MiddleCenter);
        panelShade = Box(root.transform,"Reading panel",new Vector2(.5f,.5f),new Vector2(900,450),Vector2.zero,new Color(.025f,.027f,.033f,.96f));
        title = Label(panelShade.transform,"Title",new Vector2(0,1),new Vector2(792,60),new Vector2(54,-43),34);
        body = Label(panelShade.transform,"Text",new Vector2(0,1),new Vector2(792,186),new Vector2(54,-110),25);
        options = Label(panelShade.transform,"Choices",new Vector2(0,1),new Vector2(792,90),new Vector2(54,-288),21);
        keys = Label(panelShade.transform,"Keys",new Vector2(0,0),new Vector2(792,48),new Vector2(54,25),19);
        ApplyFont();
        panelShade.gameObject.SetActive(false);
    }

    RectTransform Element(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset)
    {
        var element = new GameObject(name, typeof(RectTransform));
        var rect = element.GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        return rect;
    }

    Image Box(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset, Color color)
    {
        var image = Element(parent,name,anchor,size,offset).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    Text Label(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset, int sizePx,
        TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var text = Element(parent,name,anchor,size,offset).gameObject.AddComponent<Text>();
        text.fontSize = sizePx;
        text.color = new Color(.99f,.94f,.85f);
        text.alignment = alignment;
        text.raycastTarget = false;
        var shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectDistance = new Vector2(1,-2);
        return text;
    }

    void ApplyFont()
    {
        Font chosen = CourtyardText.Chinese && CourtyardText.ChineseFont ? CourtyardText.ChineseFont : font;
        foreach (var text in new[] {hp,target,compass,prompt,title,body,keys,options}) text.font = chosen;
    }

    void SetTextScale()
    {
        viewport.referenceResolution = PlayerPrefs.GetInt("Room01.LargeText")==0 ?
            new Vector2(1280,720) : new Vector2(1100,619);
    }

    void Update()
    {
        if (!chapter) return;
        if (Input.GetKeyDown(KeyCode.F8)) {
            PlayerPrefs.SetInt("Room01.Chinese",CourtyardText.Chinese ? 0 : 1);
            ApplyFont();
        }
        if(Input.GetKeyDown(KeyCode.F9)) {
            PlayerPrefs.SetInt("Room01.LargeText",1-PlayerPrefs.GetInt("Room01.LargeText"));
            SetTextScale();
            Notify("F9  Text size changed","F9  文字大小已调整",2);
        }
        if(Input.GetKeyDown(KeyCode.F10)) {
            PlayerPrefs.SetInt("Room01.ReduceMotion",1-PlayerPrefs.GetInt("Room01.ReduceMotion"));
            Notify("F10  Camera motion preference saved","F10  镜头动态设置已保存",2);
        }
        canvas.enabled = !FieldNotesJournal.IsOpen &&
            (!chapter.libraryConnection || !chapter.libraryConnection.ContainsHallPosition(transform.position));
        if (!canvas.enabled) return;
        var state = chapter.State;
        var health = chapter.PlayerHealth;
        if (!taughtHoly && chapter.CombatActive && chapter.thrall && !chapter.thrall.IsAlive && chapter.beast.IsAlive) {
            taughtHoly = true;
            Notify("Blood Beast  ·  Dodge when it coils. Aim close and press Q to interrupt with Holy Water.",
                "血兽 · 蓄势时准备闪避。瞄准它附近的地面，按 Q 用圣水打断扑击。", 8);
        }
        hp.text = T("HUMAN     HP ", "人类形态     生命 ") + health.Health + " / " + health.maxHealth;
        healthFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,360f * health.Health / health.maxHealth);
        target.text = !state.cleared ? T("Clear the courtyard", "清理庭院") : !state.evidence ? T("Investigate the silver marks","调查银痕") :
            chapter.LibraryOpen ? T("Cross the east bridge and enter the library", "过东桥进入图书馆") :
            chapter.UsesThreeClues && !state.tally ? T("Inspect the bodies in the upper arcade", "查看楼上拱廊内的遗体") :
            !state.inscription ? T("Read the warning at the top of the mausoleum", "到陵墓顶层阅读警告") :
            T("J — Review the clues in Field Notes", "按 J 在调查日志里确认线索");
        compass.text = Direction();
        prompt.text = health.IsDead ? T("Defeated  ·  R  Retry checkpoint", "战败  ·  R  从检查点重试") : Time.unscaledTime < noticeUntil ? T(noticeEn,noticeZh) :
            chapter.Nearby && !chapter.CombatActive ?
                (chapter.libraryConnection && chapter.libraryConnection.IsContinuous &&
                    chapter.Nearby.kind == CourtyardInteraction.Kind.LibraryDoor && chapter.LibraryOpen
                    ? (chapter.RequiresLibraryDoorInteraction ? T("E  Open library doors", "E  打开图书馆门")
                        : T("Walk into the library","直接走进图书馆")) : "E  " + InteractionLabel(chapter.Nearby.kind)) :
            (chapter.StoryOnly
                ? T("WASD Move · J Field Notes · Esc Pause", "WASD 移动 · J 调查日志 · Esc 暂停")
                : movement.UsesOrbitControls
                ? (movement.MouseLookActive
                    ? T("Mouse Look · LMB Strike · RMB Guard · WASD Move · Space Dodge · Esc Pause", "鼠标 转镜头 · 左键 攻击 · 右键 格挡 · WASD 移动 · 空格 闪避 · Esc 暂停")
                    : T("Click or Tab to look · Esc Pause", "点击画面或按 Tab 转向 · Esc 暂停"))
                : T("Click  Strike / move    Space  Dodge    Right click  Guard    J  Field Notes    F8  中文","点击  攻击／移动    空格  闪避    右键  格挡    J  调查日志    F8  English")) +
            (chapter.HolyWaterUnlocked ? T("    Q  Holy Water","    Q  圣水") : "") +
            (chapter.HolyCooldown > 0 ? "   " + chapter.HolyCooldown.ToString("0.0") + " s" : "");
        DrawPanel();
        if (panel == Panel.Evidence && Next()) Open(Panel.Runes);
        else if ((panel == Panel.Runes || panel == Panel.Tally) && Next()) Close();
        else if (panel == Panel.Warning) {
            if ((chapter.UsesThreeClues || state.courtyardConclusion) && Next()) Close();
            else if (Input.GetKeyDown(KeyCode.Alpha1)) Resolve(true);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) Resolve(false);
        }
        if (paused && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    string Direction()
    {
        if (!chapter.Objective) return "";
        Vector3 delta = chapter.Objective.position - transform.position;
        string[] bearings = {"N","NE","E","SE","S","SW","W","NW"};
        int index = Mathf.RoundToInt(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg/45f);
        return "◆  " + bearings[(index+8)%8] + "   " + Mathf.RoundToInt(delta.magnitude) + " m";
    }

    string InteractionLabel(CourtyardInteraction.Kind kind)
    {
        switch (kind) {
            case CourtyardInteraction.Kind.Checkpoint: return T("Save checkpoint","保存检查点");
            case CourtyardInteraction.Kind.Evidence: return T("Examine silver marks and runes","查看银痕与符文");
            case CourtyardInteraction.Kind.Tally: return T("Inspect the bodies and tally", "检视遗体与登记牌");
            case CourtyardInteraction.Kind.Inscription: return T("Read the inscription","阅读铭文");
            case CourtyardInteraction.Kind.LibraryDoor: return chapter.LibraryOpen ? T("Enter the library","进入图书馆") : T("Check the library door", "查看图书馆门");
            default: return T("Return to the village","返回村落");
        }
    }

    bool Next() => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
    void Open(Panel next)
    {
        FieldNotesJournal.Ensure().Close();
        movement.TakeManualControl();
        if (!paused) {
            savedTime = Time.timeScale;
            paused = true;
            Time.timeScale = 0;
        }
        panel = next;
        DrawPanel();
    }
    void Close()
    {
        if (paused) Time.timeScale = savedTime;
        paused = false;
        panel = Panel.None;
        releasedFrame = Time.frameCount;
        if (panelShade) panelShade.gameObject.SetActive(false);
    }
    void OnDestroy()
    {
        if (active != this) return;
        Close();
        active = null;
    }

    IEnumerator Intro()
    {
        movement.TakeManualControl();
        panel = Panel.Intro;
        var camera = movement.viewCamera;
        float fieldOfView = camera ? camera.fieldOfView : 55;
        var follow = camera ? camera.GetComponent<DemoCamera>() : null;
        Vector3 originalOffset = follow ? follow.offset : Vector3.zero;
        for (float t=0; t<4.5f && !Input.GetKeyDown(KeyCode.Escape); t+=Time.unscaledDeltaTime) {
            float blend = Mathf.SmoothStep(0,1,t/4.5f);
            if(PlayerPrefs.GetInt("Room01.ReduceMotion")!=0)blend=1;
            if (camera) camera.fieldOfView = Mathf.Lerp(fieldOfView-11,fieldOfView,blend);
            if (follow) follow.offset = Vector3.Lerp(originalOffset + new Vector3(-3.4f,1.5f,-1.8f),originalOffset,blend);
            yield return null;
        }
        if (camera) camera.fieldOfView = fieldOfView;
        if (follow) follow.offset = originalOffset;
        Close();
        chapter.State.courtyardIntroSeen = true;
        chapter.Save();
        if (chapter.StoryOnly)
            Notify("Follow the path to the chapel.", "沿石路前往礼拜堂。");
        else if (movement.UsesOrbitControls)
            Notify("Left click to swing. Face the enemy with the camera or movement. Space dodges.",
                "左键挥击。用视角或移动朝向敌人。空格闪避。", 10);
        else
            Notify("Human form  ·  Click an enemy to strike. Press Space to dodge during combat.",
                "人类形态 · 点击敌人攻击。在战斗中按空格闪避。", 10);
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
        for (float elapsed=0; elapsed<4; elapsed+=Time.unscaledDeltaTime) {
            if (elapsed>1 && Next()) break;
            yield return null;
        }
        Close();
    }

    public void HolyImpact(Vector3 point) => effects.HolyImpact(point);

    public void Notify(string english, string chinese, float seconds=4)
    {
        noticeEn = english;
        noticeZh = chinese;
        noticeUntil = Time.unscaledTime + seconds;
    }

    void DrawPanel()
    {
        panelShade.gameObject.SetActive(panel != Panel.None);
        if (panel == Panel.None) return;
        options.text = "";
        keys.text = T("Enter  Continue     Esc  Close     F8  中文","回车  继续     Esc  关闭     F8  English");
        switch (panel) {
            case Panel.Intro:
                title.text = T("I   The Abandoned Courtyard","第一章   荒废庭院");
                body.text = T("Find Elias's trail through the castle courtyard.","穿过城堡庭院，寻找埃利亚斯留下的踪迹。");
                keys.text = T("Esc  Skip","Esc  跳过");
                break;
            case Panel.Evidence:
                title.text = T("Silver marks","银痕");
                body.text = CourtyardText.Silver;
                break;
            case Panel.Runes:
                title.text = T("Dark-red runes","暗红符文");
                body.text = CourtyardText.Runes;
                break;
            case Panel.Tally:
                title.text = T("The bodies and the tally", "遗体与登记牌");
                body.text = CourtyardText.Tally;
                break;
            case Panel.Warning:
                title.text = T("Elias's warning","埃利亚斯的警告");
                if (chapter.UsesThreeClues)
                {
                    body.text = CourtyardText.Warning + "\n\n" + CourtyardText.TrailMark;
                    break;
                }
                body.text = CourtyardText.Warning + "\n\n" + (chapter.State.courtyardConclusion ? CourtyardText.EarlierConclusion : wrong ?
                    T("Elias left a warning. The library is ahead.","埃利亚斯留下了警告。图书馆就在前方。") :
                    T("Where should I look for Elias next?","接下来该去哪里找埃利亚斯？"));
                if (!chapter.State.courtyardConclusion) {
                    keys.text = T("1 / 2  Choose     Esc  Close     F8  中文","1／2  选择     Esc  关闭     F8  English");
                    options.text = T("1   Follow the trail into the library\n2   Assume Elias returned through the west gate",
                        "1   沿着线索进入图书馆\n2   推断埃利亚斯已从西门返回");
                }
                break;
            case Panel.Complete:
                title.text = T("Courtyard complete","庭院调查完成");
                body.text = chapter.StoryOnly
                    ? T("Three clues recorded.\nNext  The Library","已记录三处线索。\n下一站  图书馆")
                    : T("Encounters cleared  2 / 2\nEvidence recorded  3 / 3\nNext  The Library","战斗遭遇  2 / 2\n调查记录  3 / 3\n下一站  图书馆");
                keys.text = T("Enter  Continue","回车  继续");
                break;
        }
    }
}
