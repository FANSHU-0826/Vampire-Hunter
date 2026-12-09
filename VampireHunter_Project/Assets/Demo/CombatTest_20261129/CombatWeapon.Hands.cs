using UnityEngine;

namespace VampireCombatTest
{
    public sealed partial class CombatWeapon
    {
        Transform fingers, fingertips, thumb;
        Quaternion looseFingers, looseTips, looseThumb;
        bool gripCached;
        Transform torch, torchShoulder, torchElbow, torchWrist;
        float torchRaise;
        Quaternion torchInHand;
        bool torchRequested = false;

        void ApplyFingerGrip(float closed)
        {
            if (!gripCached)
            {
                gripCached = true;
                fingers = hand.Find("Right Grip Fingers");
                fingertips = fingers ? fingers.Find("Right Grip Fingertips") : null;
                thumb = hand.Find("Right Grip Thumb");
                if (fingers) looseFingers = fingers.localRotation;
                if (fingertips) looseTips = fingertips.localRotation;
                if (thumb) looseThumb = thumb.localRotation;
            }

            if (!fingers || !fingertips || !thumb)
            {
                if (skin && gripShape >= 0) skin.SetBlendShapeWeight(gripShape, 100 * closed);
                return;
            }

            fingers.localRotation = looseFingers * Quaternion.AngleAxis(-54f * closed, Vector3.right);
            fingertips.localRotation = looseTips * Quaternion.AngleAxis(-50f * closed, Vector3.right);
            thumb.localRotation = looseThumb * Quaternion.Euler(-23f * closed, 0f, 24f * closed);
        }

        internal void BindTorch(Transform prop)
        {
            torch = prop;
            var animator = motion.actor;
            torchShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            torchElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            var palm = torchWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var index = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var little = animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            // The Rogue maps only the wrist. Its fingers extend along local +Y in the bind pose.
            Vector3 grip = index && little ? (index.position + little.position) * .5f :
                palm.position + palm.up * .118f - palm.forward * .022f;
            torch.SetPositionAndRotation(grip, motion.transform.rotation);
            torchInHand = torch.localRotation;
            torch.gameObject.SetActive(CanShowTorch());
        }

        public void ToggleTorch()
        {
            torchRequested = !torchRequested;
            if (torch) torch.gameObject.SetActive(CanShowTorch());
        }

        static bool InCutscene() =>
            CinematicChapterReveal.IsPlaying ||
            PrologueCastleReveal.BlocksInput ||
            CourtyardLibraryReveal.BlocksInput ||
            VampireHunter.Crypt.CryptEntranceCinematic.IsPlaying;

        bool CanShowTorch() => torchRequested && !equipped && !InCutscene() &&
            motion.Key != "Mixamo Draw Sword" && motion.Key != "Mixamo Sheathe Sword";

        void UpdateTorch(float dt)
        {
            if (!torch) return;
            bool show = CanShowTorch();
            if (torch.gameObject.activeSelf != show) torch.gameObject.SetActive(show);
            bool locomotion = !InCutscene() && (motion.Key == "Idle" || motion.Key == "Walk" || motion.Key == "Run");
            torchRaise = locomotion ? Mathf.MoveTowards(torchRaise, show ? 1f : 0f, dt * 6f) : 0f;
            if (torchRaise > 0f && torchShoulder && torchElbow && torchWrist) RaiseTorchArm();

            if (!show) return;
            Quaternion wristOrientation = torch.parent.rotation * torchInHand;
            Vector3 shaft = wristOrientation * Vector3.up;
            Vector3 safeTilt = Vector3.RotateTowards(Vector3.up, shaft, 28f * Mathf.Deg2Rad, 0f);
            torch.rotation = Quaternion.FromToRotation(shaft, safeTilt) * wristOrientation;
        }

        void RaiseTorchArm()
        {
            var frame = motion.transform;
            Vector3 shoulder = torchShoulder.position;
            Vector3 carry = frame.position + frame.rotation * new Vector3(-.38f, 1.36f, .36f);
            // Blend toward a raised carry, keeping part of the authored wrist travel from the gait.
            Vector3 desired = Vector3.Lerp(torchWrist.position, carry, torchRaise * .83f);
            Vector3 direction = (desired - shoulder).normalized;
            float upper = Vector3.Distance(shoulder, torchElbow.position);
            float lower = Vector3.Distance(torchElbow.position, torchWrist.position);
            float distance = Mathf.Clamp(Vector3.Distance(shoulder, desired),
                Mathf.Abs(upper - lower) + .005f, upper + lower - .005f);
            float along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 outward = Vector3.ProjectOnPlane(-frame.right * .9f - Vector3.up, direction).normalized;
            Vector3 elbow = shoulder + direction * along + outward * bend;
            Vector3 wrist = shoulder + direction * distance;
            torchShoulder.rotation = Quaternion.FromToRotation(torchElbow.position - shoulder, elbow - shoulder) * torchShoulder.rotation;
            torchElbow.rotation = Quaternion.FromToRotation(torchWrist.position - torchElbow.position, wrist - torchElbow.position) * torchElbow.rotation;

            Quaternion uprightGrip = frame.rotation * Quaternion.Inverse(torchInHand);
            torchWrist.rotation = Quaternion.Slerp(torchWrist.rotation, uprightGrip, torchRaise);
        }
    }
}
