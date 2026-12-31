// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Common;

    /// <summary>
    /// Pure rules for what follows the boss's explode skill: two zombies of random non-boss
    /// kinds appear on walkable cells around the blast. Randomness is injected so EditMode
    /// tests can pin the picks, and ring placement is validated through a walkability
    /// predicate without touching physics.
    /// </summary>
    public static class BossExplosionSummons
    {
        public const int Count = 2;

        private static readonly Vector2[] RingOffsets =
        {
            new Vector2(1.5f, 0f),
            new Vector2(-1.5f, 0f),
            new Vector2(0f, 1.5f),
            new Vector2(0f, -1.5f),
            new Vector2(1.1f, 1.1f),
            new Vector2(-1.1f, 1.1f),
            new Vector2(1.1f, -1.1f),
            new Vector2(-1.1f, -1.1f)
        };

        /// <summary>
        /// Picks <paramref name="count"/> type ids uniformly at random from the non-Boss
        /// definitions (repeats allowed, so both summons may share a kind). Empty when no
        /// non-boss zombie kind is configured.
        /// </summary>
        public static string[] PickTypeIds(IReadOnlyList<ZombieDefinition> candidates, IRandomSource random, int count = Count)
        {
            if (candidates == null || count <= 0)
            {
                return new string[0];
            }

            var selectable = new List<string>();
            for (int i = 0; i < candidates.Count; i++)
            {
                ZombieDefinition definition = candidates[i];
                if (definition.Mechanic == ZombieMechanicKind.Boss || string.IsNullOrEmpty(definition.Id))
                {
                    continue;
                }

                selectable.Add(definition.Id);
            }

            if (selectable.Count == 0)
            {
                return new string[0];
            }

            var picks = new string[count];
            for (int i = 0; i < count; i++)
            {
                float roll = random != null ? random.Next01() : 0f;
                if (roll < 0f)
                {
                    roll = 0f;
                }

                int index = (int)(roll * selectable.Count);
                if (index >= selectable.Count)
                {
                    index = selectable.Count - 1;
                }

                picks[i] = selectable[index];
            }

            return picks;
        }

        /// <summary>
        /// Picks up to <paramref name="count"/> distinct ring points around the blast that
        /// satisfy <paramref name="isOpen"/> (walkable cell test), starting from a random
        /// ring position. Missing points fall back to the center so summons never vanish
        /// when the ring is blocked by walls.
        /// </summary>
        public static Vector2[] PickSpawnPositions(Vector2 center, int count, Func<Vector2, bool> isOpen, IRandomSource random)
        {
            if (count <= 0)
            {
                return new Vector2[0];
            }

            var picks = new Vector2[count];
            int start = 0;
            if (random != null && RingOffsets.Length > 0)
            {
                float roll = random.Next01();
                int shifted = (int)(roll * RingOffsets.Length);
                start = ((shifted % RingOffsets.Length) + RingOffsets.Length) % RingOffsets.Length;
            }

            int found = 0;
            for (int pass = 0; pass < RingOffsets.Length && found < count; pass++)
            {
                int index = (start + pass) % RingOffsets.Length;
                Vector2 candidate = center + RingOffsets[index];
                if (isOpen != null && !isOpen(candidate))
                {
                    continue;
                }

                picks[found++] = candidate;
            }

            for (int i = found; i < count; i++)
            {
                picks[i] = center;
            }

            return picks;
        }
    }
}
