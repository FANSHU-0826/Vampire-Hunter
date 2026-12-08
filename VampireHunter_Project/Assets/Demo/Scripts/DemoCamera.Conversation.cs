using UnityEngine;

public partial class DemoCamera
{
    internal enum ConversationShot { Arrival, Witness, Hunter }

    VillagerGesture conversationWitness;
    Camera conversationView;
    ConversationShot conversationShot;
    Vector3 conversationAxis, conversationSide, shotFrom, shotTo, shotFocus;
    Vector3 arrivalPosition;
    static readonly float[] ArrivalAngles = { -8f, 8f, -25f, 25f, -42f, 42f };
    static readonly float[] ArrivalHeights = { .42f, .85f, 1.35f };
    float originalFieldOfView, shotStarted;

    internal void BeginConversationShot(VillagerGesture witness)
    {
        if (!orbit || !target || !witness || !TryGetComponent(out conversationView)) return;

        conversationWitness = witness;
        originalFieldOfView = conversationView.fieldOfView;
        conversationAxis = Vector3.ProjectOnPlane(witness.transform.position - target.position, Vector3.up).normalized;
        if (conversationAxis.sqrMagnitude < .1f) conversationAxis = target.forward;
        conversationSide = Vector3.Cross(Vector3.up, conversationAxis);
        target.rotation = Quaternion.LookRotation(conversationAxis);
        ReleaseMouse();

        Vector3 hunterChest = target.position + Vector3.up * 1.36f;
        Vector3 witnessChest = witness.transform.position + Vector3.up * 1.29f;
        Vector3 middle = (hunterChest + witnessChest) * .5f - Vector3.up * .15f;
        arrivalPosition = FindArrivalPosition(middle, hunterChest, witnessChest);
        if (Vector3.Dot(arrivalPosition - middle, conversationSide) < 0f)
            conversationSide = -conversationSide;

        SetConversationShot(ConversationShot.Arrival);
    }

    Vector3 FindArrivalPosition(Vector3 focus, Vector3 hunterChest, Vector3 witnessChest)
    {
        Vector3 best = focus + conversationSide * 4.45f;
        float bestScore = float.NegativeInfinity;
        float aspect = Mathf.Max(1f, conversationView.aspect);
        foreach (float angle in ArrivalAngles)
        foreach (float height in ArrivalHeights)
        foreach (float sign in new[] { 1f, -1f })
        {
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.up) * conversationSide * sign;
            Vector3 desired = focus + direction * 4.45f + Vector3.up * height;
            Vector3 position = FitConversationCamera(focus, desired);
            Quaternion rotation = Quaternion.LookRotation(focus - position);
            float score = ArrivalVisibility(position, rotation, hunterChest, aspect) +
                          ArrivalVisibility(position, rotation, witnessChest, aspect);
            score += Vector3.Distance(position, focus) * .18f;
            score -= Mathf.Abs(angle) * .006f + height * .16f;
            if (score <= bestScore) continue;
            best = position;
            bestScore = score;
        }

        return best;
    }

    float ArrivalVisibility(Vector3 position, Quaternion rotation, Vector3 chest, float aspect)
    {
        Vector3 local = Quaternion.Inverse(rotation) * (chest - position);
        if (local.z < .8f || Mathf.Abs(local.x / local.z) > .40f * aspect ||
            Mathf.Abs(local.y / local.z) > .36f) return -5f;
        Vector3 line = chest - position;
        return ObstructionDistance(position, line.normalized, line.magnitude, .055f) + .06f >= line.magnitude
            ? 5f : -5f;
    }

    internal void ShowConversationSpeaker(bool hunter)
    {
        if (!conversationWitness) return;
        ConversationShot next = hunter ? ConversationShot.Hunter : ConversationShot.Witness;
        if (conversationShot != next) SetConversationShot(next);
    }

    void SetConversationShot(ConversationShot shot)
    {
        conversationShot = shot;
        Vector3 witness = conversationWitness.transform.position;
        Vector3 hunter = target.position;
        Vector3 desired;
        Vector3 track;
        float fieldOfView;
        switch (shot)
        {
            case ConversationShot.Arrival:
                shotFocus = Vector3.Lerp(hunter, witness, .5f) + Vector3.up * 1.175f;
                desired = arrivalPosition;
                track = (shotFocus - desired).normalized * .34f;
                fieldOfView = 51f;
                break;
            case ConversationShot.Witness:
                shotFocus = witness + Vector3.up * 1.28f;
                desired = shotFocus - conversationAxis * 2.55f + conversationSide * 2.05f + Vector3.up * .26f;
                track = conversationAxis * .25f - conversationSide * .16f;
                fieldOfView = 45f;
                break;
            default:
                shotFocus = hunter + Vector3.up * 1.34f;
                desired = shotFocus + conversationAxis * 2.55f + conversationSide * 1.48f + Vector3.up * .24f;
                track = -conversationAxis * .22f - conversationSide * .16f;
                fieldOfView = 43f;
                break;
        }

        shotFrom = FitConversationCamera(shotFocus, desired);
        shotTo = FitConversationCamera(shotFocus, desired + track);
        shotStarted = Time.unscaledTime;
        conversationView.fieldOfView = fieldOfView;
        UpdateConversationShot();
    }

    Vector3 FitConversationCamera(Vector3 focus, Vector3 desired)
    {
        Vector3 travel = desired - focus;
        Vector3 direction = travel.normalized;
        float distance = ObstructionDistance(focus, direction, travel.magnitude, CameraRadius);
        return focus + direction * Mathf.Max(.25f, distance);
    }

    float ObstructionDistance(Vector3 origin, Vector3 direction, float distance, float radius)
    {
        int count = Physics.SphereCastNonAlloc(origin, radius, direction, obstacles, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        var witnessRoot = conversationWitness.interaction ? conversationWitness.interaction.transform : conversationWitness.transform;
        for (int i = 0; i < count; i++)
        {
            Transform hit = obstacles[i].collider.transform;
            if (hit.IsChildOf(target) || hit.IsChildOf(witnessRoot)) continue;
            distance = Mathf.Min(distance, obstacles[i].distance - radius * .5f);
        }

        return distance;
    }

    bool UpdateConversationShot()
    {
        if (!conversationWitness)
        {
            EndConversationShot();
            return false;
        }

        float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shotStarted) / 6f));
        Vector3 position = Vector3.Lerp(shotFrom, shotTo, progress);
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(shotFocus - position));
        return true;
    }

    internal void EndConversationShot()
    {
        if (!conversationView) return;

        conversationWitness = null;
        conversationView.fieldOfView = originalFieldOfView;
        conversationView = null;
    }
}
