// @trace DR-53 DR-54 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Particle accents for hostile projectiles (mutant and boss shots): a small acid burst
    /// at launch and a splatter burst when the projectile hits the player or expires. The
    /// continuous trail itself lives on <see cref="EnemyProjectileView"/>.
    /// </summary>
    public static class EnemyProjectileFx
    {
        public static void PlayLaunch(Vector2 position, Vector2 direction)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            Vector2 perpendicular = new Vector2(-dir.y, dir.x);
            GameObject go = CreateBurst("EnemyProjectileLaunchFx", position, 16, 0.28f, 19);
            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            ps.Play();

            for (int i = 0; i < 5; i++)
            {
                Vector2 spread = (dir + perpendicular * Random.Range(-0.55f, 0.55f)).normalized;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x, position.y, 0f),
                    velocity = new Vector3(spread.x, spread.y, 0f) * Random.Range(0.8f, 2.4f),
                    startLifetime = Random.Range(0.14f, 0.28f),
                    startSize = Random.Range(0.16f, 0.3f),
                    startColor = Color.Lerp(new Color(0.82f, 1f, 0.55f, 0.95f), new Color(0.4f, 0.9f, 0.25f, 0.9f), Random.Range(0f, 1f))
                }, 1);
            }

            Object.Destroy(go, 0.5f);
        }

        public static void PlayImpact(Vector2 position, Vector2 direction)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            GameObject go = CreateBurst("EnemyProjectileImpactFx", position, 24, 0.45f, 20);
            ParticleSystem ps = go.GetComponent<ParticleSystem>();
            ps.Play();

            for (int i = 0; i < 10; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 spread = (radial + dir * 0.7f).normalized;
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x, position.y, 0f),
                    velocity = new Vector3(spread.x, spread.y, 0f) * Random.Range(1.2f, 3.6f),
                    startLifetime = Random.Range(0.22f, 0.5f),
                    startSize = Random.Range(0.12f, 0.3f),
                    startColor = Color.Lerp(new Color(0.86f, 1f, 0.55f, 0.95f), new Color(0.32f, 0.82f, 0.22f, 0.9f), Random.Range(0f, 1f))
                }, 1);
            }

            for (int i = 0; i < 3; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir2 = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(position.x, position.y, 0f),
                    velocity = new Vector3(dir2.x, dir2.y, 0f) * Random.Range(0.4f, 1.2f),
                    startLifetime = Random.Range(0.35f, 0.6f),
                    startSize = Random.Range(0.3f, 0.55f),
                    startColor = new Color(0.24f, 0.38f, 0.18f, 0.45f)
                }, 1);
            }

            Object.Destroy(go, 0.7f);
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
            main.duration = 0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startLifetime = lifetime;
            main.startSize = 0.22f;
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
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.45f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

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
