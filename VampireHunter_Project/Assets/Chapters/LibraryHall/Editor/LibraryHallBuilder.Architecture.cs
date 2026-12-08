using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class LibraryHallBuilder
{
    const string PrefabBalustrade = "Assets/Chapters/Courtyard/ThirdParty/Stonework20261111/prefabs/balustrade-arch-stone.prefab";
    const string PrefabStatue = "Assets/Chapters/Courtyard/ThirdParty/NewAssets20261111/prefabs/hooded-figure-statue.prefab";
    const string PrefabIvy = "Assets/Chapters/Courtyard/ThirdParty/Ivy20261111/low-poly-ivy.prefab";
    const string PrefabTorch = "Assets/Demo/Characters/Hunter/Torch/Hunter_TorchVisual.prefab";

    static Transform Group(string name, Transform parent)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Bounds Measure(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject Reuse(string path, Transform parent, Vector3 position, float targetSize,
                            float yaw = 0f, bool ground = true, bool stripColliders = true)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!source) throw new System.Exception("Missing reusable asset: " + path);
        var go = Object.Instantiate(source);
        go.name = source.name;
        go.transform.SetParent(parent, false);
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        if (stripColliders)
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
        foreach (var l in go.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l.gameObject);

        var b = Measure(go);
        float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (largest > 0.0001f) go.transform.localScale *= targetSize / largest;
        b = Measure(go);
        Vector3 offset = new Vector3(-b.center.x, ground ? -b.min.y : -b.center.y, -b.center.z);
        go.transform.position += offset;
        var pivot = Group(go.name + " placement", parent);
        go.transform.SetParent(pivot, true);
        pivot.position = position;
        pivot.rotation = Quaternion.Euler(0, yaw, 0);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
        go.isStatic = true;
        return pivot.gameObject;
    }

    // ---------------------------------------------------------------- shell

    static void BuildShell()
    {
        var shell = Group("Walls_Outer", env);
        var floor = new MB();
        floor.Box(new Vector3(21f, -0.3f, 15f), new Vector3(X1 - X0 + 3f, 0.6f, Z1 - Z0 + 3f),
                  Quaternion.identity, 6.5f);
        // courtyard apron: keeps the cutaway shot grounded when the south wall
        // is hidden behind the camera
        floor.Box(new Vector3(21f, -0.32f, -2.4f), new Vector3(46f, 0.6f, 5f), Quaternion.identity, 6.5f);
        Emit("Floor_Stone", shell, floor, Detailed && matDetailFloor ? matDetailFloor : matFloor, true, false);

        var walls = new MB();
        // four perimeter walls, inner faces exactly on the footprint
        var south = new MB();
        south.Box(new Vector3(21f, H * .5f, -WallT * .5f), new Vector3(X1 - X0 + WallT * 2f, H, WallT), Quaternion.identity, 7.2f);
        var southWall = Emit("Wall_South", shell, south, matWall, true);
        walls.Box(new Vector3(21f, H * .5f, Z1 + WallT * .5f), new Vector3(X1 - X0 + WallT * 2f, H, WallT), Quaternion.identity, 7.2f);
        if (!Detailed)
            walls.Box(new Vector3(-WallT * .5f, H * .5f, 15f), new Vector3(WallT, H, Z1 - Z0), Quaternion.identity, 7.2f);
        walls.Box(new Vector3(X1 + WallT * .5f, H * .5f, 15f), new Vector3(WallT, H, Z1 - Z0), Quaternion.identity, 7.2f);
        Emit("Walls_Outer_Stone", shell, walls, matWall, true);
        southWall.name = "Wall_South";

        // plinth + string course
        var trim = new MB();
        foreach (var side in new[] { 0, 1, 2, 3 })
        {
            if (side == 0) trim.Box(new Vector3(21f, .45f, .18f), new Vector3(42f, .9f, .36f), Quaternion.identity, 1.6f);
            if (side == 1) trim.Box(new Vector3(21f, .45f, 29.82f), new Vector3(42f, .9f, .36f), Quaternion.identity, 1.6f);
            if (side == 2) trim.Box(new Vector3(.18f, .45f, 15f), new Vector3(.36f, .9f, 30f), Quaternion.identity, 1.6f);
            if (side == 3) trim.Box(new Vector3(41.82f, .45f, 15f), new Vector3(.36f, .9f, 30f), Quaternion.identity, 1.6f);
        }
        // horizontal string courses tie the tall walls together
        foreach (float y in new[] { 6.0f, 12.6f, 17.4f })
        {
            trim.Box(new Vector3(21f, y, 29.78f), new Vector3(42f, .34f, .44f), Quaternion.identity, 2.6f);
            trim.Box(new Vector3(.22f, y, 15f), new Vector3(.44f, .34f, 30f), Quaternion.identity, 2.6f);
            trim.Box(new Vector3(41.78f, y, 15f), new Vector3(.44f, .34f, 30f), Quaternion.identity, 2.6f);
        }
        // buttress pilasters along the outer walls
        for (float z = 3.2f; z < 29f; z += 4.4f)
        {
            trim.Box(new Vector3(.32f, 6.5f, z), new Vector3(.64f, 13f, 1.1f), Quaternion.identity, 2.0f);
            trim.Box(new Vector3(41.68f, 6.5f, z), new Vector3(.64f, 13f, 1.1f), Quaternion.identity, 2.0f);
        }
        for (float x = 5.2f; x < 38f; x += 4.6f)
            trim.Box(new Vector3(x, 5.5f, 29.68f), new Vector3(1.0f, 11f, .64f), Quaternion.identity, 2.0f);
        Emit("Wall_Pilasters", shell, trim, matTrim, false);

        // ceiling mass and the pointed barrel vault over the nave
        var ceiling = new MB();
        ceiling.Box(new Vector3(21f, H + .4f, 15f), new Vector3(44f, .8f, 32f), Quaternion.identity, 4f);
        Emit("Ceiling_Vault_Mass", shell, ceiling, matWallDark, false, true);

        var vault = new MB();
        var arc = PointedArch(new Vector3(ArcadeWest, 14.2f, 0f),
                              new Vector3(ArcadeEast, 14.2f, 0f), 6.3f, 22);
        float[] zs = { 0.4f, 4.6f, 9.6f, 14.6f, 19.6f, 24.6f, 29.6f };
        for (int zi = 0; zi < zs.Length - 1; zi++)
            for (int i = 0; i < arc.Count - 1; i++)
            {
                Vector3 p0 = arc[i], p1 = arc[i + 1];
                Vector3 a = new Vector3(p0.x, p0.y, zs[zi]);
                Vector3 b = new Vector3(p1.x, p1.y, zs[zi]);
                Vector3 c = new Vector3(p1.x, p1.y, zs[zi + 1]);
                Vector3 d = new Vector3(p0.x, p0.y, zs[zi + 1]);
                float u0 = i / (float)arc.Count, u1 = (i + 1) / (float)arc.Count;
                float v0 = (zs[zi] - 0.4f) / 5f, v1 = (zs[zi + 1] - 0.4f) / 5f;
                vault.Quad(a, b, c, d,
                           new Vector2(u0, v0), new Vector2(u1, v0),
                           new Vector2(u1, v1), new Vector2(u0, v1));
            }
        Emit("Nave_Vault", shell, vault, matVault, false);

        BuildVaultRibs();
    }

    static void BuildVaultRibs()
    {
        var ribs = new MB();
        foreach (float z in BayZ)
        {
            ArchRib(ribs, new Vector3(ArcadeWest, 14.1f, z), new Vector3(ArcadeEast, 14.1f, z),
                    6.4f, .44f, .5f, 2.2f, 22, -.22f);
        }
        ArchRib(ribs, new Vector3(21f, 20.1f, 0.4f), new Vector3(21f, 20.1f, 24.6f),
                .6f, .3f, .34f, 2.2f, 12, -.15f);
        Emit("Ceiling_Ribs", env, ribs, matTrim, false);
    }

    static void DiagonalRib(MB mb, Vector3 a, Vector3 b)
    {
        int steps = 12;
        for (int i = 0; i < steps; i++)
        {
            float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
            Vector3 p0 = Vector3.Lerp(a, b, t0);
            Vector3 p1 = Vector3.Lerp(a, b, t1);
            Vector3 mid = (p0 + p1) * .5f;
            Vector3 seg = p1 - p0;
            var rot = Quaternion.LookRotation(seg.normalized, Vector3.up);
            mb.Box(mid, new Vector3(.4f, .38f, seg.magnitude), rot, 2.2f);
        }
    }

    // ------------------------------------------------------------- arcades

    static void BuildArcades()
    {
        if (Detailed)
        {
            BuildGothicColumns();
        }
        else
        {
        var shaft = new MB();
        var capital = new MB();
        foreach (float x in new[] { ArcadeWest, ArcadeEast })
        {
            foreach (float z in BayZ)
            {
                Vector3 c = new Vector3(x, 0, z);
                shaft.Box(c + Vector3.up * .3f, new Vector3(2.2f, .6f, 2.2f), Quaternion.identity, 1.6f);
                shaft.Box(c + Vector3.up * .72f, new Vector3(1.85f, .28f, 1.85f), Quaternion.identity, 1.6f);
                shaft.Cylinder(c + Vector3.up * 6.1f, .82f, .78f, 10.4f, 8, 1.6f, true, false);
                // engaged shafts
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.PI * .25f + i * Mathf.PI * .5f;
                    Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .74f;
                    shaft.Cylinder(c + Vector3.up * (1.0f + 5.0f) + d, .21f, .19f, 10.0f, 8, 1.6f, true, false);
                }
                capital.Box(c + Vector3.up * 3.55f, new Vector3(1.8f, .22f, 1.8f), Quaternion.identity, 1.6f);
                capital.Cylinder(c + Vector3.up * 11.42f, .92f, 1.02f, .22f, 8, 1.6f, true, true);
                capital.Cylinder(c + Vector3.up * 11.63f, 1.02f, 1.13f, .2f, 8, 1.6f, true, true);
                capital.Box(c + Vector3.up * 11.82f, new Vector3(2.35f, .18f, 2.35f), Quaternion.identity, 1.6f);
                capital.Cylinder(c + Vector3.up * 11.96f, 1.16f, 1.3f, .16f, 8, 1.6f, true, true);
                capital.Box(c + Vector3.up * 12.12f, new Vector3(2.8f, .18f, 2.8f), Quaternion.identity, 1.6f);
                capital.Box(c + Vector3.up * 12.28f, new Vector3(2.95f, .16f, 2.95f), Quaternion.identity, 1.6f);
                // carved leaf band
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * .25f + .2f;
                    Vector3 p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 1.2f + Vector3.up * 11.85f;
                    capital.Cylinder(p, .16f, .1f, .5f, 6, 1.2f, true, true);
                }
            }
        }
        Emit("Arcade_Column_Shafts", env, shaft, matWall, true);
        Emit("Arcade_Column_Capitals", env, capital, matPale, false);
        }

        // arches between columns
        var arches = new MB();
        foreach (float x in new[] { ArcadeWest, ArcadeEast })
            for (int i = 0; i < BayZ.Length - 1; i++)
            {
                float inset = Detailed ? 1.30f : .95f;
                Vector3 a = new Vector3(x, ArchSpring, BayZ[i] + inset);
                Vector3 b = new Vector3(x, ArchSpring, BayZ[i + 1] - inset);
                ArchRib(arches, a, b, ArchRise, .62f, 1.5f, 4.6f, 14);
                ArchRib(arches, a, b, ArchRise, .28f, 1.9f, 4.6f, 14);
                // spandrel wall above the arch up to the clerestory
                float midZ = (a.z + b.z) * .5f;
                float apexY = ArchSpring + ArchRise;
                float wallTop = Detailed ? apexY + .1f : 19.6f;
                ArchSpandrel(arches, x, a, b, ArchRise,
                             BayZ[i] + (Detailed ? .55f : .95f),
                             BayZ[i + 1] - (Detailed ? .55f : .95f),
                             1.35f, 4.6f);
                if (!Detailed)
                {
                    arches.Box(new Vector3(x, (apexY + 19.6f) * .5f, midZ),
                               new Vector3(1.35f, 19.6f - apexY, b.z - a.z + .6f),
                               Quaternion.identity, 2.2f);
                }
            }
        Emit("Arcade_Arches", env, arches, matWall, true);

        // clerestory wall band on the nave side with blind arcading
        var clerestory = new MB();
        var blind = new MB();
        foreach (float x in new[] { ArcadeWest, ArcadeEast })
        {
            float bandBottom = Detailed ? ArchSpring + ArchRise : 14.2f;
            clerestory.Box(new Vector3(x, (bandBottom + H) * .5f, 15f), new Vector3(1.1f, H - bandBottom, 29.6f), Quaternion.identity, 3.2f);
        }
        Emit("Clerestory_Wall", env, clerestory, matWallDark, false);
        if (Detailed)
        {
            var triforium = new MB();
            foreach (float x in new[] { ArcadeWest, ArcadeEast })
                for (int i = 0; i < BayZ.Length - 1; i++)
                {
                    float z0 = BayZ[i] + .9f, z1 = BayZ[i + 1] - .9f;
                    float y = ArchSpring + ArchRise + 1.5f;
                    // shallow bay arcade across the bay
                    int n = 3;
                    float step = (z1 - z0) / n;
                    for (int k = 0; k < n; k++)
                    {
                        float zc = z0 + step * (k + .5f);
                        ArchRib(triforium, new Vector3(x + (x < 21 ? .58f : -.58f), y, zc - step * .38f),
                                           new Vector3(x + (x < 21 ? .58f : -.58f), y, zc + step * .38f),
                                           step * .55f, .14f, .16f, 1.4f, 8);
                    }
                    // band cornices above and below the triforium
                    triforium.Box(new Vector3(x + (x < 21 ? .5f : -.5f), y - .18f, (z0 + z1) * .5f),
                                  new Vector3(.22f, .16f, z1 - z0), Quaternion.identity, 2f);
                    triforium.Box(new Vector3(x + (x < 21 ? .5f : -.5f), y + 1.35f, (z0 + z1) * .5f),
                                  new Vector3(.3f, .2f, z1 - z0), Quaternion.identity, 2f);
                }
            Emit("Clerestory_Triforium", env, triforium, matTrim, false);
        }
        Emit("Clerestory_Blind_Arcade", env, blind, matTrim, false);
    }

    // ------------------------------------------------------------- windows

    static void BuildWestWindows()
    {
        if (Detailed)
        {
            BuildPiercedWestWall();
            BuildDetailLights();
            return;
        }
        var glass = new List<MB>();
        var frame = new MB();
        float[] centres = { 7.1f, 12.1f, 17.1f, 22.1f };
        foreach (float z in centres)
        {
            float half = 1.95f;
            float sill = 4.7f, spring = 12.4f, rise = 3.1f;
            Vector3 left = new Vector3(.12f, spring, z - half);
            Vector3 right = new Vector3(.12f, spring, z + half);
            // reveal jambs and sill
            frame.Box(new Vector3(.22f, (sill + spring) * .5f, z - half - .28f),
                      new Vector3(.9f, spring - sill + .4f, .56f), Quaternion.identity, 1.6f);
            frame.Box(new Vector3(.22f, (sill + spring) * .5f, z + half + .28f),
                      new Vector3(.9f, spring - sill + .4f, .56f), Quaternion.identity, 1.6f);
            frame.Box(new Vector3(.28f, sill, z), new Vector3(1.0f, .42f, half * 2f + 1.1f), Quaternion.identity, 1.6f);
            frame.Box(new Vector3(.3f, sill - .3f, z), new Vector3(1.2f, .3f, half * 2f + 1.5f), Quaternion.identity, 1.6f);
            // arch mouldings
            ArchRing(frame, left + Vector3.up * 0f, right, rise, .0f, .46f, .8f, 1.6f, 16);
            ArchRing(frame, left, right, rise, .46f, .3f, 1.0f, 1.6f, 16);
            // tracery: mullions + transom
            foreach (float m in new[] { -.78f, .78f })
                frame.Box(new Vector3(.3f, (sill + spring + 1.6f) * .5f, z + m),
                          new Vector3(.34f, spring - sill + 1.6f, .18f), Quaternion.identity, 1.2f);
            frame.Box(new Vector3(.3f, 10.5f, z), new Vector3(.3f, .16f, half * 2f), Quaternion.identity, 1.2f);
            // tracery sub-arches in the head
            ArchRing(frame, new Vector3(.36f, spring + 1.1f, z - half * .52f),
                            new Vector3(.36f, spring + 1.1f, z - half * .06f), .95f, 0f, .16f, .22f, 1.1f, 10);
            ArchRing(frame, new Vector3(.36f, spring + 1.1f, z + half * .06f),
                            new Vector3(.36f, spring + 1.1f, z + half * .52f), .95f, 0f, .16f, .22f, 1.1f, 10);
            // glass panel
            var g = new MB();
            glass.Add(g);
            BuildArchPanel(g, new Vector3(.34f, sill, z - half), new Vector3(.34f, sill, z + half),
                           spring - sill, rise);
        }
        Emit("Window_Frames", env, frame, matTrim, false);
        var glassMB = new MB();
        foreach (var g in glass) Merge(glassMB, g);
        Emit("Window_Stained_Glass", env, glassMB, matGlass, false, false);

        // moonlight shafts from each window
        var shafts = Group("Moonlight_Shafts", env);
        foreach (float z in centres)
        {
            Shaft(shafts, new Vector3(.5f, 12.6f, z), new Vector3(6.4f, .05f, z + 2.3f), 1.35f, 3.0f);
        }
        Shaft(shafts, new Vector3(1.0f, 14.0f, 21.6f), new Vector3(9.4f, .05f, 25.6f), 1.0f, 3.4f);
    }

    static void Merge(MB dst, MB src)
    {
        int off = dst.v.Count;
        dst.v.AddRange(src.v);
        dst.n.AddRange(src.n);
        dst.uv.AddRange(src.uv);
        foreach (int i in src.t) dst.t.Add(i + off);
    }

    // Rectangular base plus pointed head, UV mapped to 0..1 over the whole panel.
    static void BuildArchPanel(MB mb, Vector3 a, Vector3 b, float straightHeight, float rise, bool flip = false)
    {
        Vector3 bottomA = a - Vector3.up * 0f;
        Vector3 bottomB = b;
        Vector3 topA = a + Vector3.up * straightHeight;
        Vector3 topB = b + Vector3.up * straightHeight;
        float u0 = 0f, u1 = 1f;
        if (flip)
            mb.Quad(bottomB, bottomA, topA, topB,
                    new Vector2(u1, 0), new Vector2(u0, 0), new Vector2(u0, .68f), new Vector2(u1, .68f));
        else
            mb.Quad(bottomA, bottomB, topB, topA,
                    new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, .68f), new Vector2(u0, .68f));
        var pts = PointedArch(topA, topB, rise, 14);
        Vector3 mid = (topA + topB) * .5f;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            float v0 = .68f + .32f * (p0.y - topA.y) / Mathf.Max(.01f, rise);
            float v1 = .68f + .32f * (p1.y - topA.y) / Mathf.Max(.01f, rise);
            float s0 = Mathf.InverseLerp(topA.z, topB.z, p0.z);
            float s1 = Mathf.InverseLerp(topA.z, topB.z, p1.z);
            if (flip)
                mb.Tri(mid, p1, p0, new Vector2(.5f, .68f), new Vector2(s1, v1), new Vector2(s0, v0));
            else
                mb.Tri(mid, p0, p1, new Vector2(.5f, .68f),
                       new Vector2(s0, v0), new Vector2(s1, v1));
        }
    }

    // Two crossed additive quads carrying a soft gradient: cheap fake god rays
    // that stay soft from any camera angle in the fixed oblique view.
    static void Shaft(Transform parent, Vector3 from, Vector3 to, float widthFrom, float widthTo)
    {
        var mb = new MB();
        Vector3 axis = (to - from).normalized;
        Vector3 side = Vector3.Cross(axis, Vector3.up).normalized;
        Vector3 side2 = Vector3.Cross(axis, side).normalized;
        foreach (var s in new[] { side, side2 })
        {
            mb.Quad(from - s * widthFrom + Vector3.zero, from + s * widthFrom,
                    to + s * widthTo, to - s * widthTo,
                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            mb.Quad(from + s * widthFrom, from - s * widthFrom,
                    to - s * widthTo, to + s * widthTo,
                    new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1));
        }
        var go = Emit("Moonlight_Shaft", parent, mb, matShaft, false, false);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------------------------------------------------- gallery + balcony

    static void BuildGallery()
    {
        var slab = new MB();
        slab.Box(new Vector3(36.6f, 5.35f, 16.6f), new Vector3(9.4f, .4f, 15.4f), Quaternion.identity, 2f);
        slab.Box(new Vector3(36.9f, 5.05f, 16.6f), new Vector3(8.8f, .22f, 15.4f), Quaternion.identity, 2f);
        Emit("Gallery_East_Floor", env, slab, matWall, true);
        Block("Gallery east extent", env, new Vector3(36.6f, 5.2f, 16.6f), new Vector3(9.4f, .4f, 15.4f));

        var brackets = new MB();
        for (float z = 10.5f; z < 24f; z += 2.6f)
        {
            brackets.Box(new Vector3(32.6f, 4.7f, z), new Vector3(1.3f, .7f, .7f), Quaternion.identity, 1.4f);
            brackets.Cylinder(new Vector3(32.4f, 4.4f, z), .28f, .1f, .9f, 6, 1.2f, true, true);
        }
        Emit("Gallery_Corbels", env, brackets, matTrim, false);

        // balustrades
        var rails = new MB();
        BalustradeRun(rails, new Vector3(32.05f, 5.55f, 9.2f), new Vector3(32.05f, 5.55f, 24.1f), 1.0f);
        BalustradeRun(rails, new Vector3(1.1f, 4.55f, 8.05f), new Vector3(4.6f, 4.55f, 8.05f), .92f);
        BalustradeRun(rails, new Vector3(4.6f, 4.55f, 2.2f), new Vector3(4.6f, 4.55f, 8.05f), .92f);
        Emit("Gallery_Balustrades", env, rails, matPale, true);

        // west balcony: floor slab carried on a blind arcade
        var west = new MB();
        west.Box(new Vector3(2.85f, 4.32f, 5.1f), new Vector3(3.7f, .3f, 6.4f), Quaternion.identity, 2f);
        west.Box(new Vector3(2.85f, 4.5f, 8.28f), new Vector3(3.9f, .18f, .36f), Quaternion.identity, 1.6f);
        west.Box(new Vector3(4.72f, 4.5f, 5.1f), new Vector3(.32f, .18f, 6.4f), Quaternion.identity, 1.6f);
        Emit("Gallery_West_Floor", env, west, matWall, true);
        Block("Gallery west extent", env, new Vector3(2.85f, 4.2f, 5.1f), new Vector3(3.7f, .32f, 6.4f));
        var westArch = new MB();
        for (int i = 0; i < 4; i++)
        {
            float z = 2.2f + i * 1.85f;
            westArch.Box(new Vector3(.62f, 2.1f, z), new Vector3(.5f, 4.2f, .4f), Quaternion.identity, 1.6f);
            ArchRib(westArch, new Vector3(.6f, 3.0f, z - .7f), new Vector3(.6f, 3.0f, z + .7f),
                    .85f, .3f, .5f, 1.5f, 10);
        }
        westArch.Box(new Vector3(.62f, 2.1f, 7.6f), new Vector3(.5f, 4.2f, .4f), Quaternion.identity, 1.6f);
        Emit("Gallery_West_Arcade", env, westArch, matMoss, false);
    }

    static void BalustradeRun(MB mb, Vector3 from, Vector3 to, float height)
    {
        Vector3 dir = to - from;
        float length = dir.magnitude;
        Vector3 n = dir.normalized;
        bool alongX = Mathf.Abs(n.x) > .5f;
        // plinth
        mb.Box((from + to) * .5f + Vector3.up * .1f,
               alongX ? new Vector3(length, .2f, .34f) : new Vector3(.34f, .2f, length),
               Quaternion.identity, 2f);
        // turned balusters
        float step = .33f;
        int count = Mathf.Max(1, Mathf.RoundToInt(length / step));
        for (int i = 0; i < count; i++)
        {
            Vector3 p = Vector3.Lerp(from, to, (i + .5f) / count);
            float h = height - .36f;
            mb.Cylinder(p + Vector3.up * (.2f + h * .5f), .075f, .065f, h, 7, 1.2f, true, false);
            mb.Cylinder(p + Vector3.up * (.2f + h * .45f), .105f, .105f, h * .2f, 7, 1.2f, true, true);
        }
        // coping
        mb.Box((from + to) * .5f + Vector3.up * (height + .09f),
               alongX ? new Vector3(length, .18f, .42f) : new Vector3(.42f, .18f, length),
               Quaternion.identity, 2f);
    }
}
