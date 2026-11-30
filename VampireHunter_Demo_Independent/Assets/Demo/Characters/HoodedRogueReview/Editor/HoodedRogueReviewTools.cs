using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class HoodedRogueReviewTools
{
    const string Root = "Assets/Demo/Characters/HoodedRogueReview";
    internal const string ScenePath = Root + "/HoodedRogueReview.unity";
    const string ProbeKey = "HoodedRogueReviewTools.VerifyOnPlay";

    static HoodedRogueReviewTools()
    {
        if (SessionState.GetBool(ProbeKey, false))
            EditorApplication.update += VerifyLoadedScene;
    }

    [MenuItem("Vampire Demo/Open Hooded Rogue Review")]
    public static void Open()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }

    public static void Verify()
    {
        EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool(ProbeKey, true);
        EditorApplication.update += VerifyLoadedScene;
        EditorApplication.EnterPlaymode();
    }

    static HoodedRogueReview review;
    static SkinnedMeshRenderer skin;
    static Mesh sampleMesh;
    static Vector3[] idleVertices;
    static int stateIndex;
    static float sampleAfter;
    static bool awaitingPose;
    static bool allPosesDeformed = true;

    static void VerifyLoadedScene()
    {
        if (!EditorApplication.isPlaying || Time.timeSinceLevelLoad < .25f)
            return;
        try
        {
            SampleNext();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }
    }

    static void SampleNext()
    {
        if (!review)
        {
            review = UnityEngine.Object.FindObjectOfType<HoodedRogueReview>();
            Require(review, "The Hooded Rogue review scene did not start.");
            var actor = review.actor;
            Require(actor.isInitialized && actor.avatar && actor.avatar.isValid && actor.avatar.isHuman
                && !actor.applyRootMotion, "Saved test scene did not load its Humanoid Animator.");
            Require(actor.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Review did not start at Idle.");
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            sampleMesh = new Mesh();
            skin.BakeMesh(sampleMesh);
            idleVertices = sampleMesh.vertices;
        }

        string state = HoodedRogueReview.States[stateIndex];
        var animator = review.actor;
        int hash = Animator.StringToHash("Base Layer." + state);
        if (!awaitingPose)
        {
            Require(animator.HasState(0, hash), "State not found: " + state);
            animator.Play(hash, 0, .33f);
            sampleAfter = Time.unscaledTime + .08f;
            awaitingPose = true;
            return;
        }
        if (Time.unscaledTime < sampleAfter) return;

        var stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        Require(stateInfo.fullPathHash == hash, "State did not play: " + state);
        var weapon = review.GetComponent<HoodedRogueSwordGrip>();
        if (weapon)
            VerifyWeapon(weapon, hash, state);
        skin.BakeMesh(sampleMesh);
        Vector3[] posed = sampleMesh.vertices;
        Require(posed.Length > 0 && posed.Length == idleVertices.Length && posed.All(v =>
            IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z)), "Invalid skin deformation: " + state);
        float maxDelta = posed.Zip(idleVertices, (a, b) => Vector3.Distance(a, b)).Max();
        var targetBones = new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        string positions = string.Join(" ", targetBones.Select(bone => bone + "=" + animator.GetBoneTransform(bone).position.ToString("F2")));
        Debug.Log($"ROGUE_STATE {state} time={stateInfo.normalizedTime:F2} skinDelta={maxDelta:F4} {positions}");
        var captureFolder = Environment.GetEnvironmentVariable("VH_ROGUE_CAPTURE_DIR");
        if (!string.IsNullOrEmpty(captureFolder))
        {
            Capture(review, captureFolder, state, 0f);
            Capture(review, captureFolder, state, 100f);
            if (weapon && HoodedRogueSwordGrip.IsTransfer(hash))
            {
                if (System.Environment.GetEnvironmentVariable("VH_GRIP_PHASES") == "1")
                    CaptureTransferPhases(review, captureFolder, state, weapon, hash);
            }
            else if (weapon && weapon.sword.activeSelf)
            {
                Capture(review, captureFolder, state, 155f, weapon.grip.position, .62f);
                Capture(review, captureFolder, state, 290f, weapon.grip.position, .62f);
                if (System.Environment.GetEnvironmentVariable("VH_GRIP_PHASES") == "1")
                    CaptureSwordPhases(review, captureFolder, state, weapon, hash);
            }
        }
        if (state != "Idle" && maxDelta <= .02f)
            allPosesDeformed = false;

        awaitingPose = false;
        stateIndex++;
        if (stateIndex < HoodedRogueReview.States.Length) return;

        Require(allPosesDeformed, "At least one action did not visibly deform the skinned mesh.");
        Debug.Log($"ROGUE_VERIFY PASS avatar={animator.avatar.name} bones={skin.bones.Length} " +
            $"leftIndex={animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal) != null} " +
            $"rightIndex={animator.GetBoneTransform(HumanBodyBones.RightIndexProximal) != null}");
        Finish(0);
    }

    static void Finish(int code)
    {
        EditorApplication.update -= VerifyLoadedScene;
        SessionState.EraseBool(ProbeKey);
        if (sampleMesh)
            UnityEngine.Object.Destroy(sampleMesh);
        EditorApplication.Exit(code);
    }

    static void CaptureTransferPhases(HoodedRogueReview review, string folder, string state,
        HoodedRogueSwordGrip weapon, int hash)
    {
        var actor = review.actor;
        var snapshot = new Mesh();
        var originalSkin = weapon.skin;
        var sampleObject = new GameObject("Sword transfer sample skin");
        sampleObject.transform.SetParent(originalSkin.transform, false);
        sampleObject.AddComponent<MeshFilter>().sharedMesh = snapshot;
        sampleObject.AddComponent<MeshRenderer>().sharedMaterials = originalSkin.sharedMaterials;
        try
        {
            originalSkin.enabled = false;
            for (int i = 0; i <= 20; i++)
            {
                float phase = i / 20f;
                actor.Play(hash, 0, phase);
                actor.Update(.0001f);
                weapon.ApplyTransferPose(hash, phase);
                float weight = HoodedRogueSwordGrip.TransferHandWeight(hash, phase);
                VerifyTransfer(weapon, weight, state);
                if (i % 2 != 0) continue;
                originalSkin.BakeMesh(snapshot);
                string key = $"{state}_{i:00}";
                Capture(review, folder, key, 155f, review.pivot.position, 4.25f);
                Capture(review, folder, key, 250f, review.pivot.position, 4.25f);
                Debug.Log($"SWORD_TRANSFER {state} phase={phase:F2} handWeight={weight:F2}");
            }
        }
        finally
        {
            originalSkin.enabled = true;
            UnityEngine.Object.DestroyImmediate(sampleObject);
            UnityEngine.Object.DestroyImmediate(snapshot);
        }
    }

    static void VerifyTransfer(HoodedRogueSwordGrip weapon, float weight, string state)
    {
        Require(weapon.sword.activeSelf, "Sword is hidden during " + state);
        Require(Mathf.Approximately(weapon.skin.GetBlendShapeWeight(weapon.gripShape), 100f * weight),
            "Sword transfer grip weight mismatch: " + state);
        if (weight > .999f)
        {
            Require(Vector3.Distance(weapon.sword.transform.position, weapon.grip.position) < .002f,
                "Drawn sword is detached from the right palm: " + state);
            VerifyForearmAngle(weapon, state);
        }
    }

    static void CaptureSwordPhases(HoodedRogueReview review, string folder, string state,
        HoodedRogueSwordGrip weapon, int hash)
    {
        var actor = review.actor;
        var head = actor.GetBoneTransform(HumanBodyBones.Head);
        var chest = actor.GetBoneTransform(HumanBodyBones.Chest);
        var hips = actor.GetBoneTransform(HumanBodyBones.Hips);
        float radiusClearance = float.PositiveInfinity;
        float phaseOfClosest = 0f;
        float farthestGripGap = 0f;
        var snapshot = new Mesh();
        var skin = weapon.skin;
        int handIndex = Array.IndexOf(skin.bones, weapon.rightHand);
        var indices = skin.sharedMesh.boneWeights.Select((weight, index) => new { weight, index })
            .Where(v => v.weight.boneIndex0 == handIndex && v.weight.weight0 > .85f)
            .Select(v => v.index).ToArray();
        Require(indices.Length > 0, "The sword hand has no weighted geometry.");
        var sampleObject = new GameObject("Sword sample skin");
        sampleObject.transform.SetParent(skin.transform, false);
        sampleObject.AddComponent<MeshFilter>().sharedMesh = snapshot;
        sampleObject.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
        var bakedVertices = new System.Collections.Generic.List<Vector3>();
        try
        {
            skin.enabled = false;
            for (int i = 0; i <= 20; i++)
            {
                float phase = i / 20f;
                actor.Play(hash, 0, phase);
                actor.Update(.0001f);
                weapon.AlignGripToForearm();
                skin.BakeMesh(snapshot);
                snapshot.GetVertices(bakedVertices);
                VerifyForearmAngle(weapon, state);
                Vector3 hilt = skin.transform.InverseTransformPoint(weapon.grip.position);
                float nearestSquared = indices.Min(index => (bakedVertices[index] - hilt).sqrMagnitude);
                farthestGripGap = Mathf.Max(farthestGripGap, Mathf.Sqrt(nearestSquared));

                Vector3 tip = weapon.grip.TransformPoint(.975f * Vector3.up);
                Vector3 bladeBase = weapon.grip.TransformPoint(.110f * Vector3.up);
                if (state == "Mixamo Sword Combo")
                {
                    Vector3 axis = (weapon.rightHand.position - weapon.rightHand.parent.position).normalized;
                    Vector3 originalBlade = Vector3.ProjectOnPlane(weapon.rightHand.TransformDirection(
                        new Vector3(.88f, 0f, .48f)), axis).normalized;
                    float originalTipHeight = weapon.grip.position.y + .975f * originalBlade.y;
                    Debug.Log($"F1_SWEEP phase={phase:F2} originalTip={originalTipHeight:F3} actualTip={tip.y:F3}");
                    if (i == 3 || i == 8 || i == 14)
                        Require(tip.y < originalTipHeight - .10f, "F1 downstroke did not lower the sword tip.");
                }

                var chestCenter = Vector3.Lerp(chest.position, hips.position, .25f);
                var headCenter = head.position + head.up * .07f;
                float clearance = Mathf.Min(SegmentClearance(headCenter, bladeBase, tip) - .11f,
                    SegmentClearance(chestCenter, bladeBase, tip) - .16f);
                if (clearance < radiusClearance)
                {
                    radiusClearance = clearance;
                    phaseOfClosest = phase;
                }
                if (i % 4 == 0 || (state == "Mixamo Sword Combo" && (i == 3 || i == 8 || i == 14)))
                {
                    string key = $"{state}_{i:00}";
                    Capture(review, folder, key, 155f, review.pivot.position, 4.25f);
                    Capture(review, folder, key, 68f, review.pivot.position, 4.25f);
                    if (i == 0 || i == 8 || i == 16)
                    {
                        Capture(review, folder, key, 235f, weapon.grip.position, .49f);
                        Capture(review, folder, key, 45f, weapon.grip.position, .49f);
                    }
                }
            }
        }
        finally
        {
            skin.enabled = true;
            UnityEngine.Object.DestroyImmediate(sampleObject);
            UnityEngine.Object.DestroyImmediate(snapshot);
        }
        Debug.Log($"SWORD_PHASES {state} maxGripGap={farthestGripGap:F3} m, bodyProxyClearance={radiusClearance:F3} m at {phaseOfClosest:F2}");
        Require(farthestGripGap < .035f, "Sword handle is too far from the sampled right-hand mesh: " + state);
    }

    static float SegmentClearance(Vector3 point, Vector3 start, Vector3 end)
    {
        var segment = end - start;
        float fraction = Mathf.Clamp01(Vector3.Dot(point - start, segment) / segment.sqrMagnitude);
        return Vector3.Distance(point, start + fraction * segment);
    }

    static void VerifyForearmAngle(HoodedRogueSwordGrip weapon, string state)
    {
        var elbow = weapon.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var axis = (weapon.rightHand.position - elbow.position).normalized;
        float angle = Vector3.Angle(weapon.grip.up, axis);
        Require(Mathf.Abs(angle - 90f) < .15f, "Sword/forearm angle is " + angle + " in " + state);
    }

    static void VerifyWeapon(HoodedRogueSwordGrip weapon, int hash, string state)
    {
        if (HoodedRogueSwordGrip.IsTransfer(hash))
        {
            var current = weapon.animator.GetCurrentAnimatorStateInfo(0);
            VerifyTransfer(weapon, HoodedRogueSwordGrip.TransferHandWeight(hash, current.normalizedTime), state);
            return;
        }
        bool armed = HoodedRogueSwordGrip.IsArmed(hash);
        Require(weapon.sword.activeSelf == armed, "Sword visibility mismatch: " + state);
        Require(Mathf.Approximately(weapon.skin.GetBlendShapeWeight(weapon.gripShape), armed ? 100f : 0f),
            "Hand pose mismatch: " + state);
        if (!armed) return;

        Require(weapon.grip.parent == weapon.rightHand && weapon.sword.transform.parent == weapon.grip,
            "Sword is detached from the right hand: " + state);
        float length = weapon.sword.GetComponentsInChildren<MeshFilter>().Max(f =>
            f.sharedMesh.bounds.size.y * f.transform.lossyScale.y);
        Require(Mathf.Abs(length - 1.04f) < .015f, "Unexpected sword length: " + length);
        Vector3 direction = weapon.grip.up;
        VerifyForearmAngle(weapon, state);
        float roll = HoodedRogueSwordGrip.BladeRoll(hash);
        Require(Quaternion.Angle(weapon.sword.transform.localRotation, Quaternion.AngleAxis(roll, Vector3.up)) < .1f,
            "Sword edge angle mismatch: " + state);
        Debug.Log($"SWORD_GRIP_CHECK {state} length={length:F3} m palm={weapon.grip.localPosition.ToString("F3")} " +
            $"blade={direction.ToString("F3")} roll={roll:F0} deg tilt={HoodedRogueSwordGrip.InwardTilt(hash):F0} deg");
    }

    static void Capture(HoodedRogueReview review, string folder, string state, float yaw,
        Vector3? target = null, float distance = 3.6f)
    {
        const int width = 850, height = 650;
        var rotation = Quaternion.Euler(8f, yaw, 0f);
        var camera = review.view;
        camera.transform.SetPositionAndRotation((target ?? review.pivot.position) + rotation * Vector3.back * distance, rotation);
        var buffer = RenderTexture.GetTemporary(width, height, 24);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = buffer;
            camera.Render();
            RenderTexture.active = buffer;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, state + "-" + yaw + ".png"), image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(buffer);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
