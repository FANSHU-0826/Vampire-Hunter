using UnityEngine;

// Chapter presentation and session-only conversation progress.
public partial class PrologueNarrative : MonoBehaviour
{
    public static PrologueNarrative Instance;
    public static bool BlocksInput => DemoChapterLauncher.IsOpen || DemoGameplayGate.InputBlocked || DemoPauseMenu.BlocksInput || CinematicChapterReveal.IsPlaying || PrologueCastleReveal.BlocksInput || FieldNotesJournal.BlocksInput || (Instance && (Instance.panel != 0 || Time.frameCount <= Instance.blockFrame));
    int panel, topic = -1, line, blockFrame;
    bool[] heard = new bool[3];
    bool emblemAtConversation;
    int[] nextLine = new int[3];
    float previousScale, introAt;
    Vector2 scroll;
    DemoInvestigation investigation;
    DemoPrologueFlow flow;
    string[][] words;
    void Awake() { Instance = this; if(!GetComponent<PrologueHud>()) gameObject.AddComponent<PrologueHud>(); investigation = GetComponent<DemoInvestigation>(); flow = GetComponent<DemoPrologueFlow>(); introAt = float.PositiveInfinity; if(!GetComponent<CinematicChapterReveal>())gameObject.AddComponent<CinematicChapterReveal>(); }
    public void BeginOpeningContext(){introAt=Time.unscaledTime;}
    void OnDisable()
    {
        Close();
        if (Instance == this) Instance = null;
    }

    void OnEnable() => Instance = this;

    void OnDestroy()
    {
        portrait?.Dispose();
        obtainedImage?.Dispose();
    }
    void Update()
    {
        if(DemoPauseMenu.BlocksInput || CinematicChapterReveal.IsPlaying || PrologueCastleReveal.BlocksInput)return;
        UpdateWorldPrompt();
        if(EvidenceInspection.IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape) && panel != 0) Close();
        if (panel == 1 && Time.frameCount > blockFrame) ReadConversationInput();

    }
    void Open(int value)
    {
        if(value==2){FieldNotesJournal.Ensure().Open();return;}
        if(panel != 0 || EvidenceInspection.IsOpen || FieldNotesJournal.IsOpen) return;
        GetComponent<DemoMovement>().TakeManualControl();
        previousScale = Time.timeScale; panel = value; scroll = Vector2.zero;
        if(value != 1) Time.timeScale = 0;
    }
    void Close()
    {
        if (panel == 0) return;
        if (panel == 1) EndConversation();
        else Time.timeScale = previousScale;
        panel = 0;
        blockFrame = Time.frameCount + 1;
    }

    public void Witness() => SpeakToWitness(null);

    internal void SpeakToWitness(DemoInteractable witness)
    {
        if (CinematicChapterReveal.IsPlaying || conversationOpen) return;
        Open(1);
        if (panel != 1) return;
        emblemAtConversation = investigation.HasEvidence;
        words = CourtyardText.Chinese ? new [] {
            new[] { "Witness|你是教团派来的吗？你们可算派人来了。", "You|告诉我事情是怎么开始的。", "Witness|起初是松林路上的行商失踪，大家还以为他们只是因为暴风雨折返了。直到铁匠家的男孩去井边打水再也没回来。", "You|昨晚发生了什么？", "Witness|栅栏外传来木头断裂的响声。等我摸到大门附近时，灯笼已经灭了，鹅卵石地上湿滑一片。我死死贴在墙后屏住呼吸。", "You|幸好你躲起来了，不然也活不到现在。你在那儿看到了什么？" },
            new[] { "You|他们往哪边去了？", "Witness|向东。穿过旧仓库，顺着松林小路往城堡方向上去了。", "You|来了多少个？", "Witness|没数清。黑暗里有个佝偻的影子，抓着我们一个人的靴子往外拖，连栅栏都没能拦住它。", "You|他们发出声音了吗？", "Witness|最初一声惨叫后就没了动静。我在沟里看不清脸，只听见重物在石头上拖拽的摩擦声，直到消失在树林里。" },
            new[] { "You|当时路上还有别人和他们在一起。", "Witness|有个穿防水斗篷的男人，衣摆裁得和你很像。两个那种怪物正蹲在推车旁，我本以为他会拔剑。", "You|然后呢？", "Witness|没有打起来。那些怪物从车辙旁退开，安静得像猎犬一样让他从中间走了过去。", emblemAtConversation ? "You|他胸前是不是戴着银质十字章——就像这枚？" : "You|你看清他的脸了吗？", emblemAtConversation ? "Witness|栅栏边太黑了，他也没把灯笼挑亮。可能是银的，也可能是锡的。" : "Witness|没有。兜帽拉得很低，背对着墙，径直从它们中间穿过往山脊去了。", emblemAtConversation ? "You|这是埃利亚斯的随身信物。就算不是他本人，也一定有人在血迹开始的地方掉了这东西。" : "You|单凭一件防水斗篷说明不了什么，这雨夜里谁都可能穿。", "Witness|信不信由你，我只知道自己亲眼所见。", "You|也许他是想不惊动守卫混进去。不管怎样，线索都指向山上。" }
        } : new [] {
            new[] { "Witness|You from the Order? Took you long enough to send someone.", "You|Tell me how it started.", "Witness|First it was peddlers on the pine road. Folk told themselves they'd turned back for the storm. Then the blacksmith's boy didn't come home from the well.", "You|And last night?", "Witness|Timber cracked out by the fence. By the time I crept past the gate, the lantern was out and the cobbles were slick. I pressed flat behind the wall and held my breath.", "You|You'd be dead if you hadn't. What did you see from there?" },
            new[] { "You|Which way did they go?", "Witness|East. Past the old storehouse and up into the pines, toward the castle.", "You|How many took them?", "Witness|Didn't count. Something hunched over in the dark, dragging one of ours by the boots. Never even slowed for the fence.", "You|Did they make a sound?", "Witness|Not after the first cry. Couldn't see a face from the ditch—just the scrape on the stones till the trees swallowed it." },
            new[] { "You|Someone else was on the road with them.", "Witness|A man in a waxed cloak, cut like yours. Two of those things were crouched by the cart. I waited for steel to come out.", "You|And?", "Witness|Nothing. They backed off the wheel-rut and let him pass between them, quiet as dogs.", emblemAtConversation ? "You|Did he wear a silver cross on his chest—like this?" : "You|Did you catch his face at all?", emblemAtConversation ? "Witness|Too dark by the fence, and he never turned his lamp up. Could've been silver, could've been tin." : "Witness|No. Hood up, back to the wall. Just walked right past them toward the ridge.", emblemAtConversation ? "You|Elias carried this. Even if it wasn't him, someone dropped it right where the blood starts." : "You|A waxed cloak doesn't name a man. Anyone could wear one in this rain.", "Witness|Believe what you like. I know what my own eyes saw.", "You|Maybe he was trying to get inside without a fight. Either way, the trail goes up the hill." }
        };
        topic = -1;
        BeginConversation(witness);
        blockFrame = Time.frameCount + 1;
    }
    public void ToggleNotes() { FieldNotesJournal.Ensure().Toggle(); }
    public bool HasPanel => panel != 0;
    public void Mentor() { Open(3); }
    bool Button(string label) { return GUILayout.Button(label, GUILayout.Height(38)); }
    void OnGUI()
    {
        if(CinematicChapterReveal.IsPlaying||PrologueCastleReveal.IsPlaying||FieldNotesJournal.IsOpen)return;
        if(EvidenceInspection.IsOpen){var saved=GUI.matrix;int savedDepth=GUI.depth;GUI.depth=-15;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/2048f,Screen.width/2048f,1));DrawPickup();GUI.matrix=saved;GUI.depth=savedDepth;return;}
        if(panel==1){var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;GUI.depth=-20;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/2048f,Screen.width/2048f,1));DrawConversation();GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;return;}
        var pickupMatrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/2048f,Screen.width/2048f,1));DrawPickup();GUI.matrix=pickupMatrix;
        DemoUiStyle.Apply();
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width/1280f, Screen.height/720f, 1));
        GUIStyle body = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
        if(panel == 0)
        {
            // Field notes entry is drawn by PrologueHud.
            float age = Time.unscaledTime - introAt;
            if(age >= 0 && age < 10 && flow.Current == DemoPrologueFlow.Stage.Investigate)
            {
                string text = age < 5
                    ? CourtyardText.Get("Three villages lost people before the Order sent me out here.", "已有三个村庄的人失踪，教团才派我前来调查。")
                    : CourtyardText.Get("Elias took this road in the autumn. Not a word since.", "埃利亚斯秋天走过这条路，自那以后便音讯全无。");
                GUI.Label(new Rect(240, 610, 800, 65), text, StoryUi.Text(22,true));
            }
        }
        else
        {
            Rect area = new Rect(200, 100, 880, 570);
            GUI.Box(area, ""); GUILayout.BeginArea(new Rect(area.x+24,area.y+18,area.width-48,area.height-36));
            scroll = GUILayout.BeginScrollView(scroll);
            if(panel == 3)
            {
                GUILayout.Label(CourtyardText.Get("ELIAS'S TRAIL MARK", "埃利亚斯的追踪刻记"),body);
                GUILayout.Label(CourtyardText.Get("Three slanted notches, cut deep with a narrow blade and rubbed with pine ash. Elias drilled that sign into me before my first winter hunt.", "三道斜向刻痕，由窄刃深切并抹上松灰。埃利亚斯在我第一次冬猎前就反复教过我这个暗号。"),body);
                GUILayout.Label(CourtyardText.Get("The drag marks end near the ridge, right where his sign picks up—pointing straight at the castle gates.", "拖拽痕迹在山脊附近中断，而他的刻记正好接上——直指城堡大门。"),body);
                GUILayout.Label(CourtyardText.Get("If he's still behind those walls, I want the truth from his own mouth.", "如果他还在那堵高墙之后，我要亲口问出真相。"),body);
                if(Button(CourtyardText.Get("Head for the castle", "前往城堡"))) { Close(); flow.FinishMentorStory(); }
            }
            GUILayout.EndScrollView();
            if(panel != 0 && Button(CourtyardText.Get("Back [Esc]", "返回 [Esc]"))) Close();
            GUILayout.EndArea();
        }
        GUI.matrix = old;
    }
}
