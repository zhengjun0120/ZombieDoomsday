// @trace DR-143 DR-144 DR-145 DR-150 DR-179 FR-10-01 FR-10-04 FR-13-03 FR-13-05 SYS-10 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Drinks;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Scene view of one drink machine (Instant interaction). Prompts follow the drink offer
    /// state (including how many of the configured purchases were already made); purchasing
    /// goes through DrinkMachineLogic and the unified transaction service. Missing art falls
    /// back to a tinted runtime square. No collider (never blocks movement).
    /// </summary>
    public sealed class DrinkMachineView : InteractableBehaviour
    {
        [SerializeField] private string drinkId = "";
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color placeholderColor = new Color(0.85f, 0.3f, 0.3f, 1f);
        [SerializeField] private Vector2 placeholderSize = new Vector2(0.9f, 1.8f);

        private DrinkMachineLogic logic;

        public string DrinkId => drinkId;
        public string DrinkName => logic != null ? logic.DisplayName : string.Empty;

        public void Bind(DrinkMachineLogic value)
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
                case DrinkOfferState.BuyAvailable:
                    return new InteractionPrompt(
                        InteractionPromptKind.DrinkBuy, logic.DisplayName, logic.Price, logic.PurchaseCount, logic.MaxPurchases);
                case DrinkOfferState.BuyInsufficientGold:
                    return new InteractionPrompt(
                        InteractionPromptKind.DrinkBuyInsufficientGold, logic.DisplayName, logic.Price, logic.PurchaseCount, logic.MaxPurchases);
                case DrinkOfferState.LimitReached:
                    return new InteractionPrompt(
                        InteractionPromptKind.DrinkLimitReached, logic.DisplayName, 0, logic.PurchaseCount, logic.MaxPurchases);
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

        public override string OfferLabel => logic != null ? logic.DisplayName : string.Empty;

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
