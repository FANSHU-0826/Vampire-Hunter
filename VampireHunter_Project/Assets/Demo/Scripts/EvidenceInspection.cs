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
    bool ownsPause;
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
        if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return)) { Close(); return; }
        if(Input.GetMouseButton(0) && previewModel && StoryUi.IsMouseInInspectionViewport())
        {
            previewModel.Rotate(Vector3.up,-Input.GetAxisRaw("Mouse X")*5,Space.World);
            previewModel.Rotate(Vector3.right,Input.GetAxisRaw("Mouse Y")*3,Space.World);
            if(previewCamera) previewCamera.Render();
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
    (string title, string mainBody, string extraNote) LocalizedCopy()
    {
        string clueId = GetComponent<DemoInteractable>()?.clueId;
        if (CourtyardText.Chinese)
        {
            if (clueId == "emblem" || itemTitle == "The Worn Hunter's Cross")
                return (
                    "磨损的猎人十字章",
                    "一枚边缘磨损的银质十字章。Elias Voss 曾将这枚徽记佩在装备上。",
                    "他数月前前往城堡，之后再无音讯，教团也未收到只言片语。这说明他曾出现在又一起失踪案附近——却仍无法解释他当时在这里做什么。"
                );
            if (clueId == "trail" || itemTitle == "What the Blood Left Behind")
                return (
                    "血泊中的残迹",
                    "一截断臂倒在血泊之中，一道长长的拖痕一直延伸向松林深处。",
                    "有人被强行拖走了。我无法辨认这截断臂属于谁，也无从判断被掳走的人当时是否还活着。幸存的目击者或许看到了更多。"
                );
        }
        string[] parts = story.Split(new[] { "\n\n" }, StringSplitOptions.None);
        return (itemTitle, parts.Length > 0 ? parts[0] : story, parts.Length > 1 ? parts[1] : null);
    }

    void OnGUI()
    {
        if(Active!=this)return;
        int depth=GUI.depth;var matrix=GUI.matrix;var color=GUI.color;GUI.depth=-10;
        float width=Screen.width;GUI.matrix=Matrix4x4.Scale(new Vector3(width/2048f,width/2048f,1));
        if(Active==this)
        {
            var (displayTitle, mainBody, extraNote) = LocalizedCopy();
            var res = StoryUi.DrawInspectionModal(
                backdrop,
                preview,
                CourtyardText.Get("FIELD INSPECTION · PROLOGUE", "现场勘验 · 序章"),
                CourtyardText.Get("Recorded in Notes [J]", "已收录至调查日志 [J]"),
                displayTitle,
                mainBody,
                CourtyardText.Get("Additional Notes", "补充笔记"),
                extraNote,
                CourtyardText.Get("[ E ]  Collect", "[ E ]  收入行囊"),
                CourtyardText.Get("[ Esc ]  Return", "[ Esc ]  返回调查")
            );
            if (res.PrimaryClicked || res.SecondaryClicked || res.ClosedClicked) Close();
        }
        GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
    }
}
