using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Finale
{

public sealed partial class ThroneRoomAtmosphere
{
    const float AwakeningWaveDuration = 1.48f;
    const float AwakeningWaveReach = 32.6f;
    static readonly Color EnergyRed = new Color(1f, 0.055f, 0.12f);
    static readonly int Energy = Shader.PropertyToID("_Energy");
    static readonly int Age = Shader.PropertyToID("_Age");
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    static readonly int BaseTint = Shader.PropertyToID("_Color");

    MeshRenderer awakeningFront;
    Material awakeningMaterial;
    AwakeningMark throneMark, roseMark;
    float roseCharge;
    readonly Light[] sweepLights = new Light[4];

    void BuildAwakeningEnergy()
    {
        Shader shader = Resources.Load<Shader>("Combat/AwakeningEnergy");
        if (shader != null)
        {
            awakeningMaterial = new Material(shader);
            awakeningFront = EnergySurface("Awakening front", BuildWaveShell(), awakeningMaterial, Vector3.zero);
            awakeningFront.enabled = false;
        }
        throneMark = BindMark("Faceted Blood Source seal", shader, 0.74f, new Color(4.0f, 0.14f, 0.24f));
        roseMark = BindMark("Rose Mosaic Glazing", shader, 3.4f, new Color(6.4f, 0.27f, 0.40f));
        for (int i = 0; i < sweepLights.Length; i++)
        {
            var light = MakeLight("Travelling blood reflection", new Vector3(i % 2 == 0 ? -12f : 12f, 3.35f, i < 2 ? 1.3f : -11.2f), 13.4f);
            light.color = EnergyRed;
            sweepLights[i] = light;
        }
    }

    float AdvanceAwakeningWave(float age)
    {
        float progress = Mathf.Clamp01(age / AwakeningWaveDuration);
        float radius = Mathf.Lerp(0.42f, AwakeningWaveReach, 1f - Mathf.Pow(1f - progress, 1.31f));
        bool moving = age >= 0f && age < AwakeningWaveDuration;
        if (awakeningFront != null)
        {
            awakeningFront.enabled = moving;
            if (moving)
            {
                awakeningFront.transform.position = awakeningCenter;
                awakeningFront.transform.localScale = new Vector3(radius, Mathf.Lerp(0.66f, 7.2f, progress), radius);
                awakeningMaterial.SetFloat(Age, age);
                awakeningMaterial.SetFloat(Energy, (1f - Ease(0.74f, 1f, progress)) * Ease(0f, 0.09f, progress));
            }
        }

        roseCharge = DriveMark(roseMark, radius, moving, 0.61f);
        DriveMark(throneMark, radius, moving, 0.76f);
        foreach (Light light in sweepLights)
        {
            float flash = moving ? WavePulse(light.transform.position, radius, 4.5f) : 0f;
            light.intensity = 3.65f * flash;
            light.enabled = flash > 0.015f;
        }
        return radius;
    }

    float DriveMark(AwakeningMark mark, float radius, bool moving, float afterglow)
    {
        if (mark == null) return 0f;
        float distance = FloorDistance(mark.position);
        float reached = Ease(-0.75f, 1.7f, radius - distance);
        float flash = moving ? WavePulse(mark.position, radius, 4.2f) : 0f;
        float strength = Mathf.Clamp01(reached * (bloodBlend * afterglow + 0.93f * flash));
        mark.SetStrength(strength);
        return strength;
    }

    float WavePulse(Vector3 point, float radius, float breadth)
    {
        float offset = (radius - FloorDistance(point)) / breadth;
        return Mathf.Exp(-offset * offset);
    }

    float FloorDistance(Vector3 point) => Vector2.Distance(new Vector2(point.x, point.z),
        new Vector2(awakeningCenter.x, awakeningCenter.z));

    static float Ease(float from, float to, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

    AwakeningMark BindMark(string symbolName, Shader shader, float haloSize, Color hotEmission)
    {
        var symbol = GameObject.Find(symbolName);
        if (symbol == null || !symbol.TryGetComponent(out Renderer renderer)) return null;
        Material source = renderer.sharedMaterial;
        if (source == null || !source.HasProperty(Emission) || !source.HasProperty(BaseTint)) return null;

        var mark = new AwakeningMark(renderer, source, hotEmission);
        if (shader != null)
        {
            mark.halo = new Material(shader);
            mark.halo.SetFloat("_Halo", 1f);
            mark.haloSurface = EnergySurface(symbolName + " afterglow", BuildHalo(haloSize), mark.halo,
                mark.position + Vector3.back * 0.14f);
            mark.haloSurface.enabled = false;
        }
        return mark;
    }

    sealed class AwakeningMark
    {
        readonly Renderer surface;
        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        readonly Color originalEmission, hotEmission, originalTint;
        public readonly Vector3 position;
        public Material halo;
        public MeshRenderer haloSurface;
        float strength = -1f;

        public AwakeningMark(Renderer renderer, Material source, Color energy)
        {
            surface = renderer;
            position = renderer.bounds.center;
            originalEmission = source.GetColor(Emission);
            originalTint = source.GetColor(BaseTint);
            hotEmission = energy;
        }

        public void SetStrength(float amount)
        {
            if (Mathf.Abs(amount - strength) < 0.002f) return;
            strength = amount;
            surface.GetPropertyBlock(properties);
            properties.SetColor(Emission, Color.Lerp(originalEmission, hotEmission, strength));
            properties.SetColor(BaseTint, Color.Lerp(originalTint, EnergyRed, strength * 0.55f));
            surface.SetPropertyBlock(properties);
            if (haloSurface == null) return;
            haloSurface.enabled = strength > 0.012f;
            halo.SetFloat(Energy, strength);
        }
    }

    MeshRenderer EnergySurface(string name, Mesh mesh, Material material, Vector3 position)
    {
        var shape = new GameObject(name);
        shape.transform.SetParent(transform, false);
        shape.transform.position = position;
        meshes.Add(mesh);
        shape.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = shape.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    static Mesh BuildWaveShell()
    {
        const int sides = 100, rows = 12;
        var vertices = new Vector3[(sides + 1) * (rows + 1)];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[sides * rows * 6];
        for (int side = 0; side <= sides; side++)
        {
            float u = side / (float)sides;
            float angle = u * Mathf.PI * 2f;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            for (int row = 0; row <= rows; row++)
            {
                float v = row / (float)rows;
                int index = side * (rows + 1) + row;
                float fold = Mathf.Sin(v * Mathf.PI);
                float radius = 1f - 0.35f * v + fold * (0.03f + Mathf.Sin(angle * 11f) * 0.019f);
                float height = Mathf.Lerp(-0.23f, 0.94f + 0.11f * Mathf.Sin(angle * 7f), v);
                vertices[index] = direction * radius + Vector3.up * height;
                uv[index] = new Vector2(u, v);
                if (side == sides || row == rows) continue;
                int triangle = (side * rows + row) * 6;
                int next = index + rows + 1;
                triangles[triangle] = index;
                triangles[triangle + 1] = index + 1;
                triangles[triangle + 2] = next;
                triangles[triangle + 3] = index + 1;
                triangles[triangle + 4] = next + 1;
                triangles[triangle + 5] = next;
            }
        }
        return new Mesh { name = "Rising blood front", vertices = vertices, uv = uv, triangles = triangles };
    }

    static Mesh BuildHalo(float radius) => new Mesh
    {
        name = "Blood mark glow",
        vertices = new[] { new Vector3(-radius, -radius), new Vector3(radius, -radius),
            new Vector3(-radius, radius), new Vector3(radius, radius) },
        uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
        triangles = new[] { 0, 2, 1, 1, 2, 3 }
    };

    void DisposeAwakeningEnergy()
    {
        if (awakeningMaterial != null) Destroy(awakeningMaterial);
        if (throneMark?.halo != null) Destroy(throneMark.halo);
        if (roseMark?.halo != null) Destroy(roseMark.halo);
    }
}
}
