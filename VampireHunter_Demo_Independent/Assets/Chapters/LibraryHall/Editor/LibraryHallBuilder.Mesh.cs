using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class LibraryHallBuilder
{
    // Merged mesh accumulator: every architectural detail is baked into as few
    // renderers as possible while keeping UVs at a constant world texel density.
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                         Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            var nn = Vector3.Cross(b - a, c - a).normalized;
            n.Add(nn); n.Add(nn); n.Add(nn); n.Add(nn);
            uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            var nn = Vector3.Cross(b - a, c - a).normalized;
            n.Add(nn); n.Add(nn); n.Add(nn);
            uv.Add(ua); uv.Add(ub); uv.Add(uc);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rot, float tile)
        {
            Box(center, size, rot, tile, Vector2.zero);
        }

        public void Box(Vector3 center, Vector3 size, Quaternion rot, float tile, Vector2 uvOffset)
        {
            Vector3 h = size * 0.5f;
            Vector3 ax = rot * Vector3.right * h.x;
            Vector3 ay = rot * Vector3.up * h.y;
            Vector3 az = rot * Vector3.forward * h.z;
            Vector3 P(float sx, float sy, float sz) => center + ax * sx + ay * sy + az * sz;

            float ux = size.x / tile, uy = size.y / tile, uz = size.z / tile;

            // +X
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1),
                 uvOffset + new Vector2(0, 0), uvOffset + new Vector2(0, uy),
                 uvOffset + new Vector2(uz, uy), uvOffset + new Vector2(uz, 0));
            // -X
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1),
                 uvOffset + new Vector2(0, 0), uvOffset + new Vector2(0, uy),
                 uvOffset + new Vector2(uz, uy), uvOffset + new Vector2(uz, 0));
            // +Y
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1),
                 uvOffset + new Vector2(0, 0), uvOffset + new Vector2(0, uz),
                 uvOffset + new Vector2(ux, uz), uvOffset + new Vector2(ux, 0));
            // -Y
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1),
                 uvOffset + new Vector2(0, 0), uvOffset + new Vector2(0, uz),
                 uvOffset + new Vector2(ux, uz), uvOffset + new Vector2(ux, 0));
            // +Z
            Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1),
                 uvOffset + new Vector2(0, 0), uvOffset + new Vector2(ux, 0),
                 uvOffset + new Vector2(ux, uy), uvOffset + new Vector2(0, uy));
            // -Z
            Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1),
                 uvOffset + new Vector2(0, 0), uvOffset + new Vector2(ux, 0),
                 uvOffset + new Vector2(ux, uy), uvOffset + new Vector2(0, uy));
        }

        public void Box(Vector3 min, Vector3 max, float tile)
        {
            Box((min + max) * 0.5f, max - min, Quaternion.identity, tile);
        }

        public void Cylinder(Vector3 center, float rBottom, float rTop, float height,
                             int segments, float tile, bool flat = false, bool caps = true)
        {
            for (int s = 0; s < segments; s++)
            {
                float a0 = Mathf.PI * 2f * s / segments;
                float a1 = Mathf.PI * 2f * (s + 1) / segments;
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0));
                Vector3 d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1));
                Vector3 b0 = center + d0 * rBottom - Vector3.up * height * 0.5f;
                Vector3 b1 = center + d1 * rBottom - Vector3.up * height * 0.5f;
                Vector3 t0 = center + d0 * rTop + Vector3.up * height * 0.5f;
                Vector3 t1 = center + d1 * rTop + Vector3.up * height * 0.5f;
                float u0 = a0 * rBottom / tile, u1 = a1 * rBottom / tile;
                float uy = height / tile;
                int i = v.Count;
                v.Add(b0); v.Add(b1); v.Add(t1); v.Add(t0);
                if (flat)
                {
                    var nn = Vector3.Cross(b1 - b0, t0 - b0).normalized;
                    n.Add(nn); n.Add(nn); n.Add(nn); n.Add(nn);
                }
                else
                {
                    n.Add(d0); n.Add(d1); n.Add(d1); n.Add(d0);
                }
                uv.Add(new Vector2(u0, 0)); uv.Add(new Vector2(u1, 0));
                uv.Add(new Vector2(u1, uy)); uv.Add(new Vector2(u0, uy));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);

                if (!caps) continue;
                // top fan
                Vector3 up = center + Vector3.up * height * 0.5f;
                int cTop = v.Count;
                v.Add(up); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 0.5f));
                v.Add(t0); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 0.5f));
                v.Add(t1); n.Add(Vector3.up); uv.Add(new Vector2(0.5f, 0.5f));
                t.Add(cTop); t.Add(cTop + 2); t.Add(cTop + 1);
                Vector3 dn = center - Vector3.up * height * 0.5f;
                int cBot = v.Count;
                v.Add(dn); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f));
                v.Add(b1); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f));
                v.Add(b0); n.Add(Vector3.down); uv.Add(new Vector2(0.5f, 0.5f));
                t.Add(cBot); t.Add(cBot + 2); t.Add(cBot + 1);
            }
        }

        public void Ring(Vector3 center, float inner, float outer, float height, int segments, float tile)
        {
            for (int s = 0; s < segments; s++)
            {
                float a0 = Mathf.PI * 2f * s / segments;
                float a1 = Mathf.PI * 2f * (s + 1) / segments;
                Vector3 d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0));
                Vector3 d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1));
                Vector3[] p =
                {
                    center + d0 * inner - Vector3.up * height * .5f,
                    center + d1 * inner - Vector3.up * height * .5f,
                    center + d1 * inner + Vector3.up * height * .5f,
                    center + d0 * inner + Vector3.up * height * .5f
                };
                Vector3[] q =
                {
                    center + d0 * outer - Vector3.up * height * .5f,
                    center + d1 * outer - Vector3.up * height * .5f,
                    center + d1 * outer + Vector3.up * height * .5f,
                    center + d0 * outer + Vector3.up * height * .5f
                };
                Vector2 u0 = new Vector2(a0 * outer / tile, 0), u1 = new Vector2(a1 * outer / tile, 0);
                Vector2 u0t = new Vector2(a0 * outer / tile, height / tile), u1t = new Vector2(a1 * outer / tile, height / tile);
                Quad(p[1], p[0], p[3], p[2], u1, u0, u0t, u1t);
                Quad(q[0], q[1], q[2], q[3], u0, u1, u1t, u0t);
                Quad(q[0], q[3], p[3], p[0], new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                Quad(q[1], q[2], p[2], p[3], new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
            }
        }
    }

    static Mesh Bake(MB mb, string assetName)
    {
        var mesh = new Mesh();
        mesh.name = assetName;
        if (mb.v.Count > 60000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(mb.v);
        mesh.SetNormals(mb.n);
        mesh.SetUVs(0, mb.uv);
        mesh.SetTriangles(mb.t, 0);
        mesh.RecalculateBounds();
        meshCounter++;
        SaveAsset(mesh, Gen + string.Format("M{0:0000}_{1}.asset", meshCounter, assetName));
        return mesh;
    }

    static GameObject Emit(string name, Transform parent, MB mb, Material mat, bool collider = false, bool shadow = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = Bake(mb, name);
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = true;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
        go.isStatic = true;
        return go;
    }

    static void SaveAsset(Object obj, string path)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(obj, path);
    }

    static void Box(MB mb, Vector3 center, Vector3 size, float tile = 2f, float yaw = 0f)
    {
        mb.Box(center, size, Quaternion.Euler(0, yaw, 0), tile);
    }

    static void Block(string name, Transform parent, Vector3 center, Vector3 size, bool collider = true, float yaw = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        if (collider) { var c = go.AddComponent<BoxCollider>(); c.size = size; }
    }

    // Pointed (drop) arch centreline between two springing points.
    static List<Vector3> PointedArch(Vector3 a, Vector3 b, float rise, int steps)
    {
        var list = new List<Vector3>();
        Vector3 mid = (a + b) * 0.5f;
        Vector3 span = b - a;
        float h = span.magnitude * 0.5f;
        if (h < 0.001f) return list;
        Vector3 dir = span.normalized;
        float c = (rise * rise - h * h) / (2f * h);
        float r = h + c;
        // Two-centred drop arch: the arc carrying the west half is centred on
        // the east side of the springing line, and vice versa.
        Vector3 cLeft = mid + dir * c;
        Vector3 cRight = mid - dir * c;
        // right half: arc around cLeft starting at a
        for (int s = 0; s <= steps; s++)
        {
            float ang = Mathf.PI + Mathf.PI * 0.5f * (0f);
            float t = s / (float)steps;
            // sweep from a (angle PI from cLeft) up to apex
            float apexAng = Mathf.Atan2(rise, -c);
            float cur = Mathf.Lerp(Mathf.PI, apexAng, t);
            list.Add(cLeft + (dir * Mathf.Cos(cur) + Vector3.up * Mathf.Sin(cur)) * r);
        }
        // left half mirrored, from apex down to b
        for (int s = 1; s <= steps; s++)
        {
            float t = s / (float)steps;
            float apexAng = Mathf.Atan2(rise, c);
            float cur = Mathf.Lerp(apexAng, 0f, t);
            list.Add(cRight + (dir * Mathf.Cos(cur) + Vector3.up * Mathf.Sin(cur)) * r);
        }
        return list;
    }

    // Stone voussoir band following a pointed arch.
    static void ArchRib(MB mb, Vector3 a, Vector3 b, float rise, float radialThickness,
                        float depth, float tile, int steps = 14, float radialOffset = -1f)
    {
        if (radialOffset < 0f) radialOffset = radialThickness * 0.5f;
        var pts = PointedArch(a, b, rise, steps);
        Vector3 axis = (b - a).normalized;
        Vector3 normalAxis = Vector3.Cross(axis, Vector3.up).normalized; // depth direction
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            Vector3 seg = p1 - p0;
            if (seg.sqrMagnitude < 1e-6f) continue;
            Vector3 tangent = seg.normalized;
            Vector3 outward = Vector3.Cross(tangent, normalAxis).normalized;
            if (outward.y < 0) outward = -outward;
            float len = seg.magnitude * 0.96f;
            Vector3 c = (p0 + p1) * 0.5f + outward * radialOffset;
            var rot = Quaternion.LookRotation(normalAxis, outward);
            mb.Box(c, new Vector3(len, radialThickness, depth), rot, tile);
        }
    }

    // Solid masonry between the arch extrados and the bay boundaries.
    static void ArchSpandrel(MB mb, float x, Vector3 left, Vector3 right, float rise,
                             float zLeftEdge, float zRightEdge, float thickness, float tile)
    {
        var pts = PointedArch(left, right, rise, 26);
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            float y0 = Mathf.Min(p0.y, p1.y), y1 = Mathf.Max(p0.y, p1.y);
            float dy = y1 - y0;
            if (dy < .002f) continue;
            float zLow = Mathf.Min(p0.z, p1.z), zHigh = Mathf.Max(p0.z, p1.z);
            if (zLeftEdge < zLow - .01f)
                mb.Box(new Vector3(x, (y0 + y1) * .5f, (zLeftEdge + zLow) * .5f),
                       new Vector3(thickness, dy + .01f, zLow - zLeftEdge),
                       Quaternion.identity, tile);
            if (zRightEdge > zHigh + .01f)
                mb.Box(new Vector3(x, (y0 + y1) * .5f, (zHigh + zRightEdge) * .5f),
                       new Vector3(thickness, dy + .01f, zRightEdge - zHigh),
                       Quaternion.identity, tile);
        }
    }

    static void ArchRing(MB mb, Vector3 a, Vector3 b, float rise, float innerOffset,
                         float thickness, float depth, float tile, int steps = 16)
    {
        var pts = PointedArch(a, b, rise, steps);
        Vector3 axis = (b - a).normalized;
        Vector3 depthAxis = Vector3.Cross(axis, Vector3.up).normalized;
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Vector3 p0 = pts[i], p1 = pts[i + 1];
            Vector3 seg = p1 - p0;
            if (seg.sqrMagnitude < 1e-6f) continue;
            Vector3 tangent = seg.normalized;
            Vector3 outward = Vector3.Cross(tangent, depthAxis).normalized;
            if (outward.y < 0) outward = -outward;
            Vector3 c = (p0 + p1) * 0.5f + outward * (innerOffset + thickness * 0.5f);
            var rot = Quaternion.LookRotation(depthAxis, outward);
            mb.Box(c, new Vector3(seg.magnitude * 1.02f, thickness, depth), rot, tile);
        }
    }
}
