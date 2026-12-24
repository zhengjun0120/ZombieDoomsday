// @trace DR-100 DR-101 DR-102 DR-124 DR-129 FR-07-02 FR-13-03 SYS-07
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Map;

    /// <summary>
    /// Scene view of a round-gated automatic door: it opens by itself when the configured
    /// Open Round starts (set in the Door Panel inspector), never costs gold and offers no
    /// interaction prompt. Visuals and the blocking collider follow the door logic state;
    /// missing sprites fall back to a runtime tinted rectangle. The opened event unlocks
    /// linked spawn hatches through MapObjectSystem.
    /// </summary>
    public sealed class DoorView : InteractableBehaviour
    {
        [SerializeField] private string doorId = "";
        [SerializeField] private string label = "Door";
        [Tooltip("Round number at which this door opens automatically (minimum 1). 1 = opens when round 1 starts.")]
        [SerializeField] private int openRound = 2;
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
        public int OpenRound => openRound;

        /// <summary>Blocking volume of the door; disabled while the door is open and re-enabled when closed.</summary>
        public Collider2D BlockingCollider => blockingCollider;

        public void Bind(DoorLogic value)
        {
            logic = value;
            ApplyOpenState();
        }

        /// <summary>
        /// Re-applies the blocking collider and sprite from the bound DoorLogic state.
        /// Called by MapObjectSystem when a round-triggered door opens automatically
        /// (there is no player Interact call to do it).
        /// </summary>
        public void RefreshOpenState()
        {
            ApplyOpenState();
        }

        /// <summary>Automatic doors are not purchased or prompted; the prompt is always empty.</summary>
        public override InteractionPrompt GetPrompt()
        {
            return default;
        }

        /// <summary>Automatic doors cannot be bought open by interacting; opening happens at the configured round.</summary>
        public override TransactionOutcome Interact(string operationId)
        {
            return new TransactionOutcome(TransactionResult.RefusedCondition, "door_opens_automatically", 0);
        }

        /// <summary>Editor/test wiring hook: fills the serialized fields of a scene door object.</summary>
        public void Configure(string id, string doorLabel, int roundToOpen, SpriteRenderer renderer, Collider2D collider, Sprite closed, Sprite open)
        {
            doorId = id ?? string.Empty;
            label = doorLabel ?? string.Empty;
            openRound = roundToOpen < 1 ? 1 : roundToOpen;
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
