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
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteRenderer[] boardRenderers;
        [SerializeField] private Collider2D boardBlockerCollider;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Color closedPlaceholderColor = new Color(0.35f, 0.24f, 0.16f, 1f);
        [SerializeField] private Color openPlaceholderColor = new Color(0.05f, 0.05f, 0.08f, 1f);
        [SerializeField] private Color plankPlaceholderColor = new Color(0.65f, 0.45f, 0.25f, 1f);

        private HatchBoardRuntime runtime;
        private bool areaUnlocked;
        private bool usingPlaceholder;
        private bool boardPlaceholdersApplied;

        public string HatchId => hatchId;
        public override InteractionKind Kind => InteractionKind.Hold;

        public void Bind(HatchBoardRuntime boardRuntime, bool isAreaUnlocked)
        {
            runtime = boardRuntime;
            areaUnlocked = isAreaUnlocked;
            RefreshVisuals();
        }

        public void SetAreaUnlocked(bool unlocked)
        {
            areaUnlocked = unlocked;
        }

        public override InteractionPrompt GetPrompt()
        {
            if (runtime == null || !areaUnlocked)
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

            if (!areaUnlocked || playerMoved)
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

                return;
            }

            bool open = runtime.IsOpen;
            if (boardBlockerCollider != null)
            {
                boardBlockerCollider.enabled = !open;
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

        private void Awake()
        {
            if (spriteRenderer != null)
            {
                if (closedSprite != null)
                {
                    usingPlaceholder = false;
                    spriteRenderer.sprite = closedSprite;
                }
                else
                {
                    if (spriteRenderer.sprite == null)
                    {
                        spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                    }

                    usingPlaceholder = true;
                    spriteRenderer.color = closedPlaceholderColor;
                }
            }

            ApplyBoardPlaceholders();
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
