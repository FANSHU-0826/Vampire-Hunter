using UnityEngine;
using UnityEngine.UI;

// Unscaled chapter presentation: world animation continues, only gameplay input is locked.
public sealed class CinematicChapterReveal : MonoBehaviour
{
    public static CinematicChapterReveal Active {get;private set;}
    public static bool IsPlaying => Active && !Active.finished;
    public const float Duration=5.2f;
    public float Elapsed => finished?Duration:Mathf.Max(0,Time.unscaledTime-started);
    public float TitleAlpha => titles?titles.alpha:0;
    public bool Finished => finished;
    public bool LiveBlurReady => blurred && blurImage && blur;
    Canvas canvas;
    CanvasGroup titles;
    RawImage blurImage,shade;
    RectTransform headline;
    Font font;
    GameObject root;
    Camera sceneCamera;
    DemoCamera followCamera;
    Vector3 cameraBasePosition,cameraStartPosition;
    Quaternion cameraBaseRotation,cameraStartRotation;
    bool cameraOverridden,followCameraWasEnabled;
    const float CameraStartDistance=3.15f,CameraStartHeight=1.75f,CameraStartSide=.8f,CameraArcLift=.7f;
    public bool CameraOverridden => cameraOverridden;
    public bool CameraStartApplied {get;private set;}
    public Vector3 CameraBasePosition => cameraBasePosition;
    public Vector3 CameraStartPosition => cameraStartPosition;
    public float CameraBlend => EvaluateCameraBlend(Elapsed);
    RenderTexture capture,blurred;
    Material blur;
    AudioSource audioSource;
    float started,lastCapture=-100;
    int lastWidth,lastHeight;
    bool finished;
    public static float EvaluateTitleAlpha(float seconds)
    {
        if(seconds<.6f||seconds>=Duration)return 0;
        if(seconds<1.8f)return Mathf.SmoothStep(0,1,(seconds-.6f)/1.2f);
        if(seconds<4)return 1;
        return 1-Mathf.SmoothStep(0,1,(seconds-4)/1.2f);
    }
    public static float EvaluateBackground(float seconds){return seconds<.6f?Mathf.SmoothStep(0,1,seconds/.6f):seconds<4?1:1-Mathf.SmoothStep(0,1,(seconds-4)/1.2f);}
    public static float EvaluateCameraBlend(float seconds){if(seconds<=.6f)return 0;if(seconds>=4)return 1;return Mathf.SmoothStep(0,1,(seconds-.6f)/3.4f);}
    public Vector3 EvaluateCameraPosition(float seconds)
    {
        float blend=EvaluateCameraBlend(seconds);
        Vector3 position=Vector3.Lerp(cameraStartPosition,cameraBasePosition,blend);
        position.y+=Mathf.Sin(Mathf.PI*blend)*CameraArcLift;
        return position;
    }
    public Quaternion EvaluateCameraRotation(float seconds)=>Quaternion.Slerp(cameraStartRotation,cameraBaseRotation,EvaluateCameraBlend(seconds));
    void Awake()
    {
        if(FieldNotesJournal.Ensure().Has("prologue-reveal")){finished=true;return;}
        Active=this;
    }
    void Start()
    {
        if(finished)return;
        var movement=GetComponent<DemoMovement>();if(movement){movement.TakeManualControl();sceneCamera=movement.viewCamera;}
        if(!sceneCamera)sceneCamera=Camera.main;
        font=Resources.Load<Font>("ChapterReveal/BebasNeue-Regular");
        if(!font){Debug.LogError("Chapter reveal requires bundled Bebas Neue font.");Finish();return;}
        SetupCinematicCamera();
        root=new GameObject("Cinematic Chapter Reveal",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        blurImage=Image("Live scene blur",root.transform);Full(blurImage.rectTransform);blurImage.raycastTarget=true;
        shade=Image("Twenty-five percent black veil",root.transform);Full(shade.rectTransform);shade.color=Color.clear;
        var titleRoot=new GameObject("Titles / CanvasGroup",typeof(RectTransform),typeof(CanvasGroup));titleRoot.transform.SetParent(root.transform,false);Full((RectTransform)titleRoot.transform);titles=titleRoot.GetComponent<CanvasGroup>();titles.alpha=0;titles.blocksRaycasts=false;
        var head=new GameObject("THE VANISHING / tracked title",typeof(RectTransform));head.transform.SetParent(titleRoot.transform,false);headline=(RectTransform)head.transform;headline.anchorMin=new Vector2(.06f,.36f);headline.anchorMax=new Vector2(.94f,.64f);headline.offsetMin=headline.offsetMax=Vector2.zero;
        Canvas.ForceUpdateCanvases();LayoutLetters();
        AddSubtitle(titleRoot.transform);
        var inspection=FindObjectOfType<EvidenceInspection>();if(inspection&&inspection.blurShader)blur=new Material(inspection.blurShader);
        SetupRenderTextures();
        RefreshBlur(); // Warm up the live render/blur before starting the 5.2-second clock.
        var clip=Resources.Load<AudioClip>("ChapterReveal/PrologueAmbience");if(clip){audioSource=gameObject.AddComponent<AudioSource>();audioSource.clip=clip;audioSource.volume=.22f;audioSource.spatialBlend=0;audioSource.playOnAwake=false;audioSource.Play();}
        started=Time.unscaledTime;
    }
    static RawImage Image(string name,Transform parent){var go=new GameObject(name,typeof(RectTransform),typeof(RawImage));go.transform.SetParent(parent,false);return go.GetComponent<RawImage>();}
    static void Full(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
    void LayoutLetters()
    {
        foreach(Transform child in headline)Destroy(child.gameObject);
        int size=Mathf.RoundToInt(((RectTransform)root.transform).rect.height*.27f);
        const string text="THE VANISHING";font.RequestCharactersInTexture(text,size,FontStyle.Normal);
        float natural=0;foreach(char c in text){CharacterInfo info;font.GetCharacterInfo(c,out info,size);natural+=info.advance;}
        float spacing=(headline.rect.width-natural)/(text.Length-1),x=0;
        foreach(char c in text){CharacterInfo info;font.GetCharacterInfo(c,out info,size);if(c!=' '){var go=new GameObject(c.ToString(),typeof(RectTransform),typeof(Text));go.transform.SetParent(headline,false);var label=go.GetComponent<Text>();label.font=font;label.fontSize=size;label.text=c.ToString();label.color=new Color32(232,222,208,255);label.alignment=TextAnchor.MiddleCenter;label.horizontalOverflow=HorizontalWrapMode.Overflow;label.verticalOverflow=VerticalWrapMode.Overflow;label.raycastTarget=false;var rect=(RectTransform)go.transform;rect.anchorMin=rect.anchorMax=new Vector2(0,.5f);rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(info.advance+30,headline.rect.height);rect.anchoredPosition=new Vector2(x+info.advance*.5f,0);}x+=info.advance+spacing;}
        lastWidth=Screen.width;lastHeight=Screen.height;
    }
    void AddSubtitle(Transform parent)
    {
        var group=new GameObject("PROLOGUE",typeof(RectTransform));group.transform.SetParent(parent,false);var rect=(RectTransform)group.transform;rect.anchorMin=new Vector2(.355f,.635f);rect.anchorMax=new Vector2(.645f,.69f);rect.offsetMin=rect.offsetMax=Vector2.zero;
        for(int i=0;i<8;i++){var go=new GameObject("PROLOGUE"[i].ToString(),typeof(RectTransform),typeof(Text));go.transform.SetParent(group.transform,false);var label=go.GetComponent<Text>();label.font=font;label.fontSize=42;label.text="PROLOGUE"[i].ToString();label.color=new Color32(232,222,208,255);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;var child=(RectTransform)go.transform;child.anchorMin=new Vector2(i/8f,0);child.anchorMax=new Vector2((i+1)/8f,1);child.offsetMin=child.offsetMax=Vector2.zero;}
        foreach(bool right in new[]{false,true}){var rule=Image("Quiet chapter rule",parent);rule.raycastTarget=false;rule.color=new Color(232/255f,222/255f,208/255f,.38f);var line=rule.rectTransform;line.anchorMin=new Vector2(right?.68f:.20f,.660f);line.anchorMax=new Vector2(right?.80f:.32f,.660f);line.offsetMin=Vector2.zero;line.offsetMax=new Vector2(0,1);}
    }
    void SetupRenderTextures()
    {
        ReleaseTextures();capture=new RenderTexture(Mathf.Max(320,Screen.width/3),Mathf.Max(180,Screen.height/3),24);blurred=new RenderTexture(capture.width,capture.height,0);blurImage.texture=blurred;
    }
    void LateUpdate()
    {
        if(finished||!root)return;
        float elapsed=Elapsed;
        if(elapsed>=Duration){Finish();return;}
        ApplyCamera(elapsed);
        titles.alpha=EvaluateTitleAlpha(elapsed);float strength=EvaluateBackground(elapsed);shade.color=new Color(0,0,0,.25f*strength);blurImage.color=new Color(1,1,1,strength);
        if(lastWidth!=Screen.width||lastHeight!=Screen.height){Canvas.ForceUpdateCanvases();LayoutLetters();SetupRenderTextures();}
        if(sceneCamera&&Time.unscaledTime-lastCapture>.066f)
        {
            RefreshBlur();
        }
    }
    void RefreshBlur()
    {
        if(!sceneCamera)return;
            lastCapture=Time.unscaledTime;var previous=sceneCamera.targetTexture;
            try{sceneCamera.targetTexture=capture;sceneCamera.Render();}finally{sceneCamera.targetTexture=previous;}
            if(blur)Graphics.Blit(capture,blurred,blur);else Graphics.Blit(capture,blurred);
    }
    void SetupCinematicCamera()
    {
        if(!sceneCamera)return;
        followCamera=sceneCamera.GetComponent<DemoCamera>();
        if(followCamera)followCameraWasEnabled=followCamera.enabled;
        Transform target=followCamera&&followCamera.target?followCamera.target:transform;
        Vector3 offset=followCamera?followCamera.offset:sceneCamera.transform.position-target.position;
        cameraBasePosition=target.position+offset;
        Vector3 toTarget=target.position-cameraBasePosition;
        cameraBaseRotation=toTarget.sqrMagnitude>.001f?Quaternion.LookRotation(toTarget,Vector3.up):sceneCamera.transform.rotation;
        if(followCamera && followCamera.orbit)
            followCamera.GetOrbitPose(out cameraBasePosition, out cameraBaseRotation);
        Vector3 forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up);
        if(forward.sqrMagnitude<.001f)forward=Vector3.forward;
        forward.Normalize();
        Vector3 side=Vector3.Cross(Vector3.up,forward);
        Vector3 probe=transform.position+Vector3.up*1.15f-forward*.55f;
        Vector3 start=transform.position+Vector3.up*CameraStartHeight-forward*CameraStartDistance+side*CameraStartSide;
        Vector3 direction=(start-probe).normalized;float length=Vector3.Distance(probe,start),nearest=length;
        foreach(var hit in Physics.RaycastAll(probe,direction,length,~0,QueryTriggerInteraction.Ignore))
            if(hit.collider.transform!=transform&&!hit.collider.transform.IsChildOf(transform)&&hit.distance<nearest)nearest=hit.distance;
        if(nearest<length)start=probe+direction*Mathf.Max(.6f,nearest-.3f);
        Vector3 look=transform.position+Vector3.up*1.2f+forward*1.7f+side*.25f;
        cameraStartPosition=start;cameraStartRotation=Quaternion.LookRotation(look-start,Vector3.up);
        cameraOverridden=true;CameraStartApplied=true;
        if(followCamera)followCamera.enabled=false;
        sceneCamera.transform.SetPositionAndRotation(cameraStartPosition,cameraStartRotation);
    }
    void ApplyCamera(float elapsed)
    {
        if(!cameraOverridden||!sceneCamera)return;
        sceneCamera.transform.SetPositionAndRotation(EvaluateCameraPosition(elapsed),EvaluateCameraRotation(elapsed));
    }
    void RestoreCamera()
    {
        if(!cameraOverridden)return;
        cameraOverridden=false;
        if(sceneCamera)sceneCamera.transform.SetPositionAndRotation(cameraBasePosition,cameraBaseRotation);
        if(followCamera)followCamera.enabled=followCameraWasEnabled;
    }
    void Finish()
    {
        finished=true;if(Active==this)Active=null;FieldNotesJournal.Ensure().Record("prologue-reveal");RestoreCamera();
        var narrative=GetComponent<PrologueNarrative>();if(narrative)narrative.BeginOpeningContext();
        if(audioSource){audioSource.Stop();Destroy(audioSource);}if(root){root.SetActive(false);Destroy(root);}ReleaseTextures();if(blur){Destroy(blur);blur=null;}
    }
    void ReleaseTextures(){if(capture){capture.Release();Destroy(capture);}if(blurred){blurred.Release();Destroy(blurred);}capture=null;blurred=null;}
    void OnDestroy(){RestoreCamera();if(Active==this)Active=null;if(root)Destroy(root);ReleaseTextures();if(blur)Destroy(blur);}
}
