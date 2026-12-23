// @trace DR-52 DR-53 DR-54 DR-56 DR-66 FR-04-01 FR-04-03 FR-04-04 FR-04-07 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Gameplay.Zombies;

    /// <summary>
    /// Zombie presentation + physics body. Chases the player in a straight line (pathfinding
    /// arrives with the map/doors batch), attacks on cooldown, flashes on hit and recovers
    /// from being stuck by relocating near the player. Rules live in ZombieRuntime.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZombieView : MonoBehaviour
    {
        private static readonly float[] RecoveryRadii = { 3.5f, 4.5f, 5.5f };

        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private Sprite[] attackSprites;
        [SerializeField] private float frameSeconds = 0.14f;
        [SerializeField] private float flashSeconds = 0.08f;
        [SerializeField] private Color flashColor = Color.white;

        private ZombieRuntime runtime;
        private IGameClock clock;
        private PlayerView target;
        private Action<ZombieView> onDied;
        private Action<ZombieView, long> onHit;
        private Action<float> onAttackPlayer;
        private StuckDetector stuck;
        private long spawnUid;
        private float animTimer;
        private int animFrame;
        private float flashTimer;
        private bool active;

        public bool IsActive => active;
        public bool IsAlive => active && runtime != null && !runtime.IsDead;
        public long SpawnUid => spawnUid;
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;

        public void Activate(
            ZombieDefinition definition,
            float healthMultiplier,
            float speedMultiplier,
            Vector2 position,
            long spawnId,
            PlayerView targetPlayer,
            IGameClock gameClock,
            Action<ZombieView> diedCallback,
            Action<ZombieView, long> hitCallback,
            Action<float> attackCallback)
        {
            runtime = new ZombieRuntime(definition, healthMultiplier, speedMultiplier);
            clock = gameClock;
            target = targetPlayer;
            onDied = diedCallback;
            onHit = hitCallback;
            onAttackPlayer = attackCallback;
            spawnUid = spawnId;
            stuck = new StuckDetector();
            animTimer = 0f;
            animFrame = 0;
            flashTimer = 0f;
            active = true;

            gameObject.SetActive(true);
            if (body != null)
            {
                body.position = position;
                body.velocity = Vector2.zero;
            }

            transform.position = new Vector3(position.x, position.y, 0f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
                spriteRenderer.sprite = walkSprites != null && walkSprites.Length > 0 ? walkSprites[0] : null;
            }
        }

        public void Deactivate()
        {
            if (!active)
            {
                return;
            }

            active = false;
            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            runtime = null;
            clock = null;
            target = null;
            onDied = null;
            onHit = null;
            onAttackPlayer = null;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Applies a bullet hit. The hit callback fires for every landed hit (hit reward);
        /// the death callback fires only for the killing hit (kill reward). Calls on an
        /// already deactivated (dead/pooled) zombie are ignored.
        /// </summary>
        public void ApplyHit(float damage, long hitUid)
        {
            if (!active || runtime == null)
            {
                return;
            }

            bool died = runtime.TakeDamage(damage);
            onHit?.Invoke(this, hitUid);
            if (died)
            {
                onDied?.Invoke(this);
                return;
            }

            if (spriteRenderer != null)
            {
                if (flashTimer <= 0f)
                {
                    spriteRenderer.color = flashColor;
                }

                flashTimer = flashSeconds;
            }
        }

        private void Update()
        {
            if (!active || runtime == null || clock == null)
            {
                return;
            }

            if (flashTimer > 0f)
            {
                flashTimer -= clock.UnscaledDeltaTime;
                if (flashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = Color.white;
                }
            }

            float dt = clock.DeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            runtime.Tick(dt);
            if (target == null)
            {
                return;
            }

            Vector2 pos = Position;
            Vector2 toTarget = target.Position - pos;
            float distance = toTarget.magnitude;

            if (distance <= runtime.AttackRange)
            {
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                if (distance > 0.0001f)
                {
                    transform.up = new Vector3(toTarget.x / distance, toTarget.y / distance, 0f);
                }

                UpdateAttackAnimation(dt);
                if (runtime.TryAttack())
                {
                    onAttackPlayer?.Invoke(runtime.AttackDamage);
                }

                return;
            }

            Vector2 dir = distance > 0.0001f ? toTarget / distance : Vector2.right;
            if (body != null)
            {
                body.velocity = dir * runtime.MoveSpeed;
            }

            transform.up = new Vector3(dir.x, dir.y, 0f);
            UpdateWalkAnimation(dt);

            if (stuck == null)
            {
                stuck = new StuckDetector();
            }

            if (stuck.Tick(pos, dt))
            {
                RecoverFromStuck();
            }
        }

        private void RecoverFromStuck()
        {
            if (target == null)
            {
                stuck.Reset();
                return;
            }

            Vector2 playerPos = target.Position;
            for (int r = 0; r < RecoveryRadii.Length; r++)
            {
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f * Mathf.Deg2Rad;
                    Vector2 candidate = playerPos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * RecoveryRadii[r];
                    if (Physics2D.OverlapCircle(candidate, 0.3f) != null)
                    {
                        continue;
                    }

                    if (body != null)
                    {
                        body.position = candidate;
                        body.velocity = Vector2.zero;
                    }

                    transform.position = new Vector3(candidate.x, candidate.y, 0f);
                    stuck.Reset();
                    return;
                }
            }

            stuck.Reset();
        }

        private void UpdateWalkAnimation(float dt)
        {
            if (spriteRenderer == null || walkSprites == null || walkSprites.Length == 0)
            {
                return;
            }

            animTimer += dt;
            if (animTimer >= frameSeconds)
            {
                animTimer -= frameSeconds;
                animFrame = (animFrame + 1) % walkSprites.Length;
            }

            spriteRenderer.sprite = walkSprites[animFrame % walkSprites.Length];
        }

        private void UpdateAttackAnimation(float dt)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (attackSprites == null || attackSprites.Length == 0)
            {
                UpdateWalkAnimation(dt);
                return;
            }

            animTimer += dt;
            if (animTimer >= frameSeconds)
            {
                animTimer -= frameSeconds;
                animFrame = (animFrame + 1) % attackSprites.Length;
            }

            spriteRenderer.sprite = attackSprites[animFrame % attackSprites.Length];
        }
    }
}
