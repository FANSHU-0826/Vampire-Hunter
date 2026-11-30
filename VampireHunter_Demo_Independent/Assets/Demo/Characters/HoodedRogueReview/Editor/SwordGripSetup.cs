using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class SwordGripSetup
{
    const string Root = "Assets/Demo/Characters/HoodedRogueReview/ReviewSword/";
    const string GripName = "Right Hand Sword Grip";
    const string PoseName = "Right Sword Grip";
    static readonly Vector3 ThumbSide = new Vector3(.88f, 0f, .48f).normalized;
    static readonly Vector3 PalmFace = Vector3.Cross(Vector3.up, ThumbSide);

    public static void InstallAndVerify()
    {
        EditorSceneManager.OpenScene(HoodedRogueReviewTools.ScenePath);
        var review = Object.FindObjectOfType<HoodedRogueReview>();
        var skin = review.actor.GetComponentInChildren<SkinnedMeshRenderer>();
        var hand = review.actor.GetBoneTransform(HumanBodyBones.RightHand);
        var gripPreview = review.GetComponent<HoodedRogueSwordGrip>();
        if (!gripPreview)
            gripPreview = review.gameObject.AddComponent<HoodedRogueSwordGrip>();

        var grip = hand.Find(GripName);
        if (grip)
            Object.DestroyImmediate(grip.gameObject);
        grip = new GameObject(GripName).transform;
        grip.SetParent(hand, false);

        // The socket stays centered between the curled fingers and the palm.
        grip.SetLocalPositionAndRotation(new Vector3(-.014f, .123f, -.026f),
            Quaternion.LookRotation(PalmFace, ThumbSide));

        var swordPath = Root + "UserSword.obj";
        var importer = (ModelImporter)AssetImporter.GetAtPath(swordPath);
        if (importer.importNormals != ModelImporterNormals.Calculate)
        {
            importer.importNormals = ModelImporterNormals.Calculate;
            importer.SaveAndReimport();
        }
        var sword = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(swordPath), grip);
        sword.name = "Hunter Sword";
        var material = PrepareMaterial();
        foreach (var renderer in sword.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterial = material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(sword);

        var modelPath = "Assets/Demo/Characters/HoodedRogueReview/hooded-rogue-rigged.fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        var original = model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
        skin.sharedMesh = PrepareGripMesh(original, Array.IndexOf(skin.bones, hand));
        PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
        gripPreview.animator = review.actor;
        gripPreview.rightHand = hand;
        gripPreview.grip = grip;
        gripPreview.sword = sword;
        gripPreview.skin = skin;
        gripPreview.gripShape = skin.sharedMesh.GetBlendShapeIndex(PoseName);
        sword.SetActive(false);
        EditorSceneManager.MarkSceneDirty(review.gameObject.scene);
        if (!EditorSceneManager.SaveScene(review.gameObject.scene))
            throw new InvalidOperationException("Could not save the sword review scene.");
        AssetDatabase.SaveAssets();
        Debug.Log("SWORD_GRIP_INSTALLED");
        HoodedRogueReviewTools.Verify();
    }

    static Material PrepareMaterial()
    {
        var path = Root + "Hunter Sword.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }

        var normal = (TextureImporter)AssetImporter.GetAtPath(Root + "Normal.png");
        if (normal.textureType != TextureImporterType.NormalMap)
        {
            normal.textureType = TextureImporterType.NormalMap;
            normal.SaveAndReimport();
        }

        var maskPath = Root + "MetallicSmoothness.png";
        if (!File.Exists(maskPath))
        {
            var metal = ReadMap("Metallic.png");
            var rough = ReadMap("Roughness.png");
            const int size = 1024;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size, v = (y + .5f) / size;
                byte metallic = (byte)(metal.GetPixelBilinear(u, v).r * 255f);
                byte smoothness = (byte)((1f - rough.GetPixelBilinear(u, v).r) * 255f);
                pixels[y * size + x] = new Color32(metallic, metallic, metallic, smoothness);
            }
            var packed = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            packed.SetPixels32(pixels);
            packed.Apply();
            File.WriteAllBytes(maskPath, packed.EncodeToPNG());
            Object.DestroyImmediate(packed);
            Object.DestroyImmediate(metal);
            Object.DestroyImmediate(rough);
            AssetDatabase.ImportAsset(maskPath, ImportAssetOptions.ForceSynchronousImport);
        }
        var mask = (TextureImporter)AssetImporter.GetAtPath(maskPath);
        if (mask.sRGBTexture)
        {
            mask.sRGBTexture = false;
            mask.SaveAndReimport();
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "BaseColor.png"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Normal.png"));
        material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.SetFloat("_Smoothness", .62f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D ReadMap(string name)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!texture.LoadImage(File.ReadAllBytes(Root + name)))
            throw new InvalidOperationException("Could not read sword texture " + name);
        return texture;
    }

    static Mesh PrepareGripMesh(Mesh original, int handIndex)
    {
        if (handIndex < 0)
            throw new InvalidOperationException("Right hand is missing from the skin.");
        var path = Root + "Hooded Rogue Grip Mesh.asset";
        var newMesh = Object.Instantiate(original);
        newMesh.name = "Hooded Rogue Grip Mesh";
        var verts = original.vertices;
        var norms = original.normals;
        var weights = original.boneWeights;
        var toHand = original.bindposes[handIndex];
        var toMesh = toHand.inverse;
        var delta = new Vector3[verts.Length];
        var normalDelta = new Vector3[verts.Length];
        int changed = 0;

        for (int i = 0; i < verts.Length; i++)
        {
            float weight = HandWeight(weights[i], handIndex);
            if (weight < .33f)
                continue;
            var point = toHand.MultiplyPoint3x4(verts[i]);
            if (point.y < .104f)
                continue;

            Vector3 corrected;
            Quaternion turn;
            if (point.x > .018f)
            {
                float thumb = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.104f, .154f, point.y)) *
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.018f, .032f, point.x));
                turn = Quaternion.AngleAxis(-28f * thumb, Vector3.up);
                var thumbBase = new Vector3(.028f, .102f, 0f);
                corrected = thumbBase + turn * (point - thumbBase) + thumb * (-ThumbSide * .009f + PalmFace * .012f);
            }
            else
            {
                // Stagger the knuckles so the little finger curls below the index finger.
                float knuckle = Mathf.Lerp(.115f, .145f, Mathf.InverseLerp(-.065f, -.006f, point.x));
                float finger = point.y - knuckle;
                if (finger <= 0)
                    continue;
                // Approximate the proximal and middle joints with smoothed bends.
                float first = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, .025f, finger));
                float second = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.023f, .055f, finger));
                var basePoint = new Vector3(point.x, knuckle, point.z + finger * .27f);
                var firstTurn = Quaternion.AngleAxis(-58f * first, ThumbSide);
                var secondTurn = Quaternion.AngleAxis(-77f * second, ThumbSide);
                var middle = Vector3.up * .028f;
                corrected = basePoint + firstTurn * (middle + secondTurn * (point - basePoint - middle));
                turn = firstTurn * secondTurn;
            }
            float amount = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.33f, .83f, weight));
            delta[i] = toMesh.MultiplyVector(corrected - point) * amount;
            normalDelta[i] = (toMesh.MultiplyVector(turn * toHand.MultiplyVector(norms[i])).normalized - norms[i]) * amount;
            if (delta[i].sqrMagnitude > 1e-8f)
                changed++;
        }

        if (changed < 150)
            throw new InvalidOperationException("Not enough hand vertices for the grip pose.");
        newMesh.AddBlendShapeFrame(PoseName, 100f, delta, normalDelta, null);
        var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!saved)
        {
            AssetDatabase.CreateAsset(newMesh, path);
            saved = newMesh;
        }
        else
        {
            EditorUtility.CopySerialized(newMesh, saved);
            Object.DestroyImmediate(newMesh);
            EditorUtility.SetDirty(saved);
        }
        Debug.Log($"SWORD_GRIP_MESH {changed} right-hand vertices adjusted");
        return saved;
    }

    static float HandWeight(BoneWeight weight, int index) =>
        (weight.boneIndex0 == index ? weight.weight0 : 0f) +
        (weight.boneIndex1 == index ? weight.weight1 : 0f) +
        (weight.boneIndex2 == index ? weight.weight2 : 0f) +
        (weight.boneIndex3 == index ? weight.weight3 : 0f);
}
