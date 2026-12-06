using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class BuildThroneRoom
{
    const string SanctuaryFinish = "Throne Inlay and Candlelight";

    [MenuItem("Vampire Hunter/Refine Throne Sanctuary")]
    public static void RefineThroneSanctuary()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
        ApplySanctuaryFinish();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static void ApplySanctuaryFinish()
    {
        GameObject chair = GameObject.Find("Throne and Blood Source");
        if (chair == null) return;
        Transform old = chair.transform.Find(SanctuaryFinish);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform detail = new GameObject(SanctuaryFinish).transform;
        detail.SetParent(chair.transform, false);

        Material wood = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/M_EbonisedCarvedWood.mat");
        wood.color = new Color(0.31f, 0.23f, 0.17f);
        Material leather = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/M_ThroneOxbloodLeather.mat");
        leather.color = new Color(0.35f, 0.102f, 0.128f);
        leather.mainTexture = SanctuaryLeather();
        leather.SetFloat("_Glossiness", 0.39f);
        EditorUtility.SetDirty(leather);
        EditorUtility.SetDirty(wood);

        Material gilt = MakeMaterial("M_SanctuaryGilt", new Color(0.58f, 0.36f, 0.18f), 0.42f, 0.48f);
        Mesh rounded = StoreRoomMesh("SanctuaryRoundedUpholstery", SanctuaryRoundedBox());
        Transform seat = chair.transform.Find("Throne Oxblood Seat");
        seat.GetComponent<MeshFilter>().sharedMesh = rounded;
        seat.position = new Vector3(0f, 1.32f, 11.59f);
        seat.localScale = new Vector3(2.05f, 0.22f, 1.08f);
        Transform frame = chair.transform.Find("Throne Seat Frame");
        frame.position = new Vector3(0f, 1.13f, 11.68f);
        frame.localScale = new Vector3(2.35f, 0.22f, 1.29f);
        RoomSurface("Gilt lancet edging", SanctuaryInlay("SanctuaryThroneGilt", 1.18f, 3.13f, 0.019f),
            gilt, new Vector3(0f, 1.25f, 12.06f), Quaternion.identity, detail);
        RoomSurface("Seam around the oxblood inset", SanctuaryInlay("SanctuaryThroneSeam", 0.88f, 2.57f, 0.0085f),
            gilt, new Vector3(0f, 1.43f, 11.982f), Quaternion.identity, detail);

        for (int side = -1; side <= 1; side += 2)
        {
            Transform arm = chair.transform.Find("Throne Armrest " + side);
            arm.position = new Vector3(side * 0.58f, 1.78f, 11.40f);
            arm.GetComponent<MeshFilter>().sharedMesh = rounded;
            chair.transform.Find("Throne Arm Support " + side).position = new Vector3(side * 0.58f, 0.72f, 10.96f);
            var pad = RoomSurface("Stitched leather arm pad " + side, rounded, leather,
                new Vector3(side * 0.58f, 1.88f, 11.36f), Quaternion.identity, detail);
            pad.transform.localScale = new Vector3(0.20f, 0.071f, 1.22f);
            var brassCap = RoomSurface("Gilt arm cap " + side, rounded, gilt,
                new Vector3(side * 0.58f, 1.765f, 10.73f), Quaternion.identity, detail);
            brassCap.transform.localScale = new Vector3(0.19f, 0.105f, 0.065f);
        }

        BuildSanctuaryCrest(chair.transform, detail, gilt);

        Material stone = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/M_Imported_CarvedStoneTrim.mat");
        Material nosing = MakeMaterial("M_SanctuaryStepEdge", new Color(0.16f, 0.13f, 0.115f), 0.19f, 0.28f);
        for (int i = 0; i < 4; i++)
        {
            Transform step = chair.transform.Find("Throne Dais Step " + i);
            Vector3 edge = step.TransformPoint(new Vector3(0f, 0.33f, -0.5f));
            DecorativeBlock("Dais chamfered nosing " + i, edge + Vector3.back * 0.009f,
                new Vector3(step.localScale.x * 0.991f, 0.054f, 0.045f), nosing, detail);
            DecorativeBlock("Dais face inlay " + i, edge + Vector3.back * 0.034f,
                new Vector3(step.localScale.x * 0.92f, 0.014f, 0.012f), gilt, detail);
        }
        MountSanctuaryCandle(detail, stone, new Vector3(-2.06f, 0.72f, 11.22f), "02", 1.04f, 18f);
        MountSanctuaryCandle(detail, stone, new Vector3(2.06f, 0.72f, 11.26f), "03", 0.89f, -22f);
        SanctuarySpot(detail, "Warm light on Elias", new Vector3(-2.9f, 4.35f, 7.8f),
            new Vector3(0f, 2.3f, 11.05f), new Color(1f, 0.73f, 0.52f), 3.15f, 57f);
        SanctuarySpot(detail, "Moonlight on the throne", new Vector3(2.65f, 4.8f, 12.45f),
            new Vector3(0f, 2.2f, 10.8f), new Color(0.46f, 0.62f, 1f), 1.8f, 64f);
    }

    static void BuildSanctuaryCrest(Transform chair, Transform detail, Material gilt)
    {
        Transform rune = chair.Find("Blood Source Rune Relic");
        if (rune != null)
            foreach (Renderer renderer in rune.GetComponentsInChildren<Renderer>()) renderer.enabled = false;

        var center = new Vector3(0f, 3.67f, 11.975f);
        Material iron = MakeMaterial("M_SanctuaryCrestIron", new Color(0.095f, 0.059f, 0.06f), 0.38f, 0.35f);
        Material enamel = MakeMaterial("M_SanctuaryCrestEnamel", new Color(0.41f, 0.087f, 0.105f), 0.22f, 0.57f,
            new Color(0.09f, 0.009f, 0.018f));
        GameObject plate = CreatePrimitive("Blood Source crest plate", PrimitiveType.Sphere, center,
            new Vector3(0.62f, 0.62f, 0.12f), iron, detail);
        Object.DestroyImmediate(plate.GetComponent<Collider>());
        RoomSurface("Blood Source gilded crest", VerticalRing("SanctuaryBloodCrest", 0.303f, 0.279f), gilt,
            center + Vector3.back * 0.03f, Quaternion.identity, detail);
        RoomSurface("Blood Source recessed inner ring", VerticalRing("SanctuaryCrestInnerRing", 0.222f, 0.216f), gilt,
            center + Vector3.back * 0.047f, Quaternion.identity, detail);

        var seal = new Mesh
        {
            vertices = new[]
            {
                new Vector3(0f, 0.168f, 0f), new Vector3(0.095f, -0.025f, 0f),
                new Vector3(0f, -0.135f, 0f), new Vector3(-0.095f, -0.025f, 0f),
                new Vector3(0f, -0.03f, -0.033f)
            },
            triangles = new[] { 0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4 }
        };
        seal.RecalculateNormals();
        RoomSurface("Faceted Blood Source seal", StoreRoomMesh("SanctuaryBloodSeal", seal), enamel,
            center + Vector3.back * 0.064f, Quaternion.identity, detail);
    }

    static Texture2D SanctuaryLeather()
    {
        const string path = MaterialPath + "/SanctuaryLeatherGrain.asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null) return texture;

        const int size = 512;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { anisoLevel = 4, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (float)(size - 1);
            float v = y / (float)(size - 1);
            float diagonalA = Mathf.Abs(Mathf.Repeat(u * 4f + v * 5.7f + 0.5f, 1f) - 0.5f);
            float diagonalB = Mathf.Abs(Mathf.Repeat(u * 4f - v * 5.7f + 0.5f, 1f) - 0.5f);
            float seam = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Min(diagonalA, diagonalB) * 32f);
            float grain = Mathf.PerlinNoise(x * 0.57f, y * 0.61f);
            float patina = Mathf.PerlinNoise(u * 9f + 3.4f, v * 12f);
            float value = 0.66f + 0.13f * grain + 0.19f * patina - 0.24f * seam;
            pixels[y * size + x] = new Color(value, value * 0.89f, value * 0.83f, 1f);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    static Mesh SanctuaryInlay(string name, float halfWidth, float height, float radius)
    {
        List<Vector2> path = LancetOutline(halfWidth, height);
        const int sides = 6;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector2 from = path[i] - path[(i + path.Count - 1) % path.Count];
            Vector2 to = path[(i + 1) % path.Count] - path[i];
            Vector2 tangent = (from.normalized + to.normalized).normalized;
            Vector2 outward = new Vector2(tangent.y, -tangent.x);
            for (int j = 0; j < sides; j++)
            {
                float angle = j * Mathf.PI * 2f / sides;
                Vector2 plane = path[i] + outward * (Mathf.Cos(angle) * radius);
                vertices.Add(new Vector3(plane.x, plane.y, -Mathf.Sin(angle) * radius));
                int a = i * sides + j;
                int b = i * sides + (j + 1) % sides;
                int next = ((i + 1) % path.Count) * sides;
                triangles.AddRange(new[] { a, b, next + j, b, next + (j + 1) % sides, next + j });
            }
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return StoreRoomMesh(name, mesh);
    }

    static Mesh SanctuaryRoundedBox()
    {
        const int corners = 4, segments = 5, count = corners * (segments + 1);
        float[] heights = { -0.5f, -0.34f, 0.34f, 0.5f };
        float[] widths = { 0.91f, 1f, 1f, 0.91f };
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        for (int ring = 0; ring < heights.Length; ring++)
        for (int corner = 0; corner < corners; corner++)
        {
            float diagonal = (corner + 0.5f) * Mathf.PI * 0.5f;
            Vector2 center = new Vector2(Mathf.Sign(Mathf.Cos(diagonal)), Mathf.Sign(Mathf.Sin(diagonal))) * 0.44f;
            for (int i = 0; i <= segments; i++)
            {
                float angle = (corner + i / (float)segments) * Mathf.PI * 0.5f;
                Vector2 point = (center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.06f) * widths[ring];
                vertices.Add(new Vector3(point.x, heights[ring], point.y));
                uvs.Add(point + Vector2.one * 0.5f);
            }
        }

        for (int ring = 0; ring < heights.Length - 1; ring++)
        for (int i = 0; i < count; i++)
        {
            int a = ring * count + i, b = ring * count + (i + 1) % count;
            triangles.AddRange(new[] { a, a + count, b, b, a + count, b + count });
        }
        int bottom = vertices.Count;
        vertices.Add(new Vector3(0f, heights[0], 0f));
        vertices.Add(new Vector3(0f, heights[3], 0f));
        uvs.Add(Vector2.one * 0.5f);
        uvs.Add(Vector2.one * 0.5f);
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            triangles.AddRange(new[] { bottom, i, next, bottom + 1, 3 * count + next, 3 * count + i });
        }
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static void MountSanctuaryCandle(Transform root, Material stone, Vector3 foot, string variant, float height, float yaw)
    {
        const string candlePath = PolyHavenPath + "/brass_candleholders/brass_candleholders_1k.fbx";
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(candlePath);
        if (source == null) return;
        var fixture = Object.Instantiate(source, root);
        fixture.name = "Sanctuary candlestick " + variant;
        fixture.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
        MeshRenderer holder = fixture.GetComponentsInChildren<MeshRenderer>()
            .FirstOrDefault(renderer => renderer.name.EndsWith("_" + variant));
        if (holder == null)
        {
            Object.DestroyImmediate(fixture);
            return;
        }
        foreach (Renderer renderer in fixture.GetComponentsInChildren<Renderer>())
            renderer.enabled = renderer == holder;
        foreach (Collider collider in fixture.GetComponentsInChildren<Collider>())
            Object.DestroyImmediate(collider);

        var materials = holder.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            string name = materials[i] != null ? materials[i].name : "";
            string finish = name.Contains("flame") ? "CandleFlame" : name.EndsWith("_candles")
                ? "Candle_candles" : "Candle_" + variant;
            var imported = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath + "/M_Imported_" + finish + ".mat");
            if (imported != null) materials[i] = imported;
        }
        holder.sharedMaterials = materials;

        RoomSurface("Integrated candle plinth " + variant, MouldingMesh("SanctuaryCandlePlinth", 0.31f, 0.38f),
            stone, foot, Quaternion.identity, root);
        fixture.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, holder.bounds.size.y));
        Bounds bounds = holder.bounds;
        fixture.transform.position += foot + Vector3.up * 0.38f - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        bounds = holder.bounds;
        Light light = CreatePointLight("Sanctuary candle flame " + variant,
            new Vector3(bounds.center.x, bounds.max.y - 0.03f, bounds.center.z - 0.075f), new Color(1f, 0.54f, 0.26f), 0.67f, 4.2f);
        light.transform.SetParent(root, true);
        light.gameObject.AddComponent<ThroneCandlelight>();
    }

    static void SanctuarySpot(Transform root, string name, Vector3 position, Vector3 focus, Color tint, float intensity, float angle)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(root, false);
        lamp.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
        lamp.type = LightType.Spot;
        lamp.color = tint;
        lamp.range = 10.5f;
        lamp.spotAngle = angle;
        lamp.intensity = intensity;
        lamp.shadows = LightShadows.None;
        lamp.renderMode = LightRenderMode.ForcePixel;
    }
}
