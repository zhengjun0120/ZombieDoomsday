// @trace DR-87 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;

    /// <summary>
    /// Unified interaction contract (SYS-13). Every facility derives from this and is
    /// registered on InteractionController: weapon buy point now; doors, drinks, upgrade
    /// station, mystery box and board repair join later. This batch handles single-press
    /// interaction; hold interactions extend this contract in the map/defense batch.
    /// </summary>
    public abstract class InteractableBehaviour : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 1.4f;

        public Vector2 Position => transform.position;
        public float InteractionRadius => interactionRadius;

        public abstract InteractionPrompt GetPrompt();

        public abstract TransactionOutcome Interact(string operationId);

        /// <summary>Called on session start/reset so the facility rebinds to the new run.</summary>
        public virtual void BindForSession()
        {
        }
    }
}
