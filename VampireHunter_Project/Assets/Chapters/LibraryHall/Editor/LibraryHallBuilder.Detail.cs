using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.AI;

// Second art pass: real gothic piers, a wall pierced by the windows so the
// moonlight can enter, volumetric fog, dust, and the props from 资源/.
public static partial class LibraryHallBuilder
{
    const string DetailRoot = Root + "ThirdParty/LibraryDetail20261117/";
    static Material matDetailFloor, matDetailDoor, matDetailBook, matDetailBrass,
                    matDetailDesk, matDetailColumn1, matDetailColumn2, matDetailColumn3;
    static readonly string[] ColumnModels =
    {
        DetailRoot + "columns/GothiColumn-Concrete01.fbx",
        DetailRoot + "columns/GothiColumn-Concrete02.fbx",
        DetailRoot + "columns/GothiColumn-Concrete03.fbx"
    };

    [MenuItem("Tools/Library Hall/Build Detail Scene")]
    public static void BuildDetailed()
    {
        Detailed = true;
        BayZ = new[] { 4.6f, 10.2f, 15.8f, 21.4f };
        ColumnScale = 0.78f;
        ArchSpring = 8.5f;
        ArchRise = 3.7f;
        Run();
        Detailed = false;
    }

    static void LoadDetailMaterials()
    {
        matDetailFloor = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Monastery_Floor.mat");
        matDetailDoor = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Carved_Door.mat");
        matDetailBook = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Open_Book.mat");
        matDetailBrass = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Astrarium_Brass.mat");
        matDetailDesk = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Writing_Desk.mat");
        matDetailColumn1 = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Gothic_Column_1.mat");
        matDetailColumn2 = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Gothic_Column_2.mat");
        matDetailColumn3 = AssetDatabase.LoadAssetAtPath<Material>(Mats + "Detail_Gothic_Column_3.mat");
    }

    // ---------------------------------------------------------- arcade piers

    static void BuildGothicColumns()
    {
        var holder = Group("Arcade_Gothic_Piers", env);
        int index = 0;
        var materials = new[] { matDetailColumn1, matDetailColumn2, matDetailColumn3 };
        foreach (float x in new[] { ArcadeWest, ArcadeEast })
            foreach (float z in BayZ)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ColumnModels[index % 3]);
                if (!prefab) { Debug.LogWarning("missing column " + ColumnModels[index % 3]); index++; continue; }
                var go = Object.Instantiate(prefab);
                go.name = "Gothic pier " + index;
                go.transform.SetParent(holder, false);
                go.transform.position = new Vector3(x, 0f, z);
                go.transform.localRotation = Quaternion.Euler(0f, index * 90f, 0f);
                go.transform.localScale = Vector3.one * ColumnScale;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                var mat = materials[index % 3];
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    r.sharedMaterial = mat != null ? mat : matPale;
                    r.shadowCastingMode = ShadowCastingMode.On;
                    r.receiveShadows = true;
                }
                go.isStatic = true;
                Block("Pier " + index + " collision", holder, new Vector3(x, 4.6f, z),
                      new Vector3(2.5f, 9.2f, 2.5f));
                index++;
            }
    }

    // ------------------------------------------------------- pierced west wall

    static readonly float[] WindowZ = { 7.7f, 14.2f, 20.7f };
    const float WindowHalf = 1.35f, WindowSill = 4.4f, WindowSpring = 10.6f, WindowRise = 3.4f;

    static void BuildPiercedWestWall()
    {
        var wall = new MB();
        float apex = WindowSpring + WindowRise;
        // vertical strips between the openings
        float prev = 0f;
        foreach (float zc in WindowZ)
        {
            float a = zc - WindowHalf, b = zc + WindowHalf;
            if (a > prev)
                wall.Box(new Vector3(-WallT * .5f, H * .5f, (prev + a) * .5f),
                         new Vector3(WallT, H, a - prev), Quaternion.identity, 7.2f);
            // below and above the opening
            wall.Box(new Vector3(-WallT * .5f, WindowSill * .5f, zc),
                     new Vector3(WallT, WindowSill, WindowHalf * 2f), Quaternion.identity, 7.2f);
            wall.Box(new Vector3(-WallT * .5f, (apex + H) * .5f, zc),
                     new Vector3(WallT, H - apex, WindowHalf * 2f), Quaternion.identity, 7.2f);
            prev = b;
        }
        wall.Box(new Vector3(-WallT * .5f, H * .5f, (prev + Z1) * .5f),
                 new Vector3(WallT, H, Z1 - prev), Quaternion.identity, 7.2f);
        Emit("Wall_West_Pierced", env, wall, matWall, true);

        var frame = new MB();
        var glassMB = new MB();
        foreach (float z in WindowZ)
        {
            Vector3 l = new Vector3(.1f, WindowSpring, z - WindowHalf);
            Vector3 r = new Vector3(.1f, WindowSpring, z + WindowHalf);
            ArchRing(frame, l, r, WindowRise, 0f, .5f, 1.0f, 1.6f, 16);
            ArchRing(frame, l, r, WindowRise, .5f, .34f, 1.15f, 1.6f, 16);
            frame.Box(new Vector3(.2f, WindowSill, z), new Vector3(.7f, .34f, WindowHalf * 2f + .8f),
                      Quaternion.identity, 1.6f);
            foreach (float m in new[] { -.72f, .72f })
                frame.Box(new Vector3(.24f, (WindowSill + WindowSpring) * .5f, z + m),
                          new Vector3(.3f, WindowSpring - WindowSill, .16f), Quaternion.identity, 1.2f);
            frame.Box(new Vector3(.24f, 8.3f, z), new Vector3(.26f, .14f, WindowHalf * 2f),
                      Quaternion.identity, 1.2f);
            ArchRing(frame, new Vector3(.26f, WindowSpring + 1.0f, z - WindowHalf * .52f),
                            new Vector3(.26f, WindowSpring + 1.0f, z - WindowHalf * .06f),
                            .85f, 0f, .14f, .2f, 1.1f, 10);
            ArchRing(frame, new Vector3(.26f, WindowSpring + 1.0f, z + WindowHalf * .06f),
                            new Vector3(.26f, WindowSpring + 1.0f, z + WindowHalf * .52f),
                            .85f, 0f, .14f, .2f, 1.1f, 10);
            BuildArchPanel(glassMB, new Vector3(.3f, WindowSill, z - WindowHalf),
                           new Vector3(.3f, WindowSill, z + WindowHalf),
                           WindowSpring - WindowSill, WindowRise);
        }
        Emit("Window_Detail_Frames", env, frame, matTrim, true);
        var glassGo = Emit("Window_Detail_Glass", env, glassMB, matGlass, false, false);
        glassGo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        // Shafts follow the same sun vector as the directional light so the
        // beams land where the real light patches fall.
        var shafts = Group("Moonlight_Shafts", env);
        foreach (float z in WindowZ)
        {
            Vector3 mouth = new Vector3(.0f, 11.2f, z);
            Vector3 floor = new Vector3(9.6f, .05f, z + 5.6f);
            Shaft(shafts, mouth, floor, 1.15f, 2.9f);
            Shaft(shafts, mouth + Vector3.up * .6f, floor + new Vector3(-.5f, 0f, 1.2f), .7f, 1.9f);
        }
    }

    static void BuildDetailLights()
    {
        // one spot per opening, parked outside the wall so the pierced masonry
        // carves the cone into a real shaft
        int i = 0;
        foreach (float z in WindowZ)
        {
            var lamp = Group("Moon shaft " + i, lightsRoot).gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.color = new Color(.58f, .74f, 1f);
            lamp.range = 46f;
            lamp.spotAngle = 46f;
            lamp.innerSpotAngle = 26f;
            lamp.intensity = 22f;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = .85f;
            lamp.transform.position = new Vector3(-7.5f, 13.6f, z + .4f);
            lamp.transform.rotation = Quaternion.LookRotation(
                new Vector3(9.0f, -12.6f, 2.2f).normalized);
            i++;
        }
    }

    static void AddVolumetricFog(VolumeProfile profile)
    {
        var fog = profile.Add<VolumetricFogVolumeComponent>();
        fog.active = true;
        fog.distance.Override(90f);
        fog.baseHeight.Override(0f);
        fog.maximumHeight.Override(19f);
        fog.enableGround.Override(false);
        fog.density.Override(.18f);
        fog.attenuationDistance.Override(34f);
        fog.enableMainLightContribution.Override(true);
        fog.anisotropy.Override(.68f);
        fog.scattering.Override(.6f);
        fog.tint.Override(new Color(.22f, .25f, .32f));
        fog.enableAdditionalLightsContribution.Override(true);
        fog.maxSteps.Override(96);
        fog.blurIterations.Override(2);
        fog.enabled.Override(true);
        fog.renderPassEvent.Override(VolumetricFogRenderPassEvent.BeforeRenderingPostProcessing);
    }

    static void BuildDust()
    {
        var go = new GameObject("Dust motes");
        go.transform.SetParent(env, false);
        go.transform.position = new Vector3(12f, 8f, 15f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 16f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.02f, .12f);
        main.startSize = new ParticleSystem.MinMaxCurve(.02f, .055f);
        main.startColor = new Color(1f, .92f, .78f, .55f);
        main.maxParticles = 900;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 55f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(38f, 14f, 28f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(.02f, .12f);
        vel.y = new ParticleSystem.MinMaxCurve(-.05f, -.01f);
        vel.z = new ParticleSystem.MinMaxCurve(-.04f, .04f);
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = .18f;
        noise.frequency = .12f;
        noise.scrollSpeed = .05f;

        var mat = Material_("Hall_Dust_Mote", Color.white,
            Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap", Generated("DustMote", 64, 64, PaintDust));
        mat.color = new Color(1f, .94f, .82f, 1f);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);
        mat.SetFloat("_SrcBlend", 1f);
        mat.SetFloat("_DstBlend", 1f);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3100;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = mat;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    static void PaintDust(Color32[] px, int w, int h)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - (w - 1) * .5f) / (w * .5f);
                float dy = (y - (h - 1) * .5f) / (h * .5f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                byte v = (byte)(a * 255f);
                px[y * w + x] = new Color32(v, v, v, 255);
            }
    }

    // ------------------------------------------------------------- new props

    static GameObject PlaceModel(string path, Transform parent, Vector3 pos, float yaw,
                                 float targetHeight, Material material = null, bool ground = true)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) { Debug.LogWarning("missing model " + path); return null; }
        var go = Object.Instantiate(prefab);
        go.name = Path.GetFileNameWithoutExtension(path);
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        if (targetHeight > 0f)
        {
            var b = Measure(go);
            if (b.size.y > .0001f) go.transform.localScale *= targetHeight / b.size.y;
        }
        var bounds = Measure(go);
        Vector3 shift = new Vector3(-bounds.center.x, ground ? -bounds.min.y : -bounds.center.y, -bounds.center.z);
        go.transform.position += shift;
        var pivot = Group(go.name + " placement", parent);
        go.transform.SetParent(pivot, true);
        pivot.position = pos;
        pivot.rotation = Quaternion.Euler(0, yaw, 0);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (material) r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
        go.isStatic = true;
        return pivot.gameObject;
    }

    static void BuildDetailProps()
    {
        var props = decor;

        // astrarium on its own stone plinth, matching the concept foreground
        var plinth = new MB();
        plinth.Box(new Vector3(5.4f, .55f, 5.2f), new Vector3(1.5f, 1.1f, 1.5f), Quaternion.identity, 1.4f);
        plinth.Box(new Vector3(5.4f, 1.16f, 5.2f), new Vector3(1.7f, .14f, 1.7f), Quaternion.identity, 1.4f);
        Emit("Astrarium plinth", props, plinth, matPale, false);
        Block("Astrarium plinth collision", props, new Vector3(5.4f, .6f, 5.2f), new Vector3(1.6f, 1.2f, 1.6f));
        var ast = PlaceModel(DetailRoot + "astrarium/NoctuaAstrarium.fbx", props,
                             new Vector3(5.4f, 1.22f, 5.2f), 18f, 2.75f, matDetailBrass);
        if (ast)
            Block("Astrarium collision", props, new Vector3(5.4f, 1.0f, 5.2f), new Vector3(2.2f, 2f, 2.2f));

        var plinth2 = new MB();
        plinth2.Box(new Vector3(36.8f, .5f, 21.6f), new Vector3(1.3f, 1.0f, 1.3f), Quaternion.identity, 1.4f);
        Emit("Astrarium plinth east", props, plinth2, matPale, false);
        var ast2 = PlaceModel(DetailRoot + "astrarium/NoctuaAstrarium.fbx", props,
                              new Vector3(36.8f, 1.0f, 21.6f), -25f, 2.2f, matDetailBrass);

        // writing desk from the new pack, in the archive
        PlaceModel(DetailRoot + "desk/MedievalWritingDesk.fbx", props,
                   new Vector3(33.2f, 0f, 18.4f), 96f, 1.05f, matDetailDesk);
        Block("Writing desk collision", props, new Vector3(33.2f, .5f, 18.4f), new Vector3(2.1f, 1f, 1.2f));

        // open book on the layout table
        var book = PlaceModel(DetailRoot + "book/OpenBook.obj", props,
                              new Vector3(21f, 1.02f, 4.75f), 8f, .42f, matDetailBook);
        var mapTableShell = Group("Open ledger", props);
        if (book) book.transform.SetParent(mapTableShell.transform, true);

        // a second open book on the archive desk
        PlaceModel(DetailRoot + "book/OpenBook.obj", props,
                   new Vector3(33.2f, 1.06f, 18.4f), 96f, .38f, matDetailBook);
    }

    static void BuildCandleClusters()
    {
        // tight clusters of candles that read as the reference's lit shelves
        var spots = new List<Vector3>
        {
            new Vector3(11.8f, 0, 10.0f), new Vector3(14.6f, 0, 10.0f),
            new Vector3(23.8f, 0, 10.0f), new Vector3(26.6f, 0, 10.0f),
            new Vector3(11.8f, 0, 16.0f), new Vector3(14.6f, 0, 14.2f),
            new Vector3(23.8f, 0, 16.0f), new Vector3(26.6f, 0, 14.2f),
            new Vector3(11.8f, 0, 21.6f), new Vector3(26.6f, 0, 21.6f),
            new Vector3(31.0f, 0, 14.0f), new Vector3(31.0f, 0, 20.3f),
            new Vector3(38.6f, 0, 11.4f), new Vector3(38.6f, 0, 22.4f),
            new Vector3(12.6f, 0, 13.4f), new Vector3(12.6f, 0, 19.6f),
            new Vector3(29.4f, 0, 13.4f), new Vector3(29.4f, 0, 19.6f),
            new Vector3(16.0f, 0, 8.7f), new Vector3(19.0f, 0, 8.7f),
            new Vector3(24.6f, 0, 8.7f), new Vector3(27.6f, 0, 8.7f)
        };
        for (int i = 0; i < spots.Count; i++)
            ShelfCandles(decor, spots[i], 4.42f, i % 2 == 0);

        // standing candelabra down the nave, as in the concept panorama
        foreach (var p in new[]
        {
            new Vector3(11.6f, 0, 11.6f), new Vector3(11.6f, 0, 22.0f),
            new Vector3(30.4f, 0, 11.6f), new Vector3(30.4f, 0, 22.0f),
            new Vector3(19.4f, 0, 12.4f), new Vector3(24.6f, 0, 17.6f)
        })
            Candelabra(decor, p, 1.75f, true);
    }
}
