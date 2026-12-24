// @trace DR-114 DR-116 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Pure crowd steering helper used on top of real zombie collision volumes: each moving
    /// zombie blends a repulsion away from nearby zombies into its path direction so groups
    /// fan out around each other instead of grinding into a jam. Separation never pushes a
    /// zombie backwards: the negative forward part is dropped, the sideways slide kept, and
    /// the resulting magnitude is preserved (clamped to 1) so a blocker ahead slows the zombie
    /// down gradually and a tiny remainder means "wait in queue". No engine state is touched;
    /// EditMode-testable.
    /// </summary>
    public static class CrowdAvoidance
    {
        /// <summary>Neighbours closer than this (centre to centre) influence the direction.</summary>
        public const float DefaultRadius = 0.95f;

        /// <summary>How strongly separation bends the path; 4 cancels forward motion around 0.72 (just before contact at 0.64).</summary>
        public const float DefaultWeight = 4f;

        private const float QueueDeadZone = 0.05f;

        public static Vector2 Steer(
            Vector2 moveDirection,
            Vector2 position,
            IList<Vector2> otherPositions,
            float radius = DefaultRadius,
            float weight = DefaultWeight)
        {
            if (moveDirection.sqrMagnitude <= 0.000001f)
            {
                return Vector2.zero;
            }

            Vector2 dir = moveDirection.normalized;
            if (otherPositions == null || otherPositions.Count == 0 || radius <= 0.0001f)
            {
                return dir;
            }

            Vector2 separation = Vector2.zero;
            float radiusSqr = radius * radius;
            for (int i = 0; i < otherPositions.Count; i++)
            {
                Vector2 away = position - otherPositions[i];
                float sqr = away.sqrMagnitude;
                if (sqr >= radiusSqr)
                {
                    continue;
                }

                if (sqr <= 0.00000001f)
                {
                    // Exact overlap: deterministic side step perpendicular to the path.
                    separation += new Vector2(-dir.y, dir.x);
                    continue;
                }

                float dist = Mathf.Sqrt(sqr);
                separation += (away / dist) * (1f - dist / radius);
            }

            if (separation.sqrMagnitude <= 0.000001f)
            {
                return dir;
            }

            Vector2 combined = dir + separation * weight;

            // Never move backwards because of a neighbour: drop the negative forward part,
            // keep the sideways slide. A blocker dead ahead leaves a tiny remainder.
            float forward = Vector2.Dot(combined, dir);
            if (forward < 0f)
            {
                combined -= dir * forward;
            }

            float magnitude = combined.magnitude;
            if (magnitude <= QueueDeadZone)
            {
                return Vector2.zero;
            }

            return magnitude > 1f ? combined / magnitude : combined;
        }
    }
}
