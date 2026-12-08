using UnityEngine;

// Unified Prologue / Courtyard HUD chrome (2048px reference viewport) shared across all chapters.
public static class ChapterHudRenderer
{
    public static readonly Color Ivory = new Color(.87f, .86f, .81f);
    public static readonly Color Gold = new Color(.66f, .58f, .39f);
    public static readonly Color BrightGold = new Color(.88f, .74f, .42f);
    public static readonly Color Muted = new Color(.64f, .63f, .58f);

    static Texture2D shade;
    static GUIStyle textStyle, smallStyle, centeredStyle, skillTitleStyle, skillStatusStyle;

    public struct ResourceMeter
    {
        public string Label;
        public float Fraction;
        public Color Fill;
        public Color Track;
    }

    public struct SkillCard
    {
        public string Label;
        public float Cooldown;
        public float MaxCooldown;
        public string ReadyText;
        public bool Available;
    }

    static void EnsureResources()
    {
        if (!shade)
        {
            shade = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                shade.SetPixel(0, y, new Color(0, 0, 0, .52f * Mathf.Pow(y / 127f, 1.7f)));
            shade.Apply();
        }
        if (textStyle == null)
        {
            Font f = CourtyardText.Chinese && CourtyardText.ChineseFont
                ? CourtyardText.ChineseFont
                : Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Liberation Serif" }, 20);
            textStyle = new GUIStyle(GUI.skin.label)
            {
                font = f, fontSize = 20, normal = { textColor = Ivory }, padding = new RectOffset(0, 0, 0, 0)
            };
            smallStyle = new GUIStyle(textStyle) { fontSize = 15, normal = { textColor = Muted } };
            centeredStyle = new GUIStyle(smallStyle) { alignment = TextAnchor.UpperCenter, fontSize = 16 };
            skillTitleStyle = new GUIStyle(textStyle) { fontSize = 15, normal = { textColor = Ivory } };
            skillStatusStyle = new GUIStyle(smallStyle) { fontSize = 14, normal = { textColor = BrightGold } };
        }
        else if (CourtyardText.Chinese && CourtyardText.ChineseFont && textStyle.font != CourtyardText.ChineseFont)
        {
            textStyle.font = smallStyle.font = centeredStyle.font = skillTitleStyle.font = skillStatusStyle.font = CourtyardText.ChineseFont;
        }
    }

    public static void Bar(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Line(Vector2 a, Vector2 b, Color color, float width = 1f)
    {
        Matrix4x4 saved = GUI.matrix;
        Vector2 d = b - a;
        GUI.matrix = saved * Matrix4x4.TRS(new Vector3(a.x, a.y, 0),
            Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
        Bar(new Rect(0, 0, d.magnitude, width), color);
        GUI.matrix = saved;
    }

    static void DrawBook(float x, float y)
    {
        Color c = Ivory;
        Line(new Vector2(x, y + 2), new Vector2(x + 11, y), c, 1.5f);
        Line(new Vector2(x + 11, y), new Vector2(x + 13, y + 3), c, 1.5f);
        Line(new Vector2(x + 13, y + 3), new Vector2(x + 24, y), c, 1.5f);
        Line(new Vector2(x + 24, y), new Vector2(x + 24, y + 18), c, 1.5f);
        Line(new Vector2(x + 24, y + 18), new Vector2(x + 13, y + 21), c, 1.5f);
        Line(new Vector2(x + 13, y + 21), new Vector2(x, y + 19), c, 1.5f);
        Line(new Vector2(x, y + 19), new Vector2(x, y + 2), c, 1.5f);
        Line(new Vector2(x + 13, y + 3), new Vector2(x + 13, y + 21), c, 1.5f);
    }

    public static void DrawChrome(
        int hp, int maxHp,
        string objective,
        string controlHint,
        float headingYaw,
        ResourceMeter[] extraMeters = null,
        SkillCard[] skills = null,
        string centerNotice = null,
        bool showJournal = true,
        bool hideCompass = false)
    {
        if (FieldNotesJournal.IsOpen || FieldNotesJournal.IsClosing) return;
        EnsureResources();
        Matrix4x4 matrix = GUI.matrix;
        Color tint = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -5;
        float scale = Screen.width / 2048f;
        float virtualHeight = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        GUI.color = Color.white;

        // Top soft gradient shade (no solid boxes)
        GUI.DrawTexture(new Rect(0, 0, 2048, 190), shade);

        // Top-left Health (+ icon, label, 5px bar)
        Bar(new Rect(59, 41, 23, 4), Ivory);
        Bar(new Rect(68.5f, 31.5f, 4, 23), Ivory);
        GUI.Label(new Rect(97, 30, 180, 28), CourtyardText.Get("HP ", "生命 ") + hp + " / " + maxHp, textStyle);
        Bar(new Rect(234, 41, 170, 5), new Color(.19f, .07f, .08f));
        Bar(new Rect(234, 41, 170f * Mathf.Clamp01((float)hp / Mathf.Max(1, maxHp)), 5), new Color(.55f, .12f, .15f));

        // Optional extra meters (Blood / Corruption / Stamina in combat) aligned cleanly beside HP without boxes
        float objectiveTop = 93f;
        if (extraMeters != null && extraMeters.Length > 0)
        {
            float mx = 59f;
            float my = 66f;
            for (int i = 0; i < extraMeters.Length; i++)
            {
                var m = extraMeters[i];
                GUI.Label(new Rect(mx, my - 3f, 130f, 22f), m.Label, smallStyle);
                Bar(new Rect(mx + 128f, my + 7f, 118f, 4f), m.Track);
                Bar(new Rect(mx + 128f, my + 7f, 118f * Mathf.Clamp01(m.Fraction), 4f), m.Fill);
                mx += 270f;
            }
            objectiveTop = 104f;
        }

        // Objective block: thin 2px vertical gold line + header + objective text
        if (!string.IsNullOrEmpty(objective))
        {
            Bar(new Rect(56, objectiveTop, 2, 53), Gold);
            GUI.Label(new Rect(81, objectiveTop + 3f, 260, 24), CourtyardText.Get("O B J E C T I V E", "当 前 目 标"), smallStyle);
            var objStyle = new GUIStyle(textStyle) { wordWrap = true };
            GUI.Label(new Rect(81, objectiveTop + 28f, 680, 56), objective, objStyle);
        }

        // Top-center Compass (identical to PrologueHud)
        if (!hideCompass)
        {
            Bar(new Rect(747, 51, 554, 1), new Color(.57f, .51f, .38f, .65f));
            string[] labels = CourtyardText.Chinese
                ? new[] { "北", "东北", "东", "东南", "南", "西南", "西", "西北" }
                : new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            for (int i = 0; i < 32; i++)
            {
                float delta = Mathf.DeltaAngle(headingYaw, i * 11.25f);
                if (Mathf.Abs(delta) > 115f) continue;
                float x = 1026f + delta * (424f / 180f);
                bool major = i % 4 == 0;
                Bar(new Rect(x, major ? 44 : 46, 1, major ? 8 : 6), new Color(.66f, .60f, .47f, .65f));
                if (major) GUI.Label(new Rect(x - 25, 27, 50, 24), labels[i / 4], centeredStyle);
            }
        }

        // Top-right Journal entry (identical to PrologueHud)
        if (showJournal)
        {
            var journal = FieldNotesJournal.Ensure();
            if (journal.HasAnyDeductionReady)
            {
                var badge = new Rect(1686, 29, 122, 28);
                Bar(badge, new Color(.14f, .095f, .03f, .90f));
                Bar(new Rect(badge.x, badge.y, badge.width, 1), Gold);
                Bar(new Rect(badge.x, badge.yMax - 1, badge.width, 1), Gold);
                var badgeStyle = new GUIStyle(skillStatusStyle) { alignment = TextAnchor.MiddleCenter };
                badgeStyle.normal.textColor = BrightGold;
                GUI.Label(badge, CourtyardText.Get("DEDUCE", "可推理"), badgeStyle);
            }
            else if (journal.UnreadCount > 0)
            {
                var unreadStyle = new GUIStyle(skillStatusStyle) { alignment = TextAnchor.MiddleRight };
                unreadStyle.normal.textColor = BrightGold;
                GUI.Label(new Rect(1710, 30, 98, 28), $"◆ {journal.UnreadCount}", unreadStyle);
            }
            DrawBook(1823, 33);
            const string journalKey = "J";
            GUI.Label(new Rect(1866, 30, 175, 30), CourtyardText.Get($"Field Notes [{journalKey}]", $"调查日志 [{journalKey}]"), textStyle);
            if (GUI.Button(new Rect(1812, 20, 218, 48), GUIContent.none, GUIStyle.none))
                journal.Toggle();
        }

        // Bottom-left control hints (identical to PrologueHud)
        if (!string.IsNullOrEmpty(controlHint))
        {
            float bottom = virtualHeight - 42f;
            GUI.Label(new Rect(58, bottom, 1260, 28), controlHint, smallStyle);
        }

        // Bottom-right dark-gold skill slots (identical to PrologueHud)
        if (skills != null && skills.Length > 0)
        {
            const float slotWidth = 228f, slotHeight = 56f, gap = 14f;
            float y = virtualHeight - 86f;
            float x = 2048f - 58f - slotWidth;
            for (int i = skills.Length - 1; i >= 0; i--)
            {
                DrawSkillSlot(new Rect(x, y, slotWidth, slotHeight), skills[i]);
                x -= slotWidth + gap;
            }
        }

        // Optional toast/notice above bottom bar
        if (!string.IsNullOrEmpty(centerNotice))
        {
            var noticeStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            noticeStyle.fontSize = 22;
            Rect nr = new Rect(324, virtualHeight - 135f, 1400, 44);
            var shadow = new GUIStyle(noticeStyle) { normal = { textColor = new Color(0, 0, 0, .85f) } };
            GUI.Label(new Rect(nr.x + 1.5f, nr.y + 1.5f, nr.width, nr.height), centerNotice, shadow);
            GUI.Label(nr, centerNotice, noticeStyle);
        }

        GUI.matrix = matrix;
        GUI.color = tint;
        GUI.depth = depth;
    }

    public static void DrawSkillSlot(Rect rect, SkillCard card)
    {
        bool ready = card.Available && card.Cooldown <= .01f;
        Bar(rect, new Color(.012f, .010f, .008f, .86f));
        Color border = ready ? new Color(.66f, .58f, .39f, .85f) : new Color(.32f, .29f, .23f, .65f);
        Bar(new Rect(rect.x, rect.y, rect.width, 1f), border);
        Bar(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), border);
        Bar(new Rect(rect.x, rect.y, 1f, rect.height), border);
        Bar(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), border);
        Bar(new Rect(rect.x + 1f, rect.y + 8f, 3f, rect.height - 16f), ready ? BrightGold : new Color(.36f, .33f, .27f));

        if (card.Cooldown > .01f && card.MaxCooldown > .01f)
        {
            float progress = 1f - Mathf.Clamp01(card.Cooldown / card.MaxCooldown);
            Bar(new Rect(rect.x + 1f, rect.yMax - 4f, (rect.width - 2f) * progress, 3f), Gold);
        }

        var lStyle = new GUIStyle(skillTitleStyle) { normal = { textColor = ready ? Ivory : new Color(.62f, .60f, .55f) } };
        GUI.Label(new Rect(rect.x + 14f, rect.y + 7f, rect.width - 20f, 22f), card.Label, lStyle);

        var sStyle = new GUIStyle(skillStatusStyle) { normal = { textColor = ready ? BrightGold : Muted } };
        string statusText = card.Cooldown > .01f ? $"{card.Cooldown:0.0} s" : (card.ReadyText ?? CourtyardText.Get("READY", "就绪"));
        GUI.Label(new Rect(rect.x + 14f, rect.y + 30f, rect.width - 20f, 20f), statusText, sStyle);
    }
}
