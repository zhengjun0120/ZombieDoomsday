// @trace DR-82 DR-83 DR-86 DR-91 FR-08-01 FR-08-05 SYS-08 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Scene view of a weapon purchase point: maps offer states to structured prompts and
    /// forwards interaction to WeaponPurchasePointLogic. No collider (never blocks movement
    /// or bullets). When no art sprite is assigned, a runtime tinted square is used as
    /// placeholder until prop_weapon_buy.png is delivered.
    /// </summary>
    public sealed class WeaponPurchasePointView : InteractableBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Color placeholderColor = new Color(0.9f, 0.7f, 0.2f, 1f);
        [SerializeField] private Vector2 placeholderSize = new Vector2(1.2f, 1.2f);

        private static Sprite placeholderSprite;
        private WeaponPurchasePointLogic logic;

        public void BindLogic(WeaponPurchasePointLogic value)
        {
            logic = value;
        }

        private void Awake()
        {
            if (spriteRenderer != null && spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = GetPlaceholderSprite();
                spriteRenderer.color = placeholderColor;
                spriteRenderer.transform.localScale = new Vector3(placeholderSize.x, placeholderSize.y, 1f);
            }
        }

        public override InteractionPrompt GetPrompt()
        {
            if (logic == null)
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
            if (logic == null)
            {
                return new TransactionOutcome(TransactionResult.RefusedCondition, "not_bound", 0);
            }

            return logic.TryInteract(operationId);
        }

        private static Sprite GetPlaceholderSprite()
        {
            if (placeholderSprite != null)
            {
                return placeholderSprite;
            }

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "RuntimePlaceholderSquare"
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            placeholderSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            placeholderSprite.name = "RuntimePlaceholderSquare";
            return placeholderSprite;
        }
    }
}
