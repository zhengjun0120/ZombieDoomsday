// @trace DR-50 FR-03-02 SYS-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using UnityEngine;
    using UnityEngine.Rendering.Universal;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Core.Clock;

    /// <summary>
    /// Pooled projectile: moves straight via kinematic MovePosition, despawns on zombie hit,
    /// wall hit or lifetime expiry, and never hits twice.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BulletView : MonoBehaviour
    {
        private const float FireLightIntensity = 0.9f;

        [SerializeField] private Rigidbody2D body;

        private Light2D fireLight;
        private Vector2 direction;
        private float speed;
        private float damage;
        private float lifeRemaining;
        private IGameClock clock;
        private Action<BulletView> onDespawn;
        private bool launched;

        private CombatFeedback feedback;
        private Transform streak;
        private Vector2 start;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        // Scale only the artwork. Scaling the Rigidbody would also stretch its trigger.
        internal void Bind(CombatFeedback effects)
        {
            feedback = effects;
            var old = GetComponent<SpriteRenderer>();
            if (old != null) old.enabled = false;
            var visual = new GameObject("Tracer").AddComponent<SpriteRenderer>();
            visual.sprite = effects.Tracer;
            visual.sortingOrder = 20;
            streak = visual.transform;
            streak.SetParent(transform, false);
            streak.localRotation = Quaternion.Euler(0, 0, 90);
        }

        internal static float VisibleLength(float travelled, float speed)
        {
            return Mathf.Clamp(travelled, 0f, Mathf.Min(1.8f, speed * 0.045f));
        }

        public bool IsLaunched => launched;

        public void Launch(
            Vector2 origin,
            Vector2 dir,
            float bulletSpeed,
            float bulletDamage,
            float lifetime,
            IGameClock gameClock,
            Action<BulletView> despawnCallback)
        {
            direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.up;
            speed = bulletSpeed;
            damage = bulletDamage;
            lifeRemaining = lifetime;
            clock = gameClock;
            onDespawn = despawnCallback;
            launched = true;
            start = origin;
            EnsureFireLight();
            if (streak != null) streak.localScale = Vector3.zero;

            transform.position = new Vector3(origin.x, origin.y, 0f);
            transform.up = new Vector3(direction.x, direction.y, 0f);
            if (body != null)
            {
                body.position = origin;
            }
        }

        /// <summary>Called by the pool when the bullet returns to the pool.</summary>
        public void Stop()
        {
            launched = false;
            if (fireLight != null) fireLight.enabled = false;
            if (streak != null) streak.localScale = Vector3.zero;
        }

        /// <summary>
        /// Warm point light carried by every player bullet: illuminates the surroundings as
        /// the shot travels; created once per pooled bullet and toggled by Launch/Stop.
        /// </summary>
        private void EnsureFireLight()
        {
            if (fireLight == null)
            {
                fireLight = GetComponent<Light2D>();
                if (fireLight == null)
                {
                    fireLight = gameObject.AddComponent<Light2D>();
                }

                fireLight.lightType = Light2D.LightType.Point;
                fireLight.blendStyleIndex = 0;
                fireLight.color = new Color(1f, 0.62f, 0.28f, 1f);
                fireLight.pointLightInnerRadius = 0.1f;
                fireLight.pointLightOuterRadius = 2.6f;
                fireLight.falloffIntensity = 0.6f;
                fireLight.shadowsEnabled = false;
            }

            fireLight.enabled = true;
            fireLight.intensity = FireLightIntensity;
        }

        private float TrailLength(Vector2 tip) => VisibleLength(Vector2.Dot(tip - start, direction), speed);

        private void LateUpdate()
        {
            if (launched && fireLight != null)
            {
                fireLight.intensity = FireLightIntensity * (0.86f + 0.14f * Mathf.Sin(Time.time * 42f));
            }

            if (!launched || streak == null) return;
            float length = TrailLength(transform.position);
            var size = feedback.Tracer.bounds.size;
            streak.localPosition = new Vector3(0, -length / 2f, 0);
            streak.localScale = new Vector3(length / size.x, CombatFeedback.TracerWidth / size.y, 1);
        }

        private void FixedUpdate()
        {
            if (!launched || body == null)
            {
                return;
            }

            // Sweep the bullet's circle over the whole step, including thin obstacles
            // that could fall between trigger callbacks at higher speeds.
            float distance = speed * Time.fixedDeltaTime;
            int count = body.Cast(direction, hits, distance);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (Ignored(hit.collider)) continue;
                Impact(hit.collider, hit.distance > 0f ? hit.point : body.position);
                return;
            }
            body.MovePosition(body.position + direction * distance);
        }

        private void Update()
        {
            if (!launched || clock == null)
            {
                return;
            }

            float dt = clock.DeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            lifeRemaining -= dt;
            if (lifeRemaining <= 0f)
            {
                Despawn();
            }
        }

        private static bool Ignored(Collider2D other)
        {
            if (other == null || other.GetComponent<BulletView>() != null || other.GetComponent<PlayerView>() != null)
                return true;

            // Player-only air walls at hatch exits never stop bullets.
            if (other.gameObject.layer == HatchExitBarrier.BarrierLayer)
                return true;

            // Trigger volumes (boss spawn zone, pickups, bullet bodies...) are gameplay
            // markers, not obstacles: shots only stop on solid world geometry, zombies,
            // closed doors and standing boards.
            if (other.isTrigger)
                return true;

            // The boss arena air wall only seals the corridor for actors; shots fly through.
            if (other.gameObject.layer == BossArenaBarrier.BarrierLayer)
                return true;

            // Planks still block actors. Only the assigned hatch blocker lets shots through.
            var hatch = other.GetComponentInParent<SpawnHatchView>();
            return hatch != null && other == hatch.BlockerCollider;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!launched || Ignored(other)) return;
            Impact(other, other.ClosestPoint(body.position - direction * speed * Time.fixedDeltaTime));
        }

        private void Impact(Collider2D other, Vector2 point)
        {
            var zombie = other.GetComponentInParent<ZombieView>();
            bool hit = zombie != null && zombie.IsAlive;
            bool mutant = hit && zombie.IsMutant;
            if (hit) zombie.ApplyHit(damage);
            feedback?.Impact(point, direction, TrailLength(point), hit, mutant, hit && !zombie.IsAlive);

            Despawn();
        }

        private void Despawn()
        {
            if (!launched)
            {
                return;
            }

            launched = false;
            onDespawn?.Invoke(this);
        }
    }
}
