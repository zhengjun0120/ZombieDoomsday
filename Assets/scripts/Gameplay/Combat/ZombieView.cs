// @trace DR-52 DR-53 DR-54 DR-56 DR-66 DR-108 DR-109 DR-114 DR-116 DR-117 DR-118 DR-119 DR-120 FR-04-01 FR-04-03 FR-04-04 FR-04-07 FR-04-06 FR-14-02 FR-14-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Audio;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;
    using ZombieDoomsday.Gameplay.Navigation;
    using ZombieDoomsday.Gameplay.Zombies;

    public enum ZombieMode
    {
        Tearing,
        Moving,
        Attacking
    }

    /// <summary>
    /// Zombie presentation + physics body.
    /// Spawns outside a hatch: while its boards stand it stays outside in Tearing mode
    /// (tearing planks, never treated as stuck). Once the hatch opens it follows a smoothed
    /// grid route through doors/hatches: A* cell centres are string-pulled into straight
    /// clear lines and diagonal shortcuts (NavigationPathSmoother) so it detours around
    /// walls instead of walking a rigged staircase or straight into obstacles; when the
    /// target stands on blocked/unreachable cells it routes to the reachable cell nearest
    /// the target and waits there. Collision volumes stay active between zombies: moving
    /// zombies steer around each other with CrowdAvoidance (queue / slide instead of
    /// grinding), and a zombie blocked by the crowd never triggers the stuck teleport.
    /// Facing rotation is applied to a child "Visual" object
    /// (never the Rigidbody2D root, which breaks interpolation / is blocked by freezeRotation).
    /// Rules live in ZombieRuntime, board state in HatchBoardRuntime, pathfinding in
    /// NavigationGrid/AStarPathfinder/NavigationPathSmoother.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZombieView : MonoBehaviour, IZombieAttackHost
    {
        private const float TearArriveDistance = 0.12f;
        private const float WaypointArriveDistance = 0.1f;
        private const float PathClearance = NavigationPathSmoother.DefaultClearance;
        private const float TearCrowdReachDistance = HatchTearSlots.CrowdReachDistance;
        private const float TearCrowdRadius = HatchTearSlots.CrowdRadius;
        private const float StuckCrowdRadius = 0.75f;
        private const int DirectionCount = CharacterVisualMath.UniqueDirectionCount;
        private const int WalkFramesPerDirection = 6;
        private const int AttackFramesPerDirection = 3;

        // Active zombies keep their real collision volumes (they push each other again).
        // This list only feeds crowd steering / stuck checks so they queue and slide around
        // each other instead of grinding into a jam, especially through one-cell doorways.
        private static readonly List<ZombieView> ActiveViews = new List<ZombieView>();

        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Child that carries the sprite; only this child is rotated to face movement. Auto-created at runtime for legacy prefabs.")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private Sprite[] attackSprites;
        [Header("Directional character sheets (5 unique views, mirrored for the west half)")]
        [SerializeField] private Sprite[] normalWalkSprites;
        [SerializeField] private Sprite[] normalAttackSprites;
        [SerializeField] private Sprite[] mutantWalkSprites;
        [SerializeField] private Sprite[] mutantAttackSprites;
        [SerializeField] private Sprite[] exploderWalkSprites;
        [SerializeField] private Sprite[] exploderAttackSprites;
        [SerializeField] private Sprite[] bossWalkSprites;
        [SerializeField] private Sprite[] bossAttackSprites;
        [SerializeField] private Sprite[] bossRangedSprites;
        [SerializeField] private Sprite[] bossDashSprites;
        [SerializeField] private Sprite[] bossChargeSprites;
        [SerializeField] private float frameSeconds = 0.14f;
        [SerializeField] private float flashSeconds = 0.08f;
        [SerializeField] private Color flashColor = Color.white;
        [Tooltip("Fallback tint for legacy prefabs without exploder sheets.")]
        [SerializeField] private Color exploderPlaceholderColor = new Color(1f, 0.42f, 0.12f, 1f);
        [Tooltip("Fallback tint for legacy prefabs without boss sheets.")]
        [SerializeField] private Color bossPlaceholderColor = new Color(0.78f, 0.16f, 0.72f, 1f);
        [Tooltip("Tint the boss pulses to while charging its explosion skill.")]
        [SerializeField] private Color bossChargeColor = new Color(1f, 0.38f, 0.22f, 1f);
        [SerializeField] private float repathInterval = 0.25f;

        private readonly List<Vector2> path = new List<Vector2>();
        private readonly List<Vector2> rawPath = new List<Vector2>();
        private readonly List<Vector2> rawPoints = new List<Vector2>();
        private readonly List<Vector2> neighborPositions = new List<Vector2>();
        private ZombieRuntime runtime;
        private IGameClock clock;
        private PlayerView target;
        private Action<ZombieView> onDamaged;
        private Action<float> onAttackPlayer;
        private Action<Vector2, Vector2, float, float, float> onFireProjectile;
        private Action<Vector2, float, float> onBossExplode;
        private IZombieMechanic attackMechanic;
        private BossZombieSkills bossSkills;
        private Vector2 bossDashDirection = Vector2.right;
        private Vector2 bossLastDashPos;
        private float bossDashBlockedTimer;
        private float bossDashFxTimer;
        private float bossChargePulse;
        private bool bossCharging;
        private StuckDetector stuck;
        private HatchBoardRuntime hatch;
        private NavigationGrid grid;
        private Vector2 tearPosition;
        private Vector2 hatchOutward;
        private long spawnUid;
        private string hatchId = "";
        private int tearSlot;
        private float animTimer;
        private int animFrame;
        private bool directionalSprites;
        private Sprite[] activeWalkSprites;
        private Sprite[] activeAttackSprites;
        private Vector2 facingDirection = Vector2.down;
        internal Material HitMaterial { get; set; }
        internal bool IsMutant { get; private set; }
        public bool IsExploder { get; private set; }
        internal CombatSounds Sounds { get; set; }
        public bool IsBoss { get; private set; }
        /// <summary>True when this zombie is part of the round alive count (death decrements the round).</summary>
        public bool CountsTowardRound { get; private set; }
        public BossSkillState BossSkill => bossSkills != null ? bossSkills.State : BossSkillState.None;
        private Material normalMaterial;
        private Color activeSpriteColor = Color.white;
        private Vector3 baseVisualScale = Vector3.zero;
        private CircleCollider2D circleCollider;
        private float baseColliderRadius = -1f;
        private float flashTimer;
        private int pathIndex;
        private int lastGridVersion = -1;
        private float repathTimer;
        private bool loggedRouteFallback;
        private bool active;
        private Collider2D bodyCollider;
        private ZombieMode mode = ZombieMode.Moving;

        public bool IsActive => active;
        public bool IsAlive => active && runtime != null && !runtime.IsDead;
        public long SpawnUid => spawnUid;
        public string HatchId => hatchId;
        public int TearSlot => tearSlot;
        public ZombieMode Mode => mode;
        public bool IsTearing => mode == ZombieMode.Tearing;
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;
        public int KillScore => runtime != null ? runtime.KillScore : 0;
        public int KillGold => runtime != null ? runtime.KillGold : 0;
        public float TearSecondsPerPlank => runtime != null ? runtime.TearSecondsPerPlank : 0f;
        public float ExplosionRadius => runtime != null ? runtime.Definition.ExplosionRadius : 0f;
        public float ExplosionDamage => runtime != null ? runtime.Definition.ExplosionDamage : 0f;
        public float BodyScale => runtime != null ? runtime.Definition.BodyScale : 1f;

        public void Activate(
            ZombieDefinition definition,
            float healthMultiplier,
            float speedMultiplier,
            Vector2 position,
            Vector2 tearSpot,
            HatchBoardRuntime boardRuntime,
            NavigationGrid navigationGrid,
            long spawnId,
            string assignedHatchId,
            int assignedTearSlot,
            PlayerView targetPlayer,
            IGameClock gameClock,
            Action<ZombieView> damageCallback,
            Action<float> attackCallback,
            Action<Vector2, Vector2, float, float, float> fireProjectileCallback = null,
            Action<Vector2, float, float> bossExplodeCallback = null,
            bool countsTowardRound = true)
        {
            EnsureVisualRoot();
            runtime = new ZombieRuntime(definition, healthMultiplier, speedMultiplier);
            attackMechanic = ZombieMechanicRegistry.Resolve(definition.Mechanic);
            clock = gameClock;
            target = targetPlayer;
            onDamaged = damageCallback;
            onAttackPlayer = attackCallback;
            onFireProjectile = fireProjectileCallback;
            onBossExplode = bossExplodeCallback;
            spawnUid = spawnId;
            CountsTowardRound = countsTowardRound;
            hatchId = assignedHatchId ?? "";
            tearSlot = assignedTearSlot;
            tearPosition = tearSpot;
            hatch = boardRuntime;
            grid = navigationGrid;
            hatchOutward = ResolveHatchOutward(hatch, grid);
            path.Clear();
            rawPath.Clear();
            rawPoints.Clear();
            pathIndex = 0;
            lastGridVersion = -1;
            repathTimer = (spawnId % 7) * 0.02f;
            loggedRouteFallback = false;
            mode = hatch != null && !hatch.IsOpen ? ZombieMode.Tearing : ZombieMode.Moving;
            stuck = new StuckDetector();
            animTimer = 0f;
            animFrame = 0;
            flashTimer = 0f;
            active = true;
            facingDirection = Vector2.down;
            bool exploder = definition.Mechanic == ZombieMechanicKind.Exploder;
            IsExploder = exploder;
            bool boss = definition.Mechanic == ZombieMechanicKind.Boss;
            IsBoss = boss;
            bossSkills = boss ? new BossZombieSkills(definition.Boss) : null;
            bossCharging = false;
            bossChargePulse = 0f;
            bossDashBlockedTimer = 0f;
            bossDashFxTimer = 0f;
            bool mutant = !exploder && !boss && string.Equals(definition.Id, "zombie.mutant", StringComparison.OrdinalIgnoreCase);
            IsMutant = mutant;
            Sprite[] directionalWalk = mutant ? mutantWalkSprites : normalWalkSprites;
            Sprite[] directionalAttack = mutant ? mutantAttackSprites : normalAttackSprites;
            if (boss || exploder)
            {
                directionalWalk = boss ? bossWalkSprites : exploderWalkSprites;
                directionalAttack = boss ? bossAttackSprites : exploderAttackSprites;
            }
            directionalSprites = directionalWalk != null && directionalAttack != null
                && directionalWalk.Length >= DirectionCount * WalkFramesPerDirection
                && directionalAttack.Length >= DirectionCount * AttackFramesPerDirection;
            bool placeholderArt = (boss || exploder) && !directionalSprites;
            activeWalkSprites = placeholderArt ? null : (directionalSprites ? directionalWalk : walkSprites);
            activeAttackSprites = placeholderArt ? null : (directionalSprites ? directionalAttack : attackSprites);
            ApplyBodyScale(definition.BodyScale <= 0f ? 1f : definition.BodyScale, placeholderArt);

            gameObject.SetActive(true);
            if (body != null)
            {
                body.position = position;
                body.velocity = Vector2.zero;
            }

            transform.position = new Vector3(position.x, position.y, 0f);
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
            }

            if (spriteRenderer != null)
            {
                if (normalMaterial == null) normalMaterial = spriteRenderer.sharedMaterial;
                spriteRenderer.sharedMaterial = normalMaterial;
                activeSpriteColor = Color.white;
                if (placeholderArt)
                {
                    // Placeholder art: the prefab's built-in Sprites/Default material plus a
                    // runtime square sprite (orange for exploders, purple for the boss) scaled
                    // by BodyScale in ApplyBodyScale.
                    spriteRenderer.flipX = false;
                    spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                    activeSpriteColor = exploder ? exploderPlaceholderColor : bossPlaceholderColor;
                }
                else if (directionalSprites)
                {
                    ApplyDirectionalSprite(activeWalkSprites, WalkFramesPerDirection, 0);
                }
                else
                {
                    spriteRenderer.flipX = false;
                    spriteRenderer.sprite = walkSprites != null && walkSprites.Length > 0 ? walkSprites[0] : null;
                }

                spriteRenderer.color = activeSpriteColor;
            }

            RegisterActiveZombie();
        }

        private void Awake()
        {
            EnsureVisualRoot();
            CacheBaseBodyMetrics();
        }

        /// <summary>Remembers the prefab's normal body size so pooled zombies can switch between normal and scaled kinds.</summary>
        private void CacheBaseBodyMetrics()
        {
            if (visualRoot != null && baseVisualScale == Vector3.zero)
            {
                baseVisualScale = visualRoot.localScale;
            }

            if (circleCollider == null)
            {
                circleCollider = GetComponent<CircleCollider2D>();
            }

            if (circleCollider != null && baseColliderRadius <= 0f)
            {
                baseColliderRadius = circleCollider.radius;
            }
        }

        private void ApplyBodyScale(float scale, bool placeholderArt)
        {
            CacheBaseBodyMetrics();
            if (visualRoot != null)
            {
                if (placeholderArt)
                {
                    // The placeholder square is 1x1 world unit; match the normal zombie frame
                    // footprint (24x32 px at 16 PPU = 1.5 x 2) times the body scale.
                    visualRoot.localScale = new Vector3(1.5f * scale, 2f * scale, 1f);
                }
                else
                {
                    // Boss sheets use 48 rows for the same world height as a 32-row zombie.
                    float artScale = IsBoss ? 32f / 48f : 1f;
                    visualRoot.localScale = baseVisualScale * (scale * artScale);
                }
            }

            if (circleCollider != null)
            {
                circleCollider.radius = baseColliderRadius * scale;
            }
        }

        /// <summary>
        /// Guarantees a child "Visual" owns the sprite so facing rotation never touches the
        /// Rigidbody2D root. Legacy prefabs (sprite on the root) get one created on the fly.
        /// </summary>
        private void EnsureVisualRoot()
        {
            if (visualRoot == null)
            {
                Transform existing = transform.Find("Visual");
                if (existing != null)
                {
                    visualRoot = existing;
                }
            }

            if (visualRoot == null && spriteRenderer != null && spriteRenderer.transform == transform)
            {
                var visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(transform, false);
                visualGo.transform.localPosition = Vector3.zero;
                visualGo.transform.localRotation = Quaternion.identity;
                var visualRenderer = visualGo.AddComponent<SpriteRenderer>();
                visualRenderer.sprite = spriteRenderer.sprite;
                visualRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
                visualRenderer.sortingOrder = spriteRenderer.sortingOrder;
                visualRenderer.color = spriteRenderer.color;
                spriteRenderer.enabled = false;
                spriteRenderer = visualRenderer;
                visualRoot = visualGo.transform;
            }
        }

        private static Vector2 ResolveHatchOutward(HatchBoardRuntime hatch, NavigationGrid navigation)
        {
            if (hatch == null || navigation == null)
            {
                return Vector2.zero;
            }

            Vector2 exitCenter = navigation.CellCenter(hatch.Definition.ExitCell.x, hatch.Definition.ExitCell.y);
            Vector2 delta = hatch.Definition.SpawnPosition - exitCenter;
            if (delta.sqrMagnitude <= 0.0001f)
            {
                return Vector2.zero;
            }

            return Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? new Vector2(delta.x >= 0f ? 1f : -1f, 0f)
                : new Vector2(0f, delta.y >= 0f ? 1f : -1f);
        }

        private void RegisterActiveZombie()
        {
            if (bodyCollider == null)
            {
                bodyCollider = GetComponent<Collider2D>();
            }

            if (!ActiveViews.Contains(this))
            {
                ActiveViews.Add(this);
            }
        }

        private void UnregisterActiveZombie()
        {
            ActiveViews.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveViews.Remove(this);
        }

        public void Deactivate()
        {
            if (!active)
            {
                return;
            }

            active = false;
            Sounds?.Silence(this);
            UnregisterActiveZombie();
            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            runtime = null;
            clock = null;
            target = null;
            hatch = null;
            grid = null;
            hatchOutward = Vector2.zero;
            hatchId = "";
            tearSlot = 0;
            path.Clear();
            rawPath.Clear();
            rawPoints.Clear();
            pathIndex = 0;
            onDamaged = null;
            onAttackPlayer = null;
            onFireProjectile = null;
            onBossExplode = null;
            attackMechanic = null;
            bossSkills = null;
            IsExploder = false;
            IsBoss = false;
            bossCharging = false;
            bossChargePulse = 0f;
            bossDashBlockedTimer = 0f;
            bossDashFxTimer = 0f;
            bossDashDirection = Vector2.right;
            CountsTowardRound = false;
            gameObject.SetActive(false);
        }

        /// <summary>Report each damaging hit once, including the final hit before the view is pooled.</summary>
        public void ApplyHit(float damage)
        {
            if (!IsAlive || !(damage > 0f)) return;

            bool died = runtime.TakeDamage(damage);
            onDamaged?.Invoke(this);
            if (died) return;

            if (spriteRenderer != null)
            {
                if (flashTimer <= 0f)
                {
                    if (HitMaterial != null) spriteRenderer.sharedMaterial = HitMaterial;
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
                flashTimer -= clock.DeltaTime;
                if (flashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.sharedMaterial = normalMaterial;
                    spriteRenderer.color = activeSpriteColor;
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

            if (mode == ZombieMode.Tearing)
            {
                UpdateTearing(dt);
                return;
            }

            UpdateChase(dt);
        }

        // ------------------------------------------------------------ facing

        /// <summary>
        /// Selects the hand-drawn compass view. The directional sheet must never be rotated
        /// as a whole, otherwise a 3/4 character becomes horizontal ("crawling"). Legacy
        /// single-sheet setups still rotate their visual child as before.
        /// </summary>
        private void ApplyFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            direction.Normalize();
            facingDirection = direction;
            // Both directional art and fallback squares stay upright.
            if (directionalSprites || IsExploder || IsBoss)
            {
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.identity;
                }

                return;
            }

            var rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(direction.x, direction.y, 0f));
            if (visualRoot != null)
            {
                visualRoot.localRotation = rotation;
            }
            else if (body == null)
            {
                transform.rotation = rotation;
            }
        }

        // ------------------------------------------------------------ outside: tear boards

        private void UpdateTearing(float dt)
        {
            if (hatch == null || hatch.IsOpen)
            {
                mode = ZombieMode.Moving;
                repathTimer = 0f;
                lastGridVersion = -1;
                return;
            }

            Vector2 pos = Position;
            Vector2 toSpot = tearPosition - pos;
            float distance = toSpot.magnitude;

            // More zombies than tear slots can crowd one hatch: when the assigned spot is
            // already taken by another body, stop at arm's reach and tear from there instead
            // of pushing into the crowd forever (collision volumes are active again).
            bool crowdedAtSpot = distance > TearArriveDistance
                && distance <= TearCrowdReachDistance
                && HasOtherZombieWithin(pos, TearCrowdRadius);

            if (distance > TearArriveDistance && !crowdedAtSpot)
            {
                Vector2 dir = toSpot / distance;
                if (body != null)
                {
                    body.velocity = dir * runtime.MoveSpeed;
                }

                ApplyFacing(dir);
                UpdateWalkAnimation(dt);
                return;
            }

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            if (grid != null && hatch != null)
            {
                Vector2 exitPos = grid.CellCenter(hatch.Definition.ExitCell.x, hatch.Definition.ExitCell.y);
                Vector2 toHatch = exitPos - pos;
                if (toHatch.sqrMagnitude > 0.0001f)
                {
                    ApplyFacing(toHatch.normalized);
                }
            }

            UpdateAttackAnimation(dt);
            hatch.AddTear(dt, runtime.TearSecondsPerPlank);
        }

        /// <summary>True while the zombie is still on the outward (spawn pocket) side of its hatch.</summary>
        private bool IsOutsideHatch(Vector2 pos)
        {
            if (hatch == null || grid == null || hatchOutward.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            Vector2 exitCenter = grid.CellCenter(hatch.Definition.ExitCell.x, hatch.Definition.ExitCell.y);
            return Vector2.Dot(pos - exitCenter, hatchOutward) > 0.2f;
        }

        // ------------------------------------------------------------ inside: route follow + attack

        private void UpdateChase(float dt)
        {
            Vector2 pos = Position;
            Vector2 playerPos = target.Position;
            Vector2 toPlayer = playerPos - pos;
            float distance = toPlayer.magnitude;

            // Boss skills (ranged mode / dash / explode) take over the frame while active;
            // between skills the normal melee chase below runs unchanged.
            if (bossSkills != null && UpdateBossSkills(dt, pos, playerPos, distance))
            {
                return;
            }

            // Stop/attack distances come from the zombie kind's mechanic strategy (melee stops
            // at its attack range, ranged stops at its preferred shooting distance).
            float stopDistance = attackMechanic != null ? attackMechanic.StopDistance(runtime.Definition) : runtime.AttackRange;
            float maxAttackDistance = attackMechanic != null ? attackMechanic.MaxAttackDistance(runtime.Definition) : runtime.AttackRange;
            if (stopDistance > maxAttackDistance)
            {
                stopDistance = maxAttackDistance;
            }

            if (distance <= stopDistance && distance <= maxAttackDistance
                && (attackMechanic == null || attackMechanic.CanEngage(runtime.Definition, this)))
            {
                mode = ZombieMode.Attacking;
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                ApplyFacing(toPlayer);
                UpdateAttackAnimation(dt);
                if (attackMechanic != null)
                {
                    attackMechanic.TryAttack(runtime.Definition, runtime, this);
                }

                if (stuck != null)
                {
                    stuck.Reset();
                }

                return;
            }

            mode = ZombieMode.Moving;

            // A repaired hatch may close again before this zombie got past it.
            if (hatch != null && !hatch.IsOpen && IsOutsideHatch(pos))
            {
                mode = ZombieMode.Tearing;
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                return;
            }

            Vector2 moveDirection = Vector2.zero;
            bool hasRoute = false;

            if (grid != null)
            {
                repathTimer -= dt;
                if (lastGridVersion != grid.Version || repathTimer <= 0f)
                {
                    Repath(pos, playerPos);
                }

                if (pathIndex < path.Count)
                {
                    Vector2 waypoint = path[pathIndex];
                    Vector2 toPoint = waypoint - pos;
                    float pointDistance = toPoint.magnitude;
                    if (pointDistance <= WaypointArriveDistance)
                    {
                        pathIndex++;
                        if (pathIndex < path.Count)
                        {
                            Vector2 toNext = path[pathIndex] - pos;
                            float nextDistance = toNext.magnitude;
                            if (nextDistance > 0.0001f)
                            {
                                moveDirection = toNext / nextDistance;
                                hasRoute = true;
                            }
                        }
                    }
                    else
                    {
                        moveDirection = toPoint / pointDistance;
                        hasRoute = true;
                    }
                }
            }
            else
            {
                // No navigation grid (legacy/test setups): direct chase.
                moveDirection = distance > 0.0001f ? toPlayer / distance : Vector2.zero;
                hasRoute = moveDirection.sqrMagnitude > 0.0001f;
            }

            if (hasRoute)
            {
                moveDirection = SteerAroundCrowd(moveDirection, pos);
                hasRoute = moveDirection.sqrMagnitude > 0.000001f;
            }

            if (body != null)
            {
                body.velocity = hasRoute ? moveDirection * runtime.MoveSpeed : Vector2.zero;
            }

            ApplyFacing(hasRoute ? moveDirection : toPlayer);
            if (hasRoute)
            {
                UpdateWalkAnimation(dt);
            }
            else if (spriteRenderer != null)
            {
                animFrame = 0;
                animTimer = 0f;
                if (directionalSprites)
                {
                    ApplyDirectionalSprite(activeWalkSprites, WalkFramesPerDirection, 0);
                }
                else if (walkSprites != null && walkSprites.Length > 0)
                {
                    spriteRenderer.sprite = walkSprites[0];
                }
            }

            if (stuck == null)
            {
                stuck = new StuckDetector();
            }

            if (hasRoute)
            {
                if (stuck.Tick(pos, dt))
                {
                    if (IsBlockedByZombieAhead(pos, moveDirection))
                    {
                        // Wedged behind the crowd, not against geometry: never teleport out
                        // of a queue. Wait for a gap and repath once it opens.
                        stuck.Reset();
                        repathTimer = 0f;
                    }
                    else
                    {
                        RecoverFromStuck();
                    }
                }
            }
            else
            {
                // Waiting on the reachable cell closest to an unreachable target (or queued
                // behind other zombies) is not being stuck; a grid change (door opening etc.)
                // triggers a fresh repath.
                stuck.Reset();
            }
        }

        // ------------------------------------------------------------ boss skills

        /// <summary>
        /// Runs the boss skill state machine for this frame. Returns true when a skill owns
        /// the frame (ranged mode / dash / explosion charge) and the default melee chase must
        /// be skipped; returns false to fall through to the normal melee chase.
        /// </summary>
        private bool UpdateBossSkills(float dt, Vector2 pos, Vector2 playerPos, float distance)
        {
            BossSkillState previous = bossSkills.State;
            bool hasLineOfSight = grid == null || (target != null && NavigationPathSmoother.HasClearLine(grid, pos, playerPos, 0f));
            BossSkillState state = bossSkills.Tick(dt, distance, hasLineOfSight);

            if (bossSkills.ConsumeExplosionTrigger())
            {
                TriggerBossExplosion(pos);
            }

            if (state != BossSkillState.Explode && bossCharging)
            {
                Sounds?.Silence(this);
                bossCharging = false;
                SetBossTint(directionalSprites ? Color.white : bossPlaceholderColor);
            }

            switch (state)
            {
                case BossSkillState.Ranged:
                    UpdateBossRanged(dt, pos, playerPos, distance, hasLineOfSight);
                    return true;
                case BossSkillState.Dash:
                    if (previous != BossSkillState.Dash)
                    {
                        BeginBossDash(pos, playerPos);
                        Sounds?.Play(Cue.Dash);
                    }

                    UpdateBossDash(dt, pos, playerPos);
                    return true;
                case BossSkillState.Explode:
                    if (previous != BossSkillState.Explode)
                    {
                        bossChargePulse = 0f;
                        Sounds?.Charge(this, runtime.Definition.Boss.Explode.ChargeSeconds);
                    }

                    UpdateBossExplodeCharge(dt, pos, playerPos);
                    return true;
                default:
                    return false;
            }
        }

        private void UpdateBossRanged(float dt, Vector2 pos, Vector2 playerPos, float distance, bool hasLineOfSight)
        {
            BossRangedSkillDefinition ranged = runtime.Definition.Boss.Ranged;
            mode = ZombieMode.Attacking;
            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            ApplyFacing(playerPos - pos);
            if (stuck != null)
            {
                stuck.Reset();
            }

            bool shoot = distance <= ranged.AttackRange && hasLineOfSight && bossSkills.RangedAttackReady;
            if (shoot)
            {
                bossSkills.NotifyRangedShot();
            }

            // The bright mouth appears on a real shot, even after a blocked line of sight.
            float sinceShot = ranged.AttackInterval - bossSkills.RangedAttackRemaining;
            int frame = bossSkills.RangedAttackReady ? 0 : sinceShot < frameSeconds ? 1 : sinceShot < frameSeconds * 2 ? 2 : 0;
            ApplyBossPose(bossRangedSprites, AttackFramesPerDirection, frame);
            if (!shoot || onFireProjectile == null)
            {
                return;
            }

            Vector2 delta = playerPos - pos;
            if (delta.sqrMagnitude > 0.0001f)
            {
                onFireProjectile(pos, delta.normalized, ranged.ProjectileSpeed, ranged.Damage, ranged.ProjectileLifetime);
                Sounds?.Play(Cue.Spit);
            }
        }

        private void BeginBossDash(Vector2 pos, Vector2 playerPos)
        {
            Vector2 delta = playerPos - pos;
            bossDashDirection = delta.sqrMagnitude > 0.0001f ? delta.normalized : facingDirection;
            bossLastDashPos = pos;
            bossDashBlockedTimer = 0f;
            bossDashFxTimer = 0f;
            if (stuck != null)
            {
                stuck.Reset();
            }
        }

        private void UpdateBossDash(float dt, Vector2 pos, Vector2 playerPos)
        {
            BossDashSkillDefinition dash = runtime.Definition.Boss.Dash;
            mode = ZombieMode.Moving;
            if (body != null)
            {
                body.velocity = bossDashDirection * dash.Speed;
            }

            ApplyFacing(bossDashDirection);
            float elapsed = dash.MaxDuration - bossSkills.StateRemaining;
            ApplyBossPose(bossDashSprites, WalkFramesPerDirection, Mathf.FloorToInt(elapsed / 0.07f));

            float bodyRadius = circleCollider != null ? circleCollider.radius : 0.32f * BodyScale;
            float hitDistance = bodyRadius + 0.35f;
            bossDashFxTimer -= dt;
            if (bossDashFxTimer <= 0f)
            {
                bossDashFxTimer = 0.05f;
                BossDashFx.PlayTrail(pos, bossDashDirection, bodyRadius, BodyScale);
            }

            if ((playerPos - pos).sqrMagnitude <= hitDistance * hitDistance && bossSkills.TryMarkDashHitPlayer())
            {
                BossDashFx.PlayImpact(Vector2.Lerp(pos, playerPos, 0.6f), bossDashDirection, true, BodyScale);
                onAttackPlayer?.Invoke(dash.Damage);
            }

            bool hitWall = false;
            if (grid != null)
            {
                Vector2 ahead = pos + bossDashDirection * (bodyRadius * 0.9f + 0.1f);
                Vector2Int cell = grid.WorldToCell(ahead);
                if (!grid.IsWalkable(cell.x, cell.y))
                {
                    hitWall = true;
                }
            }

            float moved = Vector2.Dot(pos - bossLastDashPos, bossDashDirection);
            bossLastDashPos = pos;
            if (moved < dash.Speed * dt * 0.3f)
            {
                bossDashBlockedTimer += dt;
                if (bossDashBlockedTimer >= 0.12f)
                {
                    hitWall = true;
                }
            }
            else
            {
                bossDashBlockedTimer = 0f;
            }

            if (hitWall)
            {
                BossDashFx.PlayImpact(pos + bossDashDirection * bodyRadius, bossDashDirection, false, BodyScale);
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                bossDashBlockedTimer = 0f;
                bossSkills.EndDash();
                repathTimer = 0f;
                lastGridVersion = -1;
            }
        }

        private void UpdateBossExplodeCharge(float dt, Vector2 pos, Vector2 playerPos)
        {
            mode = ZombieMode.Attacking;
            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            ApplyFacing(playerPos - pos);
            if (stuck != null)
            {
                stuck.Reset();
            }

            bossCharging = true;
            bossChargePulse += dt;
            float duration = runtime.Definition.Boss.Explode.ChargeSeconds;
            float progress = 1f - bossSkills.StateRemaining / Mathf.Max(0.001f, duration);
            ApplyBossPose(bossChargeSprites, AttackFramesPerDirection, progress < 0.4f ? 0 : progress < 0.75f ? 1 : 2);
            float pulse = Mathf.PingPong(bossChargePulse * 4f, 1f);
            SetBossTint(directionalSprites
                ? Color.Lerp(Color.white, bossChargeColor, pulse * 0.55f)
                : Color.Lerp(bossPlaceholderColor, bossChargeColor, pulse));
        }

        private void ApplyBossPose(Sprite[] sheet, int framesPerDirection, int frame)
        {
            if (!directionalSprites) return;
            if (sheet == null || sheet.Length < DirectionCount * framesPerDirection)
            {
                sheet = framesPerDirection == WalkFramesPerDirection ? activeWalkSprites : activeAttackSprites;
            }
            ApplyDirectionalSprite(sheet, framesPerDirection, frame);
        }

        private void TriggerBossExplosion(Vector2 pos)
        {
            BossExplodeSkillDefinition explode = runtime.Definition.Boss.Explode;
            if (onBossExplode != null)
            {
                onBossExplode(pos, explode.Radius, explode.Damage);
                return;
            }

            ZombieExplosionFx.Play(pos, explode.Radius);
            if (target != null)
            {
                float dealt;
                if (ZombieExplosionRules.TryGetPlayerDamage(explode.Radius, explode.Damage, pos, target.Position, out dealt))
                {
                    onAttackPlayer?.Invoke(dealt);
                }
            }
        }

        private void SetBossTint(Color color)
        {
            activeSpriteColor = color;
            if (spriteRenderer != null && flashTimer <= 0f)
            {
                spriteRenderer.color = color;
            }
        }

        /// <summary>True when another active zombie's centre is closer than <paramref name="radius"/>.</summary>
        private bool HasOtherZombieWithin(Vector2 pos, float radius)
        {
            float sqr = radius * radius;
            for (int i = 0; i < ActiveViews.Count; i++)
            {
                ZombieView other = ActiveViews[i];
                if (other == null || other == this || !other.active)
                {
                    continue;
                }

                if ((other.Position - pos).sqrMagnitude < sqr)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True when the body that holds this zombie back sits in front of it along its desired
        /// direction (someone else in the queue). A zombie trailing behind never hides a
        /// geometric stuck, so wall/prop corners still recover normally.
        /// </summary>
        private bool IsBlockedByZombieAhead(Vector2 pos, Vector2 moveDirection)
        {
            if (moveDirection.sqrMagnitude <= 0.000001f)
            {
                return false;
            }

            float sqr = StuckCrowdRadius * StuckCrowdRadius;
            for (int i = 0; i < ActiveViews.Count; i++)
            {
                ZombieView other = ActiveViews[i];
                if (other == null || other == this || !other.active)
                {
                    continue;
                }

                Vector2 delta = other.Position - pos;
                if (delta.sqrMagnitude < sqr && Vector2.Dot(delta, moveDirection) > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Blends separation from nearby active zombies into the path direction so moving
        /// zombies fan out or queue behind each other instead of pushing through contact.
        /// Collision volumes stay authoritative; this only shapes the desired velocity.
        /// </summary>
        private Vector2 SteerAroundCrowd(Vector2 moveDirection, Vector2 pos)
        {
            neighborPositions.Clear();
            for (int i = 0; i < ActiveViews.Count; i++)
            {
                ZombieView other = ActiveViews[i];
                if (other == null || other == this || !other.active)
                {
                    continue;
                }

                neighborPositions.Add(other.Position);
            }

            return CrowdAvoidance.Steer(moveDirection, pos, neighborPositions);
        }

        /// <summary>
        /// Rebuilds the smoothed route toward the player:
        /// 1. start = the zombie's walkable cell (nearest walkable if it stepped off-grid);
        /// 2. if the player's cell is walkable and connected, A* to it and finish on the
        ///    player's exact position;
        /// 3. otherwise (blocked cell / closed door / void) pick the reachable cell closest
        ///    to the player and route there, so the zombie still goes around walls to get as
        ///    near as possible instead of walking in a straight line into obstacles;
        /// 4. string-pull the cell centres into clear straight segments (NavigationPathSmoother).
        /// </summary>
        private void Repath(Vector2 pos, Vector2 playerPos)
        {
            lastGridVersion = grid.Version;
            repathTimer = repathInterval > 0f ? repathInterval : 0.25f;
            pathIndex = 0;
            path.Clear();
            rawPath.Clear();
            rawPoints.Clear();

            Vector2Int rawStart = grid.WorldToCell(pos);
            Vector2Int rawGoal = grid.WorldToCell(playerPos);
            Vector2Int start = rawStart;
            if (!grid.IsWalkable(start.x, start.y))
            {
                start = NavigationPathSmoother.NearestWalkable(grid, start);
            }

            if (!grid.IsWalkable(start.x, start.y))
            {
                if (!loggedRouteFallback)
                {
                    loggedRouteFallback = true;
                    GameLog.Warning(
                        GameLog.Session,
                        "zombie has no walkable cell: hatch=" + hatchId + " rawStartCell=" + rawStart.x + "," + rawStart.y);
                }

                return;
            }

            bool rawGoalWalkable = grid.IsWalkable(rawGoal.x, rawGoal.y);
            Vector2Int goal = rawGoalWalkable ? rawGoal : NavigationPathSmoother.NearestWalkable(grid, rawGoal);
            bool fallbackUsed = !rawGoalWalkable;

            AStarPathfinder.FindPath(grid, start, goal, rawPath);
            bool reachable = rawPath.Count > 0 || (start.x == goal.x && start.y == goal.y);
            if (!reachable)
            {
                Vector2Int closest;
                if (NavigationPathSmoother.TryGetClosestReachableCell(grid, start, rawGoal, out closest))
                {
                    goal = closest;
                    AStarPathfinder.FindPath(grid, start, goal, rawPath);
                    reachable = rawPath.Count > 0 || (start.x == goal.x && start.y == goal.y);
                    fallbackUsed = true;
                }
            }

            if (!reachable)
            {
                if (!loggedRouteFallback)
                {
                    loggedRouteFallback = true;
                    GameLog.Warning(
                        GameLog.Session,
                        "zombie route not found: hatch=" + hatchId + " rawStartCell=" + rawStart.x + "," + rawStart.y
                        + " rawGoalCell=" + rawGoal.x + "," + rawGoal.y);
                }

                return;
            }

            if (fallbackUsed && !loggedRouteFallback)
            {
                loggedRouteFallback = true;
                GameLog.Warning(
                    GameLog.Session,
                    "zombie route fallback: hatch=" + hatchId
                    + " rawGoalCell=" + rawGoal.x + "," + rawGoal.y
                    + " rawGoalWalkable=" + rawGoalWalkable
                    + " routedGoalCell=" + goal.x + "," + goal.y);
            }

            for (int i = 0; i < rawPath.Count; i++)
            {
                rawPoints.Add(rawPath[i]);
            }

            if (rawGoalWalkable && goal.x == rawGoal.x && goal.y == rawGoal.y)
            {
                if (rawPoints.Count == 0)
                {
                    rawPoints.Add(grid.CellCenter(start.x, start.y));
                }

                rawPoints.Add(playerPos);
            }
            else if (rawPoints.Count == 0)
            {
                // Already standing on the reachable cell closest to the target: hold position.
                return;
            }

            NavigationPathSmoother.Smooth(grid, pos, rawPoints, PathClearance, path);
            if (path.Count == 0 && rawPoints.Count > 0)
            {
                path.Add(rawPoints[0]);
            }
        }

        /// <summary>
        /// Stuck recovery: nudges the zombie to the nearest free walkable cell around ITSELF
        /// (never teleports it next to the player or across walls). Among the free cells of
        /// the closest ring that has any, the one closest to the player is picked so recovery
        /// keeps it moving forward instead of sending it back into the pocket. If no local
        /// cell is free it just clears the stuck timer and forces a repath.
        /// </summary>
        private void RecoverFromStuck()
        {
            if (grid == null)
            {
                stuck.Reset();
                return;
            }

            Vector2 pos = Position;
            Vector2Int center = grid.WorldToCell(pos);
            Vector2 goal = target != null ? target.Position : pos;
            for (int radius = 1; radius <= 3; radius++)
            {
                Vector2 bestCandidate = pos;
                Vector2Int bestCell = center;
                bool found = false;
                float bestDistance = float.MaxValue;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius)
                        {
                            continue;
                        }

                        int cx = center.x + dx;
                        int cy = center.y + dy;
                        if (!grid.IsWalkable(cx, cy))
                        {
                            continue;
                        }

                        Vector2 candidate = grid.CellCenter(cx, cy);
                        if (IsBlockedByObstacle(candidate))
                        {
                            continue;
                        }

                        float distance = (candidate - goal).sqrMagnitude;
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestCandidate = candidate;
                            bestCell = new Vector2Int(cx, cy);
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    GameLog.Info(
                        GameLog.Session,
                        "zombie stuck recovery: hatch=" + hatchId + " from=" + pos.x.ToString("0.0") + "," + pos.y.ToString("0.0")
                        + " toCell=" + bestCell.x + "," + bestCell.y);
                    if (body != null)
                    {
                        body.position = bestCandidate;
                        body.velocity = Vector2.zero;
                    }

                    transform.position = new Vector3(bestCandidate.x, bestCandidate.y, 0f);
                    stuck.Reset();
                    lastGridVersion = -1;
                    repathTimer = 0f;
                    return;
                }
            }

            stuck.Reset();
            lastGridVersion = -1;
            repathTimer = 0f;
            loggedRouteFallback = false;
        }

        /// <summary>True when the point overlaps any solid collider other than this zombie (walls, doors, props, other bodies).</summary>
        private bool IsBlockedByObstacle(Vector2 point)
        {
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(point, 0.3f);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D hit = overlaps[i];
                if (hit == null || hit == bodyCollider || hit.isTrigger
                    || hit.gameObject.layer == HatchExitBarrier.BarrierLayer
                    || hit.gameObject.layer == BossArenaBarrier.BarrierLayer)
                {
                    continue;
                }

                if (body != null && hit.attachedRigidbody != null && hit.attachedRigidbody == body)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        // ------------------------------------------------------------ mechanic host bridge

        float IZombieAttackHost.DistanceToTarget => target != null ? Vector2.Distance(Position, target.Position) : float.MaxValue;

        bool IZombieAttackHost.HasLineOfSight
        {
            get
            {
                if (grid == null)
                {
                    return true;
                }

                if (target == null)
                {
                    return false;
                }

                return NavigationPathSmoother.HasClearLine(grid, Position, target.Position, 0f);
            }
        }

        void IZombieAttackHost.DealMeleeDamage(float damage)
        {
            onAttackPlayer?.Invoke(damage);
        }

        void IZombieAttackHost.FireProjectileAtTarget(float speed, float damage, float lifetime)
        {
            if (target == null || onFireProjectile == null)
            {
                return;
            }

            Vector2 origin = Position;
            Vector2 direction = target.Position - origin;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            onFireProjectile(origin, direction.normalized, speed, damage, lifetime);
            Sounds?.Play(Cue.AcidSpit);
        }

        private void UpdateWalkAnimation(float dt)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (!directionalSprites && (activeWalkSprites == null || activeWalkSprites.Length == 0))
            {
                return;
            }

            int frameCount = directionalSprites
                ? DirectionCount * WalkFramesPerDirection
                : activeWalkSprites.Length;
            if (frameCount <= 0)
            {
                return;
            }

            animTimer += dt;
            while (animTimer >= frameSeconds)
            {
                animTimer -= frameSeconds;
                animFrame = (animFrame + 1) % frameCount;
            }

            if (directionalSprites)
            {
                ApplyDirectionalSprite(activeWalkSprites, WalkFramesPerDirection, animFrame);
            }
            else
            {
                spriteRenderer.sprite = activeWalkSprites[animFrame % activeWalkSprites.Length];
            }
        }

        private void UpdateAttackAnimation(float dt)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (activeAttackSprites == null || activeAttackSprites.Length == 0)
            {
                UpdateWalkAnimation(dt);
                return;
            }

            int frameCount = directionalSprites
                ? DirectionCount * AttackFramesPerDirection
                : activeAttackSprites.Length;
            if (frameCount <= 0)
            {
                UpdateWalkAnimation(dt);
                return;
            }

            animTimer += dt;
            while (animTimer >= frameSeconds)
            {
                animTimer -= frameSeconds;
                animFrame = (animFrame + 1) % frameCount;
            }

            if (directionalSprites)
            {
                ApplyDirectionalSprite(activeAttackSprites, AttackFramesPerDirection, animFrame);
            }
            else
            {
                spriteRenderer.sprite = activeAttackSprites[animFrame % activeAttackSprites.Length];
            }
        }

        private void ApplyDirectionalSprite(Sprite[] sheet, int framesPerDirection, int frame)
        {
            if (spriteRenderer == null || sheet == null || sheet.Length == 0)
            {
                return;
            }

            int directionIndex = CharacterVisualMath.UniqueDirection(facingDirection, out bool flipX);
            int index = directionIndex * framesPerDirection + Mathf.Abs(frame) % framesPerDirection;
            if (index < 0 || index >= sheet.Length)
            {
                return;
            }

            spriteRenderer.sprite = sheet[index];
            spriteRenderer.flipX = flipX;
        }
    }
}
