using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Session journal is chapter-independent. Explicit new-game resets it; scene changes do not.
public sealed class FieldNotesJournal : MonoBehaviour
{
    public static FieldNotesJournal Instance {get;private set;}
    public static bool IsOpen => Instance && Instance.open;
    public static bool BlocksInput => IsOpen || (Instance && Time.frameCount<=Instance.blockFrame);
    readonly HashSet<string> discovered=new HashSet<string>();
    public bool Concluded {get;private set;}
    public bool WrongAttempt {get;private set;}
    bool open;
    bool wrongCourtyardChoice;
    CourtyardChapter courtyard;
    int blockFrame;
    float savedTime;
    RenderTexture backdrop;
    string selected="mission", feedback="";
    bool investigationExpanded=true,peopleExpanded,placesExpanded;
    Vector2 contentScroll;
    const string Mission="The Order sent me to investigate the missing villagers. Elias Voss, my mentor, vanished while investigating the castle months ago.";
    const string Trail="A severed arm. Blood smeared toward the pines. Someone was dragged from the village. The arm cannot tell me who, or whether anyone survived.";
    const string Cross="The mark Elias wore. It connects him to this place, but does not explain why it was left here.";
    const string Witness="A body dragged past the storehouse, into the pines. A hunter walked among the creatures without being attacked. The witness did not identify him.";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap(){Ensure();}
    public static FieldNotesJournal Ensure()
    {
        if(!Instance){var root=new GameObject("Field Notes / persistent session journal");Instance=root.AddComponent<FieldNotesJournal>();}
        return Instance;
    }
    void Awake(){if(Instance&&Instance!=this){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);discovered.Add("mission");SceneManager.activeSceneChanged+=SceneChanged;}
    void OnDestroy(){if(Instance!=this)return;Close();SceneManager.activeSceneChanged-=SceneChanged;Instance=null;}
    void SceneChanged(Scene before,Scene after){Close();courtyard=null;wrongCourtyardChoice=false;}
    public string[] ExportRecords() { var entries=new string[discovered.Count];discovered.CopyTo(entries);return entries; }
    public void RestoreRecords(string[] entries) { if(entries!=null)foreach(var id in entries)Record(id); }
    public bool Has(string id){return discovered.Contains(id);}
    public void Record(string id){if(!string.IsNullOrEmpty(id))discovered.Add(id);}
    public void NewGame(){Close();discovered.Clear();discovered.Add("mission");Concluded=false;WrongAttempt=false;feedback="";selected="mission";}
    public void Toggle(){if(open)Close();else Open();}
    public void Open()
    {
        if(CourtyardPresentation.BlocksInput||CinematicChapterReveal.IsPlaying||open||EvidenceInspection.IsOpen||(PrologueNarrative.Instance&&PrologueNarrative.Instance.HasPanel))return;
        foreach(var player in FindObjectsOfType<DemoMovement>())player.TakeManualControl();
        courtyard = FindObjectOfType<CourtyardChapter>();
        if (courtyard && courtyard.CanConfirmInvestigation)
        {
            selected = "courtyard";
            contentScroll = Vector2.zero;
        }
        Capture();savedTime=Time.timeScale;Time.timeScale=0;open=true;
    }
    public void Close(){if(!open)return;open=false;Time.timeScale=savedTime;blockFrame=Time.frameCount+1;if(backdrop){backdrop.Release();Destroy(backdrop);backdrop=null;}}
    void Update()
    {
        if(open) {
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.J))Close();
            else if (selected == "courtyard" && courtyard && courtyard.CanConfirmInvestigation)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) ResolveCourtyard(true);
                if (Input.GetKeyDown(KeyCode.Alpha2)) ResolveCourtyard(false);
                if (Input.GetKeyDown(KeyCode.DownArrow)) CycleArticle(1);
                if (Input.GetKeyDown(KeyCode.UpArrow)) CycleArticle(-1);
            }
            else if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.UpArrow))
                CycleArticle(Input.GetKeyDown(KeyCode.UpArrow)?-1:1);
        }
        else if(!CinematicChapterReveal.IsPlaying&&Input.GetKeyDown(KeyCode.J)&&!EvidenceInspection.IsOpen&&(!PrologueNarrative.Instance||!PrologueNarrative.Instance.HasPanel))Open();
    }
    public bool ResolveCourtyard(bool eastBridge)
    {
        if (!open || !courtyard || !courtyard.CanConfirmInvestigation) return false;
        wrongCourtyardChoice = !eastBridge;
        return eastBridge && courtyard.ConfirmInvestigation();
    }

    void CycleArticle(int direction)
    {
        var items=new List<string> {"mission"};
        foreach(var id in new[] {"trail","emblem","witness"})if(Has(id))items.Add(id);
        if(Has("room01.silver")||Has("room01.holywater"))items.Add("courtyard");
        if(Has("room02.map")||Has("room02.diary"))items.Add("library");
        if(peopleExpanded) {
            items.Add("elias");
            if(Has("witness"))items.Add("villager");
        }
        if(placesExpanded) {
            items.Add("village");
            if(Has("forest"))items.Add("forest");
            if(Has("mentor"))items.Add("castle");
        }
        int current=Mathf.Max(0,items.IndexOf(selected));
        selected=items[(current+direction+items.Count)%items.Count];
        if(selected=="courtyard"||selected=="library")investigationExpanded=true;
        contentScroll=Vector2.zero;
    }

    void Capture()
    {
        var camera=Camera.main;var player=FindObjectOfType<DemoMovement>();if(player&&player.viewCamera)camera=player.viewCamera;if(!camera)return;
        int w=Mathf.Max(320,Screen.width/4),h=Mathf.Max(180,Screen.height/4);backdrop=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);
        var previous=camera.targetTexture;try{camera.targetTexture=backdrop;camera.Render();}finally{camera.targetTexture=previous;}
        var source=FindObjectOfType<EvidenceInspection>();if(source&&source.blurShader&&source.blurShader.isSupported)
        {
            var material=new Material(source.blurShader);var temp=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            try{for(int i=0;i<2;i++){Graphics.Blit(backdrop,temp,material);Graphics.Blit(temp,backdrop,material);}}finally{RenderTexture.ReleaseTemporary(temp);Destroy(material);}
        }
    }
    public bool Resolve(bool forest)
    {
        if(Concluded||!Has("emblem")||!Has("trail")||!Has("witness"))return false;
        var investigation=FindObjectOfType<DemoInvestigation>();if(!investigation)return false;
        if(!forest){contentScroll.y=160;WrongAttempt=true;investigation.Resolve(false);feedback="People leaving on their own would not explain the drag marks and blood. The witness saw someone being carried away.";return false;}
        if(!investigation.Resolve(true))return false;
        RecordConclusion();return true;
    }
    public void RecordConclusion(){contentScroll=Vector2.zero;Concluded=true;discovered.Add("forest");feedback="The witness saw a body dragged toward the pines. The blood trail runs the same way. I'll follow it.";}
    GUIStyle Sans(int size,Color color){return new GUIStyle(GUI.skin.label){font=CourtyardText.Chinese ? CourtyardText.ChineseFont : GUI.skin.font,fontSize=size,wordWrap=true,padding=new RectOffset(0,0,0,0),normal={textColor=color}};}
    bool Heading(float y,string title,bool expanded){GUI.Label(new Rect(115,y,24,30),expanded?"▾":"▸",Sans(18,StoryUi.Paper));GUI.Label(new Rect(151,y,300,30),title,Sans(18,new Color(.72f,.71f,.67f)));return GUI.Button(new Rect(110,y-5,333,45),GUIContent.none,GUIStyle.none);}
    void DocumentIcon(float x,float y)
    {
        Color c=StoryUi.Paper;StoryUi.Stroke(new Vector2(x,y),new Vector2(x+14,y),c);StoryUi.Stroke(new Vector2(x+14,y),new Vector2(x+21,y+7),c);StoryUi.Stroke(new Vector2(x+21,y+7),new Vector2(x+21,y+25),c);StoryUi.Stroke(new Vector2(x+21,y+25),new Vector2(x,y+25),c);StoryUi.Stroke(new Vector2(x,y+25),new Vector2(x,y),c);StoryUi.Stroke(new Vector2(x+14,y),new Vector2(x+14,y+7),c);StoryUi.Stroke(new Vector2(x+14,y+7),new Vector2(x+21,y+7),c);StoryUi.Rule(new Rect(x+5,y+13,11,1));StoryUi.Rule(new Rect(x+5,y+18,11,1));
    }
    void Entry(float y,string id,string title)
    {
        Rect r=new Rect(110,y,355,52);
        if(selected==id){StoryUi.SidebarHighlight(r);StoryUi.Fill(new Rect(r.x,y,4,52),StoryUi.Gold);}
        DocumentIcon(143,y+14);GUI.Label(new Rect(188,y+15,270,33),title,Sans(21,StoryUi.Paper));
        if(GUI.Button(r,GUIContent.none,GUIStyle.none)){selected=id;contentScroll=Vector2.zero;}
    }
    Rect ArticleRect(float x,float y,float w,float h){return new Rect(x-500,y-140,w,h);}
    float Section(float y,string label,string content)
    {
        GUIStyle detail=Sans(22,StoryUi.Paper);float height=detail.CalcHeight(new GUIContent(content),880);
        StoryUi.Fill(ArticleRect(535,y,3,height+30),StoryUi.Gold);GUI.Label(ArticleRect(567,y,875,23),label,Sans(16,new Color(.90f,.72f,.43f)));GUI.Label(ArticleRect(567,y+25,880,height+3),content,detail);return y+height+64;
    }
    void DrawContent()
    {
        if(selected=="library") {
            GUI.Label(ArticleRect(530,155,930,60),CourtyardText.Get("Library investigation","图书馆调查"),Sans(36,StoryUi.Paper));
            float noteY=235;
            if(Has("room02.map"))noteY=Section(noteY,CourtyardText.Get("LAYOUT","布局图"),CourtyardText.Get(
                "Rotate the three shelves to clear the passage. The western lever resets them before the drive is engaged.",
                "转开三座书架以打通通路。启动装置前，可用西侧拉杆复位。"));
            if(Has("room02.diary"))noteY=Section(noteY,CourtyardText.Get("DIARY","日记"),CourtyardText.Get(
                "Elias came to destroy the source, but his curiosity grew after he watched its blood heal a wound.",
                "埃利亚斯原想摧毁血之源，却在看到血液治愈伤口后改变了想法。"));
            if(Has("room02.crypt"))Section(noteY,CourtyardText.Get("CRYPT PASSAGE","墓穴通道"),CourtyardText.Get(
                "The archive drive has opened the passage beneath the castle.","传动装置已打开通往城堡地下的通道。"));
            return;
        }
        if(selected=="courtyard") {
            GUI.Label(ArticleRect(530,155,930,60),CourtyardText.Get("Courtyard investigation","庭院调查"),Sans(36,StoryUi.Paper));
            float noteY=235;
            if(Has("room01.silver")) noteY=Section(noteY,CourtyardText.Get("SILVER MARKS","银痕"),CourtyardText.Silver);
            if(Has("room01.runes")) noteY=Section(noteY,CourtyardText.Get("DARK-RED RUNES","暗红符文"),CourtyardText.Runes);
            if (courtyard && courtyard.CanConfirmInvestigation)
            {
                GUI.Label(ArticleRect(530,noteY,930,40),CourtyardText.Get("Where should I look next?", "接下来去哪里查？"),StoryUi.Text(25,false,true));
                if (StoryUi.NoteChoice(ArticleRect(535,noteY+42,925,49), CourtyardText.Get("1   Follow the trail across the east bridge to the library.", "1   沿东桥去图书馆。"))) ResolveCourtyard(true);
                if (StoryUi.NoteChoice(ArticleRect(535,noteY+98,925,49), CourtyardText.Get("2   Follow Elias back through the west gate.", "2   从西门追踪埃利亚斯。"))) ResolveCourtyard(false);
                if (wrongCourtyardChoice)
                    GUI.Label(ArticleRect(535,noteY+151,925,46),CourtyardText.Get("The tally names the library. Elias marked the east bridge.", "登记牌写的是图书馆。埃利亚斯标出的是东桥。"),StoryUi.Text(21));
                noteY += wrongCourtyardChoice ? 220 : 180;
            }
            if (Has("room01.tally")) noteY=Section(noteY,CourtyardText.Get("THE BODIES AND THE TALLY","遗体与登记牌"),CourtyardText.Tally);
            if (Has("room01.warning")) noteY=Section(noteY,"Elias Voss",CourtyardText.Warning +
                (Has("room01.trailmark") ? "\n" + CourtyardText.TrailMark : ""));
            if(Has("room01.holywater")) noteY=Section(noteY,CourtyardText.Get("HUMAN SKILL","人类技能"),
                CourtyardText.Get("Holy Water · Aim at nearby ground and press Q to interrupt an enemy in the splash.",
                    "圣水 · 瞄准附近的地面并按 Q，打断溅射范围内的敌人。"));
            if(Has("room01.conclusion")) Section(noteY,CourtyardText.Get("CONCLUSION","推理"), Has("room01.tally") ? CourtyardText.Conclusion : CourtyardText.EarlierConclusion);
            return;
        }
        string title=selected=="mission"?"The Order’s Mission":selected=="trail"?"Blood Trail":selected=="emblem"?"The Worn Cross":selected=="witness"?"Witness Account":selected=="elias"?"Elias Voss":selected=="villager"?"The Witness":selected=="village"?"The Village":selected=="forest"?"The Forest":"The Castle";
        GUI.Label(ArticleRect(530,155,930,60),title,StoryUi.Text(40));
        if(selected!="mission")
        {
            string text=selected=="trail"?Trail:selected=="emblem"?Cross:selected=="witness"?Witness:selected=="elias"?"My mentor. He disappeared months ago while investigating the castle. I found his mark near the site of another disappearance.":selected=="villager"?"He watched from behind a wall. He saw a body dragged into the pines, and a hunter pass among the creatures. He could not identify the hunter.":selected=="village"?"The disappearances began on the forest road. Now people are missing from inside the village.":selected=="forest"?"The blood trail and the witness’s account point into the pines, past the old storehouse.":"The trail and a familiar hunter’s mark lead toward the castle. Elias may still be there.";
            GUI.Label(ArticleRect(530,227,930,540),text,StoryUi.Text(27));return;
        }
        GUI.Label(ArticleRect(530,226,930,75),Mission,StoryUi.Text(26));
        float y=315;if(Has("trail"))y=Section(y,"B L O O D  T R A I L",Trail);if(Has("emblem"))y=Section(y,"W O R N  C R O S S",Cross);if(Has("witness"))y=Section(y,"W I T N E S S",Witness);
        if(y<620)y=620;StoryUi.Rule(ArticleRect(530,y,930,1));y+=33;
        if(Concluded){GUI.Label(ArticleRect(530,y,930,45),"The trail leads into the forest.",StoryUi.Text(26,false,true));GUI.Label(ArticleRect(530,y+55,930,110),feedback,StoryUi.Text(24));}
        else if(Has("emblem")&&Has("trail")&&Has("witness"))
        {
            var question=StoryUi.Text(26,false,true);question.fontStyle=FontStyle.Italic;GUI.Label(ArticleRect(530,y,930,43),"What happened to the missing villagers?",question);y+=55;
            if(StoryUi.NoteChoice(ArticleRect(535,y,925,51),"They were taken into the forest."))Resolve(true);
            if(StoryUi.NoteChoice(ArticleRect(535,y+65,925,51),"They left the village on their own."))Resolve(false);
            if(feedback.Length>0)GUI.Label(ArticleRect(535,y+130,925,100),feedback,StoryUi.Text(22));
        }
        else GUI.Label(ArticleRect(530,y,930,90),"Examine the scene and hear the witness’s account before drawing a conclusion.",StoryUi.Text(24));
    }
    void OnGUI()
    {
        if(!open)return;var old=GUI.matrix;var color=GUI.color;int depth=GUI.depth;GUI.depth=-100;
        GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;if(backdrop)GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),backdrop,ScaleMode.StretchToFill);StoryUi.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.003f,.003f,.002f,.85f));
        float scale=Mathf.Min(Screen.width/1600f,Screen.height/985f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*scale)/2,(Screen.height-985*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        StoryUi.Fill(new Rect(81,42,3,36),StoryUi.Gold);GUI.Label(new Rect(113,39,280,50),"Field Notes",StoryUi.Text(37));GUI.Label(new Rect(325,51,30,30),"/",StoryUi.Text(24));GUI.Label(new Rect(367,57,500,30),"T H E  V A N I S H I N G",Sans(15,new Color(.62f,.60f,.56f)));
        GUI.Label(new Rect(1415,49,55,34),"[ESC]",Sans(18,StoryUi.Paper));GUI.Label(new Rect(1478,49,65,34),"Close",Sans(20,StoryUi.Paper));if(GUI.Button(new Rect(1390,38,135,45),GUIContent.none,GUIStyle.none))Close();
        GUI.Label(new Rect(1140,56,230,28),CourtyardText.Get("↑ / ↓  Browse entries","↑／↓  浏览条目"),Sans(16,StoryUi.Paper));
        StoryUi.Rule(new Rect(81,97,1437,1));StoryUi.Panel(new Rect(75,125,1450,800));StoryUi.Rule(new Rect(477,126,1,798));
        float sy=173;if(Heading(sy,"I N V E S T I G A T I O N",investigationExpanded))investigationExpanded=!investigationExpanded;sy+=41;
        if(investigationExpanded){Entry(sy,"mission","The Order’s Mission");sy+=56;if(Has("trail")){Entry(sy,"trail","Blood Trail");sy+=56;}if(Has("emblem")){Entry(sy,"emblem","The Worn Cross");sy+=56;}if(Has("witness")){Entry(sy,"witness","Witness Account");sy+=56;}}
        if(Has("room01.silver")||Has("room01.holywater")) {Entry(sy,"courtyard",CourtyardText.Get("Courtyard investigation","庭院调查"));sy+=56;}
        if(Has("room02.map")||Has("room02.diary")) {Entry(sy,"library",CourtyardText.Get("Library investigation","图书馆调查"));sy+=56;}
        sy+=18;StoryUi.Rule(new Rect(110,sy,333,1));sy+=32;if(Heading(sy,"P E O P L E",peopleExpanded)){peopleExpanded=!peopleExpanded;if(peopleExpanded)placesExpanded=false;}sy+=41;
        if(peopleExpanded){Entry(sy,"elias","Elias Voss");sy+=56;if(Has("witness")){Entry(sy,"villager","The Witness");sy+=56;}}
        sy+=3;StoryUi.Rule(new Rect(110,sy,333,1));sy+=30;if(Heading(sy,"P L A C E S",placesExpanded)){placesExpanded=!placesExpanded;if(placesExpanded)peopleExpanded=false;}sy+=41;
        if(placesExpanded){Entry(sy,"village","The Village");sy+=56;if(Has("forest")){Entry(sy,"forest","The Forest");sy+=56;}if(Has("mentor")){Entry(sy,"castle","The Castle");sy+=56;}}
        StoryUi.Rule(new Rect(110,sy+3,333,1));
        // Scroll only the article; keep category navigation and Close fixed.
        GUI.BeginGroup(new Rect(500,140,990,765));contentScroll=GUI.BeginScrollView(new Rect(0,0,990,765),contentScroll,new Rect(0,0,990,selected=="courtyard"?1250:selected=="mission"&&!Concluded&&feedback.Length>0?1030:765),GUIStyle.none,selected=="courtyard"||(selected=="mission"&&!Concluded&&feedback.Length>0)?GUI.skin.verticalScrollbar:GUIStyle.none);
        DrawContent();GUI.EndScrollView();GUI.EndGroup();
        GUI.matrix=old;GUI.color=color;GUI.depth=depth;
    }
}
