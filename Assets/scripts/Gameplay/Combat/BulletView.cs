// @trace DR-50 FR-03-02 SYS-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Core.Clock;

    /// <summary>
    /// Pooled projectile: moves straight via kinematic MovePosition, despawns on zombie hit,
    /// wall hit or lifetime expiry, and never hits twice.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BulletView : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D body;

        private Vector2 direction;
        private float speed;
        private float damage;
        private float lifeRemaining;
        private long bulletUid;
        private IGameClock clock;
        private Action<BulletView> onDespawn;
        private bool launched;

        public bool IsLaunched => launched;

        public void Launch(
            Vector2 origin,
            Vector2 dir,
            float bulletSpeed,
            float bulletDamage,
            float lifetime,
            long uniqueId,
            IGameClock gameClock,
            Action<BulletView> despawnCallback)
        {
            direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.up;
            speed = bulletSpeed;
            damage = bulletDamage;
            lifeRemaining = lifetime;
            bulletUid = uniqueId;
            clock = gameClock;
            onDespawn = despawnCallback;
            launched = true;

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
        }

        private void FixedUpdate()
        {
            if (!launched || body == null)
            {
                return;
            }

            body.MovePosition(body.position + direction * (speed * Time.fixedDeltaTime));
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

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!launched || other == null)
            {
                return;
            }

            if (other.GetComponent<BulletView>() != null || other.GetComponent<PlayerView>() != null)
            {
                return;
            }

            var zombie = other.GetComponentInParent<ZombieView>();
            if (zombie != null && zombie.IsAlive)
            {
                zombie.ApplyHit(damage, bulletUid);
            }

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
