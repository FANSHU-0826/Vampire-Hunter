using System;
using UnityEngine;

// Independent Demo presentation. The source clue retains investigation ownership.
public class EvidenceInspection : MonoBehaviour
{
    public Transform displayModel;
    public string itemTitle;
    [TextArea(6, 12)] public string story;
    public Shader blurShader;
    public static EvidenceInspection Active { get; private set; }
    public static bool IsOpen => Active != null;
    public RenderTexture Backdrop => backdrop;
    public RenderTexture ModelPreview => preview;
    public bool PreviewReady => previewCamera && previewCamera.isActiveAndEnabled && previewModel;
    public static int BlockWorldInputThroughFrame { get; private set; }
    const int PreviewLayer = 30;
    float previousTimeScale;
    int oldCameraMask;
    Camera worldCamera, previewCamera;
    GameObject previewRoot;
    Transform previewModel;
    RenderTexture backdrop, preview;
    Material blur;
    DemoMovement player;
    GUIStyle titleStyle, storyStyle, smallStyle, buttonStyle;
    bool ownsPause;
    bool expanded;
    void Awake() { GetComponent<DemoInteractable>().Activated += Open; }
    void OnDestroy()
    {
        var clue = GetComponent<DemoInteractable>();
        if (clue) clue.Activated -= Open;
        Close();
    }
    void OnDisable() { Close(); }
    public void Open()
    {
        if (Active == this || !displayModel) return;
        if (Active) Active.Close();
        player = FindObjectOfType<DemoMovement>();
        worldCamera = player ? player.viewCamera : Camera.main;
        if (!worldCamera) return;
        try
        {
            oldCameraMask = worldCamera.cullingMask;
            CaptureBackground();
            worldCamera.cullingMask &= ~(1 << PreviewLayer);
            CreatePreview();
            previousTimeScale = Time.timeScale;
            ownsPause = true;
            if (player) player.TakeManualControl();
            Active = this;
            Time.timeScale = 0;
        }
        catch (Exception ex) { Close(); Debug.LogException(ex); }
    }
    void CaptureBackground()
    {
        int w = Mathf.Max(320, Screen.width / 4), h = Mathf.Max(180, Screen.height / 4);
        backdrop = new RenderTexture(w,h,0,RenderTextureFormat.ARGB32) { name = "Inspection blurred background" };
        var raw = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var ping = RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        var oldTarget = worldCamera.targetTexture;
        var oldActive = RenderTexture.active;
        try
        {
            worldCamera.targetTexture = raw;
            worldCamera.Render();
            if (blurShader && blurShader.isSupported)
            {
                blur = new Material(blurShader);
                Graphics.Blit(raw,backdrop,blur);
                for(int i=0;i<4;i++) { Graphics.Blit(backdrop,ping,blur); Graphics.Blit(ping,backdrop,blur); }
            }
            else Graphics.Blit(raw,backdrop);
        }
        finally
        {
            worldCamera.targetTexture = oldTarget;
            RenderTexture.active = oldActive;
            RenderTexture.ReleaseTemporary(raw); RenderTexture.ReleaseTemporary(ping);
        }
    }
    void CreatePreview()
    {
        previewRoot = new GameObject("Inspection preview (temporary)");
        previewRoot.transform.position = new Vector3(1000,1000,1000);
        var pivot = new GameObject("Rotation pivot").transform;
        pivot.SetParent(previewRoot.transform,false);
        previewModel = pivot;
        var clone = Instantiate(displayModel.gameObject,pivot);
        clone.name = "Inspection model";
        clone.transform.localPosition = Vector3.zero;
        clone.transform.rotation = GetComponent<DemoInteractable>().clueId == "emblem" ? Quaternion.identity : displayModel.rotation;
        clone.transform.localScale = displayModel.lossyScale;
        foreach(var component in clone.GetComponentsInChildren<MonoBehaviour>()) component.enabled = false;
        foreach(var collider in clone.GetComponentsInChildren<Collider>()) collider.enabled = false;
        foreach(var t in clone.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PreviewLayer;
        var b = ModelBounds(clone);
        if(b.size.y < b.size.x && b.size.y < b.size.z) clone.transform.Rotate(90,0,0,Space.World);
        b = ModelBounds(clone);
        clone.transform.position += pivot.position-b.center;
        b = ModelBounds(clone);
        var cameraObject = new GameObject("Inspection camera",typeof(Camera));
        cameraObject.transform.SetParent(previewRoot.transform,false);
        previewCamera = cameraObject.GetComponent<Camera>();
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = Mathf.Max(b.size.y*.63f,b.size.x*.63f);
        previewCamera.nearClipPlane = .01f; previewCamera.farClipPlane = 20;
        previewCamera.transform.position = pivot.position + Vector3.back*4;
        previewCamera.transform.LookAt(pivot);
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = Color.clear;
        previewCamera.cullingMask = 1 << PreviewLayer;
        previewCamera.allowHDR = false;
        preview = new RenderTexture(640,640,24,RenderTextureFormat.ARGB32) { name="Inspection object preview" };
        previewCamera.targetTexture = preview;
        AddLight("Inspection key",new Vector3(28,-25,0),1.5f,new Color(1,.88f,.73f));
        AddLight("Inspection fill",new Vector3(-20,145,0),0.75f,new Color(.65f,.77f,1));
        previewCamera.Render();
    }
    void AddLight(string label, Vector3 rotation, float intensity, Color color)
    {
        var go = new GameObject(label,typeof(Light));
        go.transform.SetParent(previewRoot.transform,false);
        go.transform.rotation = Quaternion.Euler(rotation);
        var light = go.GetComponent<Light>();
        light.type = LightType.Directional; light.intensity=intensity; light.color=color;
        light.cullingMask = 1 << PreviewLayer; light.shadows=LightShadows.None;
    }
    static Bounds ModelBounds(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>();
        var b=renderers[0].bounds;
        foreach(var renderer in renderers) b.Encapsulate(renderer.bounds);
        return b;
    }
    void Update()
    {
        if(Active != this) return;
        if(Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
        if(Input.GetMouseButton(0) && new Rect(Screen.width*(1335f/2048f),Screen.height-Screen.width*(401f/2048f),Screen.width*(230f/2048f),Screen.width*(226f/2048f)).Contains(Input.mousePosition))
        {
            previewModel.Rotate(Vector3.up,-Input.GetAxisRaw("Mouse X")*5,Space.World);
            previewModel.Rotate(Vector3.right,Input.GetAxisRaw("Mouse Y")*3,Space.World);
        }
    }
    public void Close()
    {
        if(Active != this && !previewRoot && !backdrop) return;
        if(Active == this) Active=null;
        BlockWorldInputThroughFrame=Time.frameCount+1;
        if(ownsPause) { Time.timeScale=previousTimeScale; ownsPause=false; }
        if(worldCamera) worldCamera.cullingMask=oldCameraMask;
        if(previewCamera) previewCamera.targetTexture=null;
        if(previewRoot) { previewRoot.SetActive(false); Destroy(previewRoot); }
        if(preview) { preview.Release(); Destroy(preview); }
        if(backdrop) { backdrop.Release(); Destroy(backdrop); }
        if(blur) Destroy(blur);
        previewRoot=null; previewModel=null; previewCamera=null; preview=null; backdrop=null;
    }
    void OnGUI()
    {
        if(Active!=this)return;
        int depth=GUI.depth;var matrix=GUI.matrix;var color=GUI.color;GUI.depth=-10;
        float width=Screen.width, height=Screen.height;GUI.matrix=Matrix4x4.Scale(new Vector3(width/2048f,width/2048f,1));
        float h=height*2048f/width;
        // Preserve the real scene outside the floating field-note card.
        Rect card=new Rect(1300,94,695,410);StoryUi.Panel(card);
        GUI.Label(new Rect(1330,122,400,27),CourtyardText.Get("F I E L D   N O T E","现 场 笔 记"),StoryUi.Text(15));StoryUi.Rule(new Rect(1330,153,220,1));
        if(GUI.Button(new Rect(1948,110,32,32),"×",StoryUi.Text(30,true)))Close();
        if(Active==this)
        {
            GUI.DrawTexture(new Rect(1335,175,230,226),preview,ScaleMode.ScaleToFit,true);
            var titleFont=StoryUi.Text(31);while(titleFont.fontSize>20&&titleFont.CalcHeight(new GUIContent(itemTitle),365)>70)titleFont.fontSize--;GUI.Label(new Rect(1595,192,365,70),itemTitle,titleFont);
            float ruleY=Mathf.Max(246,192+titleFont.CalcHeight(new GUIContent(itemTitle),365)+10);
            StoryUi.Rule(new Rect(1595,ruleY,338,1));StoryUi.Fill(new Rect(1595,ruleY,55,2),StoryUi.Gold);
            string[] parts=story.Split(new[]{"\n\n"},StringSplitOptions.None);
            var descriptionFont=StoryUi.Text(24);float descriptionY=ruleY+28;float available=400-descriptionY;while(descriptionFont.fontSize>18&&descriptionFont.CalcHeight(new GUIContent(parts[0]),360)>available)descriptionFont.fontSize--;GUI.Label(new Rect(1595,descriptionY,360,available),parts[0],descriptionFont);
            StoryUi.Rule(new Rect(1330,414,635,1));
            StoryUi.Book(new Rect(1355,446,27,23));
            if(GUI.Button(new Rect(1397,444,210,42),expanded?CourtyardText.Get("Less Notes","收起笔记"):CourtyardText.Get("More Notes","更多笔记"),StoryUi.Text(20)))expanded=!expanded;
            if(StoryUi.Choice(new Rect(1660,434,303,45),"[Esc]   Return to Investigation",true))Close();
            if(expanded&&parts.Length>1){StoryUi.Panel(new Rect(1300,517,695,190));GUI.Label(new Rect(1325,538,645,145),parts[1],StoryUi.Text(22));}
        }
        GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
    }
}
