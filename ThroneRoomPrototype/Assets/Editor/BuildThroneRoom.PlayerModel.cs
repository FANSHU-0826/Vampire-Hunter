using System;
using UnityEditor;
using UnityEngine;

public static partial class BuildThroneRoom
{
    const string RogueFolder = "Assets/Demo/Characters/LatestRogue";
    const string RogueMaterial = RogueFolder + "/Hooded Rogue.mat";

    static Animator AddPlayerModel(Transform player, RuntimeAnimatorController controller)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(RogueDaggerGripImporter.ModelPath);
        if (source == null || controller == null)
            throw new InvalidOperationException("The Rogue model or the throne room animation controller is missing.");

        var material = AssetDatabase.LoadAssetAtPath<Material>(RogueMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(RogueFolder + "/hooded-rogue-rigged_basecolor.jpg");
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(RogueFolder + "/hooded-rogue-rigged_normal.jpg"));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Glossiness", 0.28f);
            AssetDatabase.CreateAsset(material, RogueMaterial);
        }

        var visual = (GameObject)PrefabUtility.InstantiatePrefab(source, player);
        visual.name = "Hooded Rogue Model";
        visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var animator = visual.GetComponentInChildren<Animator>();
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
        {
            UnityEngine.Object.DestroyImmediate(visual);
            throw new InvalidOperationException("The Rogue model requires a valid Humanoid avatar.");
        }

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            skin.sharedMaterial = material;
            skin.updateWhenOffscreen = true;
        }
        return animator;
    }

}
