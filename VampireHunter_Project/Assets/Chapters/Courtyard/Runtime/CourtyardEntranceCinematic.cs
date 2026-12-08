using UnityEngine;
using UnityEngine.UI;
using VampireCombatTest;

// A short insert on the real courtyard stage. Enemy AI and hitboxes stay under the chapter's control.
internal sealed class CourtyardEntranceCinematic : System.IDisposable
{
    internal const float Duration = 7.6f;
    const float ThrallAt = 2.6f, BeastAt = 4.45f, ReturnAt = 6.65f;
    readonly Camera view;
    readonly Image top, bottom, fade;
    readonly CombatFighter thrall, beast;
    readonly string thrallPose, beastPose;
    readonly Shot vista, thrallShot, beastShot;
    readonly GameObject accents;
    readonly AudioSource impact;
    readonly AudioClip impactClip;
    readonly Light rim;
    bool hitPlayed, disposed;

    struct Shot
    {
        internal Vector3 from, to, focus, endFocus;
        internal float fov;
    }

    internal CourtyardEntranceCinematic(CourtyardChapter chapter, Camera view, Transform overlay)
    {
        this.view = view;
        thrall = chapter.thrall ? chapter.thrall.Combat : null;
        beast = chapter.beast ? chapter.beast.Combat : null;
        thrallPose = thrall ? thrall.motion.Key : null;
        beastPose = beast ? beast.motion.Key : null;
        top = Band(overlay, "Upper letterbox", 1f, 1f);
        bottom = Band(overlay, "Lower letterbox", 0f, 0f);
        fade = Band(overlay, "Cinematic fade", 0f, 1f);

        Vector3 player = chapter.transform.position;
        Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        Vector3 forecourt = chapter.thrall ? chapter.thrall.transform.position : player + forward * 15f;
        Vector3 focalPoint = Vector3.Lerp(player, forecourt, .67f) + Vector3.up * 1.55f;
        vista = new Shot
        {
            from = player + Vector3.up * 2.1f - forward * 2.4f + side * 2.2f,
            to = player + Vector3.up * 5.2f + forward * 3.8f + side * 1.2f,
            focus = focalPoint,
            endFocus = focalPoint + forward * 5f + Vector3.up * .45f,
            fov = 55f
        };
        thrallShot = FrameActor(thrall, vista, 3.35f, 36f, .35f);
        beastShot = FrameActor(beast, vista, 4.05f, 42f, .53f);

        accents = new GameObject("Courtyard cinematic audio and light");
        accents.transform.SetParent(overlay, false);
        if (beast && beast.gameObject.activeInHierarchy)
        {
            rim = accents.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(1f, .28f, .13f);
            rim.range = 5f;
            rim.intensity = 0f;
            accents.transform.position = beastShot.to + Vector3.up * .65f;
        }
        impact = accents.AddComponent<AudioSource>();
        impact.playOnAwake = false;
        impact.spatialBlend = 0f;
        impactClip = DemoAudioSynth.Create("Courtyard low impact", 1.8f, 38, .32f, false);
    }

    static Shot FrameActor(CombatFighter actor, Shot fallback, float distance, float fov, float lift)
    {
        if (!actor || !actor.gameObject.activeInHierarchy) return fallback;
        var skinned = actor.GetComponentInChildren<SkinnedMeshRenderer>();
        Vector3 focus = skinned ? skinned.bounds.center : actor.transform.position + Vector3.up;
        if (skinned)
            focus.y = Mathf.Clamp(focus.y, actor.transform.position.y + .8f, actor.transform.position.y + 1.5f);
        Vector3 forward = actor.transform.forward;
        Vector3 side = actor.transform.right;
        focus += Vector3.up * lift;
        Vector3 from = focus + (forward + side * .70f).normalized * distance + Vector3.up * .22f;
        Vector3 to = focus + (forward + side * .32f).normalized * (distance - .55f) + Vector3.up * .12f;
        return new Shot
        {
            from = KeepSightline(focus, from, actor.transform),
            to = KeepSightline(focus, to, actor.transform),
            focus = focus,
            endFocus = focus + Vector3.up * .16f,
            fov = fov
        };
    }

    static Vector3 KeepSightline(Vector3 focus, Vector3 desired, Transform subject)
    {
        Vector3 ray = desired - focus;
        float distance = ray.magnitude;
        if (distance <= .01f) return desired;
        ray /= distance;
        foreach (var hit in Physics.RaycastAll(focus, ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.GetComponentInParent<DemoEnemy>() || (subject && hit.transform.IsChildOf(subject))) continue;
            distance = Mathf.Min(distance, Mathf.Max(.5f, hit.distance - .22f));
        }
        return focus + ray * distance;
    }

    internal bool Tick(float seconds, Vector3 returnPosition, Quaternion returnRotation, float returnFov)
    {
        float dt = Time.unscaledDeltaTime;
        if (seconds >= Duration) return true;
        float letterbox = Mathf.SmoothStep(0f, 1f, Mathf.Min(seconds / .35f, (Duration - seconds) / .40f));
        top.rectTransform.anchorMin = new Vector2(0f, 1f - letterbox * .09f);
        bottom.rectTransform.anchorMax = new Vector2(1f, letterbox * .09f);
        if (thrall && thrall.gameObject.activeInHierarchy)
            thrall.PlayChapterPose(seconds >= ThrallAt ? "zombie scratch idle" : thrall.idle, dt);
        if (beast && beast.gameObject.activeInHierarchy)
            beast.PlayChapterPose(seconds >= BeastAt + .15f ? "Roar_Action" : "Idle1_Action", dt);
        if (seconds >= BeastAt + .15f && !hitPlayed)
        {
            hitPlayed = true;
            impact.PlayOneShot(impactClip, .40f);
        }
        if (rim)
            rim.intensity = 2.2f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BeastAt, BeastAt + .7f, seconds));

        Shot shot = seconds < ThrallAt ? vista : seconds < BeastAt ? thrallShot : beastShot;
        float phase = seconds < ThrallAt ? seconds / ThrallAt :
            seconds < BeastAt ? Mathf.InverseLerp(ThrallAt, BeastAt, seconds) :
            Mathf.InverseLerp(BeastAt, ReturnAt, seconds);
        float travel = Mathf.SmoothStep(0f, 1f, phase);
        Vector3 focus = Vector3.Lerp(shot.focus, shot.endFocus, travel);
        Vector3 position = Vector3.Lerp(shot.from, shot.to, travel);
        Quaternion rotation = Quaternion.LookRotation(focus - position);
        float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ReturnAt + .28f, Duration - .12f, seconds));
        view.transform.SetPositionAndRotation(Vector3.Lerp(position, returnPosition, settle),
            Quaternion.Slerp(rotation, returnRotation, settle));
        view.fieldOfView = Mathf.Lerp(shot.fov, returnFov, settle);
        float cut = Mathf.Max(.38f * (1f - Mathf.Clamp01(seconds / .30f)),
            1f - Mathf.Clamp01(Mathf.Abs(seconds - (ReturnAt + .28f)) / .32f));
        fade.color = new Color(0f, 0f, 0f, cut);
        return false;
    }

    static Image Band(Transform parent, string name, float min, float max)
    {
        var band = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        band.transform.SetParent(parent, false);
        band.rectTransform.anchorMin = new Vector2(0f, min);
        band.rectTransform.anchorMax = new Vector2(1f, max);
        band.rectTransform.offsetMin = band.rectTransform.offsetMax = Vector2.zero;
        band.color = Color.black;
        band.raycastTarget = false;
        return band;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        RestoreActor(thrall, thrallPose);
        RestoreActor(beast, beastPose);
        if (accents) Object.Destroy(accents);
        if (impactClip) Object.Destroy(impactClip);
    }

    static void RestoreActor(CombatFighter actor, string pose)
    {
        if (actor && actor.gameObject.activeInHierarchy && !string.IsNullOrEmpty(pose))
            actor.PlayChapterPose(pose, .18f);
    }
}
