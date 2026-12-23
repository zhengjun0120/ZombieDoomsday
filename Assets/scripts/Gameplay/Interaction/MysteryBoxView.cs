// @trace DR-159 DR-165 DR-166 DR-167 DR-179 FR-11-01 FR-11-06 FR-11-07 FR-13-03 SYS-11 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.MysteryBox;

    /// <summary>
    /// Scene view of the mystery box (Instant interaction). Idle shows the closed box, the
    /// spin state shows open/spin frames driven by the logic's SpinRemaining (so pausing the
    /// game clock freezes the animation). Missing art falls back to tinted squares.
    /// </summary>
    public sealed class MysteryBoxView : InteractableBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [SerializeField] private Sprite[] spinSprites;
        [SerializeField] private Color closedPlaceholderColor = new Color(0.4f, 0.3f, 0.55f, 1f);
        [SerializeField] private Color openPlaceholderColor = new Color(0.95f, 0.85f, 0.35f, 1f);
        [SerializeField] private float spinFrameSeconds = 0.12f;

        private MysteryBoxLogic logic;
        private bool usingPlaceholder;
        private int lastSpinFrame = -1;

        public void Bind(MysteryBoxLogic value)
        {
            logic = value;
            lastSpinFrame = -1;
            RefreshVisuals();
        }

        public override InteractionPrompt GetPrompt()
        {
            if (logic == null)
            {
                return default;
            }

            switch (logic.Evaluate())
            {
                case MysteryBoxOfferState.OpenAvailable:
                    return new InteractionPrompt(InteractionPromptKind.MysteryBoxOpen, logic.Label, logic.Price);
                case MysteryBoxOfferState.OpenInsufficientGold:
                    return new InteractionPrompt(InteractionPromptKind.MysteryBoxInsufficientGold, logic.Label, logic.Price);
                case MysteryBoxOfferState.Busy:
                    return new InteractionPrompt(InteractionPromptKind.MysteryBoxBusy, logic.Label, 0);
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

            TransactionOutcome outcome = logic.TryStart(operationId);
            if (outcome.IsSuccess)
            {
                RefreshVisuals();
            }

            return outcome;
        }

        public override string OfferLabel => logic != null ? logic.Label : "Mystery Box";

        public void RefreshVisuals()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            bool spinning = logic != null && logic.State == MysteryBoxState.Spinning;
            if (usingPlaceholder)
            {
                spriteRenderer.color = spinning ? openPlaceholderColor : closedPlaceholderColor;
                return;
            }

            if (spinning)
            {
                if (spinSprites != null && spinSprites.Length > 0)
                {
                    lastSpinFrame = 0;
                    spriteRenderer.sprite = spinSprites[0];
                }
                else if (openSprite != null)
                {
                    spriteRenderer.sprite = openSprite;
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
            if (spriteRenderer == null)
            {
                return;
            }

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
                    spriteRenderer.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                }

                usingPlaceholder = true;
                spriteRenderer.color = closedPlaceholderColor;
            }
        }

        private void Update()
        {
            if (usingPlaceholder || spriteRenderer == null || logic == null)
            {
                return;
            }

            if (logic.State != MysteryBoxState.Spinning || spinSprites == null || spinSprites.Length == 0)
            {
                return;
            }

            float elapsed = logic.SpinSeconds - logic.SpinRemaining;
            int frame = spinFrameSeconds > 0f
                ? Mathf.FloorToInt(elapsed / spinFrameSeconds) % spinSprites.Length
                : 0;
            if (frame < 0)
            {
                frame = 0;
            }

            if (frame != lastSpinFrame)
            {
                lastSpinFrame = frame;
                spriteRenderer.sprite = spinSprites[frame];
            }
        }
    }
}
