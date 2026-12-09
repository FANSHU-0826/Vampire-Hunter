using UnityEngine;

// Reference artwork uses a 2048px-wide viewport; white margins are not game content.
public sealed class PrologueHud : MonoBehaviour
{
    DemoHealth health;
    DemoPrologueFlow flow;
    DemoMovement movement;
    CourtyardPresentation courtyard;
    VampireCombatTest.FormalCombat combat;
    Texture2D shade;
    GUIStyle text, small, centered, skillTitle, skillStatus, textChinese, smallChinese;
    static readonly Color Ivory = new Color(.87f,.86f,.81f);
    static readonly Color Gold = new Color(.66f,.58f,.39f);
    static readonly Color BrightGold = new Color(.88f,.74f,.42f);
    void Awake()
    {
        health=GetComponent<DemoHealth>(); flow=GetComponent<DemoPrologueFlow>(); movement=GetComponent<DemoMovement>();
        shade=new Texture2D(1,128,TextureFormat.RGBA32,false); shade.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<128;y++) shade.SetPixel(0,y,new Color(0,0,0,.52f*Mathf.Pow(y/127f,1.7f)));
        shade.Apply();
    }
    void OnDestroy(){if(shade)Destroy(shade);}
    internal void UseCourtyardCopy(CourtyardPresentation presentation) => courtyard = presentation;
    static void Bar(Rect r,Color c){GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
    static void Line(Vector2 a,Vector2 b,Color color,float width=1)
    {
        var saved=GUI.matrix; Vector2 d=b-a; GUI.matrix=saved*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg),Vector3.one);Bar(new Rect(0,0,d.magnitude,width),color);GUI.matrix=saved;
    }
    void Book(float x,float y)
    {
        Color c=Ivory;
        Line(new Vector2(x,y+2),new Vector2(x+11,y),c,1.5f);Line(new Vector2(x+11,y),new Vector2(x+13,y+3),c,1.5f);
        Line(new Vector2(x+13,y+3),new Vector2(x+24,y),c,1.5f);Line(new Vector2(x+24,y),new Vector2(x+24,y+18),c,1.5f);
        Line(new Vector2(x+24,y+18),new Vector2(x+13,y+21),c,1.5f);Line(new Vector2(x+13,y+21),new Vector2(x,y+19),c,1.5f);
        Line(new Vector2(x,y+19),new Vector2(x,y+2),c,1.5f);Line(new Vector2(x+13,y+3),new Vector2(x+13,y+21),c,1.5f);
    }
    void OnGUI()
    {
        if(CinematicChapterReveal.IsPlaying || PrologueCastleReveal.IsPlaying)return;
        if(FieldNotesJournal.IsOpen || FieldNotesJournal.IsClosing || EvidenceInspection.IsOpen)return;
        if(courtyard && !courtyard.ShowsHud) return;
        if(PrologueNarrative.Instance && PrologueNarrative.Instance.HasPanel) return;
        var matrix=GUI.matrix;var tint=GUI.color;var depth=GUI.depth;
        GUI.depth=-5;float scale=Screen.width/2048f;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label){font=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Liberation Serif"},20),fontSize=20,normal={textColor=Ivory},padding=new RectOffset(0,0,0,0)};
            small=new GUIStyle(text){fontSize=15,normal={textColor=new Color(.64f,.63f,.58f)}};
            centered=new GUIStyle(small){alignment=TextAnchor.UpperCenter,fontSize=16};
            skillTitle=new GUIStyle(text){fontSize=15,normal={textColor=Ivory}};
            skillStatus=new GUIStyle(small){fontSize=14,normal={textColor=BrightGold}};
        }
        GUI.DrawTexture(new Rect(0,0,2048,190),shade);
        Bar(new Rect(59,41,23,4),Ivory);Bar(new Rect(68.5f,31.5f,4,23),Ivory);
        GUIStyle mainText = courtyard ? courtyard.TextStyle(text) : (CourtyardText.Chinese && CourtyardText.ChineseFont ? (textChinese ?? (textChinese = new GUIStyle(text) { font = CourtyardText.ChineseFont })) : text);
        GUIStyle smallText = courtyard ? courtyard.TextStyle(small) : (CourtyardText.Chinese && CourtyardText.ChineseFont ? (smallChinese ?? (smallChinese = new GUIStyle(small) { font = CourtyardText.ChineseFont })) : small);
        GUI.Label(new Rect(97,30,180,28),CourtyardText.Get("HP ","生命 ")+health.Health+" / "+health.maxHealth,mainText);
        Bar(new Rect(234,41,170,5),new Color(.19f,.07f,.08f));
        Bar(new Rect(234,41,170*Mathf.Clamp01((float)health.Health/health.maxHealth),5),new Color(.55f,.12f,.15f));
        Bar(new Rect(56,93,2,53),Gold);
        GUI.Label(new Rect(81,96,200,24),CourtyardText.Get("O B J E C T I V E","当 前 目 标"),smallText);
        string objective=courtyard ? courtyard.ObjectiveText : flow.Current==DemoPrologueFlow.Stage.Investigate?CourtyardText.Get("Search the village and question the survivor","搜查村庄并询问幸存者"):flow.Current==DemoPrologueFlow.Stage.Hunt?CourtyardText.Get("Clear the creature on the forest road","清除林间小路上的怪物"):flow.Current==DemoPrologueFlow.Stage.MentorClue?(flow.UsesCastleReveal ? CourtyardText.Get("Follow the trail to the ridge","沿小径前往山脊") : CourtyardText.Get("Check the stone mark at the ridge","查看山脊石碑上的痕迹")):(movement.UsesOrbitControls?CourtyardText.Get("Follow the ridge road to the castle gates","沿山脊道路前往城堡大门"):CourtyardText.Get("Follow the trail onward","继续沿小径前进"));
        GUI.Label(new Rect(81,121,650,32),objective,mainText);
        // North is world +Z. Tick positions track the view direction, not the character's movement.
        float heading=movement.viewCamera?movement.viewCamera.transform.eulerAngles.y:0;
        Bar(new Rect(747,51,554,1),new Color(.57f,.51f,.38f,.65f));
        string[] labels = CourtyardText.Chinese ? new[]{"北","东北","东","东南","南","西南","西","西北"} : new[]{"N","NE","E","SE","S","SW","W","NW"};
        for(int i=0;i<32;i++)
        {
            float delta=Mathf.DeltaAngle(heading,i*11.25f);if(Mathf.Abs(delta)>115)continue;
            float x=1026+delta*(424f/180f);bool major=i%4==0;
            Bar(new Rect(x,major?44:46,1,major?8:6),new Color(.66f,.60f,.47f,.65f));
            if(major)GUI.Label(new Rect(x-25,27,50,24),labels[i/4],centered);
        }
        var journal = FieldNotesJournal.Ensure();
        if (journal.HasAnyDeductionReady)
        {
            var badge = new Rect(1686, 29, 122, 28);
            Bar(badge, new Color(.14f, .095f, .03f, .90f));
            Bar(new Rect(badge.x, badge.y, badge.width, 1), Gold);
            Bar(new Rect(badge.x, badge.yMax - 1, badge.width, 1), Gold);
            GUIStyle badgeStyle = courtyard ? courtyard.TextStyle(skillStatus) : skillStatus;
            badgeStyle.normal.textColor = BrightGold;
            badgeStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(badge, CourtyardText.Get("DEDUCE", "可推理"), badgeStyle);
            badgeStyle.alignment = TextAnchor.UpperLeft;
        }
        else if (journal.UnreadCount > 0)
        {
            GUIStyle unreadStyle = courtyard ? courtyard.TextStyle(skillStatus) : skillStatus;
            unreadStyle.normal.textColor = BrightGold;
            unreadStyle.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(1710, 30, 98, 28), $"◆ {journal.UnreadCount}", unreadStyle);
            unreadStyle.alignment = TextAnchor.UpperLeft;
        }
        Book(1823,33);GUI.Label(new Rect(1866,30,175,30),CourtyardText.Get("Field Notes [J]","调查日志 [J]"),mainText);
        if(GUI.Button(new Rect(1812,20,218,48),GUIContent.none,GUIStyle.none))journal.Toggle();
        if (movement.UsesOrbitControls || courtyard)
        {
            float bottom = Screen.height / scale - 42f;
            GUI.Label(new Rect(58, bottom, 1200, 28),
                courtyard ? courtyard.ControlText : movement.MouseLookActive
                    ? CourtyardText.Get("LMB Strike   Hold RMB Guard   Space Dodge   R Combo   F Sword   T Torch   MMB Lock   E Interact", "左键 攻击   长按右键 防御   空格 翻滚   R 重击   F 收拔剑   T 火把   中键 锁定   E 交互")
                    : CourtyardText.Get("Click or Tab to look     WASD  Move     E  Interact     T  Torch     J  Field Notes     Esc  Pause", "点击或 Tab 转动视角   WASD 移动   E 交互   T 火把   J 调查日志   Esc 暂停"),
                smallText);
        }
        if (!EvidenceInspection.IsOpen && !DemoPauseMenu.IsOpen)
            DrawSkillSlots(Screen.height / scale);
        GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;
    }

    void DrawSkillSlots(float virtualHeight)
    {
        var activeCombat = combat ? combat : (combat = GetComponent<VampireCombatTest.FormalCombat>());
        var chapter = courtyard ? courtyard.GetComponent<CourtyardChapter>() : null;
        bool holyUnlocked = activeCombat ? activeCombat.HolyWaterUnlocked : chapter && chapter.HolyWaterUnlocked;
        bool dashUnlocked = activeCombat ? activeCombat.SilverDashUnlocked : chapter && chapter.SilverDashUnlocked;
        if (!holyUnlocked && !dashUnlocked) return;

        float holyCd = activeCombat ? activeCombat.HolyWaterCooldown : chapter ? chapter.HolyCooldown : 0f;
        float dashCd = activeCombat ? activeCombat.SilverDashCooldown : chapter ? chapter.SilverCooldown : 0f;
        const float slotWidth = 228f, slotHeight = 56f, gap = 14f;
        float y = virtualHeight - 86f;
        float x = 2048f - 58f - slotWidth;

        if (dashUnlocked)
        {
            DrawSkillSlot(new Rect(x, y, slotWidth, slotHeight),
                CourtyardText.Get("C  ·  SILVER DASH", "C  ·  银光冲刺"),
                dashCd, VampireCombatTest.CombatFighter.SilverDashCooldownDuration);
            x -= slotWidth + gap;
        }
        if (holyUnlocked)
        {
            DrawSkillSlot(new Rect(x, y, slotWidth, slotHeight),
                CourtyardText.Get("Q  ·  HOLY WATER", "Q  ·  圣水"),
                holyCd, VampireCombatTest.CombatFighter.HolyWaterCooldownDuration);
        }
    }

    void DrawSkillSlot(Rect rect, string label, float cooldown, float maxCooldown)
    {
        bool ready = cooldown <= .01f;
        Bar(rect, new Color(.012f, .010f, .008f, .86f));
        Color border = ready ? new Color(.66f, .58f, .39f, .85f) : new Color(.32f, .29f, .23f, .65f);
        Bar(new Rect(rect.x, rect.y, rect.width, 1f), border);
        Bar(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), border);
        Bar(new Rect(rect.x, rect.y, 1f, rect.height), border);
        Bar(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), border);
        Bar(new Rect(rect.x + 1f, rect.y + 8f, 3f, rect.height - 16f), ready ? BrightGold : new Color(.36f, .33f, .27f));

        if (!ready && maxCooldown > .01f)
        {
            float progress = 1f - Mathf.Clamp01(cooldown / maxCooldown);
            Bar(new Rect(rect.x + 1f, rect.yMax - 4f, (rect.width - 2f) * progress, 3f), Gold);
        }

        GUIStyle labelStyle = courtyard ? courtyard.TextStyle(skillTitle) : skillTitle;
        labelStyle.normal.textColor = ready ? Ivory : new Color(.62f, .60f, .55f);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 7f, rect.width - 20f, 22f), label, labelStyle);

        GUIStyle statusStyle = courtyard ? courtyard.TextStyle(skillStatus) : skillStatus;
        statusStyle.normal.textColor = ready ? BrightGold : new Color(.64f, .63f, .58f);
        string statusText = ready ? CourtyardText.Get("READY", "就绪") : $"{cooldown:0.0} s";
        GUI.Label(new Rect(rect.x + 14f, rect.y + 30f, rect.width - 20f, 20f), statusText, statusStyle);
    }
}
