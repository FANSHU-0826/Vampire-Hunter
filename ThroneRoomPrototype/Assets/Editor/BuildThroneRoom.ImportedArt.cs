using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class BuildThroneRoom
{
    const string PolyHavenPath = "Assets/ThirdParty/PolyHaven";
    const string ClusteredPierSuffix = " Clustered Limestone Pier";
    const int ClusteredPierShaftCount = 5;

    // Called from the scene generator, so a rebuild preserves imported art placement.
    static void ApplyImportedArt()
    {
        PreparePolyHavenTextures();
        Material wall = ImportedPBR("MedievalMasonry", "medieval_blocks_03", "medieval_blocks_03", "2k", new Color(0.74f, 0.77f, 0.81f));
        wall.SetFloat("_Weathering", 0.6f);
        wall.SetFloat("_BumpScale", 0.85f);
        Material pierStone = ImportedPBR("ClusteredPierStone", "medieval_blocks_03", "medieval_blocks_03", "2k", new Color(0.66f, 0.70f, 0.76f));
        pierStone.SetFloat("_BumpScale", 0.45f);
        Material paving = ImportedPBR("MonasteryFloor", "monastery_stone_floor", "monastery_stone_floor", "2k", new Color(0.70f, 0.73f, 0.77f));
        paving.SetFloat("_BumpScale", 0.75f);
        Material statue = ImportedPBR("GothicStatue", "gothic_statue", "gothic_statue", "2k", new Color(0.83f, 0.85f, 0.87f));

        foreach (Renderer renderer in Object.FindObjectsOfType<Renderer>())
        {
            string n = renderer.name;
            if (n.StartsWith("Limestone Slab ")) renderer.enabled = false;
            if (n.StartsWith("Blood trail"))
            {
                Vector3 position = renderer.transform.position;
                position.y = 0.039f;
                renderer.transform.position = position;
            }
            if (n.EndsWith(" Interior") && !n.Contains("Ceiling"))
            {
                renderer.sharedMaterial = wall;
                // The existing wall skins have world-mapped UVs at 6m x 4m.
                // Reproject once at the photographed material's 2m scale.
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = Object.Instantiate(filter.sharedMesh);
                Vector2[] uv = mesh.uv;
                for (int i = 0; i < uv.Length; i++) uv[i] = Vector2.Scale(uv[i], new Vector2(3, 2));
                mesh.uv = uv;
                mesh.RecalculateTangents();
                filter.sharedMesh = StoreRoomMesh(n.Replace(' ', '_') + "_Imported", mesh);
            }
        }

        // A continuous surface avoids a different copy of the photograph on every slab.
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Imported Monastery Stone Floor";
        floor.transform.position = new Vector3(0, 0.033f, 0);
        floor.transform.localScale = new Vector3(3.6f, 1, 3.6f);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.GetComponent<Renderer>().sharedMaterial = paving;
        Mesh floorMesh = Object.Instantiate(floor.GetComponent<MeshFilter>().sharedMesh);
        Vector2[] floorUV = floorMesh.vertices.Select(v => new Vector2(v.x * 3.6f / 3f, v.z * 3.6f / 3f)).ToArray();
        floorMesh.uv = floorUV;
        floorMesh.RecalculateTangents();
        floor.GetComponent<MeshFilter>().sharedMesh = StoreRoomMesh("ImportedMonasteryFloor", floorMesh);

        Material trim = ImportedPBR("CarvedStoneTrim", "medieval_blocks_03", "medieval_blocks_03", "2k", new Color(0.70f, 0.74f, 0.80f));
        trim.SetFloat("_BumpScale", 0.4f);

        foreach (GameObject column in Object.FindObjectsOfType<GameObject>())
        {
            bool aisle = column.name.StartsWith("Aisle Carved Stone Column ");
            bool sanctuary = column.name.StartsWith("Throne Sanctuary Column ");
            bool apse = column.name.StartsWith("Apse Column ");
            if ((!aisle && !sanctuary && !apse) || column.name.Contains("Mesh") || column.name.Contains("Plinth") || column.name.Contains("Capital")) continue;
            foreach (Renderer old in column.GetComponentsInChildren<Renderer>()) old.enabled = false;
            float height = aisle ? 7.6f : sanctuary ? 6.8f : 10.3f;
            RoomSurface(column.name + ClusteredPierSuffix, ClusteredPier(height), pierStone,
                column.transform.position, Quaternion.identity);
            foreach (string suffix in new[] { " Plinth", " Capital" })
            {
                GameObject moulding = GameObject.Find(column.name + suffix);
                if (moulding != null) moulding.GetComponent<Renderer>().sharedMaterial = pierStone;
            }
        }
        ApplyStoneColumnCollision();

        GameObject artRoot = new GameObject("Imported Gothic Sanctuary");
        Material recess = ImportedPBR("NicheMasonry", "medieval_blocks_03", "medieval_blocks_03", "2k", new Color(0.24f, 0.29f, 0.36f));
        recess.mainTextureScale = new Vector2(1.58f, 2.85f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 shrine = new Vector3(side * 7.25f, 0, 15.65f);
            RoomSurface("Sanctuary Integrated Statue Plinth " + side, MouldingMesh("SanctuaryStatuePlinth", 1.05f, 0.70f), pierStone,
                shrine, Quaternion.identity, artRoot.transform);
            ImportedModel("gothic_statue", "2k", "Veiled Guardian " + side, shrine + Vector3.up * 0.70f, 3.9f, 180, statue, artRoot.transform);
            RoomSurface("Guardian Blind Niche " + side, BevelledLancet("GuardianBlindNiche", 1.58f, 5.7f, 0.16f), recess,
                new Vector3(side * 7.25f, 0.6f, 16.55f), Quaternion.identity, artRoot.transform);
            RoomSurface("Guardian Niche Archivolt " + side, RibMesh("GuardianArchivolt", 1.72f, 2.6f, 0.18f, 0.28f), trim,
                new Vector3(side * 7.25f, 3.85f, 16.38f), Quaternion.identity, artRoot.transform);
            for (int edge = -1; edge <= 1; edge += 2)
                DecorativeBlock("Niche Jamb " + side + " " + edge, new Vector3(side * 7.25f + edge * 1.72f, 2.18f, 16.38f), new Vector3(0.22f, 3.35f, 0.3f), trim, artRoot.transform);

            // Keep the nave and aisles free of loose props. Sculpture belongs to the rear wall niches.
            CreatePointLight("Guardian Cool Rim " + side, new Vector3(side * 7.25f, 4.4f, 15.8f), new Color(0.38f, 0.56f, 0.82f), 1.5f, 6.5f);
            CreatePointLight("Guardian Soft Raking Light " + side, new Vector3(side * 6.1f, 4.6f, 12.7f), new Color(0.66f, 0.74f, 0.86f), 1.25f, 6.5f);
        }
        EditorUtility.SetDirty(wall);
        Debug.Log("Imported Poly Haven art applied: masonry, monastery floor, clustered piers and two rear-wall niche sculptures. No loose floor props.");
    }

    static void PreparePolyHavenTextures()
    {
        foreach (string path in Directory.GetFiles(PolyHavenPath, "*", SearchOption.AllDirectories))
        {
            if (!path.EndsWith(".jpg") && !path.EndsWith(".png")) continue;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool normal = path.Contains("_nor_gl_");
            bool srgb = path.Contains("_diff_");
            TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType == type && importer.sRGBTexture == srgb && importer.anisoLevel == 8 && importer.maxTextureSize == 2048) continue;
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }
    }

    static Texture2D ImportedTexture(string folder, string prefix, string map, string resolution)
    {
        string stem = PolyHavenPath + "/" + folder + "/" + prefix + "_" + map + "_" + resolution;
        return AssetDatabase.LoadAssetAtPath<Texture2D>(stem + ".jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>(stem + ".png");
    }

    static Material ImportedPBR(string name, string folder, string prefix, string resolution, Color tint, float metal = 0)
    {
        string path = MaterialPath + "/M_Imported_" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Vampire Hunter/Imported Weathered PBR"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = Shader.Find("Vampire Hunter/Imported Weathered PBR");
        material.color = tint;
        material.mainTexture = ImportedTexture(folder, prefix, "diff", resolution);
        if (material.mainTexture == null) throw new InvalidOperationException("Missing imported albedo: " + prefix);
        material.SetTexture("_BumpMap", ImportedTexture(folder, prefix, "nor_gl", resolution));
        material.SetTexture("_RoughnessMap", ImportedTexture(folder, prefix, "rough", resolution));
        material.SetTexture("_OcclusionMap", ImportedTexture(folder, prefix, "ao", resolution));
        material.SetTexture("_MetallicMap", ImportedTexture(folder, prefix, "metal", resolution));
        material.SetFloat("_Metallic", metal);
        material.SetFloat("_BumpScale", 1);
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject ImportedModel(string folder, string resolution, string name, Vector3 foot, float height, float yaw, Material material, Transform parent)
    {
        string path = PolyHavenPath + "/" + folder + "/" + folder + "_" + resolution + ".fbx";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Missing imported model: " + path);
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        GameObject model = Object.Instantiate(prefab, root.transform);
        model.name = folder;
        // Preserve the FBX's authored up-axis conversion before adding a world yaw.
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(0, yaw, 0) * model.transform.localRotation;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        float scale = height / Mathf.Max(bounds.size.y, 0.001f);
        model.transform.localScale *= scale;
        bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        root.transform.position = foot;
        foreach (Renderer r in renderers)
        {
            if (material != null) r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            Debug.Log(name + " mesh " + r.name + " materials " + string.Join(",", r.sharedMaterials.Select(m => m != null ? m.name : "null")));
        }
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return root;
    }

    static GameObject DecorativeBlock(string name, Vector3 center, Vector3 size, Material material, Transform parent)
    {
        GameObject go = CreatePrimitive(name, PrimitiveType.Cube, center, size, material, parent);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    [MenuItem("Vampire Hunter/Restore Stone Column Collision")]
    public static void RestoreStoneColumnCollision()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
        ApplyStoneColumnCollision();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ApplyStoneColumnCollision()
    {
        foreach (MeshFilter pier in Object.FindObjectsOfType<MeshFilter>())
        {
            if (!pier.name.EndsWith(ClusteredPierSuffix, StringComparison.Ordinal)) continue;
            string columnName = pier.name.Substring(0, pier.name.Length - ClusteredPierSuffix.Length);
            GameObject oldColumn = GameObject.Find(columnName);
            if (oldColumn != null)
                foreach (Collider collider in oldColumn.GetComponentsInChildren<Collider>()) collider.enabled = false;

            Bounds shaftBounds = pier.sharedMesh.bounds;
            CapsuleCollider[] existing = pier.GetComponents<CapsuleCollider>();
            for (int shaft = 0; shaft < ClusteredPierShaftCount; shaft++)
            {
                CapsuleCollider collider = shaft < existing.Length ? existing[shaft] : pier.gameObject.AddComponent<CapsuleCollider>();
                var (center, radius) = ClusteredPierShaft(shaft);
                // Extend the round caps past the shaft so its straight sides cover the full stone profile.
                collider.direction = 1;
                collider.center = center + Vector3.up * shaftBounds.center.y;
                collider.radius = radius * 1.2f;
                collider.height = shaftBounds.size.y + 2f * collider.radius;
                collider.isTrigger = false;
                collider.enabled = true;
            }

            GameObject plinth = GameObject.Find(columnName + " Plinth");
            if (plinth == null || !plinth.TryGetComponent(out MeshFilter plinthMesh)) continue;
            if (!plinth.TryGetComponent(out MeshCollider plinthCollider)) plinthCollider = plinth.AddComponent<MeshCollider>();
            plinthCollider.convex = true;
            plinthCollider.sharedMesh = plinthMesh.sharedMesh;
            plinthCollider.isTrigger = false;
            plinthCollider.enabled = true;
        }
    }

    static (Vector3 center, float radius) ClusteredPierShaft(int shaft)
    {
        if (shaft == 0) return (Vector3.zero, 0.43f);
        float angle = (shaft - 1) * Mathf.PI * 0.5f;
        return (new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.40f, 0.19f);
    }

    static Mesh ClusteredPier(float height)
    {
        var vertices = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var triangles = new System.Collections.Generic.List<int>();
        const int segments = 32;
        float[] rings = { 0, 0.04f, 0.065f, 0.085f, 0.89f, 0.94f, 0.965f, 1 };
        float[] profile = { 1.2f, 1.2f, 1.06f, 1, 0.94f, 1.03f, 1.2f, 1.2f };
        for (int shaft = 0; shaft < ClusteredPierShaftCount; shaft++)
        {
            var (center, radius) = ClusteredPierShaft(shaft);
            int start = vertices.Count;
            for (int ring = 0; ring < rings.Length; ring++)
            for (int side = 0; side <= segments; side++)
            {
                float angle = side * Mathf.PI * 2 / segments;
                vertices.Add(center + new Vector3(Mathf.Cos(angle) * radius * profile[ring], rings[ring] * height, Mathf.Sin(angle) * radius * profile[ring]));
                uv.Add(new Vector2(side / (float)segments * radius * Mathf.PI, rings[ring] * height / 2));
                if (ring == rings.Length - 1 || side == segments) continue;
                int p = start + ring * (segments + 1) + side;
                triangles.AddRange(new[] { p, p + 1, p + segments + 1, p + 1, p + segments + 2, p + segments + 1 });
            }
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return StoreRoomMesh("ClusteredPier_" + Mathf.RoundToInt(height * 10), mesh);
    }

    public static void BuildImportedArtPreview()
    {
        Create();
        ValidateImportedArt();
        AnimationClip idle = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Demo/Characters/Hunter/Idle.anim");
        if (idle != null)
            foreach (Animator animator in Object.FindObjectsOfType<Animator>()) idle.SampleAnimation(animator.gameObject, 0.2f);
        RenderPreview();
        // Additional view makes the imported meshes and material fidelity inspectable.
        Camera camera = Camera.main;
        Vector3 previousPosition = camera.transform.position;
        Quaternion previousRotation = camera.transform.rotation;
        camera.transform.position = new Vector3(9.1f, 4.1f, 8.3f);
        camera.transform.LookAt(new Vector3(5.1f, 2.8f, 14.3f));
        string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Previews");
        RenderTexture rt = new RenderTexture(1600, 1000, 24);
        rt.antiAliasing = 4;
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D output = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        output.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); output.Apply();
        File.WriteAllBytes(Path.Combine(directory, "ImportedSanctuaryDetail.png"), output.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = previous;
        rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(output);
        camera.transform.SetPositionAndRotation(previousPosition, previousRotation);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        Debug.Log("Imported art preview complete.");
    }

    static void ValidateImportedArt()
    {
        GameObject art = GameObject.Find("Imported Gothic Sanctuary");
        if (art == null || art.GetComponentsInChildren<Collider>().Length != 0)
            throw new InvalidOperationException("Imported art must not add movement or click colliders.");
        Renderer[] statues = art.GetComponentsInChildren<Renderer>().Where(r => r.name == "gothic_statue").ToArray();
        if (statues.Length != 2 || statues.Any(r => r.bounds.min.z < 13 || Mathf.Abs(r.bounds.center.x) < 5.5f || Mathf.Abs(r.bounds.size.y - 3.9f) > 0.1f))
            throw new InvalidOperationException("Sculptures must be upright and confined to the two rear-wall niches.");
        foreach (Renderer r in art.GetComponentsInChildren<Renderer>())
            foreach (Material m in r.sharedMaterials)
                if (m == null || m.shader == null || ShaderUtil.ShaderHasError(m.shader))
                    throw new InvalidOperationException("Invalid imported material on " + r.name);
        if (GameObject.Find("ArenaFloor").GetComponent<Collider>() == null || GameObject.Find("Imported Monastery Stone Floor").GetComponent<Collider>() != null)
            throw new InvalidOperationException("The walkable floor must retain its original collider.");
        foreach (ThroneRoomLoreMarker marker in Object.FindObjectsOfType<ThroneRoomLoreMarker>())
            if (marker.name.StartsWith("Blood trail") && marker.transform.position.y <= 0.033f)
                throw new InvalidOperationException("New floor hides a story clue.");
        if (Object.FindObjectsOfType<ThroneRoomLoreMarker>().Length != 3 || Object.FindObjectOfType<ThroneRoomBloodReserve>() == null)
            throw new InvalidOperationException("Original story clues and blood reserve must remain available.");
        Debug.Log("Imported art validation PASS: upright niche statues; valid shaders; original floor collision; no decorative colliders; three story clues and BP reserve retained.");
    }
}
