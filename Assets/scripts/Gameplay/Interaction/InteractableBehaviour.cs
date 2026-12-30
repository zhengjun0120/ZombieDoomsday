// @trace DR-122 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;

    public enum InteractionKind
    {
        Instant,
        Hold
    }

    /// <summary>
    /// Unified interaction contract (SYS-13). Every facility derives from this and is
    /// registered on InteractionController. Instant interactions (weapon buy point, doors)
    /// use Interact; hold interactions (board repair) are driven by HoldTick/HoldCancel.
    /// </summary>
    public abstract class InteractableBehaviour : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 1.4f;

        public Vector2 Position => transform.position;
        public float InteractionRadius => interactionRadius;
        public virtual float DistanceSquared(Vector2 playerPosition) => (Position - playerPosition).sqrMagnitude;

        /// <summary>Runtime wiring hook for interactables created from config at runtime.</summary>
        protected void SetInteractionRadius(float value)
        {
            if (value > 0f)
            {
                interactionRadius = value;
            }
        }

        public virtual InteractionKind Kind => InteractionKind.Instant;

        /// <summary>Short label of the offer used for purchase feedback/toasts; empty when not applicable.</summary>
        public virtual string OfferLabel => string.Empty;

        public abstract InteractionPrompt GetPrompt();

        public abstract TransactionOutcome Interact(string operationId);

        /// <summary>Driven every Running frame while the interact key is held on this target.</summary>
        public virtual void HoldTick(float deltaTime, bool playerMoved)
        {
        }

        /// <summary>Cancels any in-progress hold interaction (key release, move, damage, pause, leaving range).</summary>
        public virtual void HoldCancel()
        {
        }

        /// <summary>Called on session start/reset so the facility rebinds to the new run.</summary>
        public virtual void BindForSession()
        {
        }
    }
}
