using UnityEngine;

// Presentation adapted from the reference finale/throne-room-20261206
// ThroneRoomDirector.DuelHud / Captions / Dialogue (4393f58d4506e08f).
// The chapter retains its own story, resources, save state and map.
public sealed class Room06HUD : MonoBehaviour
{
    public Room06Chapter Chapter;
    static readonly Color Gold = new Color(.92f, .77f, .52f);
    static readonly Color Ivory = new Color(.96f, .92f, .84f);
    static readonly Color Blood = new Color(.60f, .09f, .15f);
    static readonly Color Steel = new Color(.49f, .66f, .84f);
    static readonly Color Track = new Color(.09f, .08f, .09f, .94f);
    static readonly Color CaptionGold = new Color(.91f, .75f, .50f);
    static readonly Color CaptionInk = new Color(.035f, .022f, .021f, .94f);
    Font serif, chinese;
    Texture2D edgeShade, captionShade;
    GUIStyle duelTitle, duelSubtitle, duelVitals, small;
    GUIStyle captionBody, captionSpeaker, captionButton, captionCue;
    Vector2 scroll;
    string lastPage;
    float damageShade, bossHealthTrail, trailDelay;
    int lastBossHealth;
    Object lastTarget;
    Rect controlsRect;

    void Awake()
    {
        serif = Resources.Load<Font>("Room06Duel/Typography/CrimsonText-SemiBold");
        chinese = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
        if (!serif) serif = Font.CreateDynamicFontFromOSFont("Georgia", 36);
        if (!chinese) chinese = CourtyardText.ChineseFont ? CourtyardText.ChineseFont
            : Font.CreateDynamicFontFromOSFont(new[] { "PingFang SC", "Hiragino Sans GB", "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 27);
        CreateShades();
    }
    void Update()
    {
        if (!Chapter || !Chapter.Combat) return;
        damageShade = Mathf.MoveTowards(damageShade, 0, 2.8f * Time.unscaledDeltaTime);
        var combat = Chapter.Combat;
        if (lastTarget != combat.Target || combat.EnemyHP > lastBossHealth)
            bossHealthTrail = combat.EnemyHP;
        else if (combat.EnemyHP < lastBossHealth) trailDelay = .22f;
        trailDelay -= Time.unscaledDeltaTime;
        if (trailDelay <= 0) bossHealthTrail = Mathf.MoveTowards(bossHealthTrail, combat.EnemyHP, 75 * Time.unscaledDeltaTime);
        lastTarget = combat.Target;
        lastBossHealth = combat.EnemyHP;
    }
    public void DamageFlash() { damageShade = .60f; }
    public bool BlocksPointer()
    {
        if (!Chapter) return false;
        if (Chapter.Overlay) return true;
        var pointer = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        return Chapter.ControlsOpen && controlsRect.Contains(pointer);
    }
    static string L(string en, string zh) => Room06Localization.Pick(en, zh);
    static string T(string value) => Room06Localization.Text(value);
    static float HudScale => Mathf.Max(.1f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
    static int CaptionSize(float at900, int minimum) => Mathf.Max(minimum, Mathf.RoundToInt(at900 * HudScale));
    static float CaptionInset => Mathf.Max(13, Screen.height * .025f);
    float CaptionButtonHeight => CaptionSize(38, 31);
    float CaptionButtonWidth => Mathf.Max(235, captionButton.fontSize * 14.5f);

    void PrepareStyles()
    {
        if (duelTitle == null)
        {
            duelTitle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 31, fontStyle = FontStyle.Bold };
            duelSubtitle = new GUIStyle(duelTitle) { fontSize = 15, fontStyle = FontStyle.Normal, wordWrap = true };
            duelVitals = new GUIStyle(duelSubtitle) { alignment = TextAnchor.MiddleLeft };
            small = new GUIStyle(duelVitals) { normal = { textColor = new Color(.78f, .80f, .83f) } };
            captionBody = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, padding = new RectOffset() };
            captionSpeaker = new GUIStyle(captionBody) { wordWrap = false };
            captionCue = new GUIStyle(captionBody) { fontStyle = FontStyle.Bold };
            captionButton = new GUIStyle(captionCue);
            captionButton.normal.textColor = Ivory;
            captionButton.hover.textColor = captionButton.active.textColor = CaptionGold;
        }
        Font native = Room06Localization.Chinese ? chinese : GUI.skin.font;
        duelTitle.font = duelSubtitle.font = duelVitals.font = small.font = native;
        captionBody.font = captionSpeaker.font = Room06Localization.Chinese ? chinese : serif;
        captionCue.font = captionButton.font = native;
        captionBody.fontSize = CaptionSize(36, 27);
        captionSpeaker.fontSize = CaptionSize(25, 21);
        captionCue.fontSize = CaptionSize(23, 19);
        captionButton.fontSize = CaptionSize(19, 16);
    }
    Font FontFor(string value, Font fallback)
    {
        foreach (char ch in value) if (ch >= 0x2e80 && ch <= 0x9fff) return chinese;
        return fallback;
    }
    void ShadowLabel(Rect rect, string text, GUIStyle style, Color color)
    {
        text = T(text);
        Font old = style.font;
        Color previousColor = style.normal.textColor;
        style.font = FontFor(text, old);
        Rect shadow = rect; shadow.y += 2;
        style.normal.textColor = new Color(0, 0, 0, .94f);
        GUI.Label(shadow, text, style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
        style.font = old;
        style.normal.textColor = previousColor;
    }
    static void Fill(Rect rect, Color color) => TintTexture(rect, Texture2D.whiteTexture, color);
    static void TintTexture(Rect rect, Texture2D texture, Color tint)
    {
        Color previous = GUI.color; GUI.color = tint;
        GUI.DrawTexture(rect, texture); GUI.color = previous;
    }
    static void DrawCombatMeter(Rect rect, float value, float maximum, Color fill, float trail = 0)
    {
        Fill(rect, Track);
        float length = rect.width * Mathf.Clamp01(value / Mathf.Max(1, maximum));
        float behind = rect.width * Mathf.Clamp01(trail / Mathf.Max(1, maximum));
        if (behind > length) Fill(new Rect(rect.x, rect.y, behind, rect.height), Gold);
        if (length > 0)
        {
            Fill(new Rect(rect.x, rect.y, length, rect.height), fill);
            Fill(new Rect(rect.x, rect.y, length, 1), Color.Lerp(fill, Ivory, .46f));
        }
        Fill(new Rect(rect.x, rect.yMax, rect.width, 1), new Color(Gold.r, Gold.g, Gold.b, .48f));
    }
    void OnGUI()
    {
        if (!Chapter || !Chapter.Hunter || !Chapter.Story || !Chapter.Combat) return;
        if (FieldNotesJournal.IsOpen || FieldNotesJournal.IsClosing) return;
        PrepareStyles();
        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color;
        try
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            if (Chapter.MapOpen) DrawMap();
            else if (Chapter.Overlay) DrawChapterPage();
            else DrawGameplay();
        }
        finally { GUI.matrix = matrix; GUI.color = color; }
    }
    void DrawGameplay()
    {
        var combat = Chapter.Combat;
        var story = Chapter.Story;
        var state = story.State;
        float scale = HudScale, width = Screen.width / scale, height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (state.combatInProgress)
            TintTexture(new Rect(0, 0, width, height), edgeShade, new Color(.025f, .012f, .02f, .58f));
        if (damageShade > 0)
            TintTexture(new Rect(0, 0, width, height), edgeShade, new Color(.83f, .06f, .10f, damageShade));
        if (state.combatInProgress && combat.EnemyHP > 0)
        {
            float middle = width * .5f, barWidth = Mathf.Min(630, width - 80);
            var bar = new Rect(middle - barWidth * .5f, 69, barWidth, 12);
            DrawCombatMeter(bar, combat.EnemyHP, combat.EnemyMaxHP, Blood, bossHealthTrail);
            Fill(new Rect(bar.x - 4, 67, 2, 16), Gold);
            Fill(new Rect(bar.xMax + 2, 67, 2, 16), Gold);
            ShadowLabel(new Rect(middle - 230, 24, 460, 38), combat.EnemyName, duelTitle, Ivory);
            ShadowLabel(new Rect(middle - 260, 84, 520, 23), combat.EncounterStatus, duelSubtitle, Gold);
            if (combat.EncounterId == 4)
            {
                if (combat.Elite && combat.Elite.IsAlive)
                {
                    var posture = new Rect(middle - 135, 115, 270, 4);
                    Fill(posture, Track);
                    Fill(new Rect(posture.x, posture.y, posture.width * combat.Elite.PostureProgress, posture.height),
                        combat.Elite.IsStaggered ? Ivory : Gold);
                    ShadowLabel(new Rect(middle - 185, 124, 370, 22), combat.Elite.IsStaggered ?
                        L("STANCE BROKEN · ATTACK", "架势崩溃 · 趁机进攻") : L("STANCE · RMB / PUNISH RECOVERY", "破势 · 右键招架 / 收招反击"), duelSubtitle, Gold);
                }
                else
                {
                    Fill(new Rect(middle - 11, 111, 8, 3), combat.Wave == 1 ? Gold : Track);
                    Fill(new Rect(middle + 3, 111, 8, 3), combat.Wave == 2 ? Gold : new Color(.56f, .43f, .28f, .55f));
                }
            }
            DrawReticle(scale);
        }
        if (Chapter.ControlsOpen) DrawControls(width, height, scale);
        GUI.matrix = Matrix4x4.identity;
        DrawUnifiedChapterChrome(combat, story, state);
        DrawContextPrompt();
        if (Time.unscaledTime < Chapter.ToastUntil && !string.IsNullOrEmpty(Chapter.Toast))
            DrawPrompt(Chapter.Toast, Screen.width * .5f, Screen.height - Mathf.Max(92f * HudScale, 78f), Ivory);
    }
    void DrawUnifiedChapterChrome(Room06Combat combat, Room06Story story, Room06StoryState state)
    {
        float yaw = Chapter.View ? Chapter.View.transform.eulerAngles.y : (Chapter.Hunter ? Chapter.Hunter.eulerAngles.y : 0f);
        int totalC = Mathf.Min(100, state.committedC + story.PendingC);
        var meters = new[]
        {
            new ChapterHudRenderer.ResourceMeter
            {
                Label = L($"BP {state.bp}/{story.MaxBP}", $"血能 {state.bp}/{story.MaxBP}"),
                Fraction = state.bp / (float)Mathf.Max(1, story.MaxBP),
                Fill = new Color(.35f, .52f, .80f),
                Track = new Color(.08f, .11f, .18f, .85f)
            },
            new ChapterHudRenderer.ResourceMeter
            {
                Label = L($"Corruption {totalC}/100", $"腐化 {totalC}/100"),
                Fraction = totalC / 100f,
                Fill = totalC >= 80 ? new Color(.84f, .24f, .28f) : new Color(.64f, .36f, .78f),
                Track = new Color(.14f, .08f, .16f, .85f)
            }
        };
        var skills = new System.Collections.Generic.List<ChapterHudRenderer.SkillCard>();
        if (state.mistUnlocked)
        {
            skills.Add(new ChapterHudRenderer.SkillCard
            {
                Label = L("C · Mist Dash", "C · 血雾冲刺"),
                Cooldown = combat.CooldownB,
                MaxCooldown = 3f,
                ReadyText = state.bp >= Room06Motion.BloodDashCost ? L("Ready · 20BP", "就绪 · 20血") : L("Need 20 BP", "缺血能"),
                Available = combat.CooldownB <= .05f && state.bp >= Room06Motion.BloodDashCost
            });
        }
        skills.Add(new ChapterHudRenderer.SkillCard
        {
            Label = L("Q · Blood Burst", "Q · 血爆"),
            Cooldown = combat.CooldownA,
            MaxCooldown = 4.5f,
            ReadyText = state.bp >= 25 ? L("Ready · 25BP", "就绪 · 25血") : L("Need 25 BP", "缺血能"),
            Available = combat.CooldownA <= .05f && state.bp >= 25
        });
        skills.Add(new ChapterHudRenderer.SkillCard
        {
            Label = L($"1 · Tincture ×{state.potions}", $"1 · 药剂 ×{state.potions}"),
            Cooldown = 0f,
            MaxCooldown = 1f,
            ReadyText = state.potions > 0 ? (state.hp < story.MaxHP ? L("Ready", "可用") : L("Full HP", "生命已满")) : L("Depleted", "已耗尽"),
            Available = state.potions > 0 && state.hp < story.MaxHP
        });
        skills.Add(new ChapterHudRenderer.SkillCard
        {
            Label = L("2 · Blood Regen", "2 · 血能再生"),
            Cooldown = 0f,
            MaxCooldown = 1f,
            ReadyText = state.bp >= 15 ? L("Ready · 15BP", "就绪 · 15血") : L("Need 15 BP", "缺血能"),
            Available = state.bp >= 15 && state.hp < story.MaxHP
        });
        if (combat.Motion && combat.Motion.Fighter)
        {
            var fighter = combat.Motion.Fighter;
            skills.Add(new ChapterHudRenderer.SkillCard
            {
                Label = L("R · Sword Combo", "R · 剑术连招"),
                Cooldown = fighter.SpecialRemaining,
                MaxCooldown = 5f,
                ReadyText = L("36 stamina", "36 体力"),
                Available = fighter.SpecialRemaining <= .05f && fighter.stamina >= 36f
            });
        }
        string controlHint = L(
            "WASD Move  ·  LMB Attack / Hold RMB Guard  ·  Space Roll  ·  K Bolt  ·  T Torch  ·  E Interact  ·  M Map  ·  H Controls  ·  J Journal",
            "WASD 移动  ·  左键 攻击 / 长按右键 格挡  ·  空格 翻滚  ·  K 银弩箭  ·  T 火把  ·  E 交互  ·  M 地图  ·  H 操作说明  ·  J 调查日志");
        ChapterHudRenderer.DrawChrome(
            state.hp, story.MaxHP,
            T(story.Objective),
            controlHint,
            yaw,
            meters,
            skills.ToArray(),
            null,
            showJournal: true,
            hideCompass: state.combatInProgress && combat.EnemyHP > 0);
    }
    void DrawReticle(float scale)
    {
        var combat = Chapter.Combat;
        if (!combat.Motion || !combat.Motion.IsLocked || !combat.Target || !Chapter.View) return;
        Vector3 p = Chapter.View.WorldToScreenPoint(combat.Target.transform.position + Vector3.up * 1.28f);
        if (p.z <= 0) return;
        float x = p.x / scale, y = (Screen.height - p.y) / scale;
        var cue = new Color(1, .89f, .70f, .85f);
        Fill(new Rect(x - 11, y - .75f, 5, 1.5f), cue);
        Fill(new Rect(x + 6, y - .75f, 5, 1.5f), cue);
        Fill(new Rect(x - 1, y - 1, 2, 2), cue);
    }
    string ControlGuide() => L(
        "WASD Move · Shift Sprint · Mouse Look · Tab Toggle mouse capture\nLMB Attack · RMB Deflect / Hold Guard · Space Roll · X Leap attack · MMB Target lock\nF Sword · T Torch · R Sword Combo · K Silver Bolt\nQ Blood Burst · C Mist Dash · 1 Tincture · 2 Blood Regeneration\nE Interact / Hold to absorb · J Journal · L Skills · M Map · Esc Pause",
        "WASD 移动 · Shift 疾跑 · 鼠标 转镜头 · Tab 捕获／释放鼠标\n左键 攻击 · 右键 弹反／长按格挡 · 空格 翻滚 · X 跃击 · 中键 锁敌\nF 收拔剑 · T 火把 · R 剑术连招 · K 银弩箭\nQ 血爆 · C 血雾冲刺 · 1 药剂 · 2 血能再生\nE 交互／长按吸收精华 · J 调查日志 · L 技能 · M 地图 · Esc 暂停");

    void DrawControls(float width, float height, float scale)
    {
        var panel = new Rect(24, height - 316, 560, 174);
        controlsRect = new Rect(panel.x * scale, panel.y * scale, panel.width * scale, panel.height * scale);
        Fill(panel, new Color(.035f, .039f, .047f, .88f));
        ShadowLabel(new Rect(panel.x + 18, panel.y + 10, panel.width - 36, panel.height - 20), ControlGuide(),
            small, new Color(.78f, .8f, .83f));
    }
    void DrawContextPrompt()
    {
        var combat = Chapter.Combat;
        float top = 116 * HudScale + captionCue.lineHeight * 1.4f;
        if (!string.IsNullOrEmpty(combat.ActionLabel))
        {
            var area = DrawPrompt(combat.ActionLabel, Screen.width * .5f, top, Ivory);
            if (combat.ChannelProgress > 0)
            {
                var bar = new Rect(area.x + 24, area.yMax - 3, area.width - 48, 2);
                Fill(bar, Track); bar.width *= combat.ChannelProgress; Fill(bar, CaptionGold);
            }
        }
        else if (combat.CooldownB > .05f || combat.CooldownA > .05f)
        {
            string cue = "";
            if (combat.CooldownB > .05f)
                cue = "C  ·  " + T("Blood Mist Dash") + "  " + Mathf.CeilToInt(combat.CooldownB) + "s";
            if (combat.CooldownA > .05f)
                cue += (cue.Length == 0 ? "" : "\n") + "Q  ·  " + T("Blood Burst") + "  " + Mathf.CeilToInt(combat.CooldownA) + "s";
            DrawPrompt(cue, Screen.width * .5f, top, Ivory);
        }
        if (combat.Busy || Chapter.ControlsOpen) return;
        bool essence = combat.CanAbsorb();
        if (!essence && Chapter.Nearby < 0) return;
        string text = essence ? L("Hold E  ·  Absorb essence", "按住 E  ·  吸收精华") : "E  ·  " + T(Room06Chapter.SiteNames[Chapter.Nearby]);
        Vector2 position = new Vector2(Screen.width * .5f, Screen.height * .69f);
        if (!essence && Chapter.View)
        {
            var p = Chapter.View.WorldToScreenPoint(Chapter.SitePoint(Chapter.Nearby) + Vector3.up * 1.6f);
            if (p.z > 0) position = new Vector2(Mathf.Clamp(p.x, Screen.width * .2f, Screen.width * .8f),
                Mathf.Clamp(Screen.height - p.y, Screen.height * .3f, Screen.height * .74f));
        }
        DrawPrompt(text, position.x, position.y, Ivory);
    }
    Rect DrawPrompt(string text, float centerX, float centerY, Color color)
    {
        text = T(text);
        float width = Mathf.Min(Screen.width - 20, captionCue.CalcSize(new GUIContent(text)).x + 42);
        float textWidth = width - 24;
        float height = Mathf.Ceil(captionCue.CalcHeight(new GUIContent(text), textWidth)) + 14;
        var rect = new Rect(centerX - width * .5f, centerY - height * .5f, width, height);
        TintTexture(rect, captionShade, CaptionInk);
        ShadowLabel(new Rect(rect.x + 12, rect.y + 7, textWidth, height - 14), text, captionCue, color);
        return rect;
    }
    Rect DrawCaption(string speaker, string text, float bottom, int actionRows = 0, float actionRowHeight = 0, bool scrollable = false)
    {
        speaker = T(speaker); text = T(text);
        float panelWidth = Mathf.Min(Screen.width * .92f, captionBody.fontSize * 33);
        float padding = Mathf.Clamp(panelWidth * .075f, 12, 70), lineWidth = panelWidth - 2 * padding;
        float fullHeight = Mathf.Ceil(captionBody.CalcHeight(new GUIContent(text), lineWidth - (scrollable ? 24 : 0))) + 4;
        float speakerHeight = string.IsNullOrEmpty(speaker) ? 0 : captionSpeaker.lineHeight + 5;
        float rowHeight = actionRowHeight > 0 ? actionRowHeight : CaptionButtonHeight;
        float actionHeight = actionRows == 0 ? 0 : actionRows * rowHeight + (actionRows - 1) * 7 + 13;
        float available = Mathf.Max(80, Screen.height - bottom - 76 - 30 - speakerHeight - actionHeight);
        float lineHeight = scrollable ? Mathf.Min(fullHeight, available) : fullHeight;
        float panelHeight = 30 + speakerHeight + lineHeight + actionHeight;
        var panel = new Rect((Screen.width - panelWidth) * .5f, Screen.height - bottom - panelHeight, panelWidth, panelHeight);
        TintTexture(panel, captionShade, CaptionInk);
        if (speakerHeight > 0)
        {
            var name = new Rect(panel.x + padding, panel.y + 13, lineWidth, speakerHeight);
            float halfName = captionSpeaker.CalcSize(new GUIContent(speaker)).x * .5f;
            float rule = Mathf.Clamp(lineWidth * .065f, 14, 46);
            float left = name.center.x - halfName - 12, right = name.center.x + halfName + 12;
            var softGold = new Color(CaptionGold.r, CaptionGold.g, CaptionGold.b, .57f);
            if (left - rule > name.x)
            {
                Fill(new Rect(left - rule, name.center.y, rule, 1), softGold);
                Fill(new Rect(right, name.center.y, rule, 1), softGold);
            }
            ShadowLabel(name, speaker, captionSpeaker, CaptionGold);
        }
        var body = new Rect(panel.x + padding, panel.y + 15 + speakerHeight, lineWidth, lineHeight);
        if (scrollable && fullHeight > lineHeight + .5f)
        {
            scroll = GUI.BeginScrollView(body, scroll, new Rect(0, 0, lineWidth - 24, fullHeight), false, true);
            ShadowLabel(new Rect(0, 0, lineWidth - 24, fullHeight), text, captionBody, Ivory);
            GUI.EndScrollView();
        }
        else ShadowLabel(body, text, captionBody, Ivory);
        return new Rect(body.x, body.yMax + 13, body.width, Mathf.Max(0, actionHeight - 13));
    }
    bool DrawCaptionButton(Rect rect, string label)
    {
        label = T(label);
        bool hovered = GUI.enabled && rect.Contains(Event.current.mousePosition);
        var border = new Color(CaptionGold.r, CaptionGold.g, CaptionGold.b, hovered ? .85f : .44f);
        Fill(rect, hovered ? new Color(.18f, .12f, .08f, .96f) : new Color(.04f, .027f, .023f, .83f));
        Fill(new Rect(rect.x, rect.y, rect.width, 1), border);
        Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), border);
        Font old = captionButton.font; captionButton.font = FontFor(label, old);
        bool result = GUI.Button(rect, label, captionButton); captionButton.font = old;
        return result;
    }
    void DrawChapterPage()
    {
        var story = Chapter.Story;
        bool narrative = story.IsModal;
        string title, text;
        string[] choices;
        if (narrative) { title = story.Title; text = story.Text; choices = story.Choices; }
        else if (Chapter.Boundary != null)
        {
            bool complete = Chapter.Boundary == "throne";
            title = complete ? "Broken Faith" : Chapter.Boundary == "bell" ? "The bell tower" : "The ritual hall";
            text = complete ? "The sanctum guardian has fallen. You carry Elias's confession and the knowledge of the mist to the throne room. Your chapel progress has been saved." : "This route leads to the adjacent chapter. Your progress in the chapel has been saved.";
            choices = complete ? new[] { "Return to the chapel", "Replay chapter…" } : new[] { "Return to the chapel" };
        }
        else
        {
            title = "Hunter's field guide";
            text = ControlGuide();
            choices = new[] { "Resume", "Chapter map", "Field journal", L("Skill guide", "技能说明"), "Restart chapter…", "Quit to desktop" };
        }
        title = T(title); text = T(text);
        string page = title + text + Room06Localization.Language;
        if (lastPage != page) { scroll = Vector2.zero; lastPage = page; }
        int columns = Screen.width < 565 || choices.Length == 1 ? 1 : 2;
        int rows = Mathf.CeilToInt(choices.Length / (float)columns);
        float panelWidth = Mathf.Min(Screen.width * .92f, captionBody.fontSize * 33);
        float available = panelWidth - 2 * Mathf.Clamp(panelWidth * .075f, 12, 70);
        float buttonWidth = Mathf.Min(CaptionButtonWidth, (available - (columns - 1) * 14) / columns);
        float buttonHeight = CaptionButtonHeight;
        var labels = new string[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            labels[i] = (narrative ? choices.Length == 1 ? "E  ·  " : (i + 1) + "  ·  " : "") + T(choices[i]);
            buttonHeight = Mathf.Max(buttonHeight, captionButton.CalcHeight(new GUIContent(labels[i]), buttonWidth - 12) + 12);
        }
        Rect actions = DrawCaption(title, text, CaptionInset, rows, buttonHeight, true);
        for (int i = 0; i < choices.Length; i++)
        {
            int row = i / columns, column = i % columns;
            int inRow = Mathf.Min(columns, choices.Length - row * columns);
            float rowWidth = inRow * buttonWidth + (inRow - 1) * 14;
            var rect = new Rect(actions.center.x - rowWidth * .5f + column * (buttonWidth + 14), actions.y + row * (buttonHeight + 7), buttonWidth, buttonHeight);
            if (!DrawCaptionButton(rect, labels[i])) continue;
            if (narrative) Chapter.Choose(i);
            else if (Chapter.Boundary != null) { if (i == 0) Chapter.Resume(); else Chapter.RestartPrompt(); }
            else if (i == 0) Chapter.Resume();
            else if (i == 1) Chapter.OpenMap();
            else if (i == 2) Chapter.OpenJournal();
            else if (i == 3) Chapter.OpenLoadout();
            else if (i == 4) Chapter.RestartPrompt();
            else Chapter.Quit();
            break;
        }
        DrawLanguage();
    }
    void DrawLanguage()
    {
        float h = CaptionButtonHeight, w = Mathf.Max(100, 132 * HudScale), right = Screen.width - 20;
        if (DrawCaptionButton(new Rect(right - w * 2 - 8, 15, w, h), "简体中文")) Room06Localization.SetLanguage(true);
        if (DrawCaptionButton(new Rect(right - w, 15, w, h), "English")) Room06Localization.SetLanguage(false);
    }
    void DrawMap()
    {
        float s = HudScale, w = Mathf.Min(Screen.width - 60 * s, 1080 * s), h = Mathf.Min(Screen.height - 110 * s, 740 * s);
        var panel = new Rect((Screen.width - w) * .5f, (Screen.height - h) * .5f, w, h);
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.015f, .019f, .025f, .80f));
        TintTexture(panel, captionShade, CaptionInk);
        ShadowLabel(new Rect(panel.x + 28 * s, panel.y + 10 * s, w - 56 * s, 44 * s), "Chapter map", captionSpeaker, CaptionGold);
        var map = new Rect(panel.x + 30 * s, panel.y + 82 * s, w * .56f, h - 140 * s);
        float unit = Mathf.Min(map.width / 64, map.height / 92);
        Vector2 Project(float x, float z) => new Vector2(map.center.x + x * unit, map.center.y - (z + 2) * unit);
        Rect Area(float x, float z, float sx, float sz) { var p = Project(x, z); return new Rect(p.x - sx * unit / 2, p.y - sz * unit / 2, sx * unit, sz * unit); }
        void Zone(float x, float z, float sx, float sz, int encounter)
        {
            var r = Area(x, z, sx, sz);
            Fill(r, Chapter.Story.IsEncounterCleared(encounter) ? new Color(.16f, .25f, .24f) : new Color(.19f, .18f, .18f));
            Fill(new Rect(r.x, r.y, r.width, 1), Gold * .6f);
            if (z != 0) ShadowLabel(new Rect(r.center.x - 14 * s, r.center.y - 14 * s, 28 * s, 28 * s), encounter.ToString(), captionButton, Gold);
        }
        Zone(0, -31, 20, 30, 1); Zone(0, 0, 16, 32, 1);
        Zone(-20, -2, 24, 18, 2); Zone(20, -2, 24, 18, 3); Zone(0, 29, 24, 26, 4);
        Fill(Area(0, 8, 6, .7f), Chapter.Story.State.sealBroken ? Steel : Blood);
        var player = Project(Chapter.Hunter.position.x, Chapter.Hunter.position.z);
        Fill(new Rect(player.x - 5 * s, player.y - 5 * s, 10 * s, 10 * s), Ivory);
        foreach (var id in new[] { "record", "training", "archive", "vestry", "checkpoint", "cacheWest", "cacheSouth" })
        {
            var target = Chapter.World.Target(id); if (!target) continue;
            var point = Project(target.position.x, target.position.z);
            Fill(new Rect(point.x - 2 * s, point.y - 2 * s, 4 * s, 4 * s), Gold);
        }
        ShadowLabel(new Rect(map.x, map.y - 25 * s, map.width, 25 * s), "North / Throne Room", captionButton, Ivory);
        float tx = panel.x + w * .64f, tw = w * .32f, ty = panel.y + 80 * s;
        var label = new GUIStyle(captionButton) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal };
        ShadowLabel(new Rect(tx, ty, tw, 90 * s), Chapter.Story.Objective, label, Ivory); ty += 104 * s;
        string[] names = { "South forecourt", "West archive", "East vestry", "Inner sanctum" };
        for (int i = 0; i < 4; i++)
        {
            bool done = Chapter.Story.IsEncounterCleared(i + 1);
            ShadowLabel(new Rect(tx, ty, tw, 28 * s), (i + 1) + "  " + T(names[i]), label, Ivory);
            ShadowLabel(new Rect(tx, ty + 29 * s, tw, 24 * s), done ? "Cleared" : "Uncleared", label, done ? Steel : Gold);
            ty += 76 * s;
        }
        ShadowLabel(new Rect(map.x, panel.yMax - 46 * s, map.width, 25 * s), "You are here", captionButton, Ivory);
        if (DrawCaptionButton(new Rect(tx, panel.yMax - 58 * s, tw, CaptionButtonHeight), "Return to game")) Chapter.Resume();
        DrawLanguage();
    }
    void CreateShades()
    {
        const int size = 96;
        edgeShade = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = Mathf.Abs(2f * x / (size - 1) - 1), v = Mathf.Abs(2f * y / (size - 1) - 1);
            float distance = Mathf.Sqrt(.62f * u * u + v * v);
            float alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.57f, 1.22f, distance));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
        }
        edgeShade.SetPixels32(pixels); edgeShade.Apply(false, true);
        const int captionWidth = 96, captionHeight = 24;
        captionShade = new Texture2D(captionWidth, captionHeight, TextureFormat.RGBA32, false) { name = "Caption edge fade", wrapMode = TextureWrapMode.Clamp };
        pixels = new Color32[captionWidth * captionHeight];
        for (int y = 0; y < captionHeight; y++)
        for (int x = 0; x < captionWidth; x++)
        {
            float edgeX = Mathf.Min(x, captionWidth - x - 1f) / 15, edgeY = Mathf.Min(y, captionHeight - y - 1f) / 5;
            pixels[y * captionWidth + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, edgeX) * Mathf.SmoothStep(0, 1, edgeY)));
        }
        captionShade.SetPixels32(pixels); captionShade.Apply(false, true);
    }
    void OnDestroy()
    {
        if (edgeShade) Destroy(edgeShade);
        if (captionShade) Destroy(captionShade);
    }
}
