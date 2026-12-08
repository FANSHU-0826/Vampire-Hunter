using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

public static class VampireRetargetPreview
{
    const string Root = "Assets/Demo/Characters/VampireRetargetTest/";
    const string ScenePath = Root + "VampireRetargetPreview.unity";
    const string Source = "Assets/Demo/Characters/HoodedRogueReview/MixamoSwordMotions/";

    const string SwordRoot = "Assets/Demo/Characters/HoodedRogueReview/ReviewSword/";
    const string TextureRoot = Root + "Textures/";

    static readonly string[] Motions = { "Withdrawing Sword", "Sword Combo", "Rifle Block", "Sheathing Sword" };

    [MenuItem("Vampire Demo/Vampire Retarget/Build Preview")]
    public static void Build()
    {
        var path = Root + "vampire-rigged.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        var description = importer.humanDescription;
        var sourceRig = (ModelImporter)AssetImporter.GetAtPath(
            "Assets/Demo/Characters/HoodedRogueReview/hooded-rogue-rigged.fbx");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var bones = model.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
        description.human = sourceRig.humanDescription.human.Where(b => bones.Contains(b.boneName)).ToArray();
        importer.humanDescription = description;
        importer.SaveAndReimport();
        model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        if (!avatar || !avatar.isValid || !avatar.isHuman)
            throw new InvalidOperationException("Vampire Humanoid Avatar is invalid. Inspect the FBX Rig configuration.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var actor = (GameObject)PrefabUtility.InstantiatePrefab(model);
        var animator = actor.GetComponent<Animator>() ?? actor.AddComponent<Animator>();
        animator.avatar = avatar;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var controllerPath = Root + "VampirePreview.controller";
        AssetDatabase.DeleteAsset(controllerPath);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        var states = Motions.Select(name =>
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(Source + name + ".fbx").OfType<AnimationClip>()
                .First(c => c.humanMotion && !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            var state = machine.AddState(name);
            state.motion = clip;
            return state;
        }).ToArray();
        for (int i = 0; i < states.Length; i++)
        {
            var transition = states[i].AddTransition(states[(i + 1) % states.Length]);
            transition.hasExitTime = true;
            transition.exitTime = 0.98f;
            transition.hasFixedDuration = true;
            transition.duration = 0.15f;
        }

        var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (!hand) throw new InvalidOperationException("Vampire RightHand mapping missing.");
        foreach (var state in states)
        {
            var clip = (AnimationClip)state.motion;
            var graph = PlayableGraph.Create("Retarget probe");
            try
            {
                var playable = AnimationClipPlayable.Create(graph, clip);
                var output = AnimationPlayableOutput.Create(graph, "Vampire", animator);
                output.SetSourcePlayable(playable);
                graph.Play();
                playable.SetTime(clip.length * 0.1f);
                graph.Evaluate(0);
                var start = hand.localRotation;
                float maxAngle = 0;
                for (int sample = 2; sample <= 9; sample++)
                {
                    playable.SetTime(clip.length * sample / 10f);
                    graph.Evaluate(0);
                    maxAngle = Mathf.Max(maxAngle, Quaternion.Angle(start, hand.localRotation));
                }
                if (!(maxAngle > 1f)) throw new InvalidOperationException("RightHand did not animate for " + state.name);
                Debug.Log($"VAMPIRE_RETARGET PASS {state.name}: {clip.length:F2}s, right-hand rotation {maxAngle:F1} degrees");
            }
            finally { graph.Destroy(); }
        }
        animator.runtimeAnimatorController = controller;
        animator.Rebind();
        var actorMaterial = PrepareVampireMaterial();
        foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            skin.sharedMaterials = skin.sharedMaterials.Select(_ => actorMaterial).ToArray();
        var bounds = actor.GetComponentsInChildren<Renderer>().Select(r => r.bounds)
            .Aggregate((first, next) => { first.Encapsulate(next); return first; });
        var h = Mathf.Max(bounds.size.y, 0.1f);
        AttachSword(animator, hand, h);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var lateral = Vector3.ProjectOnPlane(right.position - left.position, Vector3.up).normalized;
        var forward = Vector3.Cross(lateral, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.5f) forward = Vector3.forward;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Preview Floor";
        floor.transform.position = new Vector3(bounds.center.x, bounds.min.y - 0.01f, bounds.center.z);
        floor.transform.localScale = Vector3.one * h * 0.5f;

        var camera = new GameObject("Preview Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.13f, 0.16f, 0.2f);
        camera.transform.position = bounds.center + (forward + lateral * 0.38f + Vector3.up * 0.16f) * h * 2.3f;
        camera.transform.LookAt(bounds.center + Vector3.up * h * 0.03f);
        camera.orthographic = true;
        camera.orthographicSize = h * 0.80f;
        var light = new GameObject("Preview Key Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.transform.rotation = Quaternion.LookRotation(-forward + Vector3.down);
        RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("VAMPIRE_RETARGET preview saved: " + ScenePath);
    }

    static Material PrepareVampireMaterial()
    {
        var path = Root + "Vampire Preview.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureRoot + "vampire-rigged_basecolor.jpg");
        if (!baseColor)
            throw new InvalidOperationException("Vampire base color texture is missing.");
        material.SetTexture("_BaseMap", baseColor);

        var normalPath = TextureRoot + "vampire-rigged_normal.jpg";
        var normalImporter = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (normalImporter.textureType != TextureImporterType.NormalMap)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
        }
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.EnableKeyword("_NORMALMAP");
        var maskPath = TextureRoot + "MetallicSmoothness.png";
        if (!File.Exists(maskPath))
        {
            var metal = ReadMap("metallic");
            var roughness = ReadMap("roughness");
            var packed = new Texture2D(metal.width, metal.height, TextureFormat.RGBA32, false, true);
            var colors = metal.GetPixels32();
            var roughPixels = roughness.GetPixels32();
            for (int i = 0; i < colors.Length; i++)
                colors[i].a = (byte)(255 - roughPixels[i].r);
            packed.SetPixels32(colors);
            packed.Apply();
            File.WriteAllBytes(maskPath, packed.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(metal);
            UnityEngine.Object.DestroyImmediate(roughness);
            UnityEngine.Object.DestroyImmediate(packed);
            AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceSynchronousImport);
        }
        var maskImporter = (TextureImporter)AssetImporter.GetAtPath(maskPath);
        if (maskImporter.sRGBTexture)
        {
            maskImporter.sRGBTexture = false;
            maskImporter.SaveAndReimport();
        }
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
        material.SetFloat("_Metallic", 1f);
        material.SetFloat("_Smoothness", 0.85f);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D ReadMap(string name)
    {
        var map = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!map.LoadImage(File.ReadAllBytes(TextureRoot + "vampire-rigged_metallic-roughness_" + name + ".jpg")))
            throw new InvalidOperationException("Could not decode Vampire " + name + " texture.");
        return map;
    }

    static void AttachSword(Animator animator, Transform hand, float height)
    {
        var socket = new GameObject("Vampire Sword Grip").transform;
        socket.SetParent(hand, false);
        var forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var wristToPalm = (hand.position - forearm.position).normalized;
        var bladeAxis = Vector3.ProjectOnPlane(hand.TransformDirection(new Vector3(0.88f, 0, 0.48f)), wristToPalm).normalized;
        if (bladeAxis.sqrMagnitude < 0.1f)
            bladeAxis = Vector3.ProjectOnPlane(hand.forward, wristToPalm).normalized;
        var gripPosition = hand.position + wristToPalm * height * 0.044f;
        socket.SetPositionAndRotation(gripPosition, Quaternion.LookRotation(wristToPalm, bladeAxis));
        var sword = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(SwordRoot + "UserSword.obj"), socket);
        sword.name = "Hunter Sword";
        sword.transform.localPosition = Vector3.zero;
        sword.transform.localRotation = Quaternion.identity;
        var scale = socket.lossyScale;
        var lengthScale = height / 1.8f;
        sword.transform.localScale = new Vector3(lengthScale / scale.x, lengthScale / scale.y, lengthScale / scale.z);
        var material = AssetDatabase.LoadAssetAtPath<Material>(SwordRoot + "Hunter Sword.mat");
        foreach (var renderer in sword.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterial = material;
        sword.SetActive(false);
        var visibility = animator.gameObject.AddComponent<VampirePreviewSword>();
        visibility.animator = animator;
        visibility.sword = sword;
        Debug.Log("VAMPIRE_RETARGET textured material and sword socket attached");
    }

    [MenuItem("Vampire Demo/Vampire Retarget/Build and Play")]
    public static void BuildAndPlay()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
        OpenAndPlay();
    }

    [MenuItem("Vampire Demo/Vampire Retarget/Open and Play")]
    public static void OpenAndPlay()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath);
        EditorSceneManager.playModeStartScene = null;
        EditorApplication.EnterPlaymode();
    }
}
