using UnityEngine;

public sealed class HoodedRogueSwordGrip : MonoBehaviour
{
    public Animator animator;
    public Transform rightHand;
    public Transform grip;
    public GameObject sword;
    public SkinnedMeshRenderer skin;
    public int gripShape;

    static readonly int Combo = Animator.StringToHash("Base Layer.Sword Combo");
    static readonly int Block = Animator.StringToHash("Base Layer.Sword Block");
    static readonly int Attack = Animator.StringToHash("Base Layer.Sword Attack");
    static readonly int LightSlash = Animator.StringToHash("Base Layer.Light Slash A");
    static readonly int Recover = Animator.StringToHash("Base Layer.Light Slash Recovery");
    static readonly int Stance = Animator.StringToHash("Base Layer.Sword Stance");

    static readonly int MixamoCombo = Animator.StringToHash("Base Layer.Mixamo Sword Combo");
    static readonly int MixamoDeath = Animator.StringToHash("Base Layer.Mixamo Sword Death");

    static readonly int Draw = Animator.StringToHash("Base Layer.Mixamo Draw Sword");
    static readonly int Sheathe = Animator.StringToHash("Base Layer.Mixamo Sheathe Sword");
    static readonly Vector3 CarryHiltOffset = new Vector3(-.025f, -.065f, .13f);
    static readonly Vector3 CarryBladeDirection = new Vector3(-.28f, -.62f, -.73f).normalized;
    Transform leftHand;

    public static bool IsTransfer(int state) => state == Draw || state == Sheathe;

    public static float TransferHandWeight(int state, float phase)
    {
        return state == Draw
            ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.35f, .43f, phase))
            : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.72f, .81f, phase));
    }

    void Awake()
    {
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
    }

    public static bool IsArmed(int state) =>
        state == Combo || state == Block || state == Attack || state == LightSlash || state == Recover || state == Stance ||
        state == MixamoCombo || state == MixamoDeath;

    // Rotate about the hilt axis so the blade leads the swing without moving the palm contact.
    public static float BladeRoll(int state)
    {
        if (state == Combo) return 24f;
        if (state == Block) return 36f;
        if (state == Attack) return -18f;
        if (state == LightSlash || state == Recover) return -24f;
        return 0f;
    }

    // Swing the blade toward the body centerline inside the plane normal to the forearm.
    public static float InwardTilt(int state) => state == Combo ? 25f : 0f;

    // The three downhill beats are keyed in normalized clip time.
    // Zero tangents let the blade ease into each cut and return smoothly between cuts.
    static readonly AnimationCurve MixamoComboCutPitch = new AnimationCurve(
        new Keyframe(.10f, 0f),
        new Keyframe(.135f, -26f),
        new Keyframe(.16f, -58f),
        new Keyframe(.18f, -45f),
        new Keyframe(.205f, 0f),
        new Keyframe(.38f, 0f),
        new Keyframe(.40f, -48f),
        new Keyframe(.428f, -76f),
        new Keyframe(.453f, -57f),
        new Keyframe(.48f, 0f),
        new Keyframe(.645f, 0f),
        new Keyframe(.67f, -41f),
        new Keyframe(.695f, -81f),
        new Keyframe(.715f, -63f),
        new Keyframe(.75f, 0f));

    static readonly Vector3 ThumbSide = new Vector3(.88f, 0f, .48f).normalized;
    static readonly Vector3 PalmNormal = Vector3.Cross(Vector3.up, ThumbSide);

    int previousState;

    public void AlignGripToForearm()
    {
        // Keep the hilt at its palm socket while the blade points toward the thumb,
        // at a right angle to the current elbow-to-wrist direction.
        Vector3 forearm = (rightHand.position - rightHand.parent.position).normalized;
        Vector3 thumb = rightHand.TransformDirection(ThumbSide);
        Vector3 blade = Vector3.ProjectOnPlane(thumb, forearm);
        if (blade.sqrMagnitude < .0001f)
            blade = Vector3.ProjectOnPlane(rightHand.TransformDirection(PalmNormal), forearm);

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.fullPathHash == MixamoCombo)
        {
            float pitch = MixamoComboCutPitch.Evaluate(Mathf.Clamp01(state.normalizedTime));
            blade = Quaternion.AngleAxis(pitch, forearm) * blade;
        }
        else
        {
            // Tilting about the forearm axis keeps the 90° hilt rule exact.
            Vector3 inward = Vector3.ProjectOnPlane(-animator.transform.right, forearm);
            if (inward.sqrMagnitude > .0001f)
            {
                float tilt = InwardTilt(state.fullPathHash);
                float sense = Mathf.Sign(Vector3.Dot(Vector3.Cross(blade, inward), forearm));
                blade = Quaternion.AngleAxis(sense * tilt, forearm) * blade;
            }
        }

        Vector3 normal = Vector3.ProjectOnPlane(rightHand.TransformDirection(PalmNormal), blade);
        if (normal.sqrMagnitude < .0001f)
            normal = forearm;
        grip.rotation = Quaternion.LookRotation(normal, blade);
    }

    public void ApplyTransferPose(int state, float phase)
    {
        AlignGripToForearm();
        float handWeight = TransferHandWeight(state, phase);
        var frame = animator.transform;
        Vector3 carryPosition = leftHand.position + frame.TransformDirection(CarryHiltOffset);
        Quaternion carryRotation = Quaternion.LookRotation(frame.right, frame.TransformDirection(CarryBladeDirection));
        sword.transform.SetPositionAndRotation(Vector3.Lerp(carryPosition, grip.position, handWeight),
            Quaternion.Slerp(carryRotation, grip.rotation, handWeight));
        sword.SetActive(true);
        skin.SetBlendShapeWeight(gripShape, 100f * handWeight);
    }

    void LateUpdate()
    {
        var clip = animator.GetCurrentAnimatorStateInfo(0);
        int state = clip.fullPathHash;
        if (IsTransfer(state))
        {
            ApplyTransferPose(state, clip.normalizedTime);
            previousState = state;
            return;
        }
        bool armed = IsArmed(state);
        if (armed)
            AlignGripToForearm();
        if (state == previousState)
            return;

        previousState = state;
        if (armed)
            sword.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.AngleAxis(BladeRoll(state), Vector3.up));
        sword.SetActive(armed);
        skin.SetBlendShapeWeight(gripShape, armed ? 100f : 0f);
    }
}
