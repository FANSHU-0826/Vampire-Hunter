using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class LibraryHallBuilder
{
    static float Rand(float a, float b) { return a + (b - a) * (float)rng.NextDouble(); }

    // A freestanding double-faced bookcase; geometry is built around the local
    // origin so the same routine also dresses the rotating puzzles.
    static void BookcaseLocal(MB frame, MB books, float width, float depth, float height,
                              int rows, bool backPanel = true)
    {
        float w = width, d = depth, h = height;
        frame.Box(new Vector3(-w * .5f + .1f, h * .5f, 0), new Vector3(.2f, h, d), Quaternion.identity, 1.7f);
        frame.Box(new Vector3(w * .5f - .1f, h * .5f, 0), new Vector3(.2f, h, d), Quaternion.identity, 1.7f);
        frame.Box(new Vector3(0, .18f, 0), new Vector3(w, .36f, d + .14f), Quaternion.identity, 1.7f);
        frame.Box(new Vector3(0, h - .12f, 0), new Vector3(w + .12f, .24f, d + .08f), Quaternion.identity, 1.7f);
        frame.Box(new Vector3(0, h + .02f, 0), new Vector3(w + .24f, .12f, d + .2f), Quaternion.identity, 1.7f);
        if (backPanel)
            frame.Box(new Vector3(0, h * .5f, 0), new Vector3(w - .2f, h - .5f, .14f), Quaternion.identity, 1.7f);

        float baseY = .38f, topY = h - .34f;
        float rowH = (topY - baseY) / rows;
        for (int r = 0; r < rows; r++)
        {
            float y = baseY + r * rowH;
            if (r > 0)
                frame.Box(new Vector3(0, y, 0), new Vector3(w - .22f, .08f, d - .06f), Quaternion.identity, 1.7f);
            var off = new Vector2(Rand(0f, 4f), 0f);
            float bookH = rowH - .19f;
            books.Box(new Vector3(0, y + bookH * .5f + .05f, 0),
                      new Vector3(w - .34f, bookH, d - .3f),
                      Quaternion.identity, 2.35f, off);
            // a few volumes pushed forward for silhouette break-up
            if (r % 2 == 0 && w > 2f)
            {
                float bx = Rand(-w * .32f, w * .32f);
                books.Box(new Vector3(bx, y + bookH * .45f + .05f, d * .32f),
                          new Vector3(Rand(.14f, .26f), bookH * Rand(.72f, .95f), .16f),
                          Quaternion.Euler(0, Rand(-6f, 6f), 0), 1.1f,
                          new Vector2(Rand(0f, 4f), 0f));
            }
        }
        // brass corner straps
        frame.Box(new Vector3(0, h - .02f, d * .5f - .04f), new Vector3(w + .18f, .06f, .1f), Quaternion.identity, 1f);
    }

    static GameObject PlaceBookcase(Transform parent, string name, Vector3 pos, float yaw,
                                    float width, float depth, float height, int rows = 7)
    {
        var pivot = Group(name, parent);
        pivot.position = pos;
        pivot.rotation = Quaternion.Euler(0, yaw, 0);
        var frame = new MB();
        var books = new MB();
        BookcaseLocal(frame, books, width, depth, height, rows);
        Emit("Frame", pivot, frame, matWood, false);
        Emit("Volumes", pivot, books, matBooks, false);
        var col = new GameObject("Collision");
        col.transform.SetParent(pivot, false);
        col.transform.localPosition = new Vector3(0, height * .5f, 0);
        col.AddComponent<BoxCollider>().size = new Vector3(width, height, depth);
        return pivot.gameObject;
    }

    static void RankAlongX(Transform parent, string name, float z, float xFrom, float xTo,
                           float gapCentre, float gapHalf, float height, float depth = 1.15f)
    {
        var holder = Group(name, parent);
        var spans = new List<Vector2>();
        if (gapHalf <= 0f) spans.Add(new Vector2(xFrom, xTo));
        else
        {
            spans.Add(new Vector2(xFrom, gapCentre - gapHalf));
            spans.Add(new Vector2(gapCentre + gapHalf, xTo));
        }
        int i = 0;
        foreach (var span in spans)
        {
            float x = span.x;
            while (x < span.y - .25f)
            {
                float w = Mathf.Min(2.6f, span.y - x);
                if (w < .5f) break;
                PlaceBookcase(holder, name + "_" + i, new Vector3(x + w * .5f, 0, z), 0f, w - .04f, depth, height);
                i++;
                x += w;
            }
        }
    }

    static void RankAlongZ(Transform parent, string name, float x, float zFrom, float zTo,
                           float gapCentre, float gapHalf, float height, float depth = 1.15f)
    {
        var holder = Group(name, parent);
        var spans = new List<Vector2>();
        if (gapHalf <= 0f) spans.Add(new Vector2(zFrom, zTo));
        else
        {
            spans.Add(new Vector2(zFrom, gapCentre - gapHalf));
            spans.Add(new Vector2(gapCentre + gapHalf, zTo));
        }
        int i = 0;
        foreach (var span in spans)
        {
            float z = span.x;
            while (z < span.y - .25f)
            {
                float w = Mathf.Min(2.6f, span.y - z);
                if (w < .5f) break;
                PlaceBookcase(holder, name + "_" + i, new Vector3(x, 0, z + w * .5f), 90f, w - .04f, depth, height);
                i++;
                z += w;
            }
        }
    }

    // ------------------------------------------------------- rotating shelves

    static void RingDisc(MB mb, Vector3 centre, float inner, float outer, float thickness,
                         Vector3 axis, int segments, float tile)
    {
        axis.Normalize();
        Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized;
        Vector3 v = Vector3.Cross(axis, u).normalized;
        Vector3 off = axis * (thickness * .5f);
        for (int s = 0; s < segments; s++)
        {
            float a0 = Mathf.PI * 2f * s / segments, a1 = Mathf.PI * 2f * (s + 1) / segments;
            Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0);
            Vector3 d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
            Vector3[] pi = { centre + d0 * inner + off, centre + d1 * inner + off,
                             centre + d1 * inner - off, centre + d0 * inner - off };
            Vector3[] po = { centre + d0 * outer + off, centre + d1 * outer + off,
                             centre + d1 * outer - off, centre + d0 * outer - off };
            mb.Quad(pi[0], pi[1], pi[2], pi[3], new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            mb.Quad(po[0], po[1], po[2], po[3], new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            mb.Quad(po[0], pi[0], pi[3], po[3], new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            mb.Quad(pi[1], po[1], po[2], pi[2], new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
        }
    }

    static void Gear(MB mb, Vector3 centre, float radius, Vector3 axis, int teeth, float tile)
    {
        RingDisc(mb, centre, radius * .62f, radius, .16f, axis, 22, tile);
        RingDisc(mb, centre, radius * .13f, radius * .34f, .22f, axis, 12, tile);
        Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized;
        Vector3 v = Vector3.Cross(axis, u).normalized;
        for (int i = 0; i < teeth; i++)
        {
            float a = Mathf.PI * 2f * i / teeth;
            Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
            Vector3 tangent = -u * Mathf.Sin(a) + v * Mathf.Cos(a);
            var rot = Quaternion.LookRotation(axis, d);
            mb.Box(centre + d * (radius + .06f), new Vector3(.19f, .16f, .2f), rot, tile);
        }
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.PI * 2f * i / 4 + .4f;
            Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
            mb.Box(centre + d * radius * .5f, new Vector3(.09f, radius * .9f, .12f),
                   Quaternion.LookRotation(axis, d), tile);
        }
    }

    static GameObject RotatingShelf(string id, Vector3 pos, float closedYaw, float coreHeight)
    {
        var pivot = Group("Shelf_" + id + "_Pivot", puzzleRoot);
        pivot.position = pos;
        pivot.rotation = Quaternion.Euler(0, closedYaw, 0);

        var frame = new MB();
        var books = new MB();
        var brass = new MB();
        BookcaseLocal(frame, books, 6.2f, 0.95f, 4.4f, 7, false);
        // central tower: eight book faces around an octagonal core
        float r = 1.32f;
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.PI * 2f * i / 8f + Mathf.PI / 8f;
            Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            var rot = Quaternion.LookRotation(d, Vector3.up);
            // face frame
            frame.Box(d * (r + .02f) + Vector3.up * (coreHeight * .5f),
                      new Vector3(1.02f, coreHeight, .12f), rot, 1.6f);
            for (int row = 0; row < 5; row++)
            {
                float y = .65f + row * (coreHeight - 1.1f) / 5f;
                var off = new Vector2(Rand(0f, 4f), 0f);
                books.Box(d * (r + .10f) + Vector3.up * (y + .3f),
                          new Vector3(.86f, .48f, .1f), rot, 2.1f, off);
            }
            // brass corner columns
            Vector3 edge = new Vector3(Mathf.Sin(a - Mathf.PI / 8f), 0, Mathf.Cos(a - Mathf.PI / 8f)) * (r + .1f);
            brass.Cylinder(edge + Vector3.up * (coreHeight * .5f), .075f, .065f, coreHeight, 8, 1f, true, false);
        }
        // base drum + cornice + finial
        frame.Cylinder(Vector3.up * .34f, r + .55f, r + .42f, .68f, 8, 1.5f, true, true);
        frame.Cylinder(Vector3.up * (coreHeight + .10f), r + .52f, r + .34f, .28f, 8, 1.5f, true, true);
        frame.Cylinder(Vector3.up * (coreHeight + .26f), r + .34f, r + .30f, .10f, 8, 1.5f, true, true);
        brass.Cylinder(Vector3.up * (coreHeight + .40f), .24f, .15f, .18f, 8, 1f, true, true);
        frame.Cylinder(Vector3.up * (coreHeight + .56f), .13f, .025f, .3f, 8, 1f, true, true);
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.PI * 2f * i / 8f;
            brass.Cylinder(new Vector3(Mathf.Sin(a) * (r + .22f), coreHeight + .22f, Mathf.Cos(a) * (r + .22f)),
                           .06f, .02f, .26f, 6, 1f, true, true);
        }
        // end gears + pivot collar
        Gear(brass, new Vector3(-3.12f, 1.62f, .58f), .86f, Vector3.forward, 20, 1f);
        Gear(brass, new Vector3(3.12f, 1.62f, .58f), .86f, Vector3.forward, 20, 1f);
        brass.Cylinder(Vector3.up * 1.55f, .12f, .12f, 3.0f, 8, 1f, true, true);
        frame.Box(new Vector3(0, 4.52f, 0), new Vector3(6.5f, .24f, 1.25f), Quaternion.identity, 1.6f);

        Emit("Rotating_Frame", pivot, frame, matWood, false);
        Emit("Rotating_Volumes", pivot, books, matBooks, false);
        Emit("Rotating_Brass", pivot, brass, matBrass, false);
        Block("Shelf " + id + " collision", pivot, pos, new Vector3(6.2f, 4.6f, .95f), true, 0f);
        var shelf = pivot.gameObject.AddComponent<LibraryShelfPivot>();
        shelf.shelfId = id;
        shelf.closedYaw = closedYaw;
        shelf.openYaw = closedYaw + 90f;
        return pivot.gameObject;
    }

    static void FloorScratch(Vector3 pos, float radius, Transform parent)
    {
        var mb = new MB();
        RingDisc(mb, Vector3.up * .012f, radius - .06f, radius, .01f, Vector3.up, 48, 1f);
        RingDisc(mb, Vector3.up * .012f, radius - .5f, radius - .44f, .01f, Vector3.up, 40, 1f);
        var go = Emit("Pivot_Scratch_" + pos.x.ToString("0") + "_" + pos.z.ToString("0"), parent, mb, matBrass, false, false);
        go.transform.position = pos;
    }

    // ------------------------------------------------------------- furniture

    static void Carpet(Transform parent, string name, Vector3 centre, float width, float length,
                       float yaw = 0f, float y = .02f)
    {
        var mb = new MB();
        Quaternion rot = Quaternion.Euler(0, yaw, 0);
        Vector3 a = centre + rot * new Vector3(-width * .5f, y, -length * .5f);
        Vector3 b = centre + rot * new Vector3(width * .5f, y, -length * .5f);
        Vector3 c = centre + rot * new Vector3(width * .5f, y, length * .5f);
        Vector3 d = centre + rot * new Vector3(-width * .5f, y, length * .5f);
        float vRepeat = Mathf.Max(1f, Mathf.Round(length / 5.5f));
        mb.Quad(a, d, c, b, new Vector2(0, 0), new Vector2(0, vRepeat),
                new Vector2(1, vRepeat), new Vector2(1, 0));
        var go = Emit(name, parent, mb, matRug, false, false);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static void Table(Transform parent, string name, Vector3 pos, float width, float depth,
                      float height, float yaw, Material top)
    {
        var mb = new MB();
        var rot = Quaternion.Euler(0, yaw, 0);
        mb.Box(pos + Vector3.up * height, new Vector3(width, .14f, depth), rot, 1.4f);
        mb.Box(pos + Vector3.up * (height - .1f), new Vector3(width - .2f, .1f, depth - .2f), rot, 1.4f);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
            {
                Vector3 p = pos + rot * new Vector3(sx * (width * .5f - .28f), height * .5f, sz * (depth * .5f - .28f));
                mb.Box(p, new Vector3(.2f, height, .2f), rot, 1.2f);
            }
        Emit(name, parent, mb, top, false);
        Block(name + " collision", parent, pos + Vector3.up * height * .5f,
              new Vector3(width, height, depth), true, yaw);
    }

    static void Chair(Transform parent, Vector3 pos, float yaw)
    {
        var mb = new MB();
        var rot = Quaternion.Euler(0, yaw, 0);
        mb.Box(pos + Vector3.up * .46f, new Vector3(.52f, .08f, .5f), rot, 1.2f);
        mb.Box(pos + rot * new Vector3(0, .78f, .22f), new Vector3(.52f, .72f, .08f), rot, 1.2f);
        foreach (var sx in new[] { -1f, 1f })
            foreach (var sz in new[] { -1f, 1f })
                mb.Box(pos + rot * new Vector3(sx * .2f, .22f, sz * .2f), new Vector3(.07f, .45f, .07f), rot, 1.1f);
        Emit("Chair", parent, mb, matWoodWarm, false);
    }

    static void Ladder(Transform parent, Vector3 pos, float yaw, float height)
    {
        var mb = new MB();
        var rot = Quaternion.Euler(0, yaw, 0);
        for (int i = 0; i < 11; i++)
            mb.Box(pos + rot * new Vector3(0, .35f + i * (height - .4f) / 10f, 0),
                   new Vector3(.9f, .06f, .08f), rot, 1.2f);
        foreach (var s in new[] { -1f, 1f })
            mb.Box(pos + rot * new Vector3(s * .44f, height * .5f, 0), new Vector3(.07f, height, .09f), rot, 1.2f);
        Emit("Reading ladder", parent, mb, matWoodWarm, false);
    }

    static void Candle(Transform parent, MB wax, MB flames, Vector3 pos, float height, float radius)
    {
        wax.Cylinder(pos + Vector3.up * height * .5f, radius, radius * .92f, height, 8, .5f, true, true);
        flames.Cylinder(pos + Vector3.up * (height + .07f), radius * .55f, .01f, .14f, 6, .5f, true, false);
    }

    static MB looseWax, looseFlame;

    static void Candle(Vector3 pos, float height, float radius)
    {
        if (looseWax == null) { looseWax = new MB(); looseFlame = new MB(); }
        Candle(null, looseWax, looseFlame, pos, height, radius);
    }

    static void FlushCandles(Transform parent, string name)
    {
        if (looseWax == null) return;
        Emit(name + " wax", parent, looseWax, matWax, false);
        Emit(name + " flames", parent, looseFlame, matFlame, false, false);
        looseWax = null;
        looseFlame = null;
    }

    static void Candelabra(Transform parent, Vector3 pos, float height, bool light)
    {
        var iron = new MB();
        var wax = new MB();
        var flames = new MB();
        iron.Cylinder(pos + Vector3.up * height * .5f, .06f, .05f, height, 8, .6f, true, true);
        iron.Cylinder(pos + Vector3.up * height, .3f, .26f, .1f, 8, .6f, true, true);
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.PI * 2f * i / 5f;
            Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            Vector3 arm = pos + Vector3.up * (height - .1f) + d * .42f;
            iron.Box((pos + Vector3.up * (height - .1f) + arm) * .5f, new Vector3(.3f, .04f, .04f),
                     Quaternion.LookRotation(d), .6f);
            iron.Cylinder(arm + Vector3.up * .07f, .035f, .03f, .14f, 6, .6f, true, true);
            Candle(parent, wax, flames, arm + Vector3.up * .14f, .3f, .055f);
        }
        Candle(parent, wax, flames, pos + Vector3.up * height, .42f, .07f);
        Emit("Candelabra iron", parent, iron, matIron, false);
        Emit("Candelabra wax", parent, wax, matWax, false);
        Emit("Candelabra flames", parent, flames, matFlame, false, false);
        if (light)
        {
            var l = Group("Warm candle light", lightsRoot).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, .63f, .3f);
            l.range = 7.5f;
            l.intensity = 3.0f;
            l.shadows = LightShadows.None;
            l.transform.position = pos + Vector3.up * (height + .5f);
        }
    }

    static void Sconce(Transform parent, Vector3 pos, float yaw, bool light)
    {
        var iron = new MB();
        var wax = new MB();
        var flames = new MB();
        var rot = Quaternion.Euler(0, yaw, 0);
        iron.Box(pos, new Vector3(.18f, .5f, .12f), rot, .5f);
        iron.Box(pos + rot * new Vector3(0, .22f, .22f), new Vector3(.14f, .06f, .5f), rot, .5f);
        for (int i = 0; i < 3; i++)
            Candle(parent, wax, flames,
                   pos + rot * new Vector3(-.3f + i * .3f, .24f, .40f), Rand(.24f, .4f), .05f);
        Emit("Wall sconce iron", parent, iron, matIron, false);
        Emit("Wall sconce wax", parent, wax, matWax, false);
        Emit("Wall sconce flames", parent, flames, matFlame, false, false);
        if (light)
        {
            var l = Group("Sconce light", lightsRoot).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, .66f, .34f);
            l.range = 7f;
            l.intensity = 3.4f;
            l.shadows = LightShadows.None;
            l.transform.position = pos + rot * new Vector3(0, .6f, .5f);
        }
    }

    static void Chandelier(Transform parent, Vector3 pos, float height, float radius)
    {
        var iron = new MB();
        var brass = new MB();
        var wax = new MB();
        var flames = new MB();
        RingDisc(brass, pos + Vector3.up * height, radius - .14f, radius, .16f, Vector3.up, 26, .6f);
        RingDisc(brass, pos + Vector3.up * (height + .22f), radius * .3f, radius * .38f, .12f, Vector3.up, 18, .6f);
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.PI * 2f * i / 8f;
            Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            brass.Box(pos + Vector3.up * (height + .14f) + d * radius * .66f,
                      new Vector3(.07f, .07f, radius * .62f), Quaternion.LookRotation(d), .5f);
            Candle(parent, wax, flames, pos + Vector3.up * height + d * radius, .3f, .06f);
            // suspension chain
            for (int c = 0; c < 7; c++)
                iron.Cylinder(pos + Vector3.up * (height + .35f + c * .48f) + d * (radius * (.85f - c * .09f)),
                              .018f, .018f, .5f, 5, .4f, true, false);
        }
        Emit("Chandelier ring", parent, brass, matBrass, false);
        Emit("Chandelier chains", parent, iron, matIron, false);
        Emit("Chandelier candles", parent, wax, matWax, false);
        Emit("Chandelier flames", parent, flames, matFlame, false, false);
        var l = Group("Chandelier light", lightsRoot).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, .70f, .42f);
        l.range = 13f;
        l.intensity = 5f;
        l.shadows = LightShadows.None;
        l.transform.position = pos + Vector3.up * (height - .3f);
    }

    static void Globe(Transform parent, Vector3 pos)
    {
        var iron = new MB();
        var brass = new MB();
        iron.Cylinder(pos + Vector3.up * .35f, .34f, .28f, .7f, 8, .8f, true, true);
        iron.Cylinder(pos + Vector3.up * .75f, .06f, .05f, .4f, 6, .5f, true, true);
        RingDisc(brass, pos + Vector3.up * 1.35f, .54f, .6f, .05f, Vector3.right, 22, .5f);
        var globe = new MB();
        globe.Cylinder(pos + Vector3.up * 1.35f, .5f, .5f, .92f, 16, 2f, false, true);
        Emit("Globe stand", parent, iron, matIron, false);
        Emit("Globe meridian", parent, brass, matBrass, false);
        Emit("Globe sphere", parent, globe, matWoodWarm, false);
        Block("Globe collision", parent, pos + Vector3.up * .5f, new Vector3(.8f, 1f, .8f));
    }

    static void BookPile(Transform parent, Vector3 pos, int count)
    {
        var mb = new MB();
        float y = 0;
        for (int i = 0; i < count; i++)
        {
            float t = Rand(.07f, .12f);
            mb.Box(pos + Vector3.up * (y + t * .5f),
                   new Vector3(Rand(.3f, .48f), t, Rand(.22f, .34f)),
                   Quaternion.Euler(0, Rand(0, 40), 0), .8f, new Vector2(Rand(0f, 4f), 0f));
            y += t;
        }
        Emit("Stacked volumes", parent, mb, matBooks, false);
    }

    static void ShelfCandles(Transform parent, Vector3 pos, float height, bool light)
    {
        var wax = new MB();
        var flames = new MB();
        for (int i = 0; i < 3; i++)
            Candle(parent, wax, flames,
                   pos + new Vector3(-.34f + i * .34f, height, Rand(-.18f, .18f)),
                   Rand(.22f, .38f), .05f);
        Emit("Shelf candles", parent, wax, matWax, false);
        Emit("Shelf candle flames", parent, flames, matFlame, false, false);
        if (!light) return;
        var l = Group("Shelf candle light", lightsRoot).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, .66f, .34f);
        l.range = 8.5f;
        l.intensity = 3.0f;
        l.shadows = LightShadows.None;
        l.transform.position = pos + Vector3.up * (height + .55f);
    }

    static void Brazier(Transform parent, Vector3 pos)
    {
        var iron = new MB();
        var coals = new MB();
        var flames = new MB();
        for (int i = 0; i < 3; i++)
        {
            float a = Mathf.PI * 2f * i / 3f;
            Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .34f;
            iron.Box(pos + d * .5f + Vector3.up * .5f, new Vector3(.1f, 1.05f, .1f),
                     Quaternion.LookRotation(d), .6f);
        }
        iron.Cylinder(pos + Vector3.up * 1.0f, .28f, .52f, .42f, 12, .8f, false, true);
        iron.Cylinder(pos + Vector3.up * 1.24f, .56f, .58f, .08f, 12, .8f, false, true);
        coals.Cylinder(pos + Vector3.up * 1.16f, .46f, .46f, .1f, 10, .8f, false, true);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.7f;
            flames.Cylinder(pos + new Vector3(Mathf.Sin(a) * .18f, 1.35f, Mathf.Cos(a) * .18f),
                            .17f, .02f, Rand(.4f, .72f), 6, .6f, true, false);
        }
        Emit("Brazier stand", parent, iron, matIron, false);
        Emit("Brazier coals", parent, coals, matEmber, false, false);
        Emit("Brazier fire", parent, flames, matFlame, false, false);
        Block("Brazier collision", parent, pos + Vector3.up * .6f, new Vector3(.9f, 1.2f, .9f));
        var l = Group("Brazier light", lightsRoot).gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, .52f, .2f);
        l.range = 11f;
        l.intensity = 11f;
        l.shadows = LightShadows.None;
        l.transform.position = pos + Vector3.up * 1.7f;
    }

    static void Banner(Transform parent, Vector3 top, float yaw, float width, float length, Material mat)
    {
        var mb = new MB();
        var rot = Quaternion.Euler(0, yaw, 0);
        int cols = 6, rows = 8;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                float u0 = c / (float)cols, u1 = (c + 1) / (float)cols;
                float v0 = r / (float)rows, v1 = (r + 1) / (float)rows;
                System.Func<float, float, Vector3> P = (u, v) =>
                {
                    Vector3 local = new Vector3((u - .5f) * width, -v * length, 0);
                    local.z = Mathf.Sin(u * 3.2f + v * 2.2f) * .09f * (0.3f + v);
                    return top + rot * local;
                };
                mb.Quad(P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1),
                        new Vector2(u0, 1 - v0), new Vector2(u1, 1 - v0),
                        new Vector2(u1, 1 - v1), new Vector2(u0, 1 - v1));
                mb.Quad(P(u1, v0), P(u0, v0), P(u0, v1), P(u1, v1),
                        new Vector2(u1, 1 - v0), new Vector2(u0, 1 - v0),
                        new Vector2(u0, 1 - v1), new Vector2(u1, 1 - v1));
            }
        var iron = new MB();
        iron.Cylinder(top + rot * new Vector3(0, .05f, 0), .04f, .04f, width + .3f, 6, .6f, true, true);
        var pivot = Group("Banner", parent);
        var b = Emit("Banner cloth", pivot, mb, mat, false, false);
        b.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var rod = Emit("Banner rod", pivot, iron, matIron, false, false);
        rod.transform.rotation = rot * Quaternion.Euler(0, 0, 90);
    }

    static void Armillary(Transform parent, Vector3 pos)
    {
        var stone = new MB();
        var gold = new MB();
        stone.Box(pos + Vector3.up * .35f, new Vector3(1.1f, .7f, 1.1f), Quaternion.identity, 1.2f);
        stone.Box(pos + Vector3.up * .78f, new Vector3(.8f, .2f, .8f), Quaternion.identity, 1.2f);
        gold.Cylinder(pos + Vector3.up * .88f, .09f, .07f, .35f, 8, .6f, true, true);
        Vector3 c = pos + Vector3.up * 2.0f;
        RingDisc(gold, c, .95f, 1.02f, .06f, Vector3.up, 28, .6f);
        RingDisc(gold, c, .82f, .88f, .06f, Vector3.right, 28, .6f);
        RingDisc(gold, c, .70f, .76f, .06f, Vector3.forward, 28, .6f);
        RingDisc(gold, c, .54f, .59f, .06f, new Vector3(1, .6f, .3f).normalized, 24, .6f);
        gold.Cylinder(c, .07f, .07f, 2.05f, 8, .6f, true, true);
        Emit("Armillary pedestal", parent, stone, matPale, false);
        Emit("Armillary rings", parent, gold, matBrass, false);
        Block("Armillary collision", parent, pos + Vector3.up * .5f, new Vector3(1.2f, 1f, 1.2f));
    }

    static void ChairAt(Transform parent, Vector3 table, float yaw, float offset)
    {
        Vector3 p = table + Quaternion.Euler(0, yaw, 0) * new Vector3(offset, 0, 1.9f);
        Chair(parent, p, yaw + 180f);
    }
}
