// @trace DR-53 DR-54 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Gameplay.Interaction;

    /// <summary>
    /// Pooled hostile projectile fired by ranged zombie mechanics. Transform motion on the
    /// shared game clock (pauses with the session); hits the player once within a small
    /// radius and despawns, or despawns when its lifetime ends. No physics body needed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyProjectileView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float hitRadius = 0.45f;

        private Vector2 direction;
        private float speed;
        private float damage;
        private float remaining;
        private PlayerView target;
        private IGameClock clock;
        private Action<float> onHitPlayer;
        private Action<EnemyProjectileView> onDespawn;
        private bool active;
        private ParticleSystem trail;

        public bool IsActive => active;

        public void Launch(
            Vector2 origin,
            Vector2 travelDirection,
            float moveSpeed,
            float hitDamage,
            float lifetime,
            PlayerView targetPlayer,
            IGameClock gameClock,
            Action<float> hitCallback,
            Action<EnemyProjectileView> despawnCallback)
        {
            EnsureRenderer();
            EnsureTrail();
            if (trail != null)
            {
                trail.Clear();
                trail.Play();
            }

            EnemyProjectileFx.PlayLaunch(origin, travelDirection);
            direction = travelDirection.sqrMagnitude > 0.0001f ? travelDirection.normalized : Vector2.right;
            speed = moveSpeed < 0f ? 0f : moveSpeed;
            damage = hitDamage;
            remaining = lifetime < 0f ? 0f : lifetime;
            target = targetPlayer;
            clock = gameClock;
            onHitPlayer = hitCallback;
            onDespawn = despawnCallback;
            active = true;
            transform.position = new Vector3(origin.x, origin.y, 0f);
            transform.up = new Vector3(direction.x, direction.y, 0f);
        }

        public void Stop()
        {
            active = false;
            if (trail != null)
            {
                trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            target = null;
            clock = null;
            onHitPlayer = null;
            onDespawn = null;
        }

        private void EnsureRenderer()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sortingOrder = 18;
                spriteRenderer.sprite = Resources.Load<Sprite>("CombatFx/fx_acid");
            }
        }

        /// <summary>
        /// World-space looping trail particle system parented to the projectile: particles are
        /// left behind along the flight path and fade out, so every shot (mutant or boss)
        /// leaves a glowing acid trail.
        /// </summary>
        private void EnsureTrail()
        {
            if (trail != null)
            {
                return;
            }

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(transform, false);
            trailGo.transform.localPosition = Vector3.zero;

            var ps = trailGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            main.startSpeed = 0f;
            main.startLifetime = 0.34f;
            main.startSize = 0.26f;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.62f, 1f, 0.42f, 0.9f));
            main.gravityModifier = 0f;
            main.stopAction = ParticleSystemStopAction.None;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 65f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.07f;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.55f, 0.4f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0.25f)));

            var renderer = trailGo.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Material material = ZombieExplosionFx.SharedParticleMaterial;
                if (material != null)
                {
                    renderer.sharedMaterial = material;
                }

                renderer.sortingOrder = 17;
                renderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            trail = ps;
        }

        private void Update()
        {
            if (!active || clock == null)
            {
                return;
            }

            float dt = clock.DeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            Vector2 pos = transform.position;
            pos += direction * (speed * dt);
            transform.position = new Vector3(pos.x, pos.y, 0f);
            remaining -= dt;

            if (target != null && target.IsVisible)
            {
                Vector2 toPlayer = target.Position - pos;
                if (toPlayer.sqrMagnitude <= hitRadius * hitRadius)
                {
                    float dealt = damage;
                    Action<float> hit = onHitPlayer;
                    EnemyProjectileFx.PlayImpact(pos, direction);
                    Despawn();
                    hit?.Invoke(dealt);
                    return;
                }
            }

            if (remaining <= 0f)
            {
                EnemyProjectileFx.PlayImpact(pos, direction);
                Despawn();
            }
        }

        private void Despawn()
        {
            if (!active)
            {
                return;
            }

            active = false;
            Action<EnemyProjectileView> despawn = onDespawn;
            target = null;
            clock = null;
            onHitPlayer = null;
            onDespawn = null;
            despawn?.Invoke(this);
        }
    }
}
