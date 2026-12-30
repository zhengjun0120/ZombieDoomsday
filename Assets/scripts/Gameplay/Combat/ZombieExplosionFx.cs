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

        public static void Play(Vector2 position, float radius)
        {
            float scale = Mathf.Clamp(radius <= 0f ? 1f : radius / 2.5f, 0.6f, 1.8f);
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
    }
}
