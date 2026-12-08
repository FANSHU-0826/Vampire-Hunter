using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class SwordReviewSetup
{
    const string Folder = "Assets/Demo/Characters/HoodedRogueReview/";
    static readonly string[] Files = { "sword_regular_combo", "sword_block", "sword_light_a", "sword_light_a_rec", "sword_idle" };
    static readonly int[] Indices = { 0, 1, 7, 8, 9 };

    public static void InstallAndVerify()
    {
        var clips = Files.Select(Import).ToArray();
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Folder + "HoodedRogueReview.controller");
        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states.Where(child => child.state.name == "Native Walk" || child.state.name == "Native Run"))
            machine.RemoveState(child.state);
        for (int i = 0; i < clips.Length; i++)
        {
            var name = HoodedRogueReview.States[Indices[i]];
            var state = machine.states.Select(child => child.state).FirstOrDefault(old => old.name == name);
            if (!state)
                state = machine.AddState(name, new Vector3(780, 140 + i * 58));
            state.motion = clips[i];
            EditorUtility.SetDirty(state);
        }
        EditorUtility.SetDirty(machine);
        AssetDatabase.SaveAssets();
        HoodedRogueReviewTools.Verify();
    }

    static AnimationClip Import(string name)
    {
        var path = Folder + "SwordMotions/" + name + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        var map = new Dictionary<string, string> {
            {"Hips","pelvis"}, {"Spine","spine_01"}, {"Chest","spine_02"}, {"UpperChest","spine_03"},
            {"Neck","neck_01"}, {"Head","Head"}
        };
        foreach (var side in new[] { "Left", "Right" })
        {
            string suffix = side == "Left" ? "_l" : "_r";
            map.Add(side + "Shoulder", "clavicle" + suffix);
            map.Add(side + "UpperArm", "upperarm" + suffix);
            map.Add(side + "LowerArm", "lowerarm" + suffix);
            map.Add(side + "Hand", "hand" + suffix);
            map.Add(side + "UpperLeg", "thigh" + suffix);
            map.Add(side + "LowerLeg", "calf" + suffix);
            map.Add(side + "Foot", "foot" + suffix);
            map.Add(side + "Toes", "ball" + suffix);
        }
        var description = importer.humanDescription;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var names = model.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
        description.human = map.Select(pair => new HumanBone {
            humanName = pair.Key,
            boneName = names.First(key => string.Equals(key, pair.Value, StringComparison.OrdinalIgnoreCase)),
            limit = new HumanLimit { useDefaultValues = true }
        }).ToArray();
        importer.humanDescription = description;
        var settings = importer.defaultClipAnimations;
        foreach (var setting in settings)
            setting.loopTime = name == "sword_idle";
        importer.clipAnimations = settings;
        importer.SaveAndReimport();
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var clip = assets.OfType<AnimationClip>().Single(t => !t.name.StartsWith("__"));
        if (!clip.humanMotion || !assets.OfType<Avatar>().Any(a => a.isHuman && a.isValid))
            throw new InvalidOperationException("Invalid Humanoid motion: " + name);
        Debug.Log($"SWORD_IMPORTED {name}: {clip.length:F3} s, Humanoid");
        return clip;
    }
}
