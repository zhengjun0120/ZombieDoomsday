// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Procedural particle bursts for the boss dash skill: a dust/spark trail dragged behind
    /// the dashing boss and a debris/spark impact burst when it slams into a wall, the arena
    /// barrier or the player. Reuses the shared soft-dot material and self-destroys.
    /// </summary>
    public static class BossDashFx
    {
        /// <summary>Small dust + ember puff dropped behind the boss while dashing.</summary>
        public static void PlayTrail(Vector2 position, Vector2 direction, float bodyRadius, float scale)
        {
            float s = Mathf.Clamp(scale, 0.8f, 3f);
            Vector2 back = direction.sqrMagnitude > 0.0001f ? -direction.normalized : Vector2.left;
            Vector2 side = new Vector2(-back.y, back.x);
            Vector2 origin = position + back * (bodyRadius * 0.8f);

            GameObject go = CreateBurst("BossDashTrailFx", origin, 24, 0.55f, 23);
            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            ps.Play();

            for (int i = 0; i < 3; i++)
            {
                Vector2 lateral = side * Random.Range(-0.35f, 0.35f) + back * Random.Range(0f, 0.3f);
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(origin.x + lateral.x, origin.y + lateral.y, 0f),
                    velocity = new Vector3(
                        back.x * Random.Range(0.5f, 1.3f) + side.x * Random.Range(-0.8f, 0.8f),
                        back.y * Random.Range(0.5f, 1.3f) + side.y * Random.Range(-0.8f, 0.8f),
                        0f),
                    startLifetime = Random.Range(0.3f, 0.52f),
                    startSize = Random.Range(0.45f, 0.8f) * s,
                    startColor = new Color(0.46f, 0.41f, 0.37f, Random.Range(0.35f, 0.55f))
                }, 1);
            }

            for (int i = 0; i < 4; i++)
            {
                Vector2 emberDir = (back + side * Random.Range(-0.8f, 0.8f)).normalized;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(origin.x, origin.y, 0f),
                    velocity = new Vector3(emberDir.x, emberDir.y, 0f) * (Random.Range(1.8f, 4.4f) * s),
                    startLifetime = Random.Range(0.15f, 0.32f),
                    startSize = Random.Range(0.1f, 0.2f) * s,
                    startColor = Color.Lerp(new Color(1f, 0.86f, 0.45f, 1f), new Color(1f, 0.45f, 0.16f, 1f), Random.Range(0f, 1f))
                }, 1);
            }

            Object.Destroy(go, 0.7f);
        }

        /// <summary>Impact burst when the dash ends on a wall/barrier (hitPlayer = false) or on the player (true).</summary>
        public static void PlayImpact(Vector2 position, Vector2 direction, bool hitPlayer, float scale)
        {
            float s = Mathf.Clamp(scale, 0.8f, 3f);
            Vector2 forward = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;

            GameObject go = CreateBurst(
                hitPlayer ? "BossDashPlayerImpactFx" : "BossDashWallImpactFx",
                position,
                32,
                0.6f,
                23);
            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            ps.Play();

            int dustCount = hitPlayer ? 4 : 10;
            for (int i = 0; i < dustCount; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x + dir.x * 0.15f, position.y + dir.y * 0.15f, 0f),
                    velocity = new Vector3(dir.x, dir.y, 0f) * (Random.Range(0.6f, 2.2f) * s),
                    startLifetime = Random.Range(0.35f, 0.75f),
                    startSize = Random.Range(0.5f, 0.95f) * s,
                    startColor = hitPlayer
                        ? new Color(0.55f, 0.5f, 0.46f, Random.Range(0.3f, 0.5f))
                        : new Color(0.5f, 0.44f, 0.38f, Random.Range(0.4f, 0.6f))
                }, 1);
            }

            int sparkCount = hitPlayer ? 10 : 12;
            Vector2 perpendicular = new Vector2(-forward.y, forward.x);
            for (int i = 0; i < sparkCount; i++)
            {
                Vector2 sparkDir = (-forward + perpendicular * Random.Range(-1f, 1f)).normalized;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x, position.y, 0f),
                    velocity = new Vector3(sparkDir.x, sparkDir.y, 0f) * (Random.Range(2.2f, 6.2f) * s),
                    startLifetime = Random.Range(0.2f, 0.45f),
                    startSize = Random.Range(0.12f, 0.26f) * s,
                    startColor = hitPlayer
                        ? Color.Lerp(new Color(1f, 0.55f, 0.35f, 1f), new Color(1f, 0.25f, 0.2f, 1f), Random.Range(0f, 1f))
                        : Color.Lerp(new Color(1f, 0.92f, 0.65f, 1f), new Color(1f, 0.55f, 0.2f, 1f), Random.Range(0f, 1f))
                }, 1);
            }

            Object.Destroy(go, 0.85f);
        }

        private static GameObject CreateBurst(string name, Vector2 position, int maxParticles, float lifetime, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startLifetime = lifetime;
            main.startSize = 0.25f;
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
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.75f, 0.45f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0.3f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Material material = ZombieExplosionFx.SharedParticleMaterial;
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                }

                renderer.sortingOrder = sortingOrder;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            return go;
        }
    }
}
