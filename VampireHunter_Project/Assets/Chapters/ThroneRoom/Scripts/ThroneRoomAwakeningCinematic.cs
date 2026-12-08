using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Finale
{

sealed partial class ThroneRoomAwakeningCinematic : MonoBehaviour
{
    const float Reveal = 5.63f;
    const float Impact = 6.29f;
    const float Handoff = Impact + 1.32f;
    const float Duration = Handoff + 1.12f;
    const int ThreadSamples = 21;

    public bool IsPlaying { get; private set; }
    public bool HasErupted => erupted;
    public float Letterbox => Ramp(0f, 0.30f) * (1f - Ramp(Handoff, Duration));
    public float Fade => 1f - Ramp(0f, 0.24f);

    readonly LineRenderer[] bloodThreads = new LineRenderer[11];
    readonly Vector3[] threadPoints = new Vector3[ThreadSamples];
    ThroneRoomPresentation mentor;
    ThroneRoomCamera cameraRig;
    Action erupt, completed;
    GameObject set;
    Material threadMaterial;
    Light redKey, coolRim;
    AudioSource audioSource;
    AudioClip tension;
    float startTime, elapsed;
    bool erupted, returning;

    public void Play(ThroneRoomPresentation actor, ThroneRoomCamera rig, Action eruption, Action finish)
    {
        mentor = actor;
        cameraRig = rig;
        erupt = eruption;
        completed = finish;
        elapsed = 0f;
        erupted = returning = false;
        nextLine = 0;
        IsPlaying = true;
        if (set == null) CreateSet();
        set.SetActive(true);
        startTime = Time.unscaledTime;
        cameraRig.BeginAwakeningShot();
        audioSource.transform.position = mentor.transform.position;
        audioSource.volume = 1f;
        if (tension != null) audioSource.PlayOneShot(tension, 0.53f);
        Frame();
    }

    void Update()
    {
        if (!IsPlaying) return;
        elapsed = Time.unscaledTime - startTime;
        if (Input.GetKeyDown(KeyCode.Escape) || elapsed >= Duration)
        {
            Finish();
            return;
        }
        UpdateCutInVoice();
        Frame();
        if (elapsed >= Impact) Erupt();
    }

    void Frame()
    {
        float kneel = Ramp(0.10f, 1.05f) * (1f - Ramp(Reveal - 0.16f, Impact + 0.11f));
        float surge = Ramp(Impact - 0.29f, Impact + 0.22f) * (1f - Ramp(Impact + 0.57f, Handoff + 0.39f));
        float gaze = Ramp(PortraitStart - 0.04f, FirstLineStart + 0.50f);
        mentor.SetAwakeningPose(kneel, surge, gaze);
        PositionCamera(kneel);
        SetBloodPower(kneel);
    }

    void PositionCamera(float kneel)
    {
        Transform actor = mentor.transform;
        if (elapsed < PortraitStart)
        {
            float move = Ramp(0f, PortraitStart);
            Vector3 from = Vector3.Lerp(new Vector3(1.84f, 1.24f, 3.48f), new Vector3(1.48f, 0.85f, 2.88f), move);
            cameraRig.FrameAwakening(actor.TransformPoint(from), actor.TransformPoint(new Vector3(0f, 1.04f - kneel * 0.32f, 0.15f)), 42f);
        }
        else if (elapsed < Reveal)
        {
            FramePortrait(actor);
        }
        else if (elapsed < Handoff)
        {
            float move = Ramp(Impact - 0.12f, Handoff);
            float recoil = Mathf.Sin(Mathf.Max(0f, elapsed - Impact) * 39f)
                * Mathf.Exp(-Mathf.Max(0f, elapsed - Impact) * 9f);
            Vector3 from = Vector3.Lerp(new Vector3(1.98f, 0.96f, 3.74f), new Vector3(2.75f, 1.84f, 7.55f), move);
            from += new Vector3(0.06f, 0.10f, 0.15f) * recoil;
            float aim = 1.06f - kneel * 0.23f + 0.74f * move;
            cameraRig.FrameAwakening(actor.TransformPoint(from), actor.TransformPoint(new Vector3(0f, aim, 0.28f)),
                Mathf.Lerp(43f, 54f, move) + 2f * recoil);
        }
        else
        {
            if (!returning)
            {
                returning = true;
                cameraRig.BeginAwakeningReturn();
            }
            cameraRig.FrameAwakeningReturn(Ramp(Handoff, Duration));
        }
    }

    void SetBloodPower(float kneel)
    {
        Vector3 origin = mentor.transform.position;
        float attraction = Ramp(0.70f, 2.01f) * (1f - Ramp(Impact - 0.29f, Impact + 0.16f));
        float flash = Ramp(Impact - 0.28f, Impact) * (1f - Ramp(Impact, Impact + 0.51f));
        Vector3 chest = mentor.AwakeningChest;
        redKey.transform.position = Vector3.Lerp(
            mentor.transform.TransformPoint(new Vector3(0.13f, 0.34f + 0.50f * (1f - kneel), 0.69f)),
            chest + mentor.transform.forward * 0.34f, flash);
        redKey.intensity = 0.4f + 2.6f * attraction + 4.4f * flash;
        coolRim.transform.position = mentor.transform.TransformPoint(new Vector3(-0.89f, 1.64f, -0.83f));
        coolRim.intensity = 1.35f + 1.25f * flash;

        if (elapsed >= Impact)
        {
            SetReleasedThreads(chest);
            return;
        }

        for (int i = 0; i < bloodThreads.Length; i++)
        {
            var thread = bloodThreads[i];
            thread.widthMultiplier = 1f;
            float glow = attraction * Ramp(0.68f + (i % 4) * 0.16f, 1.73f + (i % 4) * 0.16f);
            thread.enabled = glow > 0.005f;
            if (!thread.enabled) continue;
            float angle = i * 2.399963f + elapsed * 0.84f;
            float spread = 1.02f + (i % 5) * 0.28f;
            for (int point = 0; point < ThreadSamples; point++)
            {
                float t = point / (float)(ThreadSamples - 1);
                float turn = angle + t * (1.22f + (i % 3) * 0.36f);
                var radial = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float wave = Mathf.Sin(t * Mathf.PI) * Mathf.Sin(elapsed * 10f + t * 18f + i) * 0.11f;
                threadPoints[point] = Vector3.Lerp(origin + Vector3.up * 0.045f, chest, t)
                    + radial * (spread * Mathf.Pow(1f - t, 1.4f) + wave)
                    + Vector3.up * (Mathf.Sin(t * Mathf.PI) * (0.31f + i % 4 * 0.15f));
            }
            thread.SetPositions(threadPoints);
            thread.startColor = new Color(0.39f, 0.015f, 0.10f, glow * 0.13f);
            thread.endColor = new Color(1f, 0.16f, 0.24f, glow * (0.56f + 0.21f * Mathf.Sin(elapsed * 7.3f + i)));
        }
    }

    void SetReleasedThreads(Vector3 chest)
    {
        float progress = Mathf.Clamp01((elapsed - Impact) / 0.66f);
        float strength = (1f - progress) * (1f - progress);
        for (int i = 0; i < bloodThreads.Length; i++)
        {
            var thread = bloodThreads[i];
            thread.enabled = strength > 0.004f;
            if (!thread.enabled) continue;
            float angle = i * 2.399963f;
            float distance = Mathf.Lerp(0.25f, 12.5f, progress) * (0.71f + 0.06f * (i % 5));
            for (int point = 0; point < ThreadSamples; point++)
            {
                float t = point / (float)(ThreadSamples - 1);
                float reach = distance * Mathf.Lerp(progress * 0.56f, 1f, t);
                float turn = angle + Mathf.Sin(t * 2.6f + i) * 0.30f + t * 0.36f;
                var motion = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float lift = Mathf.Sin(Mathf.PI * t * 0.83f) * reach * (0.13f + 0.05f * (i % 5));
                threadPoints[point] = chest + motion * reach + Vector3.up * lift;
            }
            thread.SetPositions(threadPoints);
            thread.widthMultiplier = 2.28f;
            thread.startColor = new Color(1.7f, 0.48f, 0.19f, strength * 0.82f);
            thread.endColor = new Color(1.1f, 0.045f, 0.12f, strength * 0.18f);
        }
    }

    void CreateSet()
    {
        set = new GameObject("Blood Source awakening cinematic");
        set.transform.SetParent(transform, false);
        Shader shader = Resources.Load<Shader>("Combat/DuelMotion");
        threadMaterial = new Material(shader == null ? Shader.Find("Sprites/Default") : shader);
        if (shader != null) threadMaterial.SetFloat("_Shape", 0f);
        for (int i = 0; i < bloodThreads.Length; i++)
        {
            var thread = new GameObject("Blood drawn into Elias").AddComponent<LineRenderer>();
            thread.transform.SetParent(set.transform, false);
            thread.sharedMaterial = threadMaterial;
            thread.positionCount = ThreadSamples;
            thread.startWidth = 0.029f + i % 3 * 0.009f;
            thread.endWidth = 0.009f;
            thread.numCornerVertices = 3;
            thread.shadowCastingMode = ShadowCastingMode.Off;
            thread.receiveShadows = false;
            thread.enabled = false;
            bloodThreads[i] = thread;
        }
        redKey = CreateLight("Blood beneath the face", new Color(1f, 0.07f, 0.15f), 5.0f);
        coolRim = CreateLight("Cold edge across the coat", new Color(0.36f, 0.53f, 1f), 3.6f);
        audioSource = set.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.22f;
        tension = ThroneRoomSound.Load("AwakeningRiser");
        BuildCutInVoice();
    }

    Light CreateLight(string name, Color color, float range)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(set.transform, false);
        lamp.type = LightType.Point;
        lamp.color = color;
        lamp.range = range;
        lamp.renderMode = LightRenderMode.ForcePixel;
        return lamp;
    }

    void Erupt()
    {
        if (erupted) return;
        erupted = true;
        erupt();
    }

    void Finish()
    {
        Erupt();
        IsPlaying = false;
        mentor.SetAwakeningPose(0f, 0f);
        cameraRig.FinishAwakeningShot();
        set.SetActive(false);
        completed();
    }

    float Ramp(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, elapsed));

    void OnDestroy()
    {
        if (threadMaterial != null) Destroy(threadMaterial);
        if (portraitMaterial != null) Destroy(portraitMaterial);
    }
}
}
