using System;
using UnityEditor;
using UnityEngine;

public static partial class BuildThroneRoom
{
    const string CastleDoorAsset = "large_castle_door";

    static ThroneRoomEntryGate BuildReturnGate(Material stone)
    {
        var root = new GameObject("Throne Hall Return Gate");
        root.transform.position = new Vector3(0f, 0f, -17.62f);

        for (int side = -1; side <= 1; side += 2)
            CreatePrimitive("Entry Approach Side Wall", PrimitiveType.Cube, new Vector3(side * 3.94f, 3.5f, -19.31f),
                new Vector3(0.56f, 7.6f, 3.34f), stone, root.transform);

        BuildEntryTerrace(root.transform, stone);

        var barrier = root.AddComponent<BoxCollider>();
        barrier.center = new Vector3(0f, 3.44f, 0f);
        barrier.size = new Vector3(7.16f, 7.2f, 0.33f);
        var controller = root.AddComponent<ThroneRoomEntryGate>();
        InstallCastleDoor(controller, barrier);
        return controller;
    }

    static void InstallCastleDoor(ThroneRoomEntryGate controller, BoxCollider barrier)
    {
        string path = PolyHavenPath + "/" + CastleDoorAsset + "/" + CastleDoorAsset + "_2k.fbx";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Missing castle door model: " + path);

        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.name = "Ironbound Castle Doors";
        model.transform.SetParent(controller.transform, false);
        model.transform.localPosition = new Vector3(-0.164f, -0.035f, 0.31f);
        model.transform.localScale = new Vector3(3.60f, 2.48f, 3.60f);

        Material wood = ImportedPBR("CastleDoor", CastleDoorAsset, CastleDoorAsset, "2k", Color.white, 0.75f);
        foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = wood;

        // The imported FBX is mirrored on X. The source's right leaf sits on the hall's left.
        Transform leftLeaf = model.transform.Find(CastleDoorAsset + "_right");
        Transform rightLeaf = model.transform.Find(CastleDoorAsset + "_left");
        var closedRotation = Quaternion.Euler(-90f, 0f, 0f);
        foreach (var leaf in new[] { leftLeaf, rightLeaf })
        {
            leaf.localRotation = closedRotation;
            Bounds bounds = leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
            var collider = leaf.gameObject.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        controller.Configure(leftLeaf, rightLeaf, closedRotation, barrier);
        controller.SetClosed(false, immediate: true);
    }
}
