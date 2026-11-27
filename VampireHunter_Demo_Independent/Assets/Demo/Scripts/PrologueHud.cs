using UnityEngine;

// Reference artwork uses a 2048px-wide viewport; white margins are not game content.
public sealed class PrologueHud : MonoBehaviour
{
    DemoHealth health;
    DemoPrologueFlow flow;
    DemoMovement movement;
    Texture2D shade, glow;
    GUIStyle text, small, centered;
    static readonly Color Ivory = new Color(.87f,.86f,.81f);
    static readonly Color Gold = new Color(.66f,.58f,.39f);
    void Awake()
    {
        health=GetComponent<DemoHealth>(); flow=GetComponent<DemoPrologueFlow>(); movement=GetComponent<DemoMovement>();
        shade=new Texture2D(1,128,TextureFormat.RGBA32,false); shade.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<128;y++) shade.SetPixel(0,y,new Color(0,0,0,.52f*Mathf.Pow(y/127f,1.7f)));
        shade.Apply();
        glow=new Texture2D(64,64,TextureFormat.RGBA32,false); glow.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<64;y++) for(int x=0;x<64;x++) { float a=Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/32); glow.SetPixel(x,y,new Color(1,.65f,.22f,a*a*.45f)); }
        glow.Apply();
    }
    void OnDestroy(){if(shade)Destroy(shade);if(glow)Destroy(glow);}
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
        if(CinematicChapterReveal.IsPlaying)return;
        if(FieldNotesJournal.IsOpen)return;
        if(PrologueNarrative.Instance && PrologueNarrative.Instance.HasPanel && !PrologueNarrative.Instance.IsConversation) return;
        var matrix=GUI.matrix;var tint=GUI.color;var depth=GUI.depth;
        GUI.depth=-5;float scale=Screen.width/2048f;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(text==null)
        {
            text=new GUIStyle(GUI.skin.label){font=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Times New Roman","Liberation Serif"},20),fontSize=20,normal={textColor=Ivory},padding=new RectOffset(0,0,0,0)};
            small=new GUIStyle(text){fontSize=15,normal={textColor=new Color(.64f,.63f,.58f)}};
            centered=new GUIStyle(small){alignment=TextAnchor.UpperCenter,fontSize=16};
        }
        GUI.DrawTexture(new Rect(0,0,2048,190),shade);
        Bar(new Rect(59,41,23,4),Ivory);Bar(new Rect(68.5f,31.5f,4,23),Ivory);
        GUI.Label(new Rect(97,30,140,28),"HP "+health.Health+" / "+health.maxHealth,text);
        Bar(new Rect(234,41,170,5),new Color(.19f,.07f,.08f));
        Bar(new Rect(234,41,170*Mathf.Clamp01((float)health.Health/health.maxHealth),5),new Color(.55f,.12f,.15f));
        Bar(new Rect(56,93,2,53),Gold);
        GUI.Label(new Rect(81,96,200,24),"O B J E C T I V E",small);
        string objective=flow.Current==DemoPrologueFlow.Stage.Investigate?"Investigate the disappearances":flow.Current==DemoPrologueFlow.Stage.Hunt?"Defeat the forest enemy":flow.Current==DemoPrologueFlow.Stage.MentorClue?"Inspect the hunter's mark":(movement.UsesOrbitControls?"Follow the forest road to the castle gate":"The search continues");
        GUI.Label(new Rect(81,121,650,32),objective,text);
        // North is world +Z. Tick positions track the view direction, not the character's movement.
        float heading=movement.viewCamera?movement.viewCamera.transform.eulerAngles.y:0;
        Bar(new Rect(747,51,554,1),new Color(.57f,.51f,.38f,.65f));
        string[] labels={"N","NE","E","SE","S","SW","W","NW"};
        for(int i=0;i<32;i++)
        {
            float delta=Mathf.DeltaAngle(heading,i*11.25f);if(Mathf.Abs(delta)>115)continue;
            float x=1026+delta*(424f/180f);bool major=i%4==0;
            Bar(new Rect(x,major?44:46,1,major?8:6),new Color(.66f,.60f,.47f,.65f));
            if(major)GUI.Label(new Rect(x-25,27,50,24),labels[i/4],centered);
        }
        GUI.DrawTexture(new Rect(1003,27,46,46),glow);
        Color gold=new Color(1,.79f,.40f);Line(new Vector2(1026,47),new Vector2(1030,52),gold,2);Line(new Vector2(1030,52),new Vector2(1026,57),gold,2);Line(new Vector2(1026,57),new Vector2(1022,52),gold,2);Line(new Vector2(1022,52),new Vector2(1026,47),gold,2);
        Book(1823,33);GUI.Label(new Rect(1866,30,175,30),"Field Notes [J]",text);
        if(GUI.Button(new Rect(1812,20,218,48),GUIContent.none,GUIStyle.none) && PrologueNarrative.Instance)PrologueNarrative.Instance.ToggleNotes();
        if (movement.UsesOrbitControls && !(PrologueNarrative.Instance && PrologueNarrative.Instance.HasPanel))
        {
            float bottom = Screen.height / scale - 42f;
            GUI.Label(new Rect(58, bottom, 1000, 28),
                movement.MouseLookActive
                    ? "Mouse  Look     LMB  Strike     Wheel  Zoom     Esc  Pause     WASD  Move     E  Interact"
                    : "Click the game or press Tab to look     WASD  Move     E  Interact     J  Notes     Esc  Pause", small);
        }
        GUI.matrix=matrix;GUI.color=tint;GUI.depth=depth;
    }
}
