using UnityEngine;

// Chapter presentation and session-only conversation progress.
public partial class PrologueNarrative : MonoBehaviour
{
    public static PrologueNarrative Instance;
    public static bool BlocksInput => DemoPauseMenu.BlocksInput || CinematicChapterReveal.IsPlaying || FieldNotesJournal.BlocksInput || (Instance && (Instance.panel != 0 || Time.frameCount <= Instance.blockFrame));
    int panel, topic = -1, line, blockFrame;
    bool[] heard = new bool[3];
    bool emblemAtConversation;
    int[] nextLine = new int[3];
    float previousScale, introAt;
    string feedback = "";
    Vector2 scroll;
    DemoInvestigation investigation;
    DemoPrologueFlow flow;
    string[][] words;
    void Awake() { Instance = this; if(!GetComponent<PrologueHud>()) gameObject.AddComponent<PrologueHud>(); investigation = GetComponent<DemoInvestigation>(); flow = GetComponent<DemoPrologueFlow>(); introAt = float.PositiveInfinity; if(!GetComponent<CinematicChapterReveal>())gameObject.AddComponent<CinematicChapterReveal>(); }
    public void BeginOpeningContext(){introAt=Time.unscaledTime;}
    void OnDestroy() { portrait?.Dispose(); obtainedImage?.Dispose(); if(panel != 0) Time.timeScale = previousScale; if(Instance == this) Instance = null; }
    void Update()
    {
        if(DemoPauseMenu.BlocksInput || CinematicChapterReveal.IsPlaying)return;
        UpdateWorldPrompt();
        if(EvidenceInspection.IsOpen) return;
        if(panel==1 && topic>=0 && Input.GetKeyDown(KeyCode.E) && Time.frameCount>blockFrame) { AdvanceConversation(); blockFrame=Time.frameCount+1; }
        if(Input.GetKeyDown(KeyCode.Escape) && panel != 0) Close();

    }
    void Open(int value)
    {
        if(value==2){FieldNotesJournal.Ensure().Open();return;}
        if(panel != 0 || EvidenceInspection.IsOpen || FieldNotesJournal.IsOpen) return;
        GetComponent<DemoMovement>().TakeManualControl();
        previousScale = Time.timeScale; panel = value; scroll = Vector2.zero;
        if(value != 1) Time.timeScale = 0;
    }
    void Close() { if(FieldNotesJournal.IsOpen)FieldNotesJournal.Ensure().Close(); if(panel == 0) return; Time.timeScale = previousScale; panel = 0; blockFrame = Time.frameCount + 1; }
    public void Witness()
    {
        emblemAtConversation = investigation.HasEvidence;
        words = new [] {
            new [] { "Witness|You're here about the missing people?", "You|Tell me what happened.", "Witness|At first it was people on the forest road. We thought they'd taken another way home. Then people started disappearing from the village.", "You|And last night?", "Witness|I heard something fall. By the time I got outside, there was blood on the ground. I stayed behind the wall. I should have called out.", "You|You stayed alive. Tell me what you saw." },
            new [] { "You|Which way did they go?", "Witness|Past the old storehouse. Into the pines.", "You|Did anyone go with them?", "Witness|Go with them? No. Something was dragging a body. I couldn't see the face.", "You|Could they still be alive?", "Witness|I don't know. I couldn't tell from where I was." },
            new [] { "You|You saw someone else?", "Witness|A man in a hunter's cloak. There were creatures on the road. I thought he'd draw his weapon.", "You|Did he?", "Witness|No. They moved aside. He walked straight past them.", emblemAtConversation ? "You|Was he wearing a silver cross? Like this one?" : "You|Did you see his face?", emblemAtConversation ? "Witness|I didn't get that close. I can't tell you it was his." : "Witness|No. His back was to me. I'm sorry.", emblemAtConversation ? "You|Elias wore this mark. But anyone could have dropped it." : "You|A cloak doesn't tell us who he was.", "Witness|I only know what I saw.", "You|He may have been trying to get inside. I need to follow the trail." }
        };
        topic = -1; Open(1); blockFrame=Time.frameCount+1;
    }
    public void ToggleNotes() { FieldNotesJournal.Ensure().Toggle(); }
    public bool HasPanel => panel != 0;
    public void Mentor() { Open(3); }
    bool Button(string label) { return GUILayout.Button(label, GUILayout.Height(38)); }
    void OnGUI()
    {
        if(CinematicChapterReveal.IsPlaying||FieldNotesJournal.IsOpen)return;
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
                string text = age < 5 ? "The Order sent me to investigate the disappearances." : "Elias came this way months ago. No word since.";
                GUI.Label(new Rect(240, 610, 800, 65), text, StoryUi.Text(22,true));
            }
        }
        else
        {
            Rect area = panel == 1 ? new Rect(160, 375, 960, 325) : new Rect(200, 100, 880, 570);
            GUI.Box(area, ""); GUILayout.BeginArea(new Rect(area.x+24,area.y+18,area.width-48,area.height-36));
            scroll = GUILayout.BeginScrollView(scroll);
            if(panel == 1)
            {
                GUILayout.Label("WITNESS", body);
                if(topic < 0)
                {
                    string[] labels = { "What happened here?", "Which way did they go?", "You saw a hunter?" };
                    for(int i=0;i<3;i++) if(Button(labels[i] + (heard[i] ? "  / Heard" : ""))) { topic=i; line=heard[i] ? 0 : nextLine[i]; scroll=Vector2.zero; var gesture=FindObjectOfType<VillagerGesture>(); if(gesture) gesture.PointForTopic(i); }
                }
                else
                {
                    string[] entry = words[topic][line].Split('|');
                    GUILayout.Label(entry[0].ToUpperInvariant(), body); GUILayout.Label(entry[1], body);
                    if(Button(line + 1 == words[topic].Length ? "Finish topic" : "Continue"))
                    {
                        nextLine[topic] = line + 1;
                        if(++line >= words[topic].Length) { heard[topic]=true; nextLine[topic]=0; topic=-1; if(heard[0] && heard[1] && heard[2]) investigation.Record("witness"); }
                        scroll=Vector2.zero;
                    }
                }
            }

            if(panel == 3)
            {
                GUILayout.Label("A FAMILIAR HAND",body);
                GUILayout.Label("The mark is worn, but the cuts are familiar. Elias taught me to leave them where another hunter would find them.",body);
                GUILayout.Label("The trail leads toward the castle. So does his mark. If he's still there, he may know what happened to these people.",body);
                GUILayout.Label("I need to hear it from him.",body);
                if(Button("Finish prologue")) { Close(); flow.FinishMentorStory(); }
            }
            GUILayout.EndScrollView();
            if(panel != 0 && Button("Return [Esc]")) Close();
            GUILayout.EndArea();
        }
        GUI.matrix = old;
    }
}
