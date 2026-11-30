using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class ZombiePackReviewSetup
{
    const string Root = "Assets/Demo/Characters/HoodedRogueReview/ZombiePack/";
    const string Model = Root + "Ch10_nonPBR.fbx";
    const string VerifyKey = "ZombiePackReviewSetup.Verify";
    static int index;
    static double sampleAfter;
    static Vector3 previousHand;
    static SkinnedMeshRenderer skin;
    static Mesh bake;
    static Vector3[] startVertices;

    static ZombiePackReviewSetup()
    {
        if (SessionState.GetBool(VerifyKey, false))
            EditorApplication.update += Tick;
    }

    public static void InstallAndVerify()
    {
        var skinImporter = (ModelImporter)AssetImporter.GetAtPath(Model);
        skinImporter.animationType = ModelImporterAnimationType.Human;
        skinImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        skinImporter.importAnimation = false;
        skinImporter.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        skinImporter.SaveAndReimport();

        var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().Single();
        if (!avatar.isHuman || !avatar.isValid)
            throw new InvalidOperationException("Zombie model did not import a valid Humanoid Avatar");

        string[] paths = Directory.GetFiles(Root + "Motions", "*.fbx").OrderBy(p => p, StringComparer.Ordinal).ToArray();
        string[] names = paths.Select(Path.GetFileNameWithoutExtension).ToArray();
        var motions = paths.Select(path => ImportMotion(path, avatar)).ToArray();
        string controllerPath = Root + "ZombiePackReview.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (!controller)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        if (controller.layers.Length == 0)
            controller.AddLayer("Base Layer");
        var machine = controller.layers[0].stateMachine;
        for (int i = 0; i < names.Length; i++)
        {
            string stateName = names[i];
            var state = machine.states.Select(entry => entry.state).FirstOrDefault(entry => entry.name == stateName);
            if (!state)
                state = machine.AddState(stateName, new Vector3(230 * (i % 5), 110 + 62 * (i / 5)));
            state.motion = motions[i];
            if (names[i] == "zombie idle") machine.defaultState = state;
        }
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        EditorSceneManager.OpenScene(HoodedRogueReviewTools.ScenePath);
        var review = Object.FindObjectOfType<HoodedRogueReview>();
        if (review.zombieReview)
        {
            Object.DestroyImmediate(review.zombieReview.focus.gameObject);
            Object.DestroyImmediate(review.zombieReview.gameObject);
        }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        model.name = "Zombie Pack Review";
        model.transform.position = new Vector3(4.65f, 0, 0);
        var animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        PrefabUtility.RecordPrefabInstancePropertyModifications(model);
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

        var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0 || renderers.Any(r => r.bones.Length == 0 || r.bones.Any(b => !b)))
            throw new InvalidOperationException("Zombie model has invalid skin bindings.");
        ApplyMaterials(renderers);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);

        var focus = new GameObject("Zombie Orbit Pivot").transform;
        focus.position = new Vector3(bounds.center.x, bounds.extents.y, bounds.center.z);
        var zombie = model.AddComponent<ZombiePackReview>();
        zombie.animator = animator;
        zombie.focus = focus;
        zombie.motions = names;
        review.zombieReview = zombie;
        EditorSceneManager.MarkSceneDirty(review.gameObject.scene);
        if (!EditorSceneManager.SaveScene(review.gameObject.scene))
            throw new InvalidOperationException("Unable to save the new preview character.");
        AssetDatabase.SaveAssets();
        Debug.Log($"ZOMBIE_MODEL avatar={avatar.name} skinRenderers={renderers.Length} bones={renderers[0].bones.Length} actions={motions.Length}");
        SessionState.SetBool(VerifyKey, true);
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static AnimationClip ImportMotion(string path, Avatar avatar)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importer.sourceAvatar = avatar;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = true;
        importer.SaveAndReimport();
        var file = Path.GetFileNameWithoutExtension(path);
        var definitions = importer.defaultClipAnimations;
        foreach (var definition in definitions)
        {
            definition.name = file;
            definition.loopTime = file.Contains("idle") || file.Contains("walking") || file.Contains("running");
        }
        importer.clipAnimations = definitions;
        importer.SaveAndReimport();
        var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
        if (!clip.humanMotion)
            throw new InvalidOperationException("Invalid Humanoid clip " + path);
        return clip;
    }

    static void ApplyMaterials(SkinnedMeshRenderer[] renderers)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var originals = renderers.SelectMany(r => r.sharedMaterials).Distinct().ToArray();
        var materials = originals.ToDictionary(m => m, m =>
        {
            string part = m.name == "Ch10_body" ? "1001" : m.name == "Ch10_body1" ? "1002" :
                throw new InvalidOperationException("Unknown zombie material " + m.name);
            string prefix = Root + "Textures/Ch10_" + part;
            string normalPath = prefix + "_Normal.png";
            var normalImporter = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            if (normalImporter.textureType != TextureImporterType.NormalMap)
            {
                normalImporter.textureType = TextureImporterType.NormalMap;
                normalImporter.SaveAndReimport();
            }

            string materialPath = Root + m.name + " URP.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(shader) { name = m.name + " URP" };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            var diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + "_Diffuse.png");
            material.SetTexture("_BaseMap", diffuse);
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", .2f);
            EditorUtility.SetDirty(material);
            Debug.Log($"ZOMBIE_MATERIAL {m.name} diffuse={diffuse.name}");
            return material;
        });
        foreach (var renderer in renderers)
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => materials[m]).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.timeSinceLevelLoad < .2f) return;
        try
        {
            var review = Object.FindObjectOfType<HoodedRogueReview>();
            var zombie = review.zombieReview;
            var actor = zombie.animator;
            var name = zombie.motions[index];
            int hash = Animator.StringToHash("Base Layer." + name);
            if (!actor.isInitialized || !actor.avatar.isValid || !actor.HasState(0, hash))
                throw new InvalidOperationException("Missing zombie state " + name);
            if (!skin)
            {
                skin = actor.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.sharedMesh.vertexCount).First();
                bake = new Mesh();
            }
            if (sampleAfter == 0)
            {
                actor.Play(hash, 0, .06f);
                actor.Update(0f);
                skin.BakeMesh(bake);
                startVertices = bake.vertices;
                previousHand = actor.GetBoneTransform(HumanBodyBones.RightHand).position;
                actor.Play(hash, 0, .56f);
                sampleAfter = EditorApplication.timeSinceStartup + .03;
                return;
            }
            if (EditorApplication.timeSinceStartup < sampleAfter) return;
            if (actor.GetCurrentAnimatorStateInfo(0).fullPathHash != hash)
                throw new InvalidOperationException("Failed to play " + name);
            skin.BakeMesh(bake);
            var vertices = bake.vertices;
            float maxDelta = vertices.Zip(startVertices, (a, b) => Vector3.Distance(a, b)).Max();
            if (!(maxDelta > .003f) || float.IsInfinity(maxDelta))
                throw new InvalidOperationException("No valid skin deformation for " + name);
            Debug.Log($"ZOMBIE_MOTION {name} skinDelta={maxDelta:F3} wristDelta={Vector3.Distance(previousHand, actor.GetBoneTransform(HumanBodyBones.RightHand).position):F3}");
            if (name == "zombie idle" || name == "zombie attack" || name == "walking" || name == "zombie stand up")
                Capture(review.view, zombie.focus.position, name);
            if (++index >= zombie.motions.Length)
            {
                Debug.Log($"ZOMBIE_VERIFY PASS {index}/{zombie.motions.Length}");
                Finish(0);
            }
            sampleAfter = 0;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Finish(1);
        }
    }

    static void Capture(Camera camera, Vector3 focus, string name)
    {
        string output = Environment.GetEnvironmentVariable("VH_ZOMBIE_CAPTURE_DIR");
        if (string.IsNullOrEmpty(output)) return;
        const int width = 850, height = 650;
        var rotation = Quaternion.Euler(8f, 155f, 0);
        camera.transform.SetPositionAndRotation(focus + rotation * Vector3.back * 3.6f, rotation);
        var rt = RenderTexture.GetTemporary(width, height, 24);
        var previous = RenderTexture.active;
        var png = new Texture2D(width, height, TextureFormat.RGB24, false);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        png.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        png.Apply();
        File.WriteAllBytes(Path.Combine(output, name + ".png"), png.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(png);
    }

    static void Finish(int result)
    {
        SessionState.EraseBool(VerifyKey);
        EditorApplication.update -= Tick;
        EditorApplication.Exit(result);
    }
}
