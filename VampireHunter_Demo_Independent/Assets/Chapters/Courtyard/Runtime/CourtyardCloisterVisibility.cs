using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Runs after DemoCamera has positioned the fixed follow camera.
[DefaultExecutionOrder(100)]
public sealed class CourtyardCloisterVisibility : MonoBehaviour
{
    public DemoCamera follow;
    public Renderer[] foreground;

    const float OccludedOpacity = .16f;
    const float ClearDelay = .18f;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    readonly Dictionary<Renderer, MeshOpening> openings = new();
    readonly Dictionary<Transform, FadeGroup> groups = new();
    readonly Dictionary<Material, Material> fades = new();
    MaterialPropertyBlock block;
    Transform canopy;

    void OnEnable()
    {
        block = new MaterialPropertyBlock();
        canopy = transform.Find("Continuous curved slate canopy");
        foreach (Renderer piece in foreground)
        {
            if (!piece) continue;
            Transform key = AssemblyOf(piece.transform);
            if (!groups.TryGetValue(key, out var group))
                groups.Add(key, group = new FadeGroup(key.name == "Continuous curved slate canopy"));
            group.parts.Add(new FadePart(piece, Transparent));
            if (piece.name != "Pointed stone voussoirs" && piece.name != "Raised archivolt" && piece.name != "Curved spandrel masonry") continue;
            var filter = piece.GetComponent<MeshFilter>();
            if (filter && filter.sharedMesh && filter.sharedMesh.isReadable)
                openings[piece] = new MeshOpening(filter.sharedMesh);
        }
    }

    Transform AssemblyOf(Transform piece)
    {
        if (canopy && (piece.name == "Continuous carved cornice" || piece.name == "Moulded upper lip"))
            return canopy;
        for (var parent = piece; parent && parent != transform; parent = parent.parent)
        {
            // A roof, banner or arch should remain visually assembled throughout the blend.
            if (parent.name == "Continuous curved slate canopy" ||
                parent.name == "Crimson sword standard" || parent.name.StartsWith("Bay "))
                return parent;
        }
        return piece;
    }

    Material Transparent(Material original)
    {
        if (!original || !original.HasProperty(BaseColor) || !original.HasProperty("_Surface")) return original;
        if (fades.TryGetValue(original, out var cached)) return cached;
        var transparent = new Material(original) {
            name = original.name + " Cloister Fade",
            hideFlags = HideFlags.HideAndDontSave
        };
        transparent.SetFloat("_Surface", 1);
        transparent.SetFloat("_Blend", 0);
        transparent.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        transparent.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        transparent.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        transparent.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        transparent.SetFloat("_ZWrite", 0);
        transparent.SetOverrideTag("RenderType", "Transparent");
        transparent.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        transparent.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        transparent.DisableKeyword("_ALPHAMODULATE_ON");
        transparent.SetShaderPassEnabled("DepthOnly", false);
        transparent.SetShaderPassEnabled("DepthNormals", false);
        transparent.SetShaderPassEnabled("DepthNormalsOnly", false);
        transparent.renderQueue = (int)RenderQueue.Transparent;
        // Keep the canopy shadow while it fades, so torch and ambient lighting do not pop.
        fades.Add(original, transparent);
        return transparent;
    }

    void LateUpdate()
    {
        Transform target = follow && follow.isActiveAndEnabled ? follow.target : null;
        Vector3 eye = follow ? follow.transform.position : Vector3.zero;
        float delta = Time.deltaTime;
        foreach (var group in groups.Values)
        {
            bool occluded = false;
            if (target)
            {
                foreach (var part in group.parts)
                {
                    if (!part.renderer) continue;
                    if (!Blocks(part.renderer, eye, target.position + Vector3.up * .7f, group.canopy) &&
                        !Blocks(part.renderer, eye, target.position + Vector3.up * 1.45f, group.canopy)) continue;
                    occluded = true;
                    break;
                }
            }
            group.hold = occluded ? ClearDelay : Mathf.Max(0, group.hold - delta);
            float opacity = Mathf.MoveTowards(group.opacity,
                occluded || group.hold > 0 ? OccludedOpacity : 1f, delta * (occluded ? 5f : 2.4f));
            if (opacity == group.opacity) continue;
            group.opacity = opacity;
            foreach (var part in group.parts) part.Apply(opacity, block);
        }
    }

    void OnDisable()
    {
        foreach (var group in groups.Values)
            foreach (var part in group.parts) part.Apply(1f, block);
        foreach (var material in fades.Values) Destroy(material);
        groups.Clear();
        fades.Clear();
        openings.Clear();
    }

    sealed class FadeGroup
    {
        public readonly bool canopy;
        public readonly List<FadePart> parts = new();
        public float opacity = 1f;
        public float hold;

        public FadeGroup(bool canopy) { this.canopy = canopy; }
    }

    sealed class FadePart
    {
        public readonly Renderer renderer;
        readonly Material[] originals;
        readonly Material[] blended;
        readonly MaterialPropertyBlock[] originalBlocks;
        bool fading;

        public FadePart(Renderer renderer, System.Func<Material, Material> makeTransparent)
        {
            this.renderer = renderer;
            originals = renderer.sharedMaterials;
            blended = new Material[originals.Length];
            originalBlocks = new MaterialPropertyBlock[originals.Length];
            for (int i = 0; i < originals.Length; i++)
            {
                blended[i] = makeTransparent(originals[i]);
                if (blended[i] == originals[i]) continue;
                originalBlocks[i] = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(originalBlocks[i], i);
            }
        }

        public void Apply(float opacity, MaterialPropertyBlock working)
        {
            if (!renderer) return;
            bool blend = opacity < 1f;
            if (fading != blend) renderer.sharedMaterials = blend ? blended : originals;
            if (blend || fading)
            {
                for (int i = 0; i < originals.Length; i++)
                {
                    var saved = originalBlocks[i];
                    if (saved == null) continue;
                    if (!blend)
                    {
                        renderer.SetPropertyBlock(saved.isEmpty ? null : saved, i);
                        continue;
                    }
                    renderer.GetPropertyBlock(working, i);
                    if (working.isEmpty) renderer.GetPropertyBlock(working);
                    Color color = saved.HasColor(BaseColor) ? saved.GetColor(BaseColor) : originals[i].GetColor(BaseColor);
                    color.a *= opacity;
                    working.SetColor(BaseColor, color);
                    renderer.SetPropertyBlock(working, i);
                }
            }
            fading = blend;
        }
    }

    bool Blocks(Renderer piece, Vector3 eye, Vector3 body, bool canopy)
    {
        Vector3 delta = body - eye;
        var bounds = piece.bounds;
        if (canopy) bounds.Expand(.65f);
        if (!bounds.IntersectRay(new Ray(eye, delta.normalized), out float distance) ||
            distance >= delta.magnitude - .12f)
            return false;
        // Bounds enclose the air under an arch. Check the stone before cutting that arch away.
        return !openings.TryGetValue(piece, out MeshOpening arch) ||
            arch.Intersects(piece.transform.InverseTransformPoint(eye),
                piece.transform.InverseTransformPoint(body - delta.normalized * .12f));
    }

    sealed class MeshOpening
    {
        readonly Vector3[] vertices;
        readonly int[] indices;

        public MeshOpening(Mesh mesh)
        {
            vertices = mesh.vertices;
            indices = mesh.triangles;
        }

        public bool Intersects(Vector3 origin, Vector3 end)
        {
            Vector3 ray = end - origin;
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = vertices[indices[i]];
                Vector3 ab = vertices[indices[i + 1]] - a;
                Vector3 ac = vertices[indices[i + 2]] - a;
                Vector3 p = Vector3.Cross(ray, ac);
                float determinant = Vector3.Dot(ab, p);
                if (Mathf.Abs(determinant) < .000001f) continue;
                Vector3 fromA = origin - a;
                float u = Vector3.Dot(fromA, p) / determinant;
                if (u < 0 || u > 1) continue;
                Vector3 q = Vector3.Cross(fromA, ab);
                float v = Vector3.Dot(ray, q) / determinant;
                if (v < 0 || u + v > 1) continue;
                float t = Vector3.Dot(ac, q) / determinant;
                if (t >= 0 && t < 1) return true;
            }
            return false;
        }
    }
}
