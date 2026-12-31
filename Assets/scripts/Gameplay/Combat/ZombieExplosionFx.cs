// @trace DR-53 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Self-destroying ParticleSystem burst played when an exploder zombie dies. Uses Unity's
    /// built-in Sprites/Default material with a small runtime-generated soft dot texture, so
    /// no extra art asset is required. Emission is manual (XY plane radial burst) and random
    /// choices are visual only.
    /// </summary>
    public static class ZombieExplosionFx
    {
        private const int FireParticles = 26;
        private const int SmokeParticles = 10;
        private static Material particleMaterial;
        private static Material glowMaterial;
        private static Material ringMaterial;

        /// <summary>Shared soft-dot particle material reused by the dash and projectile FX helpers.</summary>
        internal static Material SharedParticleMaterial => EnsureMaterial();

        public static void Play(Vector2 position, float radius)
        {
            float scale = Mathf.Clamp(radius <= 0f ? 1f : radius / 2.5f, 0.6f, 1.8f);
            LightFlashFx.Spawn(
                position,
                (radius <= 0f ? 2.5f : radius) * 2.4f,
                2.4f,
                new Color(1f, 0.55f, 0.22f, 1f),
                0.45f);
            var go = new GameObject("ZombieExplosionFx");
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.startSpeed = 0f;
            main.startLifetime = 0.4f;
            main.startSize = 0.3f;
            main.gravityModifier = 0f;
            main.stopAction = ParticleSystemStopAction.None;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Material material = EnsureMaterial();
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                }

                renderer.sortingOrder = 22;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            ps.Play();

            int fireCount = Mathf.Max(10, Mathf.RoundToInt(FireParticles * scale));
            for (int i = 0; i < fireCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float offset = Random.Range(0.05f, 0.22f) * scale;
                var emit = new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * offset, position.y + dir.y * offset, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * (Random.Range(2.2f, 6.2f) * scale),
                    startLifetime = Random.Range(0.22f, 0.55f),
                    startSize = Random.Range(0.28f, 0.62f) * scale,
                    startColor = Color.Lerp(new Color(1f, 0.92f, 0.45f, 1f), new Color(1f, 0.28f, 0.08f, 1f), Random.Range(0f, 1f))
                };
                ps.Emit(emit, 1);
            }

            int smokeCount = Mathf.Max(4, Mathf.RoundToInt(SmokeParticles * scale));
            for (int i = 0; i < smokeCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float offset = Random.Range(0.1f, 0.35f);
                var emit = new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * offset, position.y + dir.y * offset, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * Random.Range(0.5f, 1.6f),
                    startLifetime = Random.Range(0.45f, 0.8f),
                    startSize = Random.Range(0.55f, 0.95f) * scale,
                    startColor = new Color(0.28f, 0.26f, 0.25f, 0.55f)
                };
                ps.Emit(emit, 1);
            }

            Object.Destroy(go, 1.3f);
        }

        /// <summary>
        /// Boss explode skill blast scaled to the configured explosion radius: a white-hot
        /// core flash, a dense fireball with fast sparks, a shockwave ring pair expanding to
        /// the full blast diameter, a dust/smoke wave and a lingering scorch mark. Everything
        /// is procedural (built-in Sprites/Default + runtime textures) and self-destroys.
        /// </summary>
        public static void PlayBoss(Vector2 position, float radius)
        {
            float r = radius <= 0f ? 2.5f : radius;
            float scale = Mathf.Clamp(r / 2.5f, 0.8f, 2.6f);

            LightFlashFx.Spawn(position, r * 2.8f, 4.6f, new Color(1f, 0.62f, 0.3f, 1f), 0.7f);

            var root = new GameObject("BossExplosionFx");
            root.transform.position = new Vector3(position.x, position.y, 0f);

            Material dot = EnsureMaterial();
            Material glow = EnsureGlowMaterial();
            Material ring = EnsureRingMaterial();

            // 1. Core flash: short white-hot bloom then a larger orange afterglow.
            ParticleSystem core = CreateLayer(root.transform, "Core", position, glow, 26, 8, 0.4f);
            SetFadeOut(core, new[]
            {
                new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.35f), new GradientAlphaKey(0f, 1f)
            });
            SetSizeCurve(core, 1f, 0.35f);
            core.Play();
            EmitCoreFlash(core, position, r);

            // 2. Fireball + fast sparks: dense warm burst filling the blast disc.
            ParticleSystem fire = CreateLayer(root.transform, "Fire", position, dot, 24, 170, 0.6f);
            SetFadeOut(fire, new[]
            {
                new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f)
            });
            SetSizeCurve(fire, 1f, 0.16f);
            fire.Play();
            EmitFire(fire, position, r, scale);
            EmitSparks(fire, position, r, scale);

            // 3. Smoke + dust wave: slow rolling puffs and a ring of dust pushed outward.
            ParticleSystem smoke = CreateLayer(root.transform, "Smoke", position, dot, 21, 48, 1f);
            SetFadeOut(smoke, new[]
            {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.12f),
                new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f)
            });
            SetSizeCurve(smoke, 1f, 1.7f, 0.4f, 1.35f);
            smoke.Play();
            EmitSmoke(smoke, position, r, scale);
            EmitDustRing(smoke, position, r, scale);

            // 4. Shockwave rings: expand from the center to the full blast diameter (2.2 * r).
            ParticleSystem rings = CreateLayer(root.transform, "Rings", position, ring, 25, 4, 0.5f);
            SetFadeOut(rings, new[]
            {
                new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.5f), new GradientAlphaKey(0f, 1f)
            });
            SetSizeCurve(rings, 1f, 4.4f, 0.35f, 3.1f);
            rings.Play();
            EmitRings(rings, position, r);

            // 5. Lingering scorch mark under the actors.
            ParticleSystem scorch = CreateLayer(root.transform, "Scorch", position, dot, 2, 2, 2.2f);
            SetFadeOut(scorch, new[]
            {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.05f),
                new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0f, 1f)
            });
            scorch.Play();
            scorch.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, 0f),
                velocity = Vector3.zero,
                startLifetime = 2.2f,
                startSize = r * 1.55f,
                startColor = new Color(0.05f, 0.045f, 0.04f, 0.55f)
            }, 1);

            Object.Destroy(root, 2.8f);
        }

        private static ParticleSystem CreateLayer(
            Transform parent,
            string name,
            Vector2 position,
            Material material,
            int sortingOrder,
            int maxParticles,
            float startLifetime)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startLifetime = startLifetime;
            main.startSize = 0.3f;
            main.gravityModifier = 0f;
            main.stopAction = ParticleSystemStopAction.None;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                }

                renderer.sortingOrder = sortingOrder;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            return ps;
        }

        private static void SetFadeOut(ParticleSystem ps, GradientAlphaKey[] alphaKeys)
        {
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys);
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static void SetSizeCurve(ParticleSystem ps, float from, float to)
        {
            SetSizeCurve(ps, from, to, -1f, 0f);
        }

        private static void SetSizeCurve(ParticleSystem ps, float from, float to, float midTime, float midValue)
        {
            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve curve = midTime >= 0f
                ? new AnimationCurve(new Keyframe(0f, from), new Keyframe(midTime, midValue), new Keyframe(1f, to))
                : new AnimationCurve(new Keyframe(0f, from), new Keyframe(1f, to));
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        private static void EmitCoreFlash(ParticleSystem ps, Vector2 position, float r)
        {
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, 0f),
                velocity = Vector3.zero,
                startLifetime = 0.22f,
                startSize = r * 3f,
                startColor = new Color(1f, 0.96f, 0.82f, 0.95f)
            }, 1);
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, 0f),
                velocity = Vector3.zero,
                startLifetime = 0.45f,
                startSize = r * 1.9f,
                startColor = new Color(1f, 0.62f, 0.22f, 0.85f)
            }, 1);
        }

        private static void EmitRings(ParticleSystem ps, Vector2 position, float r)
        {
            // Sizes are diameters; the shared 4.4x expansion curve makes the outer ring
            // reach 0.5 * r * 4.4 = 2.2 * r, matching the full explosion diameter.
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, 0f),
                velocity = Vector3.zero,
                startLifetime = 0.46f,
                startSize = r * 0.5f,
                startColor = new Color(1f, 0.92f, 0.65f, 0.95f)
            }, 1);
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = new Vector3(position.x, position.y, 0f),
                velocity = Vector3.zero,
                startLifetime = 0.66f,
                startSize = r * 0.36f,
                startColor = new Color(1f, 0.5f, 0.18f, 0.8f)
            }, 1);
        }

        private static void EmitFire(ParticleSystem ps, Vector2 position, float r, float scale)
        {
            int fireCount = Mathf.Clamp(Mathf.RoundToInt(72 * scale), 40, 170);
            for (int i = 0; i < fireCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float offset = Mathf.Sqrt(Random.value) * r * 0.32f;
                float t = Random.Range(0f, 1f);
                Color color = t < 0.35f
                    ? Color.Lerp(new Color(1f, 0.97f, 0.82f, 1f), new Color(1f, 0.82f, 0.38f, 1f), t / 0.35f)
                    : Color.Lerp(new Color(1f, 0.82f, 0.38f, 1f), new Color(1f, 0.27f, 0.07f, 1f), (t - 0.35f) / 0.65f);
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * offset, position.y + dir.y * offset, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * (Random.Range(1.6f, 5.4f) * scale),
                    startLifetime = Random.Range(0.32f, 0.72f),
                    startSize = Random.Range(0.42f, 1.05f) * scale,
                    startColor = color
                }, 1);
            }
        }

        private static void EmitSparks(ParticleSystem ps, Vector2 position, float r, float scale)
        {
            int sparkCount = Mathf.Clamp(Mathf.RoundToInt(26 * scale), 16, 70);
            for (int i = 0; i < sparkCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float offset = Random.Range(0.1f, 0.4f) * scale;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * offset, position.y + dir.y * offset, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * (Random.Range(5.5f, 12.5f) * scale),
                    startLifetime = Random.Range(0.35f, 0.85f),
                    startSize = Random.Range(0.1f, 0.22f) * scale,
                    startColor = Color.Lerp(new Color(1f, 0.98f, 0.85f, 1f), new Color(1f, 0.6f, 0.18f, 1f), Random.Range(0f, 1f))
                }, 1);
            }
        }

        private static void EmitSmoke(ParticleSystem ps, Vector2 position, float r, float scale)
        {
            int smokeCount = Mathf.Clamp(Mathf.RoundToInt(16 * scale), 10, 40);
            for (int i = 0; i < smokeCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float offset = Mathf.Sqrt(Random.value) * r * 0.45f;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * offset, position.y + dir.y * offset, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * (Random.Range(0.9f, 2.6f) * scale),
                    startLifetime = Random.Range(1f, 1.9f),
                    startSize = Random.Range(1f, 1.9f) * scale,
                    startColor = new Color(0.24f, 0.22f, 0.21f, Random.Range(0.45f, 0.65f))
                }, 1);
            }
        }

        private static void EmitDustRing(ParticleSystem ps, Vector2 position, float r, float scale)
        {
            const int dustCount = 30;
            float ringRadius = r * 0.45f;
            for (int i = 0; i < dustCount; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) / dustCount * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * ringRadius, position.y + dir.y * ringRadius, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * (Random.Range(1.8f, 3.4f) * scale),
                    startLifetime = Random.Range(0.5f, 0.95f),
                    startSize = Random.Range(0.35f, 0.7f) * scale,
                    startColor = new Color(0.62f, 0.55f, 0.46f, Random.Range(0.4f, 0.65f))
                }, 1);
            }
        }

        private static Material EnsureMaterial()
        {
            if (particleMaterial != null)
            {
                return particleMaterial;
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            }

            if (shader == null)
            {
                return null;
            }

            particleMaterial = new Material(shader)
            {
                name = "ZombieExplosionParticleMaterial",
                mainTexture = BuildDotTexture(),
                hideFlags = HideFlags.HideAndDontSave
            };
            return particleMaterial;
        }

        private static Texture2D BuildDotTexture()
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ZombieExplosionDot",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(d * d) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Material EnsureGlowMaterial()
        {
            if (glowMaterial == null)
            {
                glowMaterial = CreateTexturedMaterial("BossExplosionGlowMaterial", BuildGlowTexture());
            }

            return glowMaterial;
        }

        private static Material EnsureRingMaterial()
        {
            if (ringMaterial == null)
            {
                ringMaterial = CreateTexturedMaterial("BossExplosionRingMaterial", BuildRingTexture());
            }

            return ringMaterial;
        }

        private static Material CreateTexturedMaterial(string name, Texture2D texture)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            }

            if (shader == null)
            {
                return null;
            }

            return new Material(shader)
            {
                name = name,
                mainTexture = texture,
                hideFlags = HideFlags.HideAndDontSave
            };
        }

        private static Texture2D BuildGlowTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "BossExplosionGlow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Pow(d, 1.7f) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D BuildRingTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "BossExplosionRing",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    float band = Mathf.Clamp01(1f - Mathf.Abs(radius - 0.82f) / 0.18f);
                    byte a = (byte)Mathf.RoundToInt(band * band * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
