using UnityEngine;

namespace VampireHunter.Crypt
{
    public sealed class CryptMemoryFigure : MonoBehaviour
    {
        public Animator animator;
        public float strideOffset;
        public Vector3 travel;
        Renderer[] renderers;
        MaterialPropertyBlock tint;
        Transform spine, leftLeg, rightLeg, leftArm, rightArm, leftElbow, rightElbow, leftHand, rightHand;
        Quaternion spineRest, leftLegRest, rightLegRest, leftArmRest, rightArmRest, leftElbowRest, rightElbowRest;
        Vector3 origin;

        void Awake()
        {
            origin = transform.position;
            renderers = GetComponentsInChildren<Renderer>();
            tint = new MaterialPropertyBlock();
            animator.applyRootMotion = false;
            animator.Update(0);
            spine = Capture(HumanBodyBones.Spine, out spineRest);
            leftLeg = Capture(HumanBodyBones.LeftUpperLeg, out leftLegRest);
            rightLeg = Capture(HumanBodyBones.RightUpperLeg, out rightLegRest);
            leftArm = Capture(HumanBodyBones.LeftUpperArm, out leftArmRest);
            rightArm = Capture(HumanBodyBones.RightUpperArm, out rightArmRest);
            leftElbow = Capture(HumanBodyBones.LeftLowerArm, out leftElbowRest);
            rightElbow = Capture(HumanBodyBones.RightLowerArm, out rightElbowRest);
            leftHand = Capture(HumanBodyBones.LeftHand, out _);
            rightHand = Capture(HumanBodyBones.RightHand, out _);
            animator.enabled = false;
            Sample(0, 0);
        }

        Transform Capture(HumanBodyBones id, out Quaternion rest)
        {
            var bone = animator.isHuman ? animator.GetBoneTransform(id) : null;
            rest = bone ? bone.localRotation : Quaternion.identity;
            return bone;
        }

        public void Sample(float time, float opacity)
        {
            if (renderers == null) return;
            float stride = Mathf.Sin(time * 7.5f + strideOffset);
            transform.position = origin + travel * Mathf.Clamp01(time / 3.4f) + Vector3.up * (.035f * Mathf.Abs(stride));
            Pose(spine, spineRest, 15 + 4 * stride);
            Pose(leftLeg, leftLegRest, 21 * stride);
            Pose(rightLeg, rightLegRest, -21 * stride);
            HoldArmsClose(leftArm, leftElbow, leftHand, leftArmRest, leftElbowRest, -1, stride);
            HoldArmsClose(rightArm, rightElbow, rightHand, rightArmRest, rightElbowRest, 1, stride);

            tint.SetColor("_Tint", new Color(.41f, .68f, .85f, .68f * opacity));
            foreach (var renderer in renderers)
            {
                renderer.enabled = opacity > .001f;
                if (renderer.enabled) renderer.SetPropertyBlock(tint);
            }
        }

        void HoldArmsClose(Transform shoulder, Transform elbow, Transform hand, Quaternion armRest,
            Quaternion elbowRest, int side, float stride)
        {
            if (!shoulder || !elbow || !hand) return;
            shoulder.localRotation = armRest;
            elbow.localRotation = elbowRest;
            Vector3 downAndForward = -transform.up + transform.forward * (.18f + .08f * stride) + transform.right * (.14f * side);
            shoulder.rotation = Quaternion.FromToRotation(elbow.position - shoulder.position, downAndForward) * shoulder.rotation;
            Vector3 across = transform.forward * .8f - transform.up * .17f - transform.right * (.63f * side);
            elbow.rotation = Quaternion.FromToRotation(hand.position - elbow.position, across) * elbow.rotation;
        }

        void Pose(Transform bone, Quaternion baseRotation, float pitch)
        {
            if (!bone) return;
            Vector3 axis = bone.parent.InverseTransformDirection(transform.right);
            bone.localRotation = Quaternion.AngleAxis(pitch, axis) * baseRotation;
        }
    }
}
