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
        [SerializeField] private Color placeholderColor = new Color(1f, 0.45f, 0.2f, 1f);
        [SerializeField] private float hitRadius = 0.45f;
        [SerializeField] private float placeholderScale = 0.32f;

        private Vector2 direction;
        private float speed;
        private float damage;
        private float remaining;
        private PlayerView target;
        private IGameClock clock;
        private Action<float> onHitPlayer;
        private Action<EnemyProjectileView> onDespawn;
        private bool active;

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
            target = null;
            clock = null;
            onHitPlayer = null;
            onDespawn = null;
        }

        private void EnsureRenderer()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sortingOrder = 18;
                spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                spriteRenderer.color = placeholderColor;
                transform.localScale = new Vector3(placeholderScale, placeholderScale, 1f);
            }
            else if (spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                spriteRenderer.color = placeholderColor;
            }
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
                    Despawn();
                    hit?.Invoke(dealt);
                    return;
                }
            }

            if (remaining <= 0f)
            {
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
