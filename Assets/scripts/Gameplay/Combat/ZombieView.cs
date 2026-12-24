// @trace DR-52 DR-53 DR-54 DR-56 DR-66 DR-108 DR-109 DR-114 DR-116 DR-117 DR-118 DR-119 DR-120 FR-04-01 FR-04-03 FR-04-04 FR-04-07 FR-04-06 FR-14-02 FR-14-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Gameplay.Boards;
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
    /// the target and waits there. Facing rotation is applied to a child "Visual" object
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

        // Active zombies ignore each other's colliders entirely: one-cell hatch gaps cannot fit
        // two bodies, and mutual pushing used to wedge both zombies against the door corners.
        private static readonly List<ZombieView> ActiveViews = new List<ZombieView>();

        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Tooltip("Child that carries the sprite; only this child is rotated to face movement. Auto-created at runtime for legacy prefabs.")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private Sprite[] attackSprites;
        [SerializeField] private float frameSeconds = 0.14f;
        [SerializeField] private float flashSeconds = 0.08f;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float repathInterval = 0.25f;

        private readonly List<Vector2> path = new List<Vector2>();
        private readonly List<Vector2> rawPath = new List<Vector2>();
        private readonly List<Vector2> rawPoints = new List<Vector2>();
        private ZombieRuntime runtime;
        private IGameClock clock;
        private PlayerView target;
        private Action<ZombieView> onDied;
        private Action<ZombieView, long> onHit;
        private Action<float> onAttackPlayer;
        private Action<Vector2, Vector2, float, float, float> onFireProjectile;
        private IZombieMechanic attackMechanic;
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
        public int HitScore => runtime != null ? runtime.HitScore : 0;
        public int KillScore => runtime != null ? runtime.KillScore : 0;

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
            Action<ZombieView> diedCallback,
            Action<ZombieView, long> hitCallback,
            Action<float> attackCallback,
            Action<Vector2, Vector2, float, float, float> fireProjectileCallback = null)
        {
            EnsureVisualRoot();
            runtime = new ZombieRuntime(definition, healthMultiplier, speedMultiplier);
            attackMechanic = ZombieMechanicRegistry.Resolve(definition.Mechanic);
            clock = gameClock;
            target = targetPlayer;
            onDied = diedCallback;
            onHit = hitCallback;
            onAttackPlayer = attackCallback;
            onFireProjectile = fireProjectileCallback;
            spawnUid = spawnId;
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
                spriteRenderer.color = Color.white;
                spriteRenderer.sprite = walkSprites != null && walkSprites.Length > 0 ? walkSprites[0] : null;
            }

            RegisterActiveZombie();
        }

        private void Awake()
        {
            EnsureVisualRoot();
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

            for (int i = 0; i < ActiveViews.Count; i++)
            {
                ZombieView other = ActiveViews[i];
                if (other != null && other != this && other.bodyCollider != null && bodyCollider != null)
                {
                    Physics2D.IgnoreCollision(bodyCollider, other.bodyCollider, true);
                }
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
            onDied = null;
            onHit = null;
            onAttackPlayer = null;
            onFireProjectile = null;
            attackMechanic = null;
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

            if (mode == ZombieMode.Tearing)
            {
                UpdateTearing(dt);
                return;
            }

            UpdateChase(dt);
        }

        // ------------------------------------------------------------ facing

        /// <summary>Rotates only the visual child toward a direction (the up-facing sprites).</summary>
        private void ApplyFacing(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0.000001f)
            {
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

            if (distance > TearArriveDistance)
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
            hatch.AddTear(dt);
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

            if (body != null)
            {
                body.velocity = hasRoute ? moveDirection * runtime.MoveSpeed : Vector2.zero;
            }

            ApplyFacing(hasRoute ? moveDirection : toPlayer);
            if (hasRoute)
            {
                UpdateWalkAnimation(dt);
            }
            else if (spriteRenderer != null && walkSprites != null && walkSprites.Length > 0)
            {
                animFrame = 0;
                animTimer = 0f;
                spriteRenderer.sprite = walkSprites[0];
            }

            if (stuck == null)
            {
                stuck = new StuckDetector();
            }

            if (hasRoute)
            {
                if (stuck.Tick(pos, dt))
                {
                    RecoverFromStuck();
                }
            }
            else
            {
                // Waiting on the reachable cell closest to an unreachable target is not being
                // stuck; a grid change (door opening etc.) triggers a fresh repath.
                stuck.Reset();
            }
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

        /// <summary>True when the point overlaps any collider other than this zombie or another zombie.</summary>
        private bool IsBlockedByObstacle(Vector2 point)
        {
            Collider2D[] overlaps = Physics2D.OverlapCircleAll(point, 0.25f);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider2D hit = overlaps[i];
                if (hit == null || hit == bodyCollider)
                {
                    continue;
                }

                if (hit.GetComponentInParent<ZombieView>() != null)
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
