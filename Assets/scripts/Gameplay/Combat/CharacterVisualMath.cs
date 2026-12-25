// @trace SYS-02 SYS-04 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Shared 8-way mapping for the hand-authored character sheets. The art stores five
    /// unique views (N, NE, E, SE, S); the west half of the compass is the same art flipped
    /// horizontally. Index 0..4 maps to those five rows; do not rotate whole sprites anymore.
    /// </summary>
    public static class CharacterVisualMath
    {
        public const int UniqueDirectionCount = 5;

        /// <summary>Returns the row index 0..4 and sets flipX for SW/W/NW.</summary>
        public static int UniqueDirection(Vector2 direction, out bool flipX)
        {
            flipX = false;
            if (direction.sqrMagnitude <= 0.000001f)
            {
                return 0;
            }

            // 0 = up (N), 90 = right (E), 180 = down (S), -90 = left (W).
            float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            int sector = Mathf.RoundToInt(angle / 45f);
            sector %= 8;
            if (sector < 0)
            {
                sector += 8;
            }

            if (sector > 4)
            {
                flipX = true;
                return 8 - sector;
            }

            return sector;
        }
    }
}
