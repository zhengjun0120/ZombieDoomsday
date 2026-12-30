// @trace DR-108 DR-114 FR-04-01 SYS-04
namespace ZombieDoomsday.Gameplay.Map
{
    using UnityEngine;

    /// <summary>
    /// Deterministic fan-out of tear spots around one hatch so several zombies can tear the
    /// same boards side by side instead of colliding over a single point (which blocked all
    /// tearing when two zombies shared the spot). Four slots: tangent +, centre, tangent -
    /// and one step further outwards. Pure math, no engine state, EditMode-testable.
    /// </summary>
    public static class HatchTearSlots
    {
        public const int SlotCount = 4;
        public const float SideOffset = 0.72f;
        public const float BackOffset = 0.7f;

        /// <summary>
        /// Crowded tearing: a zombie within CrowdReachDistance of its tear slot stops pushing
        /// and tears from where it stands once another zombie is within CrowdRadius. Sized for
        /// the 1.5x exploder (collider radius 0.48, two touching bodies ~0.96 apart) and the
        /// 0.72 slot spacing, so a large pair never grinds at a hatch without tearing.
        /// </summary>
        public const float CrowdReachDistance = 2.0f;
        public const float CrowdRadius = 1.5f;

        /// <summary>
        /// World position of <paramref name="slotIndex"/> for a hatch. Outward is derived from
        /// the hatch exit cell centre toward the spawn position, so the layout stays data-driven.
        /// </summary>
        public static Vector2 PositionFor(Vector2 tearPosition, Vector2 exitCenter, Vector2 spawnPosition, int slotIndex)
        {
            Vector2 outward = spawnPosition - exitCenter;
            if (outward.sqrMagnitude < 0.0001f)
            {
                outward = spawnPosition - tearPosition;
            }

            if (outward.sqrMagnitude < 0.0001f)
            {
                outward = Vector2.left;
            }

            outward.Normalize();
            var tangent = new Vector2(-outward.y, outward.x);
            int slot = ((slotIndex % SlotCount) + SlotCount) % SlotCount;
            switch (slot)
            {
                case 0:
                    return tearPosition + tangent * SideOffset;
                case 2:
                    return tearPosition - tangent * SideOffset;
                case 3:
                    return tearPosition + outward * BackOffset;
                default:
                    return tearPosition;
            }
        }
    }
}
