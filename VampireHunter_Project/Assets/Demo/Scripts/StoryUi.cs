using UnityEngine;

public static class StoryUi
{
    public static readonly Color Gold=new Color(.73f,.58f,.32f);
    public static readonly Color Ink=new Color(.008f,.006f,.004f,.90f);
    public static readonly Color Paper=new Color(.90f,.88f,.81f);
    static Font serif;
    static Texture2D panel, selected, row;
    public static GUIStyle Text(int size, bool center=false, bool gold=false)
    {
        if(!serif)serif=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Baskerville","Times New Roman","Liberation Serif"},30);
        Font activeFont = CourtyardText.Chinese && CourtyardText.ChineseFont ? CourtyardText.ChineseFont : serif;
        return new GUIStyle(GUI.skin.label){font=activeFont,fontSize=size,wordWrap=true,alignment=center?TextAnchor.UpperCenter:TextAnchor.UpperLeft,padding=new RectOffset(0,0,0,0),normal={textColor=gold?Gold:Paper}};
    }
    public static void Fill(Rect rect,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
    static readonly System.Collections.Generic.Dictionary<string,Texture2D> skins=new System.Collections.Generic.Dictionary<string,Texture2D>();
    static float RoundedDistance(float x,float y,float w,float h,float radius)
    {
        Vector2 q=new Vector2(Mathf.Abs(x-w*.5f)-(w*.5f-radius),Mathf.Abs(y-h*.5f)-(h*.5f-radius));
        return new Vector2(Mathf.Max(q.x,0),Mathf.Max(q.y,0)).magnitude+Mathf.Min(Mathf.Max(q.x,q.y),0)-radius;
    }
    // Rasterize at layout resolution, including outside shadow padding. Borders never rely on stretched corner UVs.
    static Texture2D Skin(int w,int h,int kind)
    {
        string key=w+":"+h+":"+kind;Texture2D texture;if(skins.TryGetValue(key,out texture))return texture;
        const int pad=22;texture=new Texture2D(w+pad*2,h+pad*2,TextureFormat.RGBAHalf,false,true);texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
        for(int py=0;py<texture.height;py++)for(int px=0;px<texture.width;px++)
        {
            float x=px-pad+.5f,y=py-pad+.5f,d=RoundedDistance(x,y,w,h,kind==0?9:4);
            float coverage=Mathf.Clamp01(.5f-d);float nx=x/w,ny=y/h;
            float shadow=Mathf.Exp(-Mathf.Max(0,d)*Mathf.Max(0,d)/110f)*.48f;
            Color c=new Color(0,0,0,shadow);
            if(coverage>0)
            {
                float warmth=Mathf.Exp(-Mathf.Pow((nx-.27f)*2.5f,2)-Mathf.Pow((ny-.45f)*1.4f,2));
                bool selected=kind==1;float edge=Mathf.Clamp01(1.6f+d);
                Color fill=selected?new Color(.018f+warmth*.017f,.013f+warmth*.012f,.006f+warmth*.005f,.94f):new Color(.005f+warmth*.008f,.0045f+warmth*.006f,.004f+warmth*.004f,kind==0?.985f:.86f);
                float shine=.55f+.45f*Mathf.Exp(-Mathf.Pow((nx-.22f)*5,2));
                Color border=selected?new Color(.58f*shine,.37f*shine,.12f*shine,.98f):new Color(.065f,.057f,.043f,.78f);
                if(kind==3){fill=new Color(.018f,.017f,.016f,.88f);border=new Color(.10f,.095f,.085f,.65f);}
                c=Color.Lerp(fill,border,kind==2?0:edge);c.a*=coverage;
                if(selected){float light=Mathf.Exp(-Mathf.Pow((y-2)/2.5f,2))*.13f; c.r+=light;c.g+=light*.6f;}
            }
            Color corrected=Color.Lerp(c.linear,c,.15f);corrected.a=c.a;texture.SetPixel(px,texture.height-1-py,corrected);
        }
        texture.Apply();skins.Add(key,texture);return texture;
    }
    static void Frame(Rect rect,int kind){GUI.DrawTexture(new Rect(rect.x-22,rect.y-22,rect.width+44,rect.height+44),Skin(Mathf.RoundToInt(rect.width),Mathf.RoundToInt(rect.height),kind));}
    public static void Panel(Rect rect){Frame(rect,0);}
    public static Rect ConversationPanel()
    {
        float height = Screen.height * 2048f / Screen.width;
        var box = new Rect(170, height - 266, 1708, 204);
        Panel(box);
        GoldLine(new Rect(box.x + 34, box.y, box.width - 68, 3));
        return box;
    }

    public static void InteractionPrompt(Camera camera, Vector3 position, string label, float width = 155f,
        Font font = null)
    {
        if (!camera) return;
        Vector3 screen = camera.WorldToScreenPoint(position);
        if (screen.z < 0f) return;
        float scale = 2048f / Screen.width;
        float x = screen.x * scale, y = (Screen.height - screen.y) * scale;
        var box = new Rect(x + 35, y - 85, width, 44);
        Panel(box);
        var text = Text(21);
        if (font) text.font = font;
        GUI.Label(new Rect(box.x + 12, box.y + 8, width - 15, 30), label, text);
        Rule(new Rect(x + 12, y - 45, 1, 45));
        Rule(new Rect(x + 12, y - 45, 24, 1));
    }
    public static bool Choice(Rect rect,string label,bool active=false,int icon=-1,Font font=null)
    {
        bool hover=rect.Contains(Event.current.mousePosition);Frame(rect,active||hover?1:2);
        GUIStyle style=Text(rect.width<400?16:24);style.wordWrap=false;
        if (font) style.font = font;
        if(icon>=0)TopicIcon(new Rect(rect.x+30,rect.y+13,28,23),icon);
        float left=icon>=0?85:25;GUI.Label(new Rect(rect.x+left,rect.y+9,rect.width-left-25,rect.height-12),label,style);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    public static bool NoteChoice(Rect rect,string label)
    {
        bool hover=rect.Contains(Event.current.mousePosition);Frame(rect,hover?1:3);
        var symbol=Text(32,true);GUI.Label(new Rect(rect.x+20,rect.y+4,32,40),"◇",symbol);
        var style=new GUIStyle(GUI.skin.label){fontSize=23,wordWrap=false,padding=new RectOffset(0,0,0,0),normal={textColor=Paper}};
        GUI.Label(new Rect(rect.x+74,rect.y+13,rect.width-94,rect.height-13),label,style);return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    static Texture2D ribbon,line;
    public static void GoldLine(Rect rect)
    {
        if(!line){line=new Texture2D(512,24,TextureFormat.RGBA32,false);line.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<24;y++)for(int x=0;x<512;x++){float u=x/511f;float fade=Mathf.Pow(Mathf.Sin(u*Mathf.PI),1.4f);float dy=Mathf.Abs(y-11.5f);float core=Mathf.Exp(-dy*dy/1.2f),halo=Mathf.Exp(-dy*dy/17f)*.32f;float hot=.45f+.55f*Mathf.Exp(-Mathf.Pow((u-.25f)*9,2));line.SetPixel(x,y,new Color(.76f,.57f,.28f,fade*(core+halo)*hot));}line.Apply();}
        GUI.DrawTexture(rect,line);
    }
    static Texture2D sidebarHighlight;
    public static void SidebarHighlight(Rect rect)
    {
        if(!sidebarHighlight){sidebarHighlight=new Texture2D(256,1,TextureFormat.RGBA32,false);sidebarHighlight.wrapMode=TextureWrapMode.Clamp;for(int x=0;x<256;x++)sidebarHighlight.SetPixel(x,0,new Color(.055f,.035f,.016f,.7f*(1-x/255f)));sidebarHighlight.Apply();}
        GUI.DrawTexture(rect,sidebarHighlight);
    }
    public static void ObtainedRibbon(Rect rect)
    {
        if(!ribbon){ribbon=new Texture2D(512,64,TextureFormat.RGBA32,false);ribbon.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<64;y++)for(int x=0;x<512;x++){float u=x/511f;float fade=Mathf.Pow(Mathf.Sin(u*Mathf.PI),.7f);ribbon.SetPixel(x,y,new Color(.012f,.008f,.004f,fade*.83f));}ribbon.Apply();}
        GUI.DrawTexture(rect,ribbon);GoldLine(new Rect(rect.x-30,rect.y-7,rect.width+60,14));GoldLine(new Rect(rect.x-30,rect.y+rect.height-7,rect.width+60,14));
    }
    public static void Stroke(Vector2 a,Vector2 b,Color c,float width=1)
    {
        var saved=GUI.matrix;var delta=b-a;GUI.matrix=saved*Matrix4x4.TRS(new Vector3(a.x,a.y,0),Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg),Vector3.one);Fill(new Rect(0,0,delta.magnitude,width),c);GUI.matrix=saved;
    }
    public static void TopicIcon(Rect r,int kind)
    {
        if(kind==0){Vector2[] p={new Vector2(0,0),new Vector2(1,0),new Vector2(1,.7f),new Vector2(.4f,.7f),new Vector2(.15f,1),new Vector2(.15f,.7f),new Vector2(0,.7f),Vector2.zero};for(int i=1;i<p.Length;i++)Stroke(r.position+Vector2.Scale(p[i-1],r.size),r.position+Vector2.Scale(p[i],r.size),Paper,1.3f);for(int i=0;i<3;i++)Fill(new Rect(r.x+7+i*6,r.y+7,2,2),Paper);}
        else if(kind==1){Stroke(new Vector2(r.center.x,r.y),new Vector2(r.center.x,r.yMax),Paper,1.5f);Stroke(new Vector2(r.x,r.center.y),new Vector2(r.xMax,r.center.y),Paper,1.5f);Stroke(new Vector2(r.center.x,r.y),new Vector2(r.xMax,r.center.y),Paper,1.5f);}
        else{for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32,b=(i+1)*Mathf.PI*2/32;Stroke(r.center+new Vector2(Mathf.Cos(a)*r.width*.5f,Mathf.Sin(a)*r.height*.35f),r.center+new Vector2(Mathf.Cos(b)*r.width*.5f,Mathf.Sin(b)*r.height*.35f),Paper,1.2f);}for(int i=0;i<16;i++){float a=i*Mathf.PI*2/16,b=(i+1)*Mathf.PI*2/16;Stroke(r.center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*5,r.center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*5,Paper,1.2f);}}
    }
    public static void Book(Rect r)
    {
        Vector2[] points={new Vector2(0,.1f),new Vector2(.4f,0),new Vector2(.5f,.12f),new Vector2(.9f,0),new Vector2(1,.1f),new Vector2(1,.85f),new Vector2(.6f,.85f),new Vector2(.5f,1),new Vector2(.4f,.85f),new Vector2(0,.85f),new Vector2(0,.1f)};
        for(int i=1;i<points.Length;i++)Stroke(r.position+Vector2.Scale(points[i-1],r.size),r.position+Vector2.Scale(points[i],r.size),Paper,1.4f);
        Stroke(r.position+new Vector2(r.width*.5f,r.height*.12f),r.position+new Vector2(r.width*.5f,r.height),Paper,1.2f);
    }
    public static void Rule(Rect rect){Fill(rect,new Color(.40f,.36f,.27f,.55f));}
}

// Captures the actual scene model, with no imported portrait artwork.
public sealed class StoryModelImage : System.IDisposable
{
    public RenderTexture Image {get;private set;}
    GameObject root;
    public StoryModelImage(Transform source,bool portrait)
    {
        root=new GameObject("Story model portrait staging");root.SetActive(false);root.transform.position=new Vector3(1500,1500,1500);
        var clone=Object.Instantiate(source.gameObject,root.transform);clone.transform.localPosition=Vector3.zero;clone.transform.localRotation=Quaternion.identity;
        foreach(var m in clone.GetComponentsInChildren<MonoBehaviour>(true))m.enabled=false;
        foreach(var c in clone.GetComponentsInChildren<Collider>(true))c.enabled=false;
        foreach(var a in clone.GetComponentsInChildren<Animator>(true))a.enabled=false;
        foreach(var l in clone.GetComponentsInChildren<Light>(true))l.enabled=false;
        foreach(var tr in clone.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=30;
        var renderers=clone.GetComponentsInChildren<Renderer>();Bounds b=new Bounds(root.transform.position,Vector3.one);
        if(renderers.Length>0){b=renderers[0].bounds;foreach(var renderer in renderers)b.Encapsulate(renderer.bounds);}
        var cameraGo=new GameObject("Model image camera",typeof(Camera));cameraGo.transform.SetParent(root.transform,false);var camera=cameraGo.GetComponent<Camera>();
        Vector3 focus=b.center;
        if(portrait)focus=b.center+Vector3.up*b.size.y*.36f;
        camera.transform.position=focus+new Vector3(portrait?.30f:0,portrait?.04f:0,portrait?1.8f:-3f);camera.transform.LookAt(focus);
        camera.orthographic=true;camera.orthographicSize=portrait?Mathf.Max(.28f,b.size.y*.14f):Mathf.Max(b.size.y*.65f,b.size.x*.65f);
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<30;camera.nearClipPlane=.01f;camera.farClipPlane=10;
        var lightGo=new GameObject("Portrait warm key",typeof(Light));lightGo.transform.SetParent(root.transform,false);lightGo.transform.rotation=Quaternion.Euler(30,140,0);var light=lightGo.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.4f;light.color=new Color(1,.86f,.69f);light.cullingMask=1<<30;
        Image=new RenderTexture(portrait?512:256,portrait?640:256,24,RenderTextureFormat.ARGB32);camera.targetTexture=Image;
        root.SetActive(true);camera.Render();root.SetActive(false);
    }
    public void Dispose(){if(root)Object.Destroy(root);if(Image){Image.Release();Object.Destroy(Image);}Image=null;}
}
