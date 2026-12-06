using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class BuildThroneRoom
{
    const string GothicSkylinePath = "Assets/Demo/Environment/ThroneRoom/GothicNightSkyline.png";

    static void BuildEntryTerrace(Transform gate, Material stone)
    {
        var terrace = new GameObject("Moonlit Entry Terrace").transform;
        terrace.SetParent(gate, false);
        Vector3 edge = gate.TransformPoint(new Vector3(0f, 0f, -4.40f));
        Material iron = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/M_DarkSteel.mat");

        DecorativeBlock("Limestone terrace curb", edge + Vector3.up * 0.14f,
            new Vector3(7.68f, 0.28f, 0.41f), stone, terrace);
        DecorativeBlock("Iron balustrade rail", edge + Vector3.up * 0.94f,
            new Vector3(7.06f, 0.09f, 0.11f), iron, terrace);
        for (int i = -7; i <= 7; i++)
        {
            Vector3 foot = edge + gate.right * (i * 0.46f);
            DecorativeBlock("Iron baluster", foot + Vector3.up * 0.62f,
                new Vector3(0.067f, 0.72f, 0.067f), iron, terrace);
            GameObject finial = DecorativeBlock("Baluster spear finial", foot + Vector3.up * 1.01f,
                new Vector3(0.13f, 0.13f, 0.08f), iron, terrace);
            finial.transform.rotation = gate.rotation * Quaternion.Euler(0f, 0f, 45f);
        }
        AddTerraceBarrier(terrace, "Terrace railing collision", gate.InverseTransformPoint(edge), new Vector3(7.94f, 4.3f, 0.23f));

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 post = edge + gate.right * (side * 3.63f);
            DecorativeBlock("Stone railing pier", post + Vector3.up * 0.64f,
                new Vector3(0.43f, 1.28f, 0.5f), stone, terrace);
            DecorativeBlock("Carved pier cap", post + Vector3.up * 1.29f,
                new Vector3(0.56f, 0.20f, 0.6f), stone, terrace);

            Vector3 returnCurb = post + gate.forward * 0.60f;
            DecorativeBlock("Side parapet", returnCurb + Vector3.up * 0.44f,
                new Vector3(0.32f, 0.88f, 1.24f), stone, terrace);
            AddTerraceBarrier(terrace, "Side parapet collision", gate.InverseTransformPoint(returnCurb),
                new Vector3(0.31f, 4.3f, 1.24f));
        }

        for (int step = 0; step < 2; step++)
        {
            float height = 0.10f - step * 0.046f;
            Vector3 tread = edge + gate.forward * (0.93f - step * 0.34f) + Vector3.up * (height * 0.5f);
            CreatePrimitive("Shallow terrace step", PrimitiveType.Cube, tread, new Vector3(7.24f, height, 0.35f), stone, terrace);
        }

        BuildGothicSkyline(gate, terrace);
        var moonlight = new GameObject("Terrace moonlight").AddComponent<Light>();
        moonlight.transform.SetParent(terrace, false);
        moonlight.transform.localPosition = new Vector3(-3.1f, 4.4f, -5.7f);
        moonlight.transform.rotation = Quaternion.LookRotation(gate.TransformPoint(new Vector3(0.4f, 0.15f, -2.45f))
            - moonlight.transform.position);
        moonlight.type = LightType.Spot;
        moonlight.spotAngle = 78f;
        moonlight.color = new Color(0.51f, 0.68f, 0.95f);
        moonlight.intensity = 1.55f;
        moonlight.range = 8.5f;
        moonlight.renderMode = LightRenderMode.ForcePixel;
    }

    static void AddTerraceBarrier(Transform parent, string name, Vector3 localPosition, Vector3 size)
    {
        var barrier = new GameObject(name).AddComponent<BoxCollider>();
        barrier.transform.SetParent(parent, false);
        barrier.transform.localPosition = localPosition + Vector3.up * (size.y * 0.5f);
        barrier.size = size;
    }

    static void BuildGothicSkyline(Transform gate, Transform terrace)
    {
        var importer = AssetImporter.GetAtPath(GothicSkylinePath) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing the Gothic night skyline texture.");
        if (importer.wrapMode != TextureWrapMode.Clamp || importer.npotScale != TextureImporterNPOTScale.None)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        const string materialPath = MaterialPath + "/M_GothicNightSkyline.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Unlit/Texture"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(GothicSkylinePath);
        EditorUtility.SetDirty(material);

        const int segments = 36;
        const int rows = 3;
        float[] heights = { -12f, 23.2f, 39f };
        float[] verticalUv = { 0f, 0.88f, 1f };
        var vertices = new Vector3[(segments + 1) * rows];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[segments * (rows - 1) * 6];
        for (int segment = 0; segment <= segments; segment++)
        {
            float u = segment / (float)segments;
            float angle = Mathf.Lerp(-68f, 68f, u) * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, -Mathf.Cos(angle));
            for (int row = 0; row < rows; row++)
            {
                int vertex = segment * rows + row;
                vertices[vertex] = direction * 32f + Vector3.up * heights[row];
                normals[vertex] = -direction;
                uv[vertex] = new Vector2(u, verticalUv[row]);
                if (segment == segments || row == rows - 1) continue;

                int triangle = (segment * (rows - 1) + row) * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + rows;
                triangles[triangle + 2] = vertex + 1;
                triangles[triangle + 3] = vertex + 1;
                triangles[triangle + 4] = vertex + rows;
                triangles[triangle + 5] = vertex + rows + 1;
            }
        }
        var mesh = new Mesh { vertices = vertices, normals = normals, uv = uv, triangles = triangles };
        mesh.RecalculateBounds();
        var skyline = RoomSurface("Gothic Skyline", StoreRoomMesh("GothicNightSkyline", mesh), material,
            gate.TransformPoint(new Vector3(-2f, 0f, -4.18f)), gate.rotation, terrace);
        var renderer = skyline.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
