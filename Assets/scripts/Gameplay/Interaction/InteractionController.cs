// @trace DR-88 DR-89 DR-90 DR-92 DR-122 DR-123 DR-125 FR-13-03 FR-14-04 FR-14-05 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Tracks the single nearest registered interactable within range, exposes its structured
    /// prompt for the HUD and forwards interactions: a press edge triggers Instant targets
    /// once; holding drives Hold targets via HoldTick until released/moved/cleared. Zero
    /// per-frame allocations: prompts are structs and target lookup scans a fixed array.
    /// </summary>
    public sealed class InteractionController : MonoBehaviour
    {
        [SerializeField] private InteractableBehaviour[] interactables;

        private int operationCounter;
        private InteractionPrompt currentPrompt;
        private InteractableBehaviour holdTarget;

        public InteractionPrompt CurrentPrompt => currentPrompt;
        public InteractableBehaviour CurrentTarget { get; private set; }
        public TransactionOutcome LastOutcome { get; private set; }

        /// <summary>
        /// Replaces the registered interactable set. Used at startup when doors and hatches
        /// (scene objects discovered by MapObjectSystem) are added to the facilities that
        /// were wired in the scene.
        /// </summary>
        public void SetInteractables(InteractableBehaviour[] items)
        {
            interactables = items ?? new InteractableBehaviour[0];
            CancelHold();
            CurrentTarget = null;
            currentPrompt = default;
        }

        public void BindForSession()
        {
            CancelHold();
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

        /// <summary>Clears target, hold state and prompt (player death / teardown).</summary>
        public void Clear()
        {
            CancelHold();
            CurrentTarget = null;
            currentPrompt = default;
        }

        /// <summary>Cancels the active hold interaction if any (damage, pause, end, leave).</summary>
        public void CancelHold()
        {
            if (holdTarget == null)
            {
                return;
            }

            holdTarget.HoldCancel();
            holdTarget = null;
        }

        /// <summary>
        /// Called once per Running frame. Returns the transaction outcome only when an Instant
        /// interaction was submitted this frame, otherwise TransactionResult.None.
        /// </summary>
        public TransactionOutcome Tick(Vector2 playerPosition, bool interactPressed, bool interactHeld, float deltaTime, bool playerMoved)
        {
            InteractableBehaviour target = FindNearest(playerPosition);
            CurrentTarget = target;
            currentPrompt = target != null ? target.GetPrompt() : default;

            TransactionOutcome outcome = default;

            if (interactPressed && target != null && target.Kind == InteractionKind.Instant)
            {
                operationCounter++;
                LastOutcome = target.Interact("interact:" + operationCounter);
                outcome = LastOutcome;
                currentPrompt = target.GetPrompt();
            }

            bool holdEligible = interactHeld && target != null && target.Kind == InteractionKind.Hold;
            if (holdEligible)
            {
                if (holdTarget != target)
                {
                    CancelHold();
                    holdTarget = target;
                }

                holdTarget.HoldTick(deltaTime, playerMoved);
            }
            else
            {
                CancelHold();
            }

            return outcome;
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
                float sqr = item.DistanceSquared(playerPosition);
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
