using System;
using UnityEditor;
using UnityEngine;

public static partial class BuildThroneRoom
{
    const string MentorFolder = "Assets/Demo/Characters/MentorVampire";
    const string MentorMaterial = MentorFolder + "/Elias Vampire.mat";

    internal static Animator AddMentorModel(Transform mentor, RuntimeAnimatorController controller)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(MentorVampireImporter.ModelPath);
        var material = AssetDatabase.LoadAssetAtPath<Material>(MentorMaterial);
        if (source == null || material == null || controller == null)
            throw new InvalidOperationException("The Elias vampire model, material or animation controller is missing.");

        var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, mentor);
        visual.name = "Elias Vampire Model";
        visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var animator = visual.GetComponentInChildren<Animator>();
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
        {
            UnityEngine.Object.DestroyImmediate(visual);
            throw new InvalidOperationException("The Elias vampire model requires a valid Humanoid avatar.");
        }

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        Transform hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var grip = new GameObject("Dagger Grip").transform;
        grip.SetParent(hand, false);
        grip.SetLocalPositionAndRotation(new Vector3(0.030f, 0.134f, -0.016f),
            Quaternion.LookRotation(-MentorVampireImporter.BackOfPalm, MentorVampireImporter.PalmWidth));
        foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skin.sharedMaterial = material;
            skin.updateWhenOffscreen = true;
        }
        return animator;
    }
}
