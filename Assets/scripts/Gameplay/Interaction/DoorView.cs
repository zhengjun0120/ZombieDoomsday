// @trace DR-100 DR-101 DR-102 DR-124 DR-129 FR-07-02 FR-13-03 SYS-07
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Map;

    /// <summary>
    /// Scene view of a locked/unlocked door (Instant interaction). Paid doors open through
    /// DoorLogic -> TransactionService; FixedRound (special) doors have no interaction and
    /// open automatically when their configured round starts (driven by MapObjectSystem).
    /// Visuals and the blocking collider follow the open state; missing sprites fall back to
    /// a runtime tinted rectangle.
    /// </summary>
    public sealed class DoorView : InteractableBehaviour
    {
        [SerializeField] private string doorId = "";
        [SerializeField] private string label = "Door";
        [SerializeField] private DoorOpeningMode openingMode = DoorOpeningMode.Paid;
        [SerializeField, Min(1)] private int openRound = 3;
        [SerializeField, Min(1)] private int price = 500;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Collider2D blockingCollider;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Color closedPlaceholderColor = new Color(0.55f, 0.25f, 0.2f, 1f);
        [SerializeField] private Color openPlaceholderColor = new Color(0.3f, 0.75f, 0.4f, 0.45f);

        private DoorLogic logic;
        private bool usingPlaceholder;

        public string DoorId => doorId;
        public string Label => label;
        public DoorOpeningMode OpeningMode => openingMode;
        public int OpenRound => openRound;
        public int Price => price;
        public override string OfferLabel => Label;

        // Measure from the closest edge so both ends of wide doors are usable. Special
        // (FixedRound) doors never take part in interaction; they open on their own.
        public override float DistanceSquared(Vector2 playerPosition)
        {
            if (logic == null || logic.IsOpen || !logic.IsPaid) return float.PositiveInfinity;
            return (blockingCollider.ClosestPoint(playerPosition) - playerPosition).sqrMagnitude;
        }

        /// <summary>Blocking volume of the door; disabled while the door is open and re-enabled when closed.</summary>
        public Collider2D BlockingCollider => blockingCollider;

        public void Bind(DoorLogic value)
        {
            logic = value;
            ApplyOpenState();
        }

        /// <summary>Re-applies the open visuals/collider after the door opened without interaction (FixedRound).</summary>
        public void RefreshOpenState()
        {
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

        /// <summary>Editor/test wiring hook: fills the serialized fields of a scene door object.</summary>
        public void Configure(string id, string doorLabel, int goldPrice, SpriteRenderer renderer, Collider2D collider, Sprite closed, Sprite open, DoorOpeningMode mode = DoorOpeningMode.Paid, int roundToOpen = 3)
        {
            doorId = id ?? string.Empty;
            label = doorLabel ?? string.Empty;
            openingMode = mode;
            openRound = Mathf.Max(1, roundToOpen);
            price = Mathf.Max(1, goldPrice);
            spriteRenderer = renderer;
            blockingCollider = collider;
            closedSprite = closed;
            openSprite = open;
            InitializeVisuals();
        }

        private void Awake()
        {
            InitializeVisuals();
        }

        private void InitializeVisuals()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            if (closedSprite != null)
            {
                usingPlaceholder = false;
                spriteRenderer.sprite = closedSprite;
                spriteRenderer.color = Color.white;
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
