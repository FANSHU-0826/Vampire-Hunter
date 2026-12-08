using UnityEngine;
using VampireCombatTest;

// Epic camera sweep across the east bridge to the Grand Library after the Courtyard deduction.
[DefaultExecutionOrder(42)]
public sealed class CourtyardLibraryReveal : MonoBehaviour
{
    const float Duration = 9.5f;
    static CourtyardLibraryReveal active;
    static int releasedFrame = -1;
    public static bool IsPlaying => active;
    public static bool BlocksInput => IsPlaying || Time.frameCount <= releasedFrame;

    DemoCamera follow;
    Camera view;
    CombatFighter hunter;
    AudioSource score;
    AudioSource voiceCue;
    Vector3 playerPos, libraryPos, bridgeDir, sideDir, returnPos;
    Quaternion returnRot;
    float started, originalFov, elapsed;
    bool cameraWasEnabled;
    int lastCueBeat = -1;

    public static void Begin(CourtyardChapter chapter, Transform libraryTarget)
    {
        if (active || !chapter || !libraryTarget) return;
        if (!chapter.TryGetComponent(out DemoMovement movement) || !movement.viewCamera ||
            !movement.viewCamera.TryGetComponent(out DemoCamera dc)) return;

        var reveal = chapter.gameObject.AddComponent<CourtyardLibraryReveal>();
        reveal.StartReveal(chapter, movement, dc, libraryTarget.position);
    }

    void StartReveal(CourtyardChapter chapter, DemoMovement movement, DemoCamera dc, Vector3 targetPos)
    {
        active = this;
        follow = dc;
        view = movement.viewCamera;
        hunter = movement.Combat ? movement.Combat.Hunter : null;
        playerPos = chapter.transform.position;
        libraryPos = targetPos;
        Vector3 delta = Vector3.ProjectOnPlane(libraryPos - playerPos, Vector3.up);
        bridgeDir = delta.sqrMagnitude > .01f ? delta.normalized : Vector3.forward;
        sideDir = Vector3.Cross(Vector3.up, bridgeDir);
        originalFov = view.fieldOfView;
        cameraWasEnabled = follow.enabled;

        started = Time.unscaledTime;
        elapsed = 0f;
        movement.TakeManualControl();
        if (hunter && hunter.Alive) hunter.StandForConversation(libraryPos);
        follow.ReleaseMouse(true);
        follow.enabled = false;

        Vector3 lookDir = bridgeDir;
        follow.RestoreConnectionView(Mathf.Atan2(lookDir.x, lookDir.z) * Mathf.Rad2Deg, follow.startPitch, false);
        follow.GetOrbitPose(out returnPos, out returnRot);

        var ambience = Resources.Load<AudioClip>("ChapterReveal/PrologueAmbience");
        if (ambience)
        {
            score = gameObject.AddComponent<AudioSource>();
            score.clip = ambience;
            score.spatialBlend = 0f;
            score.volume = 0f;
            score.Play();
        }
        voiceCue = gameObject.AddComponent<AudioSource>();
        voiceCue.spatialBlend = 0f;
        voiceCue.playOnAwake = false;
    }

    void LateUpdate()
    {
        if (active != this) return;
        elapsed = Time.unscaledTime - started;
        if (elapsed >= Duration || (elapsed > 1.2f && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space))))
        {
            Finish();
            return;
        }

        if (score) score.volume = .28f * Ease(0f, 1.5f, elapsed) * (1f - Ease(7.5f, Duration, elapsed));
        if (hunter && hunter.Alive) hunter.EvaluateVisual(Time.unscaledDeltaTime);

        int beat = elapsed < 4.4f ? 0 : 1;
        if (beat != lastCueBeat)
        {
            lastCueBeat = beat;
            var clip = DemoAudioSynth.Create(beat == 0 ? "LibraryCue1" : "LibraryCue2", 1.1f, beat == 0 ? 110f : 146.8f, .16f, false);
            if (voiceCue && clip) voiceCue.PlayOneShot(clip);
        }

        if (elapsed < 3.2f)
        {
            // Beat 1: rise behind the hunter looking east across the mist-shrouded bridge.
            float t = Ease(0f, 3.2f, elapsed);
            Vector3 eye = playerPos - bridgeDir * Mathf.Lerp(3.2f, 2.0f, t) - sideDir * Mathf.Lerp(1.1f, 1.8f, t)
                + Vector3.up * Mathf.Lerp(1.6f, 4.6f, t);
            Vector3 focus = Vector3.Lerp(playerPos + Vector3.up * 1.5f + bridgeDir * 4f,
                libraryPos + Vector3.up * 5.5f, t);
            Frame(eye, focus, Mathf.Lerp(originalFov, 46f, t));
        }
        else if (elapsed < 7.6f)
        {
            // Beat 2: sweeping low-to-high pan across the bridge toward the towering Library facade.
            float t = Ease(3.2f, 7.6f, elapsed);
            Vector3 bridgeMid = Vector3.Lerp(playerPos, libraryPos, .52f);
            Vector3 eye = Vector3.Lerp(
                bridgeMid - bridgeDir * 6f - sideDir * 7.5f + Vector3.up * 4.8f,
                libraryPos - bridgeDir * 11.5f + sideDir * 3.2f + Vector3.up * 3.2f, t);
            Vector3 focus = Vector3.Lerp(
                libraryPos + Vector3.up * 7.5f,
                libraryPos + Vector3.up * 2.8f, t);
            Frame(eye, focus, Mathf.Lerp(46f, 40f, t));
        }
        else
        {
            // Beat 3: hold briefly on the grand doors, then return to the hunter.
            float t = Ease(7.6f, Duration, elapsed);
            Vector3 closeEye = libraryPos - bridgeDir * 11.5f + sideDir * 3.2f + Vector3.up * 3.2f;
            Quaternion closeRot = Quaternion.LookRotation((libraryPos + Vector3.up * 2.8f) - closeEye);
            view.transform.SetPositionAndRotation(
                Vector3.Lerp(closeEye, returnPos, t),
                Quaternion.Slerp(closeRot, returnRot, t));
            view.fieldOfView = Mathf.Lerp(40f, originalFov, t);
        }
    }

    void Frame(Vector3 pos, Vector3 focus, float fov)
    {
        view.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
        view.fieldOfView = fov;
    }

    static float Ease(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

    void Finish()
    {
        if (active == this) active = null;
        releasedFrame = Time.frameCount + 1;
        if (view)
        {
            view.transform.SetPositionAndRotation(returnPos, returnRot);
            view.fieldOfView = originalFov;
        }
        if (follow) follow.enabled = cameraWasEnabled;
        Destroy(this);
    }

    void OnDestroy()
    {
        if (active == this) active = null;
        if (score) Destroy(score);
        if (voiceCue) Destroy(voiceCue);
    }

    void OnGUI()
    {
        if (active != this || Event.current.type != EventType.Repaint) return;
        int depth = GUI.depth;
        GUI.depth = -120;
        float bar = Screen.height * .085f * Ease(0f, .5f, elapsed) * (1f - Ease(8.4f, Duration, elapsed));
        StoryUi.Fill(new Rect(0f, 0f, Screen.width, bar), Color.black);
        StoryUi.Fill(new Rect(0f, Screen.height - bar, Screen.width, bar), Color.black);

        float alpha = elapsed < 4.4f
            ? Ease(.35f, 1.1f, elapsed) * (1f - Ease(3.8f, 4.4f, elapsed))
            : Ease(4.5f, 5.2f, elapsed) * (1f - Ease(8.2f, 9.0f, elapsed));
        if (alpha > .01f)
        {
            string line = elapsed < 4.4f
                ? CourtyardText.Get(
                    "Elias's warning points east—across the mist-choked bridge.",
                    "埃利亚斯的警告指向东方——穿过迷雾笼罩的东桥。")
                : CourtyardText.Get(
                    "Beyond the iron arches stands the Grand Library. The truth he died to hide awaits behind those doors.",
                    "铁拱桥尽头，便是宏伟的藏书大厅。他用生命守护的真相，就在那扇大门之后。");
            var style = new GUIStyle(StoryUi.Text(28, false, false));
            style.alignment = TextAnchor.MiddleCenter;
            style.wordWrap = true;
            if (CourtyardText.Chinese && CourtyardText.ChineseFont) style.font = CourtyardText.ChineseFont;
            Color prev = GUI.color;
            GUI.color = new Color(1f, .97f, .90f, alpha);
            Rect rect = new Rect(Screen.width * .14f, Screen.height - bar - 84f, Screen.width * .72f, 72f);
            GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), line,
                new GUIStyle(style) { normal = { textColor = new Color(0f, 0f, 0f, alpha * .85f) } });
            GUI.Label(rect, line, style);
            GUI.color = prev;
        }
        GUI.depth = depth;
    }
}
