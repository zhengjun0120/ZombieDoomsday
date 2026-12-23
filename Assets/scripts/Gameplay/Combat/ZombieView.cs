// @trace DR-52 DR-53 DR-54 DR-56 DR-66 DR-108 DR-109 DR-114 DR-116 DR-117 DR-118 DR-119 DR-120 FR-04-01 FR-04-03 FR-04-04 FR-04-07 FR-04-06 FR-14-02 FR-14-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Core.Clock;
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
    /// (tearing planks, never treated as stuck). Once the hatch opens it follows a grid
    /// A* path through doors/hatches, attacks on cooldown, flashes on hit and falls back to
    /// a walkable relocation when it gets stuck inside the map. Rules live in ZombieRuntime,
    /// board state in HatchBoardRuntime, pathfinding in NavigationGrid/AStarPathfinder.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZombieView : MonoBehaviour
    {
        private static readonly float[] RecoveryRadii = { 3.5f, 4.5f, 5.5f };
        private const float TearArriveDistance = 0.12f;

        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] walkSprites;
        [SerializeField] private Sprite[] attackSprites;
        [SerializeField] private float frameSeconds = 0.14f;
        [SerializeField] private float flashSeconds = 0.08f;
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField] private float repathInterval = 0.25f;

        private readonly List<Vector2> path = new List<Vector2>();
        private ZombieRuntime runtime;
        private IGameClock clock;
        private PlayerView target;
        private Action<ZombieView> onDied;
        private Action<ZombieView, long> onHit;
        private Action<float> onAttackPlayer;
        private StuckDetector stuck;
        private HatchBoardRuntime hatch;
        private NavigationGrid grid;
        private Vector2 tearPosition;
        private long spawnUid;
        private string hatchId = "";
        private int tearSlot;
        private float animTimer;
        private int animFrame;
        private float flashTimer;
        private int pathIndex;
        private int lastGridVersion = -1;
        private float repathTimer;
        private bool passedHatch;
        private bool active;
        private ZombieMode mode = ZombieMode.Moving;

        public bool IsActive => active;
        public bool IsAlive => active && runtime != null && !runtime.IsDead;
        public long SpawnUid => spawnUid;
        public string HatchId => hatchId;
        public int TearSlot => tearSlot;
        public ZombieMode Mode => mode;
        public bool IsTearing => mode == ZombieMode.Tearing;
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;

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
            Action<float> attackCallback)
        {
            runtime = new ZombieRuntime(definition, healthMultiplier, speedMultiplier);
            clock = gameClock;
            target = targetPlayer;
            onDied = diedCallback;
            onHit = hitCallback;
            onAttackPlayer = attackCallback;
            spawnUid = spawnId;
            hatchId = assignedHatchId ?? "";
            tearSlot = assignedTearSlot;
            tearPosition = tearSpot;
            hatch = boardRuntime;
            grid = navigationGrid;
            path.Clear();
            pathIndex = 0;
            lastGridVersion = -1;
            repathTimer = (spawnId % 7) * 0.02f;
            passedHatch = false;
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
            hatch = null;
            grid = null;
            hatchId = "";
            tearSlot = 0;
            path.Clear();
            pathIndex = 0;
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

            if (mode == ZombieMode.Tearing)
            {
                UpdateTearing(dt);
                return;
            }

            UpdateChase(dt);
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

                transform.up = new Vector3(dir.x, dir.y, 0f);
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
                    toHatch.Normalize();
                    transform.up = new Vector3(toHatch.x, toHatch.y, 0f);
                }
            }

            UpdateAttackAnimation(dt);
            hatch.AddTear(dt);
        }

        // ------------------------------------------------------------ inside: path follow + attack

        private void UpdateChase(float dt)
        {
            Vector2 pos = Position;
            Vector2 playerPos = target.Position;
            Vector2 toPlayer = playerPos - pos;
            float distance = toPlayer.magnitude;

            if (distance <= runtime.AttackRange)
            {
                mode = ZombieMode.Attacking;
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                if (distance > 0.0001f)
                {
                    transform.up = new Vector3(toPlayer.x / distance, toPlayer.y / distance, 0f);
                }

                UpdateAttackAnimation(dt);
                if (runtime.TryAttack())
                {
                    onAttackPlayer?.Invoke(runtime.AttackDamage);
                }

                return;
            }

            mode = ZombieMode.Moving;

            // A repaired hatch may close again before this zombie passed through.
            if (hatch != null && !passedHatch && !hatch.IsOpen)
            {
                mode = ZombieMode.Tearing;
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                return;
            }

            Vector2 moveDirection = distance > 0.0001f ? toPlayer / distance : Vector2.right;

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
                    if (pointDistance <= 0.12f)
                    {
                        pathIndex++;
                        if (pathIndex >= 1)
                        {
                            passedHatch = true;
                        }
                    }
                    else
                    {
                        moveDirection = toPoint / pointDistance;
                    }
                }
            }
            else
            {
                passedHatch = true;
            }

            if (body != null)
            {
                body.velocity = moveDirection * runtime.MoveSpeed;
            }

            transform.up = new Vector3(moveDirection.x, moveDirection.y, 0f);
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

        private void Repath(Vector2 pos, Vector2 playerPos)
        {
            lastGridVersion = grid.Version;
            repathTimer = repathInterval > 0f ? repathInterval : 0.25f;

            Vector2Int start = grid.WorldToCell(pos);
            Vector2Int goal = grid.WorldToCell(playerPos);
            if (!grid.IsWalkable(goal.x, goal.y))
            {
                goal = NearestWalkable(goal);
            }

            if (!grid.IsWalkable(start.x, start.y))
            {
                start = NearestWalkable(start);
            }

            pathIndex = 0;
            AStarPathfinder.FindPath(grid, start, goal, path);
        }

        private Vector2Int NearestWalkable(Vector2Int cell)
        {
            if (grid == null || grid.IsWalkable(cell.x, cell.y))
            {
                return cell;
            }

            for (int radius = 1; radius <= 4; radius++)
            {
                Vector2Int best = cell;
                bool found = false;
                int bestSqr = int.MaxValue;
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dy) != radius)
                        {
                            continue;
                        }

                        int x = cell.x + dx;
                        int y = cell.y + dy;
                        if (!grid.IsWalkable(x, y))
                        {
                            continue;
                        }

                        int sqr = dx * dx + dy * dy;
                        if (sqr < bestSqr)
                        {
                            bestSqr = sqr;
                            best = new Vector2Int(x, y);
                            found = true;
                        }
                    }
                }

                if (found)
                {
                    return best;
                }
            }

            return cell;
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
                    if (grid != null)
                    {
                        Vector2Int cell = grid.WorldToCell(candidate);
                        if (!grid.IsWalkable(cell.x, cell.y))
                        {
                            continue;
                        }
                    }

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
                    passedHatch = true;
                    lastGridVersion = -1;
                    repathTimer = 0f;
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
