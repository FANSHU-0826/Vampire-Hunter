using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

static class CourtyardBridgeConnection
{
    const string RootName = "East bridge bend to library";
    const string MeshFolder = "Assets/Chapters/Courtyard/Scenes/";
    const int Spans = 56;
    const float HalfBridgeWidth = 3.1f;
    const float LandingFront = -4.65f;

    [MenuItem("Vampire Demo/Fit full courtyard bridge to library gate")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(Room01PlayEntry.OrbitCourtyard);
        var bridge = GameObject.Find("Diagonal stone bridge").transform;
        var gate = Object.FindObjectOfType<CourtyardLibraryFacade>().transform;
        var formerGateFootprint = GameObject.Find("East gate footprint");
        if (formerGateFootprint) formerGateFootprint.SetActive(false);
        var formerGate = Object.FindObjectsOfType<LODGroup>().FirstOrDefault(item =>
            item.name == "ancient-stone-gate-ruin-moss-covered" &&
            (item.transform.position - new Vector3(36f, .30f, -14f)).sqrMagnitude < 1f);
        if (formerGate) formerGate.gameObject.SetActive(false);
        foreach (string ledgeName in new[] { "East exit ledge body", "East exit ledge paving" })
        {
            var ledge = GameObject.Find(ledgeName).transform;
            var center = ledge.position;
            var size = ledge.localScale;
            center.z = -11.6f;
            size.z = 9.2f;
            ledge.position = center;
            ledge.localScale = size;
        }
        HideBridgeDressing();
        var previous = bridge.Find(RootName);
        if (previous) Object.DestroyImmediate(previous.gameObject);

        var deck = bridge.Find("Stone bridge deck");
        var coping = bridge.Find("Bridge coping");
        var sourceRail = bridge.Find("Bridge east approach parapet");
        var paving = coping.GetComponent<MeshRenderer>().sharedMaterial;
        var stone = sourceRail.GetComponent<MeshRenderer>().sharedMaterial;
        var piers = bridge.Cast<Transform>().Where(item => item.name == "Bridge stone brazier pier").ToArray();

        foreach (Transform item in bridge)
        {
            string name = item.name;
            if (item == deck || item == coping || name.StartsWith("Bridge abutment ") ||
                name.StartsWith("Bridge approach ") || name.EndsWith("approach parapet") ||
                name == "balustrade-arch-stone" || name == "Bridge parapet balustrade guard" ||
                name == "Bridge arch")
                item.gameObject.SetActive(false);
        }

        var bend = new GameObject(RootName).transform;
        bend.SetParent(bridge, false);
        int layer = deck.gameObject.layer;
        Vector3 start = bridge.TransformPoint(new Vector3(-15.55f, .06f, 0));
        Vector3 end = gate.TransformPoint(new Vector3(0, .025f, LandingFront));
        Vector3 mainHeading = bridge.right;
        Vector3 gateHeading = gate.forward;
        Vector3 p1 = start + mainHeading * 11.5f;
        Vector3 p2 = end - gateHeading * 6.65f;
        var centers = new Vector3[Spans + 1];
        var edges = new Vector3[Spans + 1];
        var lengths = new float[Spans + 1];
        for (int i = 0; i <= Spans; i++)
        {
            float t = (float)i / Spans, u = 1f - t;
            Vector3 point = u * u * u * start + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * end;
            float crown = Mathf.Sin(Mathf.PI * t);
            point.y = Mathf.Lerp(start.y, end.y, Mathf.SmoothStep(0, 1, t)) + .45f * crown;
            Vector3 heading = u * u * (p1 - start) + 2f * u * t * (p2 - p1) + t * t * (end - p2);
            heading.y = 0f;
            centers[i] = bend.InverseTransformPoint(point);
            edges[i] = bend.InverseTransformVector(Vector3.Cross(Vector3.up, heading.normalized) * HalfBridgeWidth);
            if (i > 0) lengths[i] = lengths[i - 1] + Vector3.Distance(centers[i - 1], centers[i]);
        }

        Volume(bend, "Continuous paving and deck collider", "Paving", paving, layer,
            centers, edges, lengths, -1.08f, 1.08f, -.30f, 0, Spans, true);
        Volume(bend, "Stone bridge apron", "Apron", stone, layer,
            centers, edges, lengths, -1.05f, 1.05f, -1.40f, -.29f, Spans, false,
            t => -7.8f + 6.35f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(2f * t - 1f, 2f))));
        for (int side = -1; side <= 1; side += 2)
        {
            int stop = Spans;
            Volume(bend, side < 0 ? "Left stone parapet" : "Right stone parapet", "Rail " + side, stone,
                layer, centers, edges, lengths, side - .074f, side + .074f, -.025f, .83f, stop, true);
            Volume(bend, side < 0 ? "Left parapet coping" : "Right parapet coping", "Rail Cap " + side, paving,
                layer, centers, edges, lengths, side - .10f, side + .10f, .83f, .94f, stop, false);
        }

        for (int i = 0; i < piers.Length; i++)
        {
            int at = i % 2 == 0 ? 6 : Spans - 8;
            float side = i < 2 ? 1f : -1f;
            piers[i].localPosition = centers[at] + edges[at] * (side * 1.03f) + Vector3.up * .015f;
        }

        var sign = new GameObject("Bridge bend wayfinding anchor").transform;
        sign.SetParent(bend, false);
        sign.localPosition = centers[Spans - 13] - edges[Spans - 13] * .88f + Vector3.up * .025f;
        BuildLandwardBank(bend, centers, edges, lengths, layer);
        BuildLibraryLanding(bend, gate, paving, stone, layer);
        BuildGateFoundation(bend, gate, stone, layer);

        var surface = bridge.GetComponentInParent<NavMeshSurface>();
        var saved = surface.navMeshData;
        if (!saved) throw new InvalidOperationException("The courtyard navigation asset is missing.");
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        var baked = surface.navMeshData;
        if (!baked || baked == saved) throw new InvalidOperationException("The courtyard navigation did not rebake.");
        surface.RemoveData();
        surface.navMeshData = saved;
        baked.name = saved.name;
        EditorUtility.CopySerialized(baked, saved);
        Object.DestroyImmediate(baked);
        EditorUtility.SetDirty(saved);
        surface.AddData();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the bridge connection.");
        AssetDatabase.SaveAssets();
        Debug.Log($"COURTYARD BRIDGE BEND saved {lengths[Spans]:F2} m, {start:F2} to {end:F2}");
    }

    static void HideBridgeDressing()
    {
        Vector3 crossingRock = new Vector3(31.93f, .84f, -15.20f);
        Vector3[] crossingBushes = {
            new Vector3(33.13f, .30f, -15.03f), new Vector3(33.44f, .28f, -16.78f),
            new Vector3(34.72f, .28f, -15.56f)
        };
        foreach (var renderer in Object.FindObjectsOfType<MeshRenderer>())
        {
            var dressing = renderer.transform.parent;
            if (!dressing) continue;
            if (dressing.name == "pf_boulder_01 placement" &&
                (renderer.bounds.center - crossingRock).sqrMagnitude < .22f ||
                dressing.name == "GreenBush_Var01_Prefab" &&
                crossingBushes.Any(point => (renderer.transform.position - point).sqrMagnitude < .18f))
                dressing.gameObject.SetActive(false);
        }
    }

    static void BuildLandwardBank(Transform parent, Vector3[] bridge, Vector3[] edges, float[] distance, int layer)
    {
        var terrain = GameObject.Find("Playable rock shelf and southern gorge");
        var ground = terrain.GetComponent<Collider>();
        var soil = terrain.GetComponent<MeshRenderer>().sharedMaterials[0];
        var center = new Vector3[bridge.Length];
        var halfWidth = new Vector3[bridge.Length];
        for (int i = 0; i < bridge.Length; i++)
        {
            Vector3 near = parent.TransformPoint(bridge[i] - edges[i] * .995f);
            near.y -= .16f;
            Vector3 far = near + Vector3.forward * .6f;
            for (int step = 0; step < 27; step++)
            {
                Vector3 candidate = near + Vector3.forward * (.40f + step * .36f);
                if (!ground.Raycast(new Ray(candidate + Vector3.up * 3f, Vector3.down), out var hit, 12f) ||
                    hit.point.y < -.48f || hit.normal.y < .70f) continue;
                Vector3 overlap = candidate + Vector3.forward * .52f;
                if (ground.Raycast(new Ray(overlap + Vector3.up * 3f, Vector3.down), out var match, 10f))
                    far = match.point - Vector3.up * .024f;
                else
                    far = hit.point - Vector3.up * .024f;
                break;
            }
            center[i] = parent.InverseTransformPoint((near + far) * .5f);
            halfWidth[i] = parent.InverseTransformVector((near - far) * .5f);
        }
        Volume(parent, "Landward hillside connected to curved bridge", "Landward Bank", soil, layer,
            center, halfWidth, distance, -1f, 1f, -3.7f, 0f, bridge.Length - 1, true);
    }

    static void BuildLibraryLanding(Transform parent, Transform gate, Material paving, Material stone, int layer)
    {
        // Keep the full bridge mouth open into the terrace and keep the door on its own threshold.
        StraightVolume(parent, gate, "Wide library forecourt paving", "Landing", paving, layer,
            LandingFront - .025f, -.02f, -4.65f, 6.20f, -.29f, .025f, true);
        StraightVolume(parent, gate, "Stone plinth under widened landing", "Landing Base", stone, layer,
            LandingFront - .02f, .18f, -4.50f, 6.12f, -6.9f, -.275f, false);
        StraightVolume(parent, gate, "Entrance crossing inside the door", "Door Crossing", paving, layer,
            -.035f, 2.25f, -1.39f, 1.39f, -.25f, .025f, true);
        StraightVolume(parent, gate, "Landing right parapet", "Landing Rail Right", stone, layer,
            LandingFront, -.15f, 5.90f, 6.22f, .01f, .93f, true);
        StraightVolume(parent, gate, "Landing left parapet", "Landing Rail Left", stone, layer,
            LandingFront, -.15f, -4.65f, -4.34f, .01f, .93f, true);
        StraightVolume(parent, gate, "Landing right return", "Landing Return Right", stone, layer,
            LandingFront - .02f, LandingFront + .32f, 3.08f, 6.22f, .01f, .93f, true);
        StraightVolume(parent, gate, "Landing left return", "Landing Return Left", stone, layer,
            LandingFront - .02f, LandingFront + .32f, -4.65f, -3.08f, .01f, .93f, true);
    }

    static void StraightVolume(Transform parent, Transform gate, string name, string filename, Material material,
        int layer, float start, float end, float left, float right, float bottom, float top, bool collision)
    {
        Vector3[] points = { new Vector3(0f, 0f, start), new Vector3(0f, 0f, end) };
        for (int i = 0; i < points.Length; i++) points[i] = parent.InverseTransformPoint(gate.TransformPoint(points[i]));
        var edge = parent.InverseTransformVector(gate.right);
        Volume(parent, name, filename, material, layer, points, new[] { edge, edge }, new[] { 0f, end - start },
            left, right, bottom, top, 1, collision);
    }

    static void BuildGateFoundation(Transform parent, Transform gate, Material stone, int layer)
    {
        var wallCenters = new[] { new Vector3(0, -.035f, -.18f), new Vector3(0, -.035f, 2.25f) }
            .Select(point => parent.InverseTransformPoint(gate.TransformPoint(point))).ToArray();
        Vector3 edge = parent.InverseTransformVector(gate.right * 7.02f);
        Volume(parent, "Continuous facade foundation under bridge landing", "Gate Foundation",
            stone, layer, wallCenters, new[] { edge, edge }, new[] { 0f, 2.43f },
            -7.55f, 0f, -1f, 1f, 1, false);
        Vector3 pierEdge = parent.InverseTransformVector(gate.right * .69f);
        var gatePier = gate.Find("Right central wall").GetComponentInChildren<MeshRenderer>();
        Material pierStone = gatePier.sharedMaterial;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3[] joint = { new Vector3(side * 6.34f, 0, -.03f), new Vector3(side * 6.34f, 0, 1.85f) };
            for (int i = 0; i < joint.Length; i++) joint[i] = parent.InverseTransformPoint(gate.TransformPoint(joint[i]));
            Volume(parent, "Stone infill at tower joint " + side, "Tower Joint " + side, pierStone, layer,
                joint, new[] { pierEdge, pierEdge }, new[] { 0f, 1.88f }, -.28f, 6.18f, -1f, 1f, 1, false);

            Vector3[] lining = { new Vector3(side * 1.63f, 0, .42f), new Vector3(side * 1.63f, 0, 3.70f) };
            for (int i = 0; i < lining.Length; i++) lining[i] = parent.InverseTransformPoint(gate.TransformPoint(lining[i]));
            Vector3 liningEdge = parent.InverseTransformVector(gate.right * .21f);
            Volume(parent, "Masonry lining inside entrance " + side, "Entrance Lining " + side, stone, layer,
                lining, new[] { liningEdge, liningEdge }, new[] { 0f, 3.28f }, -.08f, 4.9f, -1f, 1f, 1, false);
        }
    }

    static void Volume(Transform parent, string name, string filename, Material material, int layer,
        Vector3[] centers, Vector3[] edges, float[] distances, float a, float b, float bottom, float top,
        int count, bool collision, Func<float, float> bottomProfile = null)
    {
        var vertices = new Vector3[(count + 1) * 12];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[count * 24 + 12];
        int face = 0;
        void Quad(int start, int end, int corner)
        {
            triangles[face++] = start + corner;
            triangles[face++] = end + corner;
            triangles[face++] = end + corner + 1;
            triangles[face++] = start + corner;
            triangles[face++] = end + corner + 1;
            triangles[face++] = start + corner + 1;
        }
        for (int i = 0; i <= count; i++)
        {
            Vector3 left = centers[i] + edges[i] * a;
            Vector3 right = centers[i] + edges[i] * b;
            float baseHeight = bottomProfile == null ? bottom : bottomProfile((float)i / count);
            Vector3[] section =
            {
                left + Vector3.up * top, right + Vector3.up * top,
                right + Vector3.up * top, right + Vector3.up * baseHeight,
                right + Vector3.up * baseHeight, left + Vector3.up * baseHeight,
                left + Vector3.up * baseHeight, left + Vector3.up * top,
                right + Vector3.up * top, left + Vector3.up * top,
                left + Vector3.up * baseHeight, right + Vector3.up * baseHeight
            };
            int index = i * 12;
            for (int corner = 0; corner < section.Length; corner++)
            {
                vertices[index + corner] = section[corner];
                float offset = corner < 2 || corner == 4 || corner == 5 ? (right - left).magnitude : top - baseHeight;
                uv[index + corner] = new Vector2(distances[i] / 4f, (corner % 2 == 0 ? 0 : offset) / 4f);
            }
            if (i > 0)
                for (int n = 0; n < 8; n += 2)
                    Quad(index - 12, index, n);
        }
        int last = count * 12;
        foreach (int index in new[] { 8, 10, 9, 8, 11, 10, last + 8, last + 9, last + 10, last + 8, last + 10, last + 11 })
            triangles[face++] = index;
        string path = MeshFolder + "Courtyard East Bridge " + filename + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = !asset;
        if (isNew) asset = new Mesh { name = name };
        else asset.Clear();
        asset.vertices = vertices;
        asset.uv = uv;
        asset.triangles = triangles;
        asset.RecalculateNormals();
        asset.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);

        var part = new GameObject(name) { layer = layer };
        part.transform.SetParent(parent, false);
        part.AddComponent<MeshFilter>().sharedMesh = asset;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        if (filename == "Paving") renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (collision) part.AddComponent<MeshCollider>().sharedMesh = asset;
    }
}
