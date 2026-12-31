// @trace DR-138 DR-140 DR-142 DR-179 FR-09-01 FR-09-03 FR-13-03 FR-13-05 SYS-09 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Upgrades;

    /// <summary>
    /// Scene view of the device upgrade station (Instant interaction). Buys the next upgrade
    /// level of the current weapon via UpgradeStationLogic; missing art falls back to a tinted square.
    /// </summary>
    public sealed class UpgradeStationView : InteractableBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color placeholderColor = new Color(0.35f, 0.55f, 0.85f, 1f);
        [SerializeField] private Vector2 placeholderSize = new Vector2(1.2f, 1.2f);

        private UpgradeStationLogic logic;

        public void Bind(UpgradeStationLogic value)
        {
            logic = value;
        }

        public override InteractionPrompt GetPrompt()
        {
            if (logic == null)
            {
                return default;
            }

            switch (logic.Evaluate())
            {
                case UpgradeOfferState.Available:
                    return new InteractionPrompt(InteractionPromptKind.UpgradeAvailable, logic.Label, logic.Price);
                case UpgradeOfferState.InsufficientGold:
                    return new InteractionPrompt(InteractionPromptKind.UpgradeInsufficientGold, logic.Label, logic.Price);
                case UpgradeOfferState.AlreadyUpgraded:
                    return new InteractionPrompt(InteractionPromptKind.UpgradeAlreadyUpgraded, logic.Label, 0);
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

            return logic.TryInteract(operationId);
        }

        public override string OfferLabel => logic != null ? logic.Label : "Upgrade";

        private void Awake()
        {
            if (spriteRenderer != null && spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                spriteRenderer.color = placeholderColor;
                spriteRenderer.transform.localScale = new Vector3(placeholderSize.x, placeholderSize.y, 1f);
            }
        }
    }
}
