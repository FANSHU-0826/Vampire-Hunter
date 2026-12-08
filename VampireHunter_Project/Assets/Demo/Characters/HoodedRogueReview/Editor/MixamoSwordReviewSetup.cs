using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class MixamoSwordReviewSetup
{
    const string Root = "Assets/Demo/Characters/HoodedRogueReview/";

    static readonly (string File, string State)[] Motions =
    {
        ("Sword Combo", "Mixamo Sword Combo"),
        ("Sword Death", "Mixamo Sword Death"),
        ("Withdrawing Sword", "Mixamo Draw Sword"),
        ("Sheathing Sword", "Mixamo Sheathe Sword")
    };

    public static void InstallAndVerify()
    {
        var clips = Motions.Select(pair => ImportClip(pair.File)).ToArray();
        var path = Root + "HoodedRogueReview.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        var machine = controller.layers[0].stateMachine;
        for (int i = 0; i < clips.Length; i++)
        {
            string stateName = Motions[i].State;
            var state = machine.states.Select(child => child.state).FirstOrDefault(existing => existing.name == stateName);
            if (!state)
                state = machine.AddState(stateName, new Vector3(1030, 140 + 60 * i));
            state.motion = clips[i];
            EditorUtility.SetDirty(state);
        }

        EditorUtility.SetDirty(machine);
        AssetDatabase.SaveAssets();
        HoodedRogueReviewTools.Verify();
    }

    static AnimationClip ImportClip(string name)
    {
        string path = Root + "MixamoSwordMotions/" + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = true;
        importer.SaveAndReimport();

        var definitions = importer.defaultClipAnimations;
        foreach (var definition in definitions)
            definition.loopTime = false;
        importer.clipAnimations = definitions;
        importer.SaveAndReimport();
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var clip = assets.OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
        if (!clip.humanMotion || !assets.OfType<Avatar>().Any(a => a.isHuman && a.isValid))
            throw new InvalidOperationException("Invalid Mixamo Humanoid clip: " + name);
        Debug.Log($"MIXAMO_SWORD {name} length={clip.length:F3} s Humanoid");
        return clip;
    }
}
