// @trace DR-100 DR-101 DR-102 DR-124 DR-129 FR-07-02 FR-13-03 SYS-07
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Map;

    /// <summary>
    /// Scene view of a locked/unlocked door (Instant interaction). Opening goes through
    /// DoorLogic -> TransactionService. Visuals and the blocking collider follow the open
    /// state; missing sprites fall back to a runtime tinted rectangle.
    /// </summary>
    public sealed class DoorView : InteractableBehaviour
    {
        [SerializeField] private string doorId = "";
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Color closedPlaceholderColor = new Color(0.55f, 0.25f, 0.2f, 1f);
        [SerializeField] private Color openPlaceholderColor = new Color(0.3f, 0.75f, 0.4f, 0.45f);

        private DoorLogic logic;
        private bool usingPlaceholder;

        public string DoorId => doorId;

        public void Bind(DoorLogic value)
        {
            logic = value;
            ApplyOpenState();
        }

        public override InteractionPrompt GetPrompt()
        {
            if (logic == null)
            {
                return default;
            }

            switch (logic.Evaluate())
            {
                case DoorOfferState.OpenAvailable:
                    return new InteractionPrompt(InteractionPromptKind.OpenDoor, logic.Label, logic.Price);
                case DoorOfferState.OpenInsufficientGold:
                    return new InteractionPrompt(InteractionPromptKind.DoorInsufficientGold, logic.Label, logic.Price);
                default:
                    return default;
            }
        }

        public override TransactionOutcome Interact(string operationId)
        {
            if (logic == null)
            {
                return new TransactionOutcome(TransactionResult.RefusedCondition, "not_bound", 0);
            }

            TransactionOutcome outcome = logic.TryOpen(operationId);
            ApplyOpenState();
            return outcome;
        }

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (closedSprite != null)
            {
                usingPlaceholder = false;
                spriteRenderer.sprite = closedSprite;
                return;
            }

            if (spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
            }

            usingPlaceholder = true;
            spriteRenderer.color = closedPlaceholderColor;
            if (blockingCollider != null)
            {
                blockingCollider.enabled = true;
            }
        }

        private void ApplyOpenState()
        {
            bool open = logic != null && logic.IsOpen;
            if (blockingCollider != null)
            {
                blockingCollider.enabled = !open;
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
    }
}
