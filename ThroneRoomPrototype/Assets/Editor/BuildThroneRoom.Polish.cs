using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class BuildThroneRoom
{
    const string MeshPath = "Assets/Generated/RoomMeshes";

    static Mesh StoreRoomMesh(string name, Mesh mesh)
    {
        mesh.name = name;
        if (mesh.uv.Length == mesh.vertexCount) mesh.RecalculateTangents();
        System.IO.Directory.CreateDirectory(MeshPath);
        string path = MeshPath + "/" + name + ".asset";
        Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (saved == null)
        {
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, saved);
        saved.name = name;
        Object.DestroyImmediate(mesh);
        EditorUtility.SetDirty(saved);
        return saved;
    }

    static GameObject RoomSurface(string name, Mesh mesh, Material material, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        GameObject go = new GameObject(name);
        go.transform.SetPositionAndRotation(position, rotation);
        if (parent != null) go.transform.SetParent(parent, true);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return go;
    }

    static void ApplyDressedMasonry(Material material)
    {
        Shader aged = Shader.Find("Vampire Hunter/Aged Interior Stone");
        if (aged != null) material.shader = aged;
        const string path = MaterialPath + "/DressedLimestone.asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture == null)
        {
            const int size = 512;
            texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            texture.name = "DressedLimestone";
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * 4f, v = y / (float)size * 8f;
                int row = Mathf.FloorToInt(v);
                u += (row % 2) * 0.5f;
                int column = Mathf.FloorToInt(u);
                float dx = Mathf.Min(u - column, 1f - (u - column));
                float dy = Mathf.Min(v - row, 1f - (v - row));
                float edge = Mathf.Min(dx, dy * 0.5f);
                float fine = Mathf.PerlinNoise(x * 0.34f, y * 0.34f);
                float cloud = Mathf.PerlinNoise(x * 0.033f, y * 0.033f);
                float block = Mathf.PerlinNoise((column % 4) * 2.7f + 3f, row * 3.1f);
                float value = 0.43f + fine * 0.035f + cloud * 0.05f + block * 0.065f;
                float bevel = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.008f, 0.026f, edge));
                value = Mathf.Lerp(0.245f + fine * 0.025f, value, bevel);
                pixels[y * size + x] = new Color(value * 0.95f, value * 0.97f, value);
            }
            texture.SetPixels(pixels); texture.Apply(); texture.wrapMode = TextureWrapMode.Repeat; texture.anisoLevel = 8;
            AssetDatabase.CreateAsset(texture, path);
        }
        material.color = new Color(0.77f, 0.79f, 0.83f);
        material.mainTexture = texture;
        material.mainTextureScale = Vector2.one;
        material.DisableKeyword("_NORMALMAP");
        material.SetFloat("_Metallic", 0f); material.SetFloat("_Glossiness", 0.12f);
        EditorUtility.SetDirty(material);
    }

    static void BuildCloseJointPaving(Material[] materials)
    {
        // Close joints and staggered courses remove the former oversized black checkerboard.
        for (int row = 0; row < 15; row++)
        for (int column = 0; column < 30; column++)
        {
            float x = -17.4f + column * 1.2f + (row % 2) * 0.6f;
            if (x > 17.45f) continue;
            int hash = (row * 17 + column * 31) % materials.Length;
            GameObject slab = CreatePrimitive("Limestone Slab " + row + " " + column, PrimitiveType.Cube,
                new Vector3(x, 0.014f, -16.8f + row * 2.4f), new Vector3(1.184f, 0.025f, 2.384f), materials[hash]);
            if ((row + column) % 3 == 0) slab.transform.Rotate(0f, 180f, 0f);
            Object.DestroyImmediate(slab.GetComponent<Collider>());
        }
    }

    static void BuildWornCarpet()
    {
        // Native material data: woven fibres, a cloth border, uneven worn edges and broad stains.
        const string texturePath = MaterialPath + "/CarpetWeave.asset";
        Texture2D fabric = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (fabric == null)
        {
            fabric = new Texture2D(256, 1024, TextureFormat.RGBA32, true);
            fabric.name = "CarpetWeave";
            Color[] pixels = new Color[256 * 1024];
            for (int y = 0; y < 1024; y++)
            for (int x = 0; x < 256; x++)
            {
                float u = x / 255f, v = y / 1023f;
                float grain = Mathf.PerlinNoise(u * 41f + 7f, v * 163f + 9f);
                float wear = Mathf.PerlinNoise(u * 5f + 3f, v * 17f + 2f);
                float thread = ((x + y) % 2 == 0 ? 0.94f : 1.04f);
                float edge = Mathf.Min(u, 1f - u);
                float fray = 0.006f + 0.014f * Mathf.PerlinNoise(v * 75f, 2.3f);
                float alpha = edge < fray || v < fray * 0.20f || v > 1f - fray * 0.20f ? 0f : 1f;
                Color c = Color.Lerp(new Color(0.115f, 0.038f, 0.043f), new Color(0.32f, 0.10f, 0.11f), grain * 0.45f + wear * 0.45f);
                if ((edge > 0.04f && edge < 0.048f) || (edge > 0.065f && edge < 0.07f))
                    c = Color.Lerp(c, new Color(0.34f, 0.27f, 0.16f), 0.6f + wear * 0.2f);
                c *= thread * Mathf.Lerp(0.7f, 1f, wear);
                c.a = alpha;
                pixels[y * 256 + x] = c;
            }
            fabric.SetPixels(pixels);
            fabric.Apply(true, false);
            fabric.wrapMode = TextureWrapMode.Clamp;
            fabric.anisoLevel = 8;
            AssetDatabase.CreateAsset(fabric, texturePath);
        }
        Material cloth = MakeMaterial("M_WornBurgundyRunner", Color.white, 0f, 0.06f);
        cloth.mainTexture = fabric;
        cloth.SetFloat("_Mode", 1f);
        cloth.SetFloat("_Cutoff", 0.48f);
        cloth.SetOverrideTag("RenderType", "TransparentCutout");
        cloth.EnableKeyword("_ALPHATEST_ON");
        cloth.renderQueue = 2450;
        const int widthSegments = 16, lengthSegments = 80;
        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int row = 0; row <= lengthSegments; row++)
        for (int col = 0; col <= widthSegments; col++)
        {
            float u = col / (float)widthSegments, v = row / (float)lengthSegments;
            float edgeWeight = Mathf.Pow(Mathf.Abs(u - 0.5f) * 2f, 5f);
            float ripple = edgeWeight * (0.01f + Mathf.Sin(v * 46f + u * 7f) * 0.008f);
            vertices.Add(new Vector3((u - 0.5f) * 5.0f, 0.043f + ripple, Mathf.Lerp(-11.8f, 6.0f, v)));
            uv.Add(new Vector2(u, v));
            if (row == lengthSegments || col == widthSegments) continue;
            int a = row * (widthSegments + 1) + col;
            triangles.Add(a); triangles.Add(a + widthSegments + 1); triangles.Add(a + 1);
            triangles.Add(a + 1); triangles.Add(a + widthSegments + 1); triangles.Add(a + widthSegments + 2);
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GameObject carpet = RoomSurface("Worn Burgundy Processional Runner", StoreRoomMesh("ProcessionalRunner", mesh), cloth, Vector3.zero, Quaternion.identity);
        carpet.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static GameObject CarvedColumn(string name, Vector3 foot, float height, Material finish, Transform parent = null)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.position = foot;
        if (parent != null) pivot.transform.SetParent(parent, true);
        GameObject model = InstantiateUnityProp(name + " Viking Carved Mesh", PillarPrefabPath, Vector3.zero, Vector3.one);
        if (model == null) return pivot;
        model.transform.rotation = Quaternion.identity;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { Object.DestroyImmediate(model); return pivot; }
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float scale = height / Mathf.Max(bounds.size.y, 0.001f);
        model.transform.localScale = Vector3.one * scale;
        Vector3 anchor = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.transform.position = foot - anchor * scale;
        model.transform.SetParent(pivot.transform, true);
        foreach (Renderer renderer in renderers) renderer.sharedMaterial = finish;
        return pivot;
    }

    static Material EbonyWood()
    {
        Material wood = MakeMaterial("M_EbonisedCarvedWood", new Color(0.16f, 0.13f, 0.105f), 0.04f, 0.3f);
        wood.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Viking Village/Textures/wood_tiled_02_a.tif");
        wood.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Viking Village/Textures/wood_tiled_02_n.tif"));
        wood.EnableKeyword("_NORMALMAP"); wood.SetFloat("_BumpScale", 0.35f);
        wood.mainTextureScale = new Vector2(1f, 2f);
        return wood;
    }

    static GameObject BuildRefinedThrone(Material stone, Material brass, Material steel, Material glow)
    {
        GameObject root = new GameObject("Throne and Blood Source");
        Material wood = EbonyWood();
        Material upholstery = MakeMaterial("M_ThroneOxbloodLeather", new Color(0.19f, 0.042f, 0.055f), 0f, 0.31f);
        // A low, continuous stepped dais keeps the central combat floor legible.
        for (int i = 0; i < 4; i++)
        {
            float top = (i + 1) * 0.18f;
            GameObject step = CreatePrimitive("Throne Dais Step " + i, PrimitiveType.Cube,
                new Vector3(0f, top - 0.09f, 10.4f + i * 0.32f), new Vector3(10f - i * 0.9f, 0.18f, 8.8f - i * 0.64f), stone, root.transform);
            step.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        CreatePrimitive("Throne Seat Frame", PrimitiveType.Cube, new Vector3(0f, 1.37f, 11.6f), new Vector3(2.35f, 0.22f, 1.65f), wood, root.transform);
        CreatePrimitive("Throne Oxblood Seat", PrimitiveType.Cube, new Vector3(0f, 1.56f, 11.45f), new Vector3(2.05f, 0.22f, 1.42f), upholstery, root.transform);
        CreatePrimitive("Throne Carved Back", PrimitiveType.Cube, new Vector3(0f, 3.1f, 12.24f), new Vector3(2.55f, 4.1f, 0.2f), wood, root.transform);
        CreatePrimitive("Throne Recessed Leather", PrimitiveType.Cube, new Vector3(0f, 3.05f, 12.10f), new Vector3(2.02f, 3.43f, 0.1f), upholstery, root.transform);
        for (int side = -1; side <= 1; side += 2)
        {
            CarvedColumn("Throne Carved Upright " + side, new Vector3(side * 1.38f, 0.72f, 12.2f), 5.0f, wood, root.transform);
            CarvedColumn("Throne Arm Support " + side, new Vector3(side * 1.22f, 0.72f, 10.96f), 1.45f, wood, root.transform);
            CreatePrimitive("Throne Armrest " + side, PrimitiveType.Cube, new Vector3(side * 1.22f, 2.13f, 11.5f), new Vector3(0.22f, 0.16f, 1.38f), wood, root.transform);
            CreatePrimitive("Throne Fine Inlay " + side, PrimitiveType.Cube, new Vector3(side * 1.065f, 3.05f, 12.022f), new Vector3(0.035f, 3.45f, 0.022f), brass, root.transform);
        }
        CreatePrimitive("Throne Back Crest Rail", PrimitiveType.Cube, new Vector3(0f, 5.17f, 12.18f), new Vector3(2.58f, 0.16f, 0.22f), wood, root.transform);
        // Mount the existing Unity rune as a small crest, integrated into the chair back.
        GameObject relic = InstantiateUnityProp("Blood Source Rune Relic", RunePrefabPath, Vector3.zero, Vector3.one);
        if (relic != null)
        {
            relic.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Renderer[] renderers = relic.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
                float scale = 0.72f / Mathf.Max(bounds.size.y, 0.01f);
                relic.transform.localScale = Vector3.one * scale;
                relic.transform.position = new Vector3(0f, 3.8f, 11.93f) - bounds.center * scale;
                foreach (Renderer r in renderers)
                {
                    Material[] materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = BloodRelicMaterial(materials[i]);
                    r.sharedMaterials = materials;
                }
            }
            relic.transform.SetParent(root.transform, true);
        }
        return root;
    }

    static void BuildInteriorColonnade(Material stone, Material brass)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 5; i++)
                CarvedColumn("Aisle Carved Stone Column " + side + " " + i,
                    new Vector3(side * 15.5f, 0f, -13f + i * 6.5f), 8.7f, stone);
            CarvedColumn("Throne Sanctuary Column " + side, new Vector3(side * 5.3f, 0.72f, 12.6f), 6.8f, stone);
            CarvedColumn("Apse Column " + side, new Vector3(side * 8.8f, 0f, 16.6f), 10.3f, stone);
            // Modest stone dado and cornice give the walls depth, without loose outdoor rubble.
            CreatePrimitive("Wall Dado " + side, PrimitiveType.Cube, new Vector3(side * 17.32f, 0.5f, 0f), new Vector3(0.3f, 1f, 35.5f), stone);
            CreatePrimitive("Wall Dado Cap " + side, PrimitiveType.Cube, new Vector3(side * 17.22f, 1.05f, 0f), new Vector3(0.42f, 0.1f, 35.5f), stone);
        }
    }

    static List<Vector2> LancetOutline(float width, float height)
    {
        List<Vector2> p = new List<Vector2> { new Vector2(-width, 0f), new Vector2(width, 0f), new Vector2(width, height * 0.68f) };
        for (int i = 1; i <= 16; i++)
        {
            float t = i / 16f;
            Vector2 a = new Vector2(width, height * 0.68f), b = new Vector2(width * 0.72f, height * 0.88f), c = new Vector2(0f, height);
            p.Add((1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c);
        }
        for (int i = 1; i <= 16; i++)
        {
            float t = i / 16f;
            Vector2 a = new Vector2(0f, height), b = new Vector2(-width * 0.72f, height * 0.88f), c = new Vector2(-width, height * 0.68f);
            p.Add((1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c);
        }
        return p;
    }

    static Mesh LancetMesh(bool frame)
    {
        List<Vector2> outline = LancetOutline(1.12f, 5.85f);
        List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
        if (frame)
        {
            foreach (Vector2 p in outline) { v.Add(p); v.Add(new Vector3(p.x * 1.17f, (p.y - 2.9f) * 1.055f + 2.9f, 0f)); }
            for (int i = 0; i < outline.Count; i++)
            {
                int a = i * 2, b = ((i + 1) % outline.Count) * 2;
                t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
            }
        }
        else
        {
            v.Add(new Vector3(0f, 2.9f, 0f)); foreach (Vector2 p in outline) v.Add(p);
            for (int i = 0; i < outline.Count; i++) t.AddRange(new[] { 0, i + 1, (i + 1) % outline.Count + 1 });
        }
        // These architectural skins are visible from both sides but do not cast shell shadows.
        int count = t.Count, vertexCount = v.Count;
        v.AddRange(v.ToArray());
        for (int i = 0; i < count; i += 3) t.AddRange(new[] { t[i] + vertexCount, t[i + 2] + vertexCount, t[i + 1] + vertexCount });
        List<Vector2> uv = new List<Vector2>();
        foreach (Vector3 p in v) uv.Add(new Vector2(p.x * 0.45f + 0.5f, p.y * 0.17f));
        Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return StoreRoomMesh(frame ? "LancetStoneSurround" : "LancetGlazing", mesh);
    }

    static void BuildLancetWindow(string name, int side, float z, Material stone, Material glass, Material ruby)
    {
        Quaternion rotation = Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f);
        Vector3 position = new Vector3(side * 17.40f, 1.55f, z);
        GameObject pane = RoomSurface(name + " Pointed Glazing", LancetMesh(false), glass, position, rotation);
        GameObject frame = RoomSurface(name + " Carved Stone Surround", LancetMesh(true), stone, position - Vector3.right * side * 0.05f, rotation);
        pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        frame.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Material lead = MakeMaterial("M_WindowLead", new Color(0.055f, 0.065f, 0.075f), 0.4f, 0.2f);
        CreateBeam(name + " Lead Mullion", position + new Vector3(-side * 0.07f, 0f, 0f), position + new Vector3(-side * 0.07f, 5.65f, 0f), 0.025f, lead, null);
        CreateBeam(name + " Lead Transom", position + new Vector3(-side * 0.07f, 2.4f, -1.08f), position + new Vector3(-side * 0.07f, 2.4f, 1.08f), 0.023f, lead, null);
    }

    static Mesh VerticalRing(string name, float outer, float inner)
    {
        const int count = 96; Vector3[] v = new Vector3[count * 4]; Vector2[] uv = new Vector2[count * 4]; int[] t = new int[count * 12];
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            v[i * 2] = d * outer; v[i * 2 + 1] = d * inner;
            v[count * 2 + i * 2] = v[i * 2]; v[count * 2 + i * 2 + 1] = v[i * 2 + 1];
            uv[i * 2] = new Vector2(v[i * 2].x, v[i * 2].y) * 0.2f;
            uv[i * 2 + 1] = new Vector2(v[i * 2 + 1].x, v[i * 2 + 1].y) * 0.2f;
            uv[count * 2 + i * 2] = uv[i * 2]; uv[count * 2 + i * 2 + 1] = uv[i * 2 + 1];
            int n = (i + 1) % count * 2, k = i * 12, b = i * 2;
            int offset = count * 2;
            int[] tris = { b, n, b + 1, b + 1, n, n + 1, b + offset, b + 1 + offset, n + offset, b + 1 + offset, n + 1 + offset, n + offset };
            System.Array.Copy(tris, 0, t, k, 12);
        }
        Mesh mesh = new Mesh { vertices = v, uv = uv, triangles = t }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return StoreRoomMesh(name, mesh);
    }

    static void BuildRefinedRose(Vector3 center, Material stone, Material brass, Material blue, Material ruby)
    {
        BuildGothicRose(center, stone, brass);
    }

    static void FinishInteriorLighting()
    {
        foreach (Renderer renderer in Object.FindObjectsOfType<Renderer>())
        {
            string name = renderer.name;
            // The entry lintel/ceiling skins were casting a huge rectangular shadow across the floor.
            if (name.Contains("Interior") || name.StartsWith("Entry") || name.StartsWith("Vault") || name.EndsWith("Wall"))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        foreach (Light light in Object.FindObjectsOfType<Light>())
        {
            if (light.name.Contains("Wall Torch")) { light.color = new Color(1f, 0.49f, 0.24f); light.intensity = 2.15f; light.range = 9.5f; }
        }
        GameObject keyObject = new GameObject("Throne Architectural Key");
        keyObject.transform.position = new Vector3(-1.5f, 8.6f, 5.5f);
        keyObject.transform.LookAt(new Vector3(0f, 2.7f, 11.8f));
        Light key = keyObject.AddComponent<Light>(); key.type = LightType.Spot;
        key.color = new Color(0.65f, 0.75f, 0.94f); key.intensity = 2.7f; key.range = 20f; key.spotAngle = 58f;
        key.shadows = LightShadows.Soft; key.shadowStrength = 0.6f;
        CreatePointLight("Throne Warm Raking Light", new Vector3(3.8f, 3.8f, 10f), new Color(1f, 0.59f, 0.3f), 1.0f, 11f);
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePointLight("Window Cool Bounce " + side, new Vector3(side * 13.9f, 5.0f, 1f), new Color(0.4f, 0.56f, 0.82f), 0.85f, 18f);
            CreatePointLight("Window Rear Cool Bounce " + side, new Vector3(side * 13.9f, 5.0f, 12f), new Color(0.4f, 0.56f, 0.82f), 0.75f, 14f);
        }
        QualitySettings.pixelLightCount = 8;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowDistance = 45f;
    }
}
