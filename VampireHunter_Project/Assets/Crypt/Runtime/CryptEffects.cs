using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Crypt
{
    public sealed class CryptEffects : MonoBehaviour
    {
        public static Material Template;
        public static Material BloodTemplate;
        public static Material TelegraphTemplate;

        static Shader telegraphShader;
        static Shader particleShader;
        static Mesh sharedShardMesh;
        static Material sharedSparkMat;
        static Material sharedMistMat;
        static Texture2D sharedSoftGlowTex;

        public float lifetime = 1f, radius = 3f;
        float birth;
        bool warning, shatter, aim, fan;
        float fanHalfAngle;
        Vector3 fanDirection;
        LineRenderer ring;
        Material ownedMaterial;
        Material telegraphMat;
        LineRenderer[] rays;
        Light glow;
        float peakLightIntensity;
        Mesh ownedCore;
        Material coreMaterial;
        Transform core;
        Transform telegraphQuad;

        void Awake() { birth = Time.time; }

        public static void Burst(Vector3 point, Color color, float size = 3f)
        {
            Create(point, color, size, 0.85f, false, false);
        }

        public static GameObject Telegraph(Vector3 point, float size, float seconds)
        {
            return Create(point, new Color(2.4f, 0.24f, 0.08f, 1f), size, seconds, true, false);
        }

        public static GameObject AimTelegraph(Vector3 point, float size, float seconds)
        {
            var go = Create(point, new Color(1.5f, 0.08f, 0.18f, 0.9f), size, seconds, true, false);
            go.name = "Blood Burst aim marks";
            var fx = go.GetComponent<CryptEffects>();
            fx.aim = true;
            fx.ring.enabled = false;
            if (fx.telegraphMat)
            {
                fx.telegraphMat.SetColor("_EdgeColor", new Color(1.7f, 0.09f, 0.22f, 0.78f));
                fx.telegraphMat.SetColor("_FillColor", new Color(0.55f, 0.02f, 0.08f, 0.22f));
            }
            fx.rays = new LineRenderer[5];
            for (int i = 0; i < 5; i++)
            {
                var mark = new GameObject("Broken blood aim arc").AddComponent<LineRenderer>();
                mark.transform.SetParent(go.transform, false);
                mark.useWorldSpace = false;
                mark.positionCount = 7;
                mark.sharedMaterial = fx.ownedMaterial;
                mark.widthMultiplier = 0.045f;
                mark.shadowCastingMode = ShadowCastingMode.Off;
                mark.receiveShadows = false;
                for (int j = 0; j < 7; j++)
                {
                    float a = (i * 72 - 14 + j * 4.6f) * Mathf.Deg2Rad;
                    mark.SetPosition(j, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * size);
                }
                fx.rays[i] = mark;
            }
            return go;
        }

        public static GameObject FanTelegraph(Vector3 origin, Vector3 direction, float range, float halfAngle, float seconds)
        {
            var go = Telegraph(origin, range, seconds);
            go.name = "Guardian heavy strike warning";
            var fx = go.GetComponent<CryptEffects>();
            fx.fan = true;
            fx.fanDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
            fx.fanHalfAngle = halfAngle;
            fx.ring.positionCount = 66;
            fx.WriteShape(1f);
            if (fx.telegraphQuad && fx.telegraphMat)
            {
                float yaw = Mathf.Atan2(fx.fanDirection.x, fx.fanDirection.z) * Mathf.Rad2Deg;
                fx.telegraphQuad.localRotation = Quaternion.Euler(90f, yaw, 0f);
                fx.telegraphMat.SetFloat("_HalfAngleRad", halfAngle * Mathf.Deg2Rad);
                fx.telegraphMat.SetColor("_EdgeColor", new Color(2.8f, 0.34f, 0.08f, 1f));
                fx.telegraphMat.SetColor("_FillColor", new Color(1.1f, 0.06f, 0.12f, 0.42f));
            }
            return go;
        }

        public static void Shatter(Vector3 point)
        {
            Create(point, new Color(2.9f, 0.24f, 0.42f, 1f), 1.9f, 0.85f, false, true);
        }

        public static void Spark(Vector3 point)
        {
            Create(point, new Color(2.8f, 0.45f, 0.18f, 1f), 0.55f, 0.26f, false, true);
        }

        static GameObject Create(Vector3 point, Color color, float size, float seconds, bool warning, bool shatter)
        {
            EnsureSharedAssets();
            var go = new GameObject("Blood pulse (temporary)");
            go.transform.position = point + Vector3.up * 0.09f;
            var fx = go.AddComponent<CryptEffects>();
            fx.radius = size;
            fx.lifetime = seconds;
            fx.warning = warning;
            fx.shatter = shatter;

            fx.ring = go.AddComponent<LineRenderer>();
            fx.ring.useWorldSpace = false;
            fx.ring.loop = true;
            fx.ring.positionCount = 64;
            fx.ring.enabled = warning || !shatter;
            fx.ring.shadowCastingMode = ShadowCastingMode.Off;
            fx.ring.receiveShadows = false;

            fx.ownedMaterial = Template
                ? new Material(Template)
                : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            Color hdrTint = new Color(
                Mathf.Max(color.r * 2.2f, 0.1f),
                Mathf.Max(color.g * 1.6f, 0.04f),
                Mathf.Max(color.b * 1.8f, 0.08f),
                1f);
            fx.ownedMaterial.SetColor("_BaseColor", hdrTint);
            fx.ring.sharedMaterial = fx.ownedMaterial;
            fx.ring.widthMultiplier = warning ? 0.065f : 0.16f;
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2f / 64f;
                fx.ring.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * size);
            }

            if (warning)
            {
                fx.CreateTelegraphSurface(size);
            }
            else
            {
                if (!shatter && BloodTemplate) fx.CreateCore();
                fx.CreateStylizedParticles(size, color, shatter);

                fx.glow = go.AddComponent<Light>();
                fx.glow.type = LightType.Point;
                fx.glow.color = shatter ? new Color(1f, 0.18f, 0.34f) : new Color(1f, 0.07f, 0.16f);
                fx.glow.range = size * 2.6f;
                fx.peakLightIntensity = shatter ? (size > 1f ? 7.5f : 4.2f) : 6.2f;
                fx.glow.intensity = fx.peakLightIntensity;
                fx.glow.shadows = LightShadows.None;
            }
            return go;
        }

        void CreateTelegraphSurface(float size)
        {
            if (!telegraphShader) return;
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Stylized telegraph fill";
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = Vector3.down * 0.02f;
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size * 2f, size * 2f, 1f);
            Destroy(quad.GetComponent<Collider>());

            telegraphMat = TelegraphTemplate ? new Material(TelegraphTemplate) : new Material(telegraphShader);
            telegraphMat.SetColor("_EdgeColor", new Color(2.5f, 0.24f, 0.1f, 1f));
            telegraphMat.SetColor("_FillColor", new Color(0.95f, 0.05f, 0.12f, 0.38f));
            telegraphMat.SetFloat("_Progress", 0f);
            telegraphMat.SetFloat("_HalfAngleRad", Mathf.PI);

            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = telegraphMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            telegraphQuad = quad.transform;
        }

        void CreateStylizedParticles(float size, Color baseColor, bool isShatter)
        {
            bool isTinySpark = isShatter && size < 1f;

            // Layer 1: High-velocity stretched energy sparks / blood streaks
            var sparkGo = new GameObject(isShatter ? "Shatter energy sparks" : "Blood burst streaks");
            sparkGo.transform.SetParent(transform, false);
            var ps = sparkGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = true;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(isTinySpark ? 0.14f : 0.32f, isTinySpark ? 0.26f : 0.68f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(size * (isTinySpark ? 5.5f : 2.1f), size * (isTinySpark ? 9.5f : 4.2f));
            main.startSize = new ParticleSystem.MinMaxCurve(isTinySpark ? 0.05f : 0.08f, isTinySpark ? 0.11f : 0.18f);
            main.gravityModifier = isShatter ? 1.4f : 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isTinySpark ? 18 : isShatter ? 34 : 42)) });

            var shape = ps.shape;
            shape.shapeType = isShatter ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Hemisphere;
            shape.radius = size * (isShatter ? 0.22f : 0.18f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.85f, 0.55f), 0f),
                    new GradientColorKey(isShatter ? new Color(1f, 0.16f, 0.38f) : new Color(0.95f, 0.06f, 0.14f), 0.32f),
                    new GradientColorKey(new Color(0.35f, 0.01f, 0.06f), 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.95f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var sizeOver = ps.sizeOverLifetime;
            sizeOver.enabled = true;
            sizeOver.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.05f)));

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.09f;
            r.lengthScale = isTinySpark ? 2.6f : 3.2f;
            r.sharedMaterial = sharedSparkMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();

            if (isTinySpark) return;

            // Layer 2: For shield shatter, 3D spinning crimson crystal shards; for blood burst, rising crimson mist plumes
            if (isShatter)
            {
                var shardGo = new GameObject("Shield crystal shards");
                shardGo.transform.SetParent(transform, false);
                var sps = shardGo.AddComponent<ParticleSystem>();
                sps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var smain = sps.main;
                smain.loop = false;
                smain.playOnAwake = true;
                smain.duration = lifetime;
                smain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.82f);
                smain.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 6.2f);
                smain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
                smain.startRotation3D = true;
                smain.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                smain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                smain.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                smain.gravityModifier = 2.1f;
                smain.simulationSpace = ParticleSystemSimulationSpace.World;

                var sem = sps.emission;
                sem.rateOverTime = 0;
                sem.SetBursts(new[] { new ParticleSystem.Burst(0f, 22) });

                var sshape = sps.shape;
                sshape.shapeType = ParticleSystemShapeType.Sphere;
                sshape.radius = 0.65f;

                var rot = sps.rotationOverLifetime;
                rot.enabled = true;
                rot.x = new ParticleSystem.MinMaxCurve(-8f, 8f);
                rot.y = new ParticleSystem.MinMaxCurve(-8f, 8f);

                var scol = sps.colorOverLifetime;
                scol.enabled = true;
                var sgrad = new Gradient();
                sgrad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.32f, 0.48f), 0f), new GradientColorKey(new Color(0.55f, 0.03f, 0.14f), 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) }
                );
                scol.color = sgrad;

                var sr = sps.GetComponent<ParticleSystemRenderer>();
                sr.renderMode = ParticleSystemRenderMode.Mesh;
                sr.mesh = sharedShardMesh;
                sr.sharedMaterial = sharedSparkMat;
                sr.shadowCastingMode = ShadowCastingMode.Off;
                sr.receiveShadows = false;
                sps.Play();
            }
            else
            {
                var mistGo = new GameObject("Blood burst mist plumes");
                mistGo.transform.SetParent(transform, false);
                var mps = mistGo.AddComponent<ParticleSystem>();
                mps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var mmain = mps.main;
                mmain.loop = false;
                mmain.playOnAwake = true;
                mmain.duration = lifetime;
                mmain.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
                mmain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
                mmain.startSize = new ParticleSystem.MinMaxCurve(size * 0.28f, size * 0.52f);
                mmain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                mmain.simulationSpace = ParticleSystemSimulationSpace.World;

                var mem = mps.emission;
                mem.rateOverTime = 0;
                mem.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

                var mshape = mps.shape;
                mshape.shapeType = ParticleSystemShapeType.Circle;
                mshape.radius = size * 0.42f;
                mshape.rotation = new Vector3(-90f, 0f, 0f);

                var mcol = mps.colorOverLifetime;
                mcol.enabled = true;
                var mgrad = new Gradient();
                mgrad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.12f, 0.22f), 0f), new GradientColorKey(new Color(0.45f, 0.02f, 0.09f), 1f) },
                    new[] { new GradientAlphaKey(0.72f, 0f), new GradientAlphaKey(0.48f, 0.4f), new GradientAlphaKey(0f, 1f) }
                );
                mcol.color = mgrad;

                var msize = mps.sizeOverLifetime;
                msize.enabled = true;
                msize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.4f, 1.15f), new Keyframe(1f, 1.6f)));

                var mr = mps.GetComponent<ParticleSystemRenderer>();
                mr.sharedMaterial = sharedMistMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mps.Play();
            }
        }

        void Update()
        {
            float t = (Time.time - birth) / Mathf.Max(0.01f, lifetime);
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            if (telegraphMat)
            {
                telegraphMat.SetFloat("_Progress", aim ? 0.35f + 0.15f * Mathf.Sin(Time.time * 5f) : t);
            }

            if (ring && ring.enabled)
            {
                float scale = warning ? 1f : Mathf.Lerp(0.14f, 1.12f, Mathf.Sqrt(t));
                WriteShape(scale);
                ring.widthMultiplier = warning
                    ? Mathf.Lerp(0.045f, 0.13f, t)
                    : Mathf.Lerp(0.26f, 0.015f, t);
                float alpha = warning ? 0.65f + 0.35f * t : Mathf.Pow(1f - t, 1.8f);
                ring.startColor = ring.endColor = new Color(1f, 1f, 1f, alpha);
            }

            if (aim && rays != null)
            {
                float pulse = 0.6f + 0.35f * Mathf.Sin(Time.time * 7f);
                foreach (var mark in rays)
                    if (mark) mark.startColor = mark.endColor = new Color(1f, 1f, 1f, pulse);
            }

            if (core && coreMaterial)
            {
                core.localScale = Vector3.one * Mathf.Lerp(0.18f, radius * 1.12f, Mathf.Sqrt(t));
                coreMaterial.SetColor("_BaseColor", new Color(0.75f, 0.025f, 0.06f, 0.95f * Mathf.Pow(1f - t, 0.65f)));
            }

            if (glow)
            {
                glow.intensity = peakLightIntensity * Mathf.Pow(Mathf.Clamp01(1f - t * 2.0f), 2f);
            }
        }

        void WriteShape(float scale)
        {
            if (fan)
            {
                ring.SetPosition(0, Vector3.zero);
                for (int i = 0; i <= 64; i++)
                {
                    ring.SetPosition(i + 1,
                        Quaternion.AngleAxis(Mathf.Lerp(-fanHalfAngle, fanHalfAngle, i / 64f), Vector3.up) *
                        fanDirection * radius);
                }
            }
            else
            {
                for (int i = 0; i < 64; i++)
                {
                    float a = i * Mathf.PI * 2f / 64f;
                    float irregular = warning ? 1f : 1f + 0.045f * Mathf.Sin(a * 5f + 1.2f) + 0.025f * Mathf.Sin(a * 11f + 0.5f);
                    ring.SetPosition(i, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * scale * irregular);
                }
            }
        }

        void CreateCore()
        {
            const int count = 28;
            var vertices = new Vector3[count + 1];
            var uv = new Vector2[count + 1];
            var triangles = new int[count * 3];
            var colors = new Color[count + 1];
            colors[0] = Color.white;
            uv[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count;
                float r = 0.80f + 0.12f * Mathf.Sin(i * 2.7f) + 0.08f * Mathf.Sin(i * 1.3f);
                vertices[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r;
                uv[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                colors[i + 1] = new Color(1f, 1f, 1f, 0.18f);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % count + 1;
            }
            ownedCore = new Mesh { name = "Temporary dark blood core" };
            ownedCore.vertices = vertices;
            ownedCore.uv = uv;
            ownedCore.triangles = triangles;
            ownedCore.colors = colors;
            ownedCore.RecalculateBounds();

            var go = new GameObject("Dark blood burst core");
            core = go.transform;
            core.SetParent(transform, false);
            core.localPosition = Vector3.down * 0.015f;
            go.AddComponent<MeshFilter>().sharedMesh = ownedCore;
            coreMaterial = new Material(BloodTemplate);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = coreMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        static void EnsureSharedAssets()
        {
            telegraphShader = TelegraphTemplate ? TelegraphTemplate.shader : Shader.Find("VampireHunter/CryptTelegraph");
            if (!particleShader) particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            if (!sharedSoftGlowTex)
            {
                const int s = 64;
                sharedSoftGlowTex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var pixels = new Color32[s * s];
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2f - 1f;
                    float dy = (y + 0.5f) / s * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - d * 1.4f), 3.0f);
                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt((a * 0.7f + core * 0.6f) * 255f), 0, 255);
                    byte alpha = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                    pixels[y * s + x] = new Color32(v, v, v, alpha);
                }
                sharedSoftGlowTex.SetPixels32(pixels);
                sharedSoftGlowTex.Apply(false, true);
            }

            if (!sharedSparkMat && particleShader)
            {
                sharedSparkMat = new Material(particleShader);
                sharedSparkMat.SetFloat("_Surface", 1f);
                sharedSparkMat.SetFloat("_Blend", 2f);
                sharedSparkMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                sharedSparkMat.SetFloat("_DstBlend", (float)BlendMode.One);
                sharedSparkMat.SetFloat("_ZWrite", 0f);
                sharedSparkMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                sharedSparkMat.EnableKeyword("_BLENDMODE_ADD");
                sharedSparkMat.SetTexture("_BaseMap", sharedSoftGlowTex);
                sharedSparkMat.SetColor("_BaseColor", new Color(2.8f, 0.52f, 0.22f, 1f));
                sharedSparkMat.renderQueue = 3120;
            }

            if (!sharedMistMat && particleShader)
            {
                sharedMistMat = new Material(particleShader);
                sharedMistMat.SetFloat("_Surface", 1f);
                sharedMistMat.SetFloat("_Blend", 2f);
                sharedMistMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                sharedMistMat.SetFloat("_DstBlend", (float)BlendMode.One);
                sharedMistMat.SetFloat("_ZWrite", 0f);
                sharedMistMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                sharedMistMat.EnableKeyword("_BLENDMODE_ADD");
                sharedMistMat.SetTexture("_BaseMap", sharedSoftGlowTex);
                sharedMistMat.SetColor("_BaseColor", new Color(1.5f, 0.08f, 0.12f, 0.58f));
                sharedMistMat.renderQueue = 3090;
            }

            if (!sharedShardMesh)
            {
                sharedShardMesh = new Mesh { name = "CrystalShard" };
                sharedShardMesh.vertices = new[]
                {
                    new Vector3(0, 0.65f, 0),
                    new Vector3(0.32f, 0, 0),
                    new Vector3(0, 0, 0.32f),
                    new Vector3(-0.32f, 0, 0),
                    new Vector3(0, 0, -0.32f),
                    new Vector3(0, -0.55f, 0)
                };
                sharedShardMesh.triangles = new[]
                {
                    0,1,2, 0,2,3, 0,3,4, 0,4,1,
                    5,2,1, 5,3,2, 5,4,3, 5,1,4
                };
                sharedShardMesh.RecalculateNormals();
            }
        }

        void OnDestroy()
        {
            if (ownedMaterial) Destroy(ownedMaterial);
            if (telegraphMat) Destroy(telegraphMat);
            if (ownedCore) Destroy(ownedCore);
            if (coreMaterial) Destroy(coreMaterial);
        }
    }
}
