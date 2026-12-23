// @trace DR-88 DR-89 DR-90 DR-92 FR-13-03 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Tracks the single nearest registered interactable within range, exposes its structured
    /// prompt for the HUD and forwards at most one interaction per key press. Zero per-frame
    /// allocations: prompts are structs and target lookup scans a fixed array.
    /// </summary>
    public sealed class InteractionController : MonoBehaviour
    {
        [SerializeField] private InteractableBehaviour[] interactables;

        private int operationCounter;
        private InteractionPrompt currentPrompt;

        public InteractionPrompt CurrentPrompt => currentPrompt;
        public InteractableBehaviour CurrentTarget { get; private set; }
        public TransactionOutcome LastOutcome { get; private set; }

        public void BindForSession()
        {
            operationCounter = 0;
            currentPrompt = default;
            LastOutcome = default;
            CurrentTarget = null;
            if (interactables == null)
            {
                return;
            }

            for (int i = 0; i < interactables.Length; i++)
            {
                if (interactables[i] != null)
                {
                    interactables[i].BindForSession();
                }
            }
        }

        /// <summary>Clears target and prompt (player death / teardown).</summary>
        public void Clear()
        {
            CurrentTarget = null;
            currentPrompt = default;
        }

        /// <summary>
        /// Called once per Running frame. Returns the transaction outcome only when an
        /// interaction was submitted this frame, otherwise TransactionResult.None.
        /// </summary>
        public TransactionOutcome Tick(Vector2 playerPosition, bool interactPressed)
        {
            InteractableBehaviour target = FindNearest(playerPosition);
            CurrentTarget = target;
            currentPrompt = target != null ? target.GetPrompt() : default;

            if (interactPressed && target != null)
            {
                operationCounter++;
                LastOutcome = target.Interact("interact:" + operationCounter);
                return LastOutcome;
            }

            return default;
        }

        private InteractableBehaviour FindNearest(Vector2 playerPosition)
        {
            if (interactables == null || interactables.Length == 0)
            {
                return null;
            }

            InteractableBehaviour best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < interactables.Length; i++)
            {
                var item = interactables[i];
                if (item == null || !item.isActiveAndEnabled)
                {
                    continue;
                }

                float radius = item.InteractionRadius;
                float sqr = ((Vector2)item.Position - playerPosition).sqrMagnitude;
                if (sqr <= radius * radius && sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = item;
                }
            }

            return best;
        }
    }
}
