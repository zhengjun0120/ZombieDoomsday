// @trace DR-108 DR-110 DR-111 DR-112 DR-123 DR-124 DR-129 FR-14-04 FR-14-05 FR-14-07 FR-14-09 SYS-05 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Scene view of a spawn hatch and its board repair hold interaction. Board planks,
    /// blocker collider and open/closed visuals follow HatchBoardRuntime. Plan toggling
    /// keeps the prompt in sync; missing art falls back to runtime squares.
    /// </summary>
    public sealed class SpawnHatchView : InteractableBehaviour
    {
        [SerializeField] private string hatchId = "";
        [Tooltip("Door object that unlocks this hatch when opened. Leave empty for available from round 1.")]
        [SerializeField] private DoorView linkedDoor;
        [Tooltip("Child object marker (SpawnPoint): zombies spawn at this child's world position. Leave empty to use the default anchor two cells outward from the hatch.")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private int maxBoards = 6;
        [Tooltip("Fallback seconds per plank. Gameplay tearing uses each zombie's Tear Plank time from the Zombie Config panel instead.")]
        [SerializeField] private float tearSecondsPerPlank = 2.5f;
        [SerializeField] private float repairSecondsPerPlank = 1.5f;
        [SerializeField] private int repairScore = 10;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteRenderer[] boardRenderers;
        [Tooltip("Optional progressive board sprites (s0 intact .. s5 broken). When set, boardRenderers[0] shows the matching state for the current board count and the hatch base renderer is hidden.")]
        [SerializeField] private Sprite[] boardStateSprites;
        [SerializeField] private Collider2D boardBlockerCollider;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Color closedPlaceholderColor = new Color(0.35f, 0.24f, 0.16f, 1f);
        [SerializeField] private Color openPlaceholderColor = new Color(0.05f, 0.05f, 0.08f, 1f);
        [SerializeField] private Color plankPlaceholderColor = new Color(0.65f, 0.45f, 0.25f, 1f);

        private HatchBoardRuntime runtime;
        private bool unlocked;
        private bool usingPlaceholder;
        private bool boardPlaceholdersApplied;

        public string HatchId => hatchId;
        public DoorView LinkedDoor => linkedDoor;
        public int MaxBoards => maxBoards;
        public float TearSecondsPerPlank => tearSecondsPerPlank;
        public float RepairSecondsPerPlank => repairSecondsPerPlank;
        public int RepairScore => repairScore;
        public float RepairProgress01 => runtime?.RepairProgress01 ?? 0f;

        /// <summary>Optional child marker (normally named "SpawnPoint") whose world position is the zombie spawn point.</summary>
        public Transform SpawnPoint => spawnPoint;
        public Vector2? SpawnPointWorldPosition => spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2?)null;

        /// <summary>Blocking volume placed on the hatch cell; disabled while the boards are torn open.</summary>
        public Collider2D BlockerCollider => boardBlockerCollider;

        public override InteractionKind Kind => InteractionKind.Hold;

        public void Bind(HatchBoardRuntime boardRuntime, bool isUnlocked)
        {
            runtime = boardRuntime;
            unlocked = isUnlocked;
            RefreshVisuals();
        }

        /// <summary>Called when the door bound to this hatch opens (unlockByDoorId).</summary>
        public void SetUnlocked(bool value)
        {
            unlocked = value;
        }

        public override InteractionPrompt GetPrompt()
        {
            if (runtime == null || !unlocked)
            {
                return default;
            }

            if (runtime.IsFull)
            {
                return new InteractionPrompt(InteractionPromptKind.BoardFull, string.Empty, 0, runtime.Boards, runtime.MaxBoards);
            }

            if (runtime.RepairProgress01 > 0f)
            {
                return new InteractionPrompt(InteractionPromptKind.BoardRepairing, string.Empty, 0, runtime.Boards, runtime.MaxBoards);
            }

            return new InteractionPrompt(InteractionPromptKind.BoardRepair, string.Empty, 0, runtime.Boards, runtime.MaxBoards);
        }

        public override TransactionOutcome Interact(string operationId)
        {
            // Hold interactions never use the instant Interact path.
            return default;
        }

        public override void HoldTick(float deltaTime, bool playerMoved)
        {
            if (runtime == null)
            {
                return;
            }

            if (!unlocked || playerMoved)
            {
                runtime.CancelRepair();
                return;
            }

            runtime.RepairTick(deltaTime);
        }

        public override void HoldCancel()
        {
            if (runtime != null)
            {
                runtime.CancelRepair();
            }
        }

        /// <summary>Applies board count, blocker collider and open/closed visuals from the runtime.</summary>
        public void RefreshVisuals()
        {
            if (runtime == null)
            {
                if (boardBlockerCollider != null)
                {
                    boardBlockerCollider.enabled = true;
                }

                if (UsesBoardStateSprites)
                {
                    ApplyBoardStateVisuals(maxBoards);
                    return;
                }

                if (boardRenderers != null)
                {
                    for (int i = 0; i < boardRenderers.Length; i++)
                    {
                        if (boardRenderers[i] != null)
                        {
                            boardRenderers[i].enabled = true;
                        }
                    }
                }

                if (spriteRenderer != null)
                {
                    if (usingPlaceholder)
                    {
                        spriteRenderer.color = closedPlaceholderColor;
                    }
                    else if (closedSprite != null)
                    {
                        spriteRenderer.sprite = closedSprite;
                        spriteRenderer.color = Color.white;
                    }
                }

                return;
            }

            bool open = runtime.IsOpen;
            if (boardBlockerCollider != null)
            {
                boardBlockerCollider.enabled = !open;
            }

            if (UsesBoardStateSprites)
            {
                ApplyBoardStateVisuals(runtime.Boards);
                return;
            }

            if (boardRenderers != null)
            {
                for (int i = 0; i < boardRenderers.Length; i++)
                {
                    if (boardRenderers[i] != null)
                    {
                        boardRenderers[i].enabled = i < runtime.Boards;
                    }
                }
            }

            if (spriteRenderer == null)
            {
                return;
            }

            if (usingPlaceholder)
            {
                spriteRenderer.color = open ? openPlaceholderColor : closedPlaceholderColor;
                return;
            }

            if (open)
            {
                if (openSprite != null)
                {
                    spriteRenderer.sprite = openSprite;
                }
                else
                {
                    spriteRenderer.color = openPlaceholderColor;
                }
            }
            else if (closedSprite != null)
            {
                spriteRenderer.sprite = closedSprite;
                spriteRenderer.color = Color.white;
            }
        }

        /// <summary>Editor/test wiring hook: fills the serialized fields of a scene hatch object.</summary>
        public void Configure(
            string id,
            DoorView unlocksWhenDoorOpens,
            int boards,
            float tearSeconds,
            float repairSeconds,
            int score,
            SpriteRenderer renderer,
            SpriteRenderer[] planks,
            Collider2D blocker,
            Sprite closed,
            Sprite open,
            float radius,
            Transform spawnMarker = null,
            Sprite[] boardStates = null)
        {
            hatchId = id ?? string.Empty;
            linkedDoor = unlocksWhenDoorOpens;
            spawnPoint = spawnMarker;
            maxBoards = boards < 0 ? 0 : boards;
            tearSecondsPerPlank = tearSeconds;
            repairSecondsPerPlank = repairSeconds;
            repairScore = score;
            spriteRenderer = renderer;
            boardRenderers = planks ?? new SpriteRenderer[0];
            boardStateSprites = boardStates ?? new Sprite[0];
            boardBlockerCollider = blocker;
            closedSprite = closed;
            openSprite = open;
            if (radius > 0f)
            {
                SetInteractionRadius(radius);
            }

            boardPlaceholdersApplied = false;
            InitializeVisuals();
            RefreshVisuals();
        }

        private void Awake()
        {
            InitializeVisuals();
        }

        private void OnDrawGizmosSelected()
        {
            if (spawnPoint == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.45f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(spawnPoint.position, 0.28f);
            Gizmos.DrawLine(transform.position, spawnPoint.position);
        }

        private void InitializeVisuals()
        {
            if (UsesBoardStateSprites)
            {
                usingPlaceholder = false;
                ApplyBoardStateVisuals(maxBoards);
                return;
            }

            if (spriteRenderer != null)
            {
                if (closedSprite != null)
                {
                    usingPlaceholder = false;
                    spriteRenderer.enabled = true;
                    spriteRenderer.sprite = closedSprite;
                    spriteRenderer.color = Color.white;
                }
                else
                {
                    if (spriteRenderer.sprite == null)
                    {
                        spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                    }

                    spriteRenderer.enabled = true;
                    usingPlaceholder = true;
                    spriteRenderer.color = closedPlaceholderColor;
                }
            }

            ApplyBoardPlaceholders();
        }

        private bool UsesBoardStateSprites
        {
            get
            {
                return boardStateSprites != null && boardStateSprites.Length > 0
                    && boardRenderers != null && boardRenderers.Length > 0
                    && boardRenderers[0] != null;
            }
        }

        /// <summary>
        /// Maps the current board count onto the progressive state sprites: s0 = full
        /// (maxBoards), each torn board advances one step, and the final sprite (fully
        /// broken) is reserved for 0 boards so the last plank never shows an empty hole.
        /// </summary>
        private int ResolveBoardStateIndex(int boards)
        {
            int last = boardStateSprites.Length - 1;
            if (last <= 0)
            {
                return 0;
            }

            if (boards <= 0)
            {
                return last;
            }

            if (maxBoards <= 0)
            {
                return 0;
            }

            int damage = maxBoards - Mathf.Clamp(boards, 0, maxBoards);
            int index = Mathf.Clamp(damage, 0, last);
            if (index >= last)
            {
                index = last - 1;
            }

            return index;
        }

        private void ApplyBoardStateVisuals(int boards)
        {
            if (!UsesBoardStateSprites)
            {
                return;
            }

            // Wasteland board states include the hatch frame and open hole; keep the
            // legacy placeholder base renderer hidden so it does not show underneath.
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            SpriteRenderer stateRenderer = boardRenderers[0];
            stateRenderer.enabled = true;
            stateRenderer.sprite = boardStateSprites[ResolveBoardStateIndex(boards)];
            stateRenderer.color = Color.white;

            for (int i = 1; i < boardRenderers.Length; i++)
            {
                if (boardRenderers[i] != null)
                {
                    boardRenderers[i].enabled = false;
                }
            }
        }

        private void ApplyBoardPlaceholders()
        {
            if (boardPlaceholdersApplied || boardRenderers == null)
            {
                return;
            }

            boardPlaceholdersApplied = true;
            for (int i = 0; i < boardRenderers.Length; i++)
            {
                var plank = boardRenderers[i];
                if (plank != null && plank.sprite == null)
                {
                    plank.sprite = RuntimePlaceholderSprite.GetSquare();
                    plank.color = plankPlaceholderColor;
                }
            }
        }
    }
}
