namespace ZombieDoomsday.Gameplay.P0
{
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// P0 playable slice: player movement + rotate-to-aim + shooting, simple zombie chase
    /// and a placeholder HUD. Art, movement and collision are intentionally lightweight;
    /// this is a validation prototype, not the final gameplay architecture.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)]
    public sealed class P0PrototypeRunner : MonoBehaviour
    {
        [Header("P0 art references")]
        [SerializeField] private Sprite playerIdleSprite;
        [SerializeField] private Sprite[] playerWalkSprites;
        [SerializeField] private Sprite[] zombieWalkSprites;
        [SerializeField] private Sprite[] zombieAttackSprites;
        [SerializeField] private Sprite bulletSprite;

        [Header("Sorting orders")]
        [SerializeField] private int playerSortingOrder = 10;
        [SerializeField] private int zombieSortingOrder = 9;
        [SerializeField] private int bulletSortingOrder = 20;

        [Header("HUD")]
        [SerializeField] private P0HudView hud;

        [Header("Placeholder tuning")]
        [SerializeField] private P0CombatTuning tuning = new P0CombatTuning();

        private sealed class ZombieState
        {
            public GameObject GameObject;
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public float Health;
            public float AttackCooldown;
            public float AnimationTime;
        }

        private sealed class BulletState
        {
            public GameObject GameObject;
            public Vector2 Velocity;
            public float Remaining;
        }

        private readonly List<ZombieState> zombies = new List<ZombieState>();
        private readonly List<BulletState> bullets = new List<BulletState>();

        private CompositionRoot root;
        private EventSubscription sessionStartedSubscription;
        private Transform runtimeRoot;
        private GameObject playerObject;
        private SpriteRenderer playerRenderer;
        private Vector2 playerPosition;
        private float playerHealth;
        private int playerAmmo;
        private float fireCooldown;
        private float reloadRemaining;
        private float playerAnimationTime;
        private int roundNumber = 1;
        private bool initialized;

        private void Start()
        {
            root = CompositionRoot.Instance;
            if (root == null || root.Bus == null || root.Session == null || root.Clock == null)
            {
                Debug.LogError("[P0] CompositionRoot is not available; P0 prototype disabled.");
                enabled = false;
                return;
            }

            if (tuning == null)
            {
                tuning = new P0CombatTuning();
            }

            if (!ValidateArtReferences())
            {
                enabled = false;
                return;
            }

            runtimeRoot = new GameObject("P0 Runtime").transform;
            sessionStartedSubscription = root.Bus.Subscribe<SessionStarted>(OnSessionStarted);
            ResetWorld();
            initialized = true;
        }

        private void OnDestroy()
        {
            if (sessionStartedSubscription != null)
            {
                sessionStartedSubscription.Dispose();
                sessionStartedSubscription = null;
            }

            DestroyWorldObjects();
            if (runtimeRoot != null)
            {
                Destroy(runtimeRoot.gameObject);
                runtimeRoot = null;
            }
        }

        private bool ValidateArtReferences()
        {
            if (playerIdleSprite == null || bulletSprite == null
                || playerWalkSprites == null || playerWalkSprites.Length == 0
                || zombieWalkSprites == null || zombieWalkSprites.Length == 0)
            {
                Debug.LogError("[P0] P0 art references are not wired; run ZombieDoomsday/Bootstrap/Generate Scene And Configs.");
                return false;
            }

            if (hud == null)
            {
                Debug.LogWarning("[P0] HUD reference is missing; gameplay will run without the P0 HUD.");
            }

            return true;
        }

        private void OnSessionStarted(SessionStarted evt)
        {
            if (initialized)
            {
                ResetWorld();
            }
        }

        private void ResetWorld()
        {
            DestroyWorldObjects();

            playerHealth = tuning.playerMaxHealth;
            playerAmmo = tuning.magazineSize;
            fireCooldown = 0f;
            reloadRemaining = 0f;
            playerAnimationTime = 0f;
            roundNumber = 1;
            playerPosition = P0PrototypeLayout.PlayerStart;

            playerObject = new GameObject("P0 Player");
            playerObject.transform.SetParent(runtimeRoot, false);
            playerObject.transform.position = new Vector3(playerPosition.x, playerPosition.y, 0f);
            playerRenderer = playerObject.AddComponent<SpriteRenderer>();
            playerRenderer.sprite = playerIdleSprite;
            playerRenderer.sortingOrder = playerSortingOrder;

            SpawnZombies();
            UpdateHud();
        }

        private void SpawnZombies()
        {
            int count = Mathf.Max(0, tuning.zombieCount);
            for (int i = 0; i < count; i++)
            {
                Vector2 spawn = P0PrototypeLayout.ZombieSpawns[i % P0PrototypeLayout.ZombieSpawns.Length];
                SpawnZombie(spawn);
            }
        }

        private void SpawnZombie(Vector2 position)
        {
            var zombieObject = new GameObject("P0 Zombie");
            zombieObject.transform.SetParent(runtimeRoot, false);
            var renderer = zombieObject.AddComponent<SpriteRenderer>();
            renderer.sprite = zombieWalkSprites[0];
            renderer.sortingOrder = zombieSortingOrder;

            var state = new ZombieState
            {
                GameObject = zombieObject,
                Renderer = renderer,
                Position = ClampToRoom(position, tuning.zombieRadius),
                Health = tuning.zombieMaxHealth,
                AttackCooldown = 0f,
                AnimationTime = 0f,
            };
            zombieObject.transform.position = new Vector3(state.Position.x, state.Position.y, 0f);
            zombies.Add(state);
        }

        private void Update()
        {
            if (!initialized || root == null || root.Session == null || root.Clock == null)
            {
                return;
            }

            if (root.Session.CurrentPhase != SessionPhase.Running)
            {
                return;
            }

            float dt = root.Clock.DeltaTime;
            if (dt <= 0f)
            {
                return;
            }

            InputSnapshot input = root.CurrentInput;

            UpdatePlayer(input, dt);
            UpdateBullets(dt);
            UpdateZombies(dt);
            UpdateHud();
        }

        private void UpdatePlayer(InputSnapshot input, float dt)
        {
            Vector2 move = input.Move;
            bool moving = move.sqrMagnitude > 0.0001f;

            if (moving)
            {
                playerPosition += move * tuning.playerMoveSpeed * dt;
                playerPosition = ClampToRoom(playerPosition, tuning.playerRadius);
                playerObject.transform.position = new Vector3(playerPosition.x, playerPosition.y, 0f);
            }

            Vector2 aimPoint = new Vector2(input.AimWorld.x, input.AimWorld.y);
            Vector2 aimDirection = aimPoint - playerPosition;
            bool hasAim = aimDirection.sqrMagnitude > 0.0001f;

            if (hasAim)
            {
                aimDirection.Normalize();
                playerObject.transform.up = new Vector3(aimDirection.x, aimDirection.y, 0f);
            }
            else
            {
                Vector3 up = playerObject.transform.up;
                aimDirection = new Vector2(up.x, up.y).normalized;
            }

            UpdatePlayerAnimation(moving, dt);

            fireCooldown = Mathf.Max(0f, fireCooldown - dt);

            if (reloadRemaining > 0f)
            {
                reloadRemaining -= dt;
                if (reloadRemaining <= 0f)
                {
                    reloadRemaining = 0f;
                    playerAmmo = tuning.magazineSize;
                }

                return;
            }

            if (playerAmmo <= 0)
            {
                reloadRemaining = tuning.reloadSeconds;
                return;
            }

            if (input.ReloadPressed && playerAmmo < tuning.magazineSize)
            {
                reloadRemaining = tuning.reloadSeconds;
                return;
            }

            if (input.FireHeld && fireCooldown <= 0f)
            {
                FireBullet(aimDirection);
                playerAmmo--;
                fireCooldown = tuning.fireInterval;

                if (playerAmmo <= 0)
                {
                    reloadRemaining = tuning.reloadSeconds;
                }
            }
        }

        private void UpdatePlayerAnimation(bool moving, float dt)
        {
            if (moving)
            {
                playerAnimationTime += dt;
                int frame = Mathf.FloorToInt(playerAnimationTime * tuning.walkAnimationFps) % playerWalkSprites.Length;
                playerRenderer.sprite = playerWalkSprites[frame];
                return;
            }

            playerAnimationTime = 0f;
            playerRenderer.sprite = playerIdleSprite;
        }

        private void FireBullet(Vector2 direction)
        {
            var bulletObject = new GameObject("P0 Bullet");
            bulletObject.transform.SetParent(runtimeRoot, false);
            var renderer = bulletObject.AddComponent<SpriteRenderer>();
            renderer.sprite = bulletSprite;
            renderer.sortingOrder = bulletSortingOrder;

            Vector2 position = playerPosition + direction * tuning.bulletSpawnOffset;
            bulletObject.transform.position = new Vector3(position.x, position.y, 0f);
            bulletObject.transform.up = new Vector3(direction.x, direction.y, 0f);

            bullets.Add(new BulletState
            {
                GameObject = bulletObject,
                Velocity = direction * tuning.bulletSpeed,
                Remaining = tuning.bulletLifetime,
            });
        }

        private void UpdateBullets(float dt)
        {
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                BulletState bullet = bullets[i];
                bullet.Remaining -= dt;
                if (bullet.Remaining <= 0f)
                {
                    RemoveBullet(i);
                    continue;
                }

                Vector2 current = bullet.GameObject.transform.position;
                Vector2 next = current + bullet.Velocity * dt;
                if (!P0PrototypeLayout.InteriorBounds.Contains(next))
                {
                    RemoveBullet(i);
                    continue;
                }

                bool hit = false;
                for (int z = zombies.Count - 1; z >= 0; z--)
                {
                    if (BulletHitsZombie(next, zombies[z].Position))
                    {
                        DamageZombie(z, tuning.bulletDamage);
                        hit = true;
                        break;
                    }
                }

                if (hit)
                {
                    RemoveBullet(i);
                    continue;
                }

                bullet.GameObject.transform.position = new Vector3(next.x, next.y, 0f);
            }
        }

        private bool BulletHitsZombie(Vector2 bulletPosition, Vector2 zombiePosition)
        {
            float radius = tuning.bulletRadius + tuning.zombieRadius;
            return (bulletPosition - zombiePosition).sqrMagnitude <= radius * radius;
        }

        private void UpdateZombies(float dt)
        {
            for (int i = zombies.Count - 1; i >= 0; i--)
            {
                if (root.Session.CurrentPhase != SessionPhase.Running)
                {
                    return;
                }

                ZombieState zombie = zombies[i];
                Vector2 toPlayer = playerPosition - zombie.Position;
                float distance = toPlayer.magnitude;

                if (distance > 0.0001f)
                {
                    Vector2 direction = toPlayer / distance;
                    zombie.GameObject.transform.up = new Vector3(direction.x, direction.y, 0f);
                }

                zombie.AnimationTime += dt;

                if (distance <= tuning.zombieAttackRange)
                {
                    AnimateZombie(zombie, zombieAttackSprites, tuning.attackAnimationFps);

                    if (zombie.AttackCooldown <= 0f)
                    {
                        DamagePlayer(tuning.zombieDamage);
                        zombie.AttackCooldown = tuning.zombieAttackInterval;
                    }

                    zombie.AttackCooldown -= dt;
                    continue;
                }

                Vector2 moveDirection = distance > 0.0001f ? toPlayer / distance : Vector2.zero;
                zombie.Position = ClampToRoom(zombie.Position + moveDirection * tuning.zombieMoveSpeed * dt, tuning.zombieRadius);
                zombie.GameObject.transform.position = new Vector3(zombie.Position.x, zombie.Position.y, 0f);
                zombie.AttackCooldown = 0f;
                AnimateZombie(zombie, zombieWalkSprites, tuning.walkAnimationFps);
            }
        }

        private static void AnimateZombie(ZombieState zombie, Sprite[] sprites, float framesPerSecond)
        {
            if (sprites == null || sprites.Length == 0)
            {
                return;
            }

            int frame = Mathf.FloorToInt(zombie.AnimationTime * framesPerSecond) % sprites.Length;
            zombie.Renderer.sprite = sprites[frame];
        }

        private void DamageZombie(int index, float amount)
        {
            ZombieState zombie = zombies[index];
            zombie.Health -= amount;
            if (zombie.Health > 0f)
            {
                return;
            }

            if (zombie.GameObject != null)
            {
                zombie.GameObject.SetActive(false);
                Destroy(zombie.GameObject);
            }

            zombies.RemoveAt(index);
        }

        private void DamagePlayer(float amount)
        {
            if (root.Session.CurrentPhase != SessionPhase.Running)
            {
                return;
            }

            playerHealth = Mathf.Max(0f, playerHealth - amount);
            if (playerHealth <= 0f)
            {
                root.Session.EndSession("p0-player-died");
            }
        }

        private void UpdateHud()
        {
            if (hud == null)
            {
                return;
            }

            hud.SetRound(roundNumber);
            hud.SetHealth(Mathf.CeilToInt(playerHealth), Mathf.CeilToInt(tuning.playerMaxHealth));
            hud.SetAmmo(playerAmmo, tuning.magazineSize);
            hud.SetWeapon("PISTOL");
        }

        private static Vector2 ClampToRoom(Vector2 position, float radius)
        {
            Rect bounds = P0PrototypeLayout.InteriorBounds;
            position.x = Mathf.Clamp(position.x, bounds.xMin + radius, bounds.xMax - radius);
            position.y = Mathf.Clamp(position.y, bounds.yMin + radius, bounds.yMax - radius);
            return position;
        }

        private void RemoveBullet(int index)
        {
            BulletState bullet = bullets[index];
            if (bullet.GameObject != null)
            {
                bullet.GameObject.SetActive(false);
                Destroy(bullet.GameObject);
            }

            bullets.RemoveAt(index);
        }

        private void DestroyWorldObjects()
        {
            for (int i = 0; i < zombies.Count; i++)
            {
                if (zombies[i].GameObject != null)
                {
                    zombies[i].GameObject.SetActive(false);
                    Destroy(zombies[i].GameObject);
                }
            }

            zombies.Clear();

            for (int i = 0; i < bullets.Count; i++)
            {
                if (bullets[i].GameObject != null)
                {
                    bullets[i].GameObject.SetActive(false);
                    Destroy(bullets[i].GameObject);
                }
            }

            bullets.Clear();

            if (playerObject != null)
            {
                playerObject.SetActive(false);
                Destroy(playerObject);
                playerObject = null;
                playerRenderer = null;
            }
        }
    }
}
