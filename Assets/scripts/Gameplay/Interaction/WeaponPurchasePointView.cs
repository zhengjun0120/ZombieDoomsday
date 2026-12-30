// @trace DR-82 DR-83 DR-86 DR-91 FR-08-01 FR-08-05 SYS-08 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Weapons;

    /// <summary>
    /// Scene view of a weapon purchase point: maps offer states to structured prompts and
    /// forwards interaction to WeaponPurchasePointLogic. No collider (never blocks movement
    /// or bullets). When no art sprite is assigned, a runtime tinted square is used as
    /// placeholder until prop_weapon_buy.png is delivered.
    /// </summary>
    public sealed class WeaponPurchasePointView : InteractableBehaviour
    {
        [SerializeField] private WeaponConfigAsset weaponConfig;
        [SerializeField] private bool refillOnly;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color placeholderColor = new Color(0.9f, 0.7f, 0.2f, 1f);
        [SerializeField] private Vector2 placeholderSize = new Vector2(1.2f, 1.2f);

        private WeaponPurchasePointLogic logic;
        public WeaponConfigAsset WeaponConfig => weaponConfig;
        public override string OfferLabel => logic?.OfferLabel ?? string.Empty;
        /// <summary>True when the last successful interaction was a paid ammo refill rather than a purchase.</summary>
        public bool LastInteractionWasRefill { get; private set; }

        public void BindLogic(WeaponPurchasePointLogic value)
        {
            logic = value;
        }

        private void Awake()
        {
            if (spriteRenderer != null && spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = RuntimePlaceholderSprite.GetSquare();
                spriteRenderer.color = placeholderColor;
                spriteRenderer.transform.localScale = new Vector3(placeholderSize.x, placeholderSize.y, 1f);
            }
        }

        public override InteractionPrompt GetPrompt()
        {
            if (logic == null || (refillOnly && !logic.OwnsWeapon))
            {
                return default;
            }

            switch (logic.Evaluate())
            {
                case WeaponOfferState.BuyAvailable:
                    return new InteractionPrompt(InteractionPromptKind.WeaponBuy, logic.OfferLabel, logic.PurchasePrice);
                case WeaponOfferState.BuyInsufficientGold:
                    return new InteractionPrompt(InteractionPromptKind.WeaponBuyInsufficientGold, logic.OfferLabel, logic.PurchasePrice);
                case WeaponOfferState.RefillAvailable:
                    return new InteractionPrompt(InteractionPromptKind.WeaponRefill, logic.OfferLabel, logic.RefillPrice);
                case WeaponOfferState.RefillInsufficientGold:
                    return new InteractionPrompt(InteractionPromptKind.WeaponRefillInsufficientGold, logic.OfferLabel, logic.RefillPrice);
                case WeaponOfferState.RefillNotNeeded:
                    return new InteractionPrompt(InteractionPromptKind.WeaponAmmoFull, logic.OfferLabel, 0);
                default:
                    return default;
            }
        }

        public override TransactionOutcome Interact(string operationId)
        {
            LastInteractionWasRefill = false;
            if (logic == null || (refillOnly && !logic.OwnsWeapon))
            {
                return new TransactionOutcome(TransactionResult.RefusedCondition, "not_bound", 0);
            }

            bool refilling = logic.OwnsWeapon;
            TransactionOutcome outcome = logic.TryInteract(operationId);
            LastInteractionWasRefill = refilling && outcome.IsSuccess;
            return outcome;
        }
    }
}
