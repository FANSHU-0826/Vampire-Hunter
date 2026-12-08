using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEngine.Rendering;

// Samples the baked NavMesh of the delivered courtyard scene, verifies every sample against the
// real ground colliders, checks reachability from the player spawn and stamps the result onto a
// top-down plan render. Read-only: the scene is never saved.
public static class CourtyardWalkableMap20261114
{
    const string ScenePath = "Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_PrologueLighting.unity";
    const string OutDir = "Evidence/courtyard-walkable-map-20261120/";
    const float Step = .4f;
    const int Tex = 2048;
    const int WalkMask = ~(1 << 1);

    struct Tri { public Vector3 a, b, c; public Vector2 min, max; }
    struct Sample { public Vector3 p; public int tri; public int comp; public bool grounded; public bool low; }

    struct EdgeKey : IEquatable<EdgeKey>
    {
        int ax, ay, az, bx, by, bz;
        public EdgeKey(int ax, int ay, int az, int bx, int by, int bz)
        { this.ax = ax; this.ay = ay; this.az = az; this.bx = bx; this.by = by; this.bz = bz; }
        public bool Equals(EdgeKey o) =>
            ax == o.ax && ay == o.ay && az == o.az && bx == o.bx && by == o.by && bz == o.bz;
        public override bool Equals(object o) => o is EdgeKey k && Equals(k);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + ax; h = h * 31 + ay; h = h * 31 + az;
                h = h * 31 + bx; h = h * 31 + by; h = h * 31 + bz;
                return h;
            }
        }
        static int Q(float v) => Mathf.RoundToInt(v / .02f);
        public static EdgeKey Make(Vector3 p, Vector3 q)
        {
            int ax = Q(p.x), ay = Q(p.y), az = Q(p.z);
            int bx = Q(q.x), by = Q(q.y), bz = Q(q.z);
            if (ax > bx || (ax == bx && (ay > by || (ay == by && az > bz))))
                return new EdgeKey(bx, by, bz, ax, ay, az);
            return new EdgeKey(ax, ay, az, bx, by, bz);
        }
    }

    public static void Run()
    {
        try { RunInner(); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
        EditorApplication.Exit(0);
    }

    public static void RunAreas()
    {
        try { RunAreasInner(); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
        EditorApplication.Exit(0);
    }

    static void RunAreasInner()
    {
        const string areasOut = "Evidence/courtyard-region-map-20261120/";
        Directory.CreateDirectory(areasOut);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        AssetDatabase.Refresh();
        EnsureNavMesh();
        var nav = NavMesh.CalculateTriangulation();
        if (nav.vertices == null || nav.vertices.Length == 0)
            throw new Exception("No navmesh triangulation in " + ScenePath);
        var px = CaptureTopDown(nav.vertices, out float cx, out float cz, out float half);

        var labels = new (string text, Vector3 point, bool leftSide)[]
        {
            ("WEST GATE", new Vector3(-33.5f, 0f, -3.5f), false),
            ("CAMP", new Vector3(-21f, 0f, 3f), false),
            ("FOUNTAIN PLAZA", new Vector3(0f, 0f, 4.5f), false),
            ("SW COLUMNS", new Vector3(-29.5f, 0f, -21.5f), false),
            ("BRIDGE", new Vector3(19f, 0f, -11.5f), false),
            ("CHAPEL", new Vector3(31.5f, 0f, -3.5f), false),
            ("STAIRS", new Vector3(2.5f, 0f, 19f), false),
            ("TOMB TERRACE", new Vector3(13f, 0f, 27f), false),
            ("LOGGIA", new Vector3(-25f, 0f, 25.5f), true),
            ("EAST ARCHES", new Vector3(42f, 0f, 6f), true),
            ("SOUTH GORGE", new Vector3(5f, 0f, -31f), false)
        };

        var lines = new List<string>();
        lines.Add("Courtyard area map — 2026-11-20; scene " + ScenePath);
        lines.Add("Top-down orthographic, 2048 px, metres per pixel " + (half * 2f / Tex).ToString("0.000"));
        foreach (var l in labels)
        {
            int ax = WorldToPixel(l.point.x, cx, half), ay = WorldToPixel(l.point.z, cz, half);
            int bx = LabelBox(px, ax, ay, l.text, l.leftSide);
            lines.Add(l.text + " anchor=(" + l.point.x.ToString("0.0") + ", " + l.point.z.ToString("0.0") +
                      ") pixel=(" + ax + ", " + ay + ") boxX=" + bx);
        }

        DrawAreaTitle(px);
        int barLength = Mathf.RoundToInt(10f / Mathf.Max(.0001f, half * 2f / Tex));
        int bx0 = Tex - 40 - barLength, by0 = 60;
        Fill(px, Tex, bx0, by0, barLength, 6, new Color32(235, 235, 235, 255));
        Fill(px, Tex, bx0, by0 - 6, 3, 18, new Color32(235, 235, 235, 255));
        Fill(px, Tex, bx0 + barLength - 3, by0 - 6, 3, 18, new Color32(235, 235, 235, 255));
        DrawText(px, Tex, bx0 + barLength / 2 - 12, by0 + 14, "10M", 2, new Color32(235, 235, 235, 255));

        var tex = new Texture2D(Tex, Tex, TextureFormat.RGB24, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(areasOut + "region-map.png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        File.WriteAllLines(areasOut + "region-map.txt", lines);
        Debug.Log(string.Join("\n", lines));
    }

    static void DrawAreaTitle(Color32[] px)
    {
        int x = 28, y = Tex - 60;
        Fill(px, Tex, x - 8, y - 12, 700, 48, new Color32(8, 10, 14, 205));
        DrawText(px, Tex, x, y + 3, "COURTYARD AREA MAP 2026-11-20", 3, new Color32(245, 245, 245, 255));
    }

    static int LabelBox(Color32[] px, int ax, int ay, string text, bool leftSide)
    {
        const int scale = 2;
        int bw = text.Length * 6 * scale + 12, bh = 7 * scale + 10;
        int bx = leftSide ? ax - bw - 16 : ax + 16;
        int by = ay + 12;
        bx = Mathf.Clamp(bx, 10, Tex - bw - 10);
        by = Mathf.Clamp(by, 10, Tex - bh - 10);
        int ex = leftSide ? bx + bw : bx;
        int ey = by + bh / 2;
        Line(px, ax, ay, ex, ey, new Color32(255, 220, 90, 255));
        Fill(px, Tex, bx, by, bw, bh, new Color32(8, 10, 14, 210));
        Fill(px, Tex, bx, by, bw, 2, new Color32(255, 220, 90, 160));
        Fill(px, Tex, bx, by + bh - 2, bw, 2, new Color32(255, 220, 90, 160));
        DrawText(px, Tex, bx + 6, by + 5, text, scale, new Color32(245, 245, 245, 255));
        Disc(px, Tex, ax, ay, 5, new Color32(255, 220, 90, 255));
        Disc(px, Tex, ax, ay, 2, new Color32(20, 20, 20, 255));
        return bx;
    }

    static void Line(Color32[] px, int x0, int y0, int x1, int y1, Color32 c)
    {
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        while (true)
        {
            if (x0 >= 0 && y0 >= 0 && x0 < Tex && y0 < Tex) px[y0 * Tex + x0] = c;
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    public static void RunStairsProbe()
    {
        try { RunStairsProbeInner(); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
        EditorApplication.Exit(0);
    }

    static void RunStairsProbeInner()
    {
        const string probeOut = "Evidence/courtyard-stair-probe-20261120/";
        Directory.CreateDirectory(probeOut);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        AssetDatabase.Refresh();
        EnsureNavMesh();
        Physics.SyncTransforms();

        var points = new (float x, float z)[]
        {
            (2.5f, 13f), (2.5f, 14.5f), (2.5f, 15.5f), (2.5f, 16.5f), (2.5f, 17.5f),
            (2.5f, 19f), (2.5f, 20.5f), (2.5f, 21.8f), (2.5f, 23f), (2.5f, 24.5f),
            (0.6f, 17f), (4.4f, 17f), (0.6f, 21f), (4.4f, 21f),
            (0.2f, 13f), (0.2f, 15.5f), (4.8f, 13f), (4.8f, 14.5f), (4.8f, 15.5f),
            (1.0f, 19f), (4.0f, 19f)
        };
        var lines = new List<string>();
        lines.Add("Courtyard stair collision probe — 2026-11-20");
        lines.Add("x | z | expectedY | navY | navDelta | topColliderY | topDelta | collider | layer");
        foreach (var p in points)
        {
            float expected = StairY(p.z);
            bool nav = NavMesh.SamplePosition(new Vector3(p.x, expected + 1.5f, p.z), out var hit, 3f, WalkMask);
            bool down = Physics.Raycast(new Vector3(p.x, expected + 3f, p.z), Vector3.down, out var h, 8f,
                ~0, QueryTriggerInteraction.Ignore);
            lines.Add(
                p.x.ToString("0.00") + " | " + p.z.ToString("0.00") + " | " + expected.ToString("0.00") + " | " +
                (nav ? hit.position.y.ToString("0.00") : "none") + " | " +
                (nav ? (hit.position.y - expected).ToString("+0.00;-0.00;0.00") : "n/a") + " | " +
                (down ? h.point.y.ToString("0.00") : "none") + " | " +
                (down ? (h.point.y - expected).ToString("+0.00;-0.00;0.00") : "n/a") + " | " +
                (down ? h.collider.name : "none") + " | " +
                (down ? LayerMask.LayerToName(h.collider.gameObject.layer) : "none"));
        }
        File.WriteAllLines(probeOut + "stair-probe.txt", lines);
        Debug.Log(string.Join("\n", lines));
    }

    static float StairY(float z)
    {
        if (z <= 15.95f) return Mathf.Lerp(-.04f, 3.14f, Mathf.InverseLerp(12.15f, 15.95f, z));
        if (z <= 17.95f) return 3.14f;
        if (z <= 22.35f) return Mathf.Lerp(3.14f, 6.96f, Mathf.InverseLerp(17.95f, 22.35f, z));
        return 6.96f;
    }

    public static void RunBoundaryProbe()
    {
        try { RunBoundaryProbeInner(); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
        EditorApplication.Exit(0);
    }

    static void RunBoundaryProbeInner()
    {
        const string outDir = "Evidence/courtyard-nav-boundary-20261120/";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        AssetDatabase.Refresh();
        EnsureNavMesh();
        Physics.SyncTransforms();

        var lines = new List<string>();
        lines.Add("Courtyard nav boundary probe — 2026-11-20");
        lines.Add("Edit mode; NavMesh.Raycast with the walkable mask (~Not Walkable).");
        int fails = 0;

        void Edge(string name, Vector3 from, Vector3 to, bool expectHit)
        {
            bool hit = NavMesh.Raycast(from, to, out var edge, WalkMask);
            bool pass = hit == expectHit;
            if (!pass) fails++;
            lines.Add((pass ? "PASS " : "FAIL ") + name + " expected=" + (expectHit ? "edge" : "open") +
                      " hit=" + hit + (hit ? " edge=" + F(edge.position) : ""));
        }

        Edge("west boundary", new Vector3(-33f, .5f, -4f), new Vector3(-45f, .5f, -4f), true);
        Edge("north boundary", new Vector3(2.5f, 7.3f, 29.5f), new Vector3(2.5f, 7.3f, 40f), true);
        Edge("tomb east slope", new Vector3(20f, 7.3f, 24f), new Vector3(38f, 7.3f, 24f), true);
        Edge("terrace south guard", new Vector3(-15f, 7.3f, 27f), new Vector3(-15f, 7.3f, 20f), true);
        Edge("stair axis open", new Vector3(2.5f, .6f, 12.5f), new Vector3(2.5f, 6.8f, 22.2f), false);

        var seed = new Vector3(-32.5f, -.02f, -5f);
        foreach (var p in new[] { new Vector3(44f, 1f, 13f), new Vector3(42f, 1f, 3f) })
        {
            var path = new NavMeshPath();
            bool ok = NavMesh.SamplePosition(p, out var ph, 3.5f, WalkMask) &&
                      NavMesh.CalculatePath(seed, ph.position, WalkMask, path) &&
                      path.status == NavMeshPathStatus.PathComplete;
            if (!ok) fails++;
            lines.Add((ok ? "PASS " : "FAIL ") + "east arch target " + p.ToString("F1") +
                      " nav=" + (ok ? ph.position.ToString("F2") : "none"));
        }

        var cam = GameObject.Find("CameraRig")?.GetComponent<Camera>();
        if (!cam) { lines.Add("FAIL no CameraRig camera"); fails++; }
        else
        {
            int groundMask = GroundMask();
            var start = new Vector3(2.5f, .1f, 10f);
            foreach (var target in new[]
            {
                new Vector3(2.5f, 2.0f, 14.5f),
                new Vector3(4.4f, 4.0f, 19f),
                new Vector3(2.5f, 7.0f, 24f)
            })
            {
                var from = cam.transform.position;
                var ray = new Ray(from, (target - from).normalized);
                bool hitGround = Physics.Raycast(ray, out var hit, 200f, groundMask, QueryTriggerInteraction.Ignore);
                Vector3 navPos = default;
                bool nav = false;
                if (hitGround && NavMesh.SamplePosition(hit.point, out var navHit, .5f, WalkMask))
                { nav = true; navPos = navHit.position; }
                var path = new NavMeshPath();
                bool pathOk = nav && NavMesh.CalculatePath(start, navPos, WalkMask, path) &&
                              path.status == NavMeshPathStatus.PathComplete;
                bool pass = hitGround && nav && pathOk;
                if (!pass) fails++;
                lines.Add((pass ? "PASS " : "FAIL ") + "stair click " + target.ToString("F1") +
                          " hit=" + (hitGround ? hit.point.ToString("F2") : "none") +
                          " nav=" + (nav ? navPos.ToString("F2") : "none") +
                          " path=" + (nav ? path.status.ToString() : "none"));
            }
        }

        lines.Add("FINAL " + (fails == 0 ? "PASS" : "FAIL " + fails));
        File.WriteAllLines(outDir + "boundary-probe.txt", lines);
        Debug.Log(string.Join("\n", lines));
    }

    static void RunInner()
    {
        Directory.CreateDirectory(OutDir);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        AssetDatabase.Refresh();
        Physics.SyncTransforms();

        EnsureNavMesh();
        var nav = NavMesh.CalculateTriangulation();
        if (nav.vertices == null || nav.vertices.Length == 0 || nav.indices == null || nav.indices.Length == 0)
            throw new Exception("No navmesh triangulation in " + ScenePath);

        var verts = nav.vertices;
        var triList = new List<Tri>();
        for (int t = 0; t < nav.indices.Length / 3; t++)
        {
            if (nav.areas != null && t < nav.areas.Length && nav.areas[t] == 1) continue;
            var a = verts[nav.indices[t * 3]];
            var b = verts[nav.indices[t * 3 + 1]];
            var c = verts[nav.indices[t * 3 + 2]];
            triList.Add(new Tri
            {
                a = a, b = b, c = c,
                min = new Vector2(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Mathf.Min(a.z, Mathf.Min(b.z, c.z))),
                max = new Vector2(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), Mathf.Max(a.z, Mathf.Max(b.z, c.z)))
            });
        }
        var tris = triList.ToArray();

        var edgeMap = new Dictionary<EdgeKey, List<int>>();
        for (int t = 0; t < tris.Length; t++)
        {
            AddEdge(edgeMap, t, tris[t].a, tris[t].b);
            AddEdge(edgeMap, t, tris[t].b, tris[t].c);
            AddEdge(edgeMap, t, tris[t].c, tris[t].a);
        }

        int[] comp = new int[tris.Length];
        for (int i = 0; i < comp.Length; i++) comp[i] = -1;
        var comps = new List<List<int>>();
        for (int t = 0; t < tris.Length; t++)
        {
            if (comp[t] >= 0) continue;
            int id = comps.Count;
            var list = new List<int>();
            var queue = new Queue<int>();
            queue.Enqueue(t); comp[t] = id;
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue(); list.Add(cur);
                AddNeighbours(queue, comp, id, cur, tris[cur].a, tris[cur].b, edgeMap, t);
                AddNeighbours(queue, comp, id, cur, tris[cur].b, tris[cur].c, edgeMap, t);
                AddNeighbours(queue, comp, id, cur, tris[cur].c, tris[cur].a, edgeMap, t);
            }
            comps.Add(list);
        }

        Vector3 seed = SeedPoint();
        if (NavMesh.SamplePosition(seed, out var seedHit, 3f, WalkMask)) seed = seedHit.position;
        int seedTri = NearestTriangle(seed, tris);
        int mainComp = comp[seedTri];

        const float cell = 1f;
        var buckets = new Dictionary<long, List<int>>();
        for (int t = 0; t < tris.Length; t++)
        {
            int x0 = Mathf.FloorToInt(tris[t].min.x / cell), x1 = Mathf.FloorToInt(tris[t].max.x / cell);
            int z0 = Mathf.FloorToInt(tris[t].min.y / cell), z1 = Mathf.FloorToInt(tris[t].max.y / cell);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long k = Key(x, z);
                    if (!buckets.TryGetValue(k, out var list)) { list = new List<int>(); buckets[k] = list; }
                    list.Add(t);
                }
        }

        int groundMask = GroundMask();
        int noGroundAnyLayer = 0;
        var noGroundLayers = new Dictionary<string, int>();
        var samples = new List<Sample>();
        float minX = verts.Min(v => v.x), maxX = verts.Max(v => v.x);
        float minZ = verts.Min(v => v.z), maxZ = verts.Max(v => v.z);
        int gx0 = Mathf.FloorToInt(minX / Step), gx1 = Mathf.CeilToInt(maxX / Step);
        int gz0 = Mathf.FloorToInt(minZ / Step), gz1 = Mathf.CeilToInt(maxZ / Step);
        var hits = new List<(float y, int tri)>();
        for (int gx = gx0; gx <= gx1; gx++)
            for (int gz = gz0; gz <= gz1; gz++)
            {
                float x = (gx + .5f) * Step, z = (gz + .5f) * Step;
                if (!buckets.TryGetValue(Key(Mathf.FloorToInt(x / cell), Mathf.FloorToInt(z / cell)), out var list)) continue;
                hits.Clear();
                foreach (int ti in list)
                {
                    var tri = tris[ti];
                    if (!InsideXZ(x, z, tri, out float w0, out float w1, out float w2)) continue;
                    float y = w0 * tri.a.y + w1 * tri.b.y + w2 * tri.c.y;
                    bool duplicate = false;
                    for (int i = 0; i < hits.Count; i++)
                        if (Mathf.Abs(hits[i].y - y) < .45f) { duplicate = true; break; }
                    if (!duplicate) hits.Add((y, ti));
                }
                foreach (var h in hits)
                {
                    var p = new Vector3(x, h.y, z);
                    bool grounded = Physics.Raycast(new Vector3(x, h.y + .08f, z), Vector3.down, out var gh, 1.0f,
                        groundMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(gh.point.y - h.y) <= .5f;
                    bool low = Physics.Raycast(new Vector3(x, h.y + .15f, z), Vector3.up, out _, 1.75f,
                        ~0, QueryTriggerInteraction.Ignore);
                    if (!grounded && Physics.Raycast(new Vector3(x, h.y + .08f, z), Vector3.down, out var any,
                        .7f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        noGroundAnyLayer++;
                        string ln = LayerMask.LayerToName(any.collider.gameObject.layer);
                        if (string.IsNullOrEmpty(ln)) ln = "layer " + any.collider.gameObject.layer;
                        noGroundLayers[ln] = noGroundLayers.TryGetValue(ln, out var n) ? n + 1 : 1;
                    }
                    samples.Add(new Sample { p = p, tri = h.tri, comp = comp[h.tri], grounded = grounded, low = low });
                }
            }

        samples.Sort((l, r) => l.p.y.CompareTo(r.p.y));

        int[] band = { 0, 0, 0, 0 };
        int reachable = 0, island = 0, noGround = 0, lowHead = 0;
        foreach (var s in samples)
        {
            if (!s.grounded) noGround++;
            if (s.low) lowHead++;
            if (s.comp == mainComp) { reachable++; band[Band(s.p.y)]++; }
            else island++;
        }

        int pathChecks = 0, pathComplete = 0;
        var path = new NavMeshPath();
        var compPath = new int[comps.Count, 2];
        int stride = Mathf.Max(1, samples.Count / 2000);
        for (int i = 0; i < samples.Count; i += stride)
        {
            var s = samples[i];
            pathChecks++;
            bool ok = NavMesh.CalculatePath(seed, s.p, WalkMask, path) &&
                      path.status == NavMeshPathStatus.PathComplete;
            if (ok) pathComplete++;
            compPath[s.comp, 0]++;
            if (ok) compPath[s.comp, 1]++;
        }

        var compLines = new List<string>();
        for (int c = 0; c < comps.Count; c++)
        {
            var pts = samples.Where(s => s.comp == c).ToList();
            if (pts.Count == 0) continue;
            Vector3 lo = pts[0].p, hi = pts[0].p;
            foreach (var s in pts) { lo = Vector3.Min(lo, s.p); hi = Vector3.Max(hi, s.p); }
            compLines.Add("comp #" + c + (c == mainComp ? " MAIN" : "") +
                ": samples=" + pts.Count + " groundMissing=" + pts.Count(s => !s.grounded) +
                " y=" + lo.y.ToString("0.00") + ".." + hi.y.ToString("0.00") +
                " xz=(" + lo.x.ToString("0.0") + "," + lo.z.ToString("0.0") + ")-(" +
                hi.x.ToString("0.0") + "," + hi.z.ToString("0.0") + ")" +
                " paths=" + compPath[c, 1] + "/" + compPath[c, 0]);
        }

        RenderMap(samples, mainComp, verts);

        var sb = new StringBuilder();
        sb.AppendLine("Courtyard walkable map — 2026-11-20 (Asia/Shanghai)");
        sb.AppendLine("Unity 2022.3.62f3 / macOS / edit-mode batch; scene " + ScenePath);
        sb.AppendLine("NavMesh triangles: " + tris.Length + "; connected components: " + comps.Count);
        sb.AppendLine("Seed (player spawn): " + F(seed) + "; main component #" + mainComp);
        sb.AppendLine("Grid step: " + Step.ToString("0.00") + " m; samples: " + samples.Count);
        sb.AppendLine("Reachable from spawn: " + reachable + " (bands 0-1.5=" + band[0] +
                      ", 1.5-4.5=" + band[1] + ", 4.5-7.5=" + band[2] + ", 7.5+=" + band[3] + ")");
        sb.AppendLine("Isolated island samples: " + island + "; islands: " + (comps.Count - 1));
        sb.AppendLine("No ground collider within 0.50 m under sample (ground mask): " + noGround);
        sb.AppendLine("  of which any-layer collider within .7 m: " + noGroundAnyLayer);
        foreach (var kv in noGroundLayers.OrderByDescending(k => k.Value).Take(6))
            sb.AppendLine("    layer '" + kv.Key + "': " + kv.Value);
        sb.AppendLine("Low headroom (<1.75 m): " + lowHead);
        sb.AppendLine("Estimated walkable surface: " + (samples.Count * Step * Step).ToString("0") +
                      " m2 across all levels; reachable from spawn: " + (reachable * Step * Step).ToString("0") + " m2");
        sb.AppendLine("Path checks from spawn: " + pathComplete + "/" + pathChecks + " complete");
        sb.AppendLine();
        sb.AppendLine("Components:");
        foreach (var line in compLines) sb.AppendLine("  " + line);
        sb.AppendLine();
        sb.AppendLine("Named probes from spawn (NavMesh.SamplePosition radius 2.0 m):");
        var probeTargets = new (string name, Vector3 point, bool expectReachable)[]
        {
            ("west hill (blocked)", new Vector3(-45f, 12f, 5f), false),
            ("north crest (blocked)", new Vector3(0f, 12f, 50f), false),
            ("tomb east slope (blocked)", new Vector3(32f, 7f, 24f), false),
            ("east arch route", new Vector3(40f, 1.2f, 10f), true),
            ("gorge floor (blocked)", new Vector3(0f, -12f, -30f), false),
            ("upper stair exit", new Vector3(2.5f, 7f, 29.5f), true),
            ("loggia floor", new Vector3(-25f, 7f, 28f), true),
            ("bridge deck", new Vector3(8.5f, .6f, -11f), true),
            ("chapel front", new Vector3(29.9f, .4f, -6.5f), true),
            ("west gate", new Vector3(-33f, 0f, -4f), true)
        };
        foreach (var pt in probeTargets)
        {
            var probePath = new NavMeshPath();
            bool found = NavMesh.SamplePosition(pt.point, out var probeHit, 2f, WalkMask);
            bool ok = found && NavMesh.CalculatePath(seed, probeHit.position, WalkMask, probePath) &&
                      probePath.status == NavMeshPathStatus.PathComplete;
            bool pass = pt.expectReachable ? ok : !ok;
            float len = 0f;
            if (found && probePath.corners != null)
                for (int k = 1; k < probePath.corners.Length; k++)
                    len += Vector3.Distance(probePath.corners[k - 1], probePath.corners[k]);
            sb.AppendLine("  " + (pass ? "PASS " : "FAIL ") + pt.name +
                          " expect=" + (pt.expectReachable ? "reachable" : "blocked") +
                          " requested=" + F(pt.point) +
                          " nav=" + (found ? F(probeHit.position) : "none") +
                          " status=" + (found ? probePath.status.ToString() : "none") +
                          " length=" + len.ToString("0.0") + "m");
        }
        sb.AppendLine();

        var islandLines = new List<string>();
        int islandId = 0;
        for (int c = 0; c < comps.Count; c++)
        {
            if (c == mainComp) continue;
            islandId++;
            var set = comps[c];
            var pts = samples.Where(s => s.comp == c).ToList();
            Vector3 lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 hi = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (int ti in set)
            {
                foreach (var v in new[] { tris[ti].a, tris[ti].b, tris[ti].c })
                { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
            }
            islandLines.Add("island " + islandId + ": triangles=" + set.Count + " samples=" + pts.Count +
                            " bounds=(" + F(lo) + ")-(" + F(hi) + ")");
            foreach (var p in pts.Take(8)) islandLines.Add("    " + F(p.p));
        }
        sb.AppendLine("Islands:");
        if (islandLines.Count == 0) sb.AppendLine("  none");
        else foreach (var line in islandLines) sb.AppendLine("  " + line);

        sb.AppendLine();
        sb.AppendLine("Low-headroom samples (first 40):");
        foreach (var s in samples.Where(s => s.low).Take(40)) sb.AppendLine("  " + F(s.p));
        sb.AppendLine("Samples without ground collider (first 40):");
        foreach (var s in samples.Where(s => !s.grounded).Take(40)) sb.AppendLine("  " + F(s.p));

        File.WriteAllText(OutDir + "walkable-map.txt", sb.ToString());

        var csv = new StringBuilder("x,y,z,elevation_band,reachable,grounded,low_headroom\n");
        foreach (var s in samples)
            csv.Append(s.p.x.ToString("0.00")).Append(',').Append(s.p.y.ToString("0.00")).Append(',')
               .Append(s.p.z.ToString("0.00")).Append(',').Append(Band(s.p.y)).Append(',')
               .Append(s.comp == mainComp ? 1 : 0).Append(',')
               .Append(s.grounded ? 1 : 0).Append(',').Append(s.low ? 1 : 0).Append('\n');
        File.WriteAllText(OutDir + "walkable-points.csv", csv.ToString());

        Debug.Log(sb.ToString());
    }

    static void EnsureNavMesh()
    {
        var nav = NavMesh.CalculateTriangulation();
        if (nav.vertices != null && nav.vertices.Length > 0) return;
        var surfaces = UnityEngine.Object.FindObjectsOfType<NavMeshSurface>(true);
        foreach (var s in surfaces) if (s.navMeshData != null) s.AddData();
        nav = NavMesh.CalculateTriangulation();
        if (nav.vertices == null || nav.vertices.Length == 0)
            throw new Exception("NavMeshSurface data not readable; surfaces=" + surfaces.Length);
    }

    static void AddEdge(Dictionary<EdgeKey, List<int>> map, int t, Vector3 a, Vector3 b)
    {
        var k = EdgeKey.Make(a, b);
        if (!map.TryGetValue(k, out var list)) { list = new List<int>(); map[k] = list; }
        list.Add(t);
    }

    static void AddNeighbours(Queue<int> queue, int[] comp, int id, int cur, Vector3 a, Vector3 b,
        Dictionary<EdgeKey, List<int>> map, int self)
    {
        if (!map.TryGetValue(EdgeKey.Make(a, b), out var list)) return;
        foreach (int n in list)
        {
            if (n == cur || comp[n] >= 0) continue;
            comp[n] = id;
            queue.Enqueue(n);
        }
    }

    static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

    static bool InsideXZ(float x, float z, Tri t, out float w0, out float w1, out float w2)
    {
        float ax = t.a.x, az = t.a.z, bx = t.b.x, bz = t.b.z, cx = t.c.x, cz = t.c.z;
        float d = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz);
        if (Mathf.Abs(d) < 1e-8f) { w0 = w1 = w2 = 0; return false; }
        w0 = ((bz - cz) * (x - cx) + (cx - bx) * (z - cz)) / d;
        w1 = ((cz - az) * (x - cx) + (ax - cx) * (z - cz)) / d;
        w2 = 1f - w0 - w1;
        return w0 >= -1e-3f && w1 >= -1e-3f && w2 >= -1e-3f;
    }

    static Vector3 SeedPoint()
    {
        var chapter = UnityEngine.Object.FindObjectOfType<CourtyardChapter>();
        if (chapter && chapter.spawn) return chapter.spawn.position;
        var movement = UnityEngine.Object.FindObjectOfType<DemoMovement>();
        if (movement) return movement.transform.position;
        return new Vector3(-33f, 0f, -4f);
    }

    static int NearestTriangle(Vector3 p, Tri[] tris)
    {
        int best = 0; float bestD = float.MaxValue;
        for (int i = 0; i < tris.Length; i++)
        {
            var c = (tris[i].a + tris[i].b + tris[i].c) / 3f;
            float d = (c - p).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    static int GroundMask()
    {
        var m = UnityEngine.Object.FindObjectOfType<DemoMovement>();
        int mask = m ? m.groundMask.value : 0;
        return mask != 0 ? mask : ~(1 << 2);
    }

    static int Band(float y) => y < 1.5f ? 0 : y < 4.5f ? 1 : y < 7.5f ? 2 : 3;

    static string F(Vector3 v) =>
        "(" + v.x.ToString("0.00") + ", " + v.y.ToString("0.00") + ", " + v.z.ToString("0.00") + ")";

    // ---------- map render ----------

    static void RenderMap(List<Sample> samples, int mainComp, Vector3[] verts)
    {
        var basePixels = CaptureTopDown(verts, out float cx, out float cz, out float half);

        var baseTex = new Texture2D(Tex, Tex, TextureFormat.RGB24, false);
        baseTex.SetPixels32(basePixels);
        baseTex.Apply();
        File.WriteAllBytes(OutDir + "map-base.png", baseTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(baseTex);

        var all = (Color32[])basePixels.Clone();
        var issues = (Color32[])basePixels.Clone();
        int reachableCount = 0;
        foreach (var s in samples)
        {
            int x = WorldToPixel(s.p.x, cx, half), y = WorldToPixel(s.p.z, cz, half);
            if (s.comp != mainComp)
            {
                Disc(all, Tex, x, y, 2, new Color32(255, 145, 30, 255));
                Disc(issues, Tex, x, y, 3, new Color32(255, 145, 30, 255));
                continue;
            }
            reachableCount++;
            Disc(all, Tex, x, y, 2, BandColor(Band(s.p.y)));
            if (!s.grounded) Disc(issues, Tex, x, y, 3, new Color32(255, 55, 55, 255));
            else if (s.low) Disc(issues, Tex, x, y, 3, new Color32(255, 255, 255, 255));
        }

        float metresPerPixel = half * 2f / Tex;
        DrawLegend(all, Tex, samples.Count, reachableCount, Step * Step, metresPerPixel, false);
        DrawLegend(issues, Tex, samples.Count, reachableCount, Step * Step, metresPerPixel, true);

        var tex = new Texture2D(Tex, Tex, TextureFormat.RGB24, false);
        tex.SetPixels32(all);
        tex.Apply();
        File.WriteAllBytes(OutDir + "walkable-map.png", tex.EncodeToPNG());
        tex.SetPixels32(issues);
        tex.Apply();
        File.WriteAllBytes(OutDir + "walkable-issues.png", tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
    }

    static int WorldToPixel(float v, float center, float half) =>
        Mathf.RoundToInt((v - (center - half)) / (2f * half) * Tex);

    static Color32[] CaptureTopDown(Vector3[] verts, out float cx, out float cz, out float half)
    {
        var cameras = UnityEngine.Object.FindObjectsOfType<Camera>(true);
        var camStates = cameras.Select(c => (camera: c, enabled: c.enabled)).ToArray();
        foreach (var c in cameras) c.enabled = false;

        bool fogWas = RenderSettings.fog;
        var ambientModeWas = RenderSettings.ambientMode;
        var ambientLightWas = RenderSettings.ambientLight;
        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.78f, .8f, .82f);

        var dirs = UnityEngine.Object.FindObjectsOfType<Light>(true)
            .Where(l => l.type == LightType.Directional)
            .Select(l => (light: l, intensity: l.intensity, shadows: l.shadows)).ToArray();
        foreach (var d in dirs) { d.light.intensity = 1.2f; d.light.shadows = LightShadows.None; }

        var fogRoot = GameObject.Find("Fog patches");
        bool fogRootWas = fogRoot ? fogRoot.activeSelf : false;
        if (fogRoot) fogRoot.SetActive(false);
        VolumetricFogVolumeComponent volumeFog = null;
        bool fogOverrideWas = false; float fogDensityWas = 0f;
        foreach (var v in UnityEngine.Object.FindObjectsOfType<Volume>(true))
        {
            if (!v.sharedProfile) continue;
            var f = v.sharedProfile.components.OfType<VolumetricFogVolumeComponent>().FirstOrDefault();
            if (f == null) continue;
            volumeFog = f; fogOverrideWas = f.density.overrideState; fogDensityWas = f.density.value;
            f.density.Override(.03f);
            break;
        }

        cx = (verts.Min(v => v.x) + verts.Max(v => v.x)) * .5f;
        cz = (verts.Min(v => v.z) + verts.Max(v => v.z)) * .5f;
        float spanX = verts.Max(v => v.x) - verts.Min(v => v.x);
        float spanZ = verts.Max(v => v.z) - verts.Min(v => v.z);
        float maxY = verts.Max(v => v.y);
        half = Mathf.Max(spanX, spanZ) * .5f + 5f;

        var go = new GameObject("Walkable map camera");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = half;
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.07f, .09f, .11f);
        cam.transform.position = new Vector3(cx, maxY + 90f, cz);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        var rt = new RenderTexture(Tex, Tex, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(Tex, Tex, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Tex, Tex), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        var pixels = tex.GetPixels32();

        cam.targetTexture = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(go);

        if (fogRoot) fogRoot.SetActive(fogRootWas);
        if (volumeFog != null) { volumeFog.density.Override(fogDensityWas); volumeFog.density.overrideState = fogOverrideWas; }
        RenderSettings.fog = fogWas;
        RenderSettings.ambientMode = ambientModeWas;
        RenderSettings.ambientLight = ambientLightWas;
        foreach (var d in dirs) { d.light.intensity = d.intensity; d.light.shadows = d.shadows; }
        foreach (var c in camStates) c.camera.enabled = c.enabled;
        return pixels;
    }

    static Color32 BandColor(int band) =>
        band == 0 ? new Color32(60, 220, 90, 255) :
        band == 1 ? new Color32(60, 200, 255, 255) :
        band == 2 ? new Color32(255, 215, 70, 255) :
                    new Color32(255, 90, 230, 255);

    static void DrawLegend(Color32[] px, int w, int sampleCount, int reachableCount, float cellArea,
        float metresPerPixel, bool issues)
    {
        int x = 24, y = 24, pw = 640, ph = 300;
        Fill(px, w, x, y, pw, ph, new Color32(10, 14, 18, 210));
        int lx = x + 20, ly = y + ph - 30;
        DrawText(px, w, lx, ly,
            issues ? "COURTYARD WALKABLE ISSUES 2026-11-20" : "COURTYARD WALKABLE MAP 2026-11-20",
            2, new Color32(240, 240, 240, 255));
        ly -= 26;
        var rows = issues
            ? new (Color32 col, string label)[]
            {
                (new Color32(255, 145, 30, 255), "ISOLATED ISLAND"),
                (new Color32(255, 55, 55, 255), "NO GROUND COLLIDER"),
                (new Color32(255, 255, 255, 255), "LOW HEADROOM")
            }
            : new (Color32 col, string label)[]
            {
                (BandColor(0), "WALKABLE 0-1.5M"),
                (BandColor(1), "WALKABLE 1.5-4.5M"),
                (BandColor(2), "WALKABLE 4.5-7.5M"),
                (BandColor(3), "WALKABLE 7.5M AND UP"),
                (new Color32(255, 145, 30, 255), "ISOLATED ISLAND")
            };
        foreach (var row in rows)
        {
            Fill(px, w, lx, ly + 2, 18, 18, row.col);
            DrawText(px, w, lx + 28, ly + 3, row.label, 2, new Color32(225, 225, 225, 255));
            ly -= 22;
        }
        DrawText(px, w, lx, ly + 3, "GRID 0.4M", 2, new Color32(190, 190, 190, 255));
        ly -= 22;
        DrawText(px, w, lx, ly + 3, "SAMPLES " + sampleCount + " REACHABLE " + reachableCount,
            2, new Color32(190, 190, 190, 255));
        ly -= 22;
        DrawText(px, w, lx, ly + 3,
            "AREA " + Mathf.RoundToInt(sampleCount * cellArea) + "M2 REACHABLE " +
            Mathf.RoundToInt(reachableCount * cellArea) + "M2",
            2, new Color32(190, 190, 190, 255));

        int barLength = Mathf.RoundToInt(10f / Mathf.Max(.0001f, metresPerPixel));
        int bx = w - 40 - barLength, by = 60;
        Fill(px, w, bx, by, barLength, 6, new Color32(235, 235, 235, 255));
        Fill(px, w, bx, by - 6, 3, 18, new Color32(235, 235, 235, 255));
        Fill(px, w, bx + barLength - 3, by - 6, 3, 18, new Color32(235, 235, 235, 255));
        DrawText(px, w, bx + barLength / 2 - 12, by + 14, "10M", 2, new Color32(235, 235, 235, 255));
    }

    static void Fill(Color32[] px, int w, int x, int y, int width, int height, Color32 c)
    {
        for (int yy = y; yy < y + height; yy++)
            for (int xx = x; xx < x + width; xx++)
            {
                if (xx < 0 || yy < 0 || xx >= w || yy >= w) continue;
                int i = yy * w + xx;
                px[i] = new Color32(
                    (byte)Mathf.RoundToInt(px[i].r * (1f - c.a / 255f) + c.r * (c.a / 255f)),
                    (byte)Mathf.RoundToInt(px[i].g * (1f - c.a / 255f) + c.g * (c.a / 255f)),
                    (byte)Mathf.RoundToInt(px[i].b * (1f - c.a / 255f) + c.b * (c.a / 255f)),
                    255);
            }
    }

    static void Disc(Color32[] px, int w, int cx, int cy, int r, Color32 c)
    {
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dy * dy > r * r) continue;
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= w || y >= w) continue;
                px[y * w + x] = c;
            }
    }

    static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
    {
        {' ', new[]{"00000","00000","00000","00000","00000","00000","00000"}},
        {'-', new[]{"00000","00000","00000","11111","00000","00000","00000"}},
        {'.', new[]{"00000","00000","00000","00000","00000","00110","00110"}},
        {'0', new[]{"01110","10001","10011","10101","11001","10001","01110"}},
        {'1', new[]{"00100","01100","00100","00100","00100","00100","01110"}},
        {'2', new[]{"01110","10001","00001","00010","00100","01000","11111"}},
        {'3', new[]{"11111","00010","00100","00010","00001","10001","01110"}},
        {'4', new[]{"00010","00110","01010","10010","11111","00010","00010"}},
        {'5', new[]{"11111","10000","11110","00001","00001","10001","01110"}},
        {'6', new[]{"00110","01000","10000","11110","10001","10001","01110"}},
        {'7', new[]{"11111","00001","00010","00100","01000","01000","01000"}},
        {'8', new[]{"01110","10001","10001","01110","10001","10001","01110"}},
        {'9', new[]{"01110","10001","10001","01111","00001","00010","01100"}},
        {'A', new[]{"01110","10001","10001","11111","10001","10001","10001"}},
        {'B', new[]{"11110","10001","10001","11110","10001","10001","11110"}},
        {'C', new[]{"01111","10000","10000","10000","10000","10000","01111"}},
        {'D', new[]{"11110","10001","10001","10001","10001","10001","11110"}},
        {'E', new[]{"11111","10000","10000","11110","10000","10000","11111"}},
        {'F', new[]{"11111","10000","10000","11110","10000","10000","10000"}},
        {'G', new[]{"01111","10000","10000","10111","10001","10001","01110"}},
        {'H', new[]{"10001","10001","10001","11111","10001","10001","10001"}},
        {'I', new[]{"11111","00100","00100","00100","00100","00100","11111"}},
        {'J', new[]{"00111","00010","00010","00010","00010","10010","01100"}},
        {'K', new[]{"10001","10010","10100","11000","10100","10010","10001"}},
        {'L', new[]{"10000","10000","10000","10000","10000","10000","11111"}},
        {'M', new[]{"10001","11011","10101","10101","10001","10001","10001"}},
        {'N', new[]{"10001","11001","10101","10011","10001","10001","10001"}},
        {'O', new[]{"01110","10001","10001","10001","10001","10001","01110"}},
        {'P', new[]{"11110","10001","10001","11110","10000","10000","10000"}},
        {'Q', new[]{"01110","10001","10001","10001","10101","10010","01101"}},
        {'R', new[]{"11110","10001","10001","11110","10100","10010","10001"}},
        {'S', new[]{"01111","10000","10000","01110","00001","00001","11110"}},
        {'T', new[]{"11111","00100","00100","00100","00100","00100","00100"}},
        {'U', new[]{"10001","10001","10001","10001","10001","10001","01110"}},
        {'V', new[]{"10001","10001","10001","10001","10001","01010","00100"}},
        {'W', new[]{"10001","10001","10001","10101","10101","10101","01010"}},
        {'X', new[]{"10001","10001","01010","00100","01010","10001","10001"}},
        {'Y', new[]{"10001","10001","01010","00100","00100","00100","00100"}},
        {'Z', new[]{"11111","00001","00010","00100","01000","10000","11111"}}
    };

    static void DrawText(Color32[] px, int w, int x, int y, string text, int scale, Color32 c)
    {
        int cx = x;
        foreach (char raw in text)
        {
            char ch = char.ToUpperInvariant(raw);
            if (!Glyphs.TryGetValue(ch, out var rows)) { cx += 4 * scale; continue; }
            for (int r = 0; r < 7; r++)
                for (int col = 0; col < 5; col++)
                {
                    if (rows[r][col] != '1') continue;
                    for (int sy = 0; sy < scale; sy++)
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int pxX = cx + col * scale + sx;
                            int pxY = y + (6 - r) * scale + sy;
                            if (pxX < 0 || pxY < 0 || pxX >= w || pxY >= w) continue;
                            px[pxY * w + pxX] = c;
                        }
                }
            cx += 6 * scale;
        }
    }
}
