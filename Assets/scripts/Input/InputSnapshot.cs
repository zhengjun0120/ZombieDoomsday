// @trace DR-14 DR-20
namespace ZombieDoomsday.Input
{
    using UnityEngine;

    /// <summary>
    /// Read-only per-frame input snapshot. Valid for the frame it was sampled in;
    /// holds no scene references except the aim world point value.
    /// </summary>
    public readonly struct InputSnapshot
    {
        public readonly Vector2 Move;
        public readonly Vector3 AimWorld;
        public readonly bool FireHeld;
        public readonly bool FirePressed;
        public readonly bool ReloadPressed;
        public readonly bool InteractPressed;
        public readonly bool InteractHeld;
        public readonly bool SwapPressed;
        public readonly bool PausePressed;
        public readonly bool NextRoundPressed;

        public InputSnapshot(
            Vector2 move,
            Vector3 aimWorld,
            bool fireHeld,
            bool firePressed,
            bool reloadPressed,
            bool interactPressed,
            bool interactHeld,
            bool swapPressed,
            bool pausePressed,
            bool nextRoundPressed = false)
        {
            Move = move;
            AimWorld = aimWorld;
            FireHeld = fireHeld;
            FirePressed = firePressed;
            ReloadPressed = reloadPressed;
            InteractPressed = interactPressed;
            InteractHeld = interactHeld;
            SwapPressed = swapPressed;
            PausePressed = pausePressed;
            NextRoundPressed = nextRoundPressed;
        }

        public static InputSnapshot Empty => new InputSnapshot(Vector2.zero, Vector3.zero, false, false, false, false, false, false, false);
    }
}
