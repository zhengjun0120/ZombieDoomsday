// @trace DR-107 DR-121 FR-05-03 FR-05-04 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using System.Collections.Generic;

    /// <summary>
    /// Round-scoped snapshot of eligible hatches: hatch objects that are unlocked when the
    /// round starts (initially available or unlocked by an opened door), optionally narrowed
    /// by the round's allowed hatch selection. If none are accessible, use all unlocked
    /// hatches so an unpaid door cannot stall the wave. Unlocking a
    /// hatch mid-round does not add it until the next BeginRound snapshot. Spawns either take
    /// the next hatch round-robin or ask for a specific hatch id (fixed hatch override).
    /// </summary>
    public sealed class MapSpawnSelector
    {
        private readonly List<HatchDefinition> slots = new List<HatchDefinition>();
        private int nextIndex;

        public int Count => slots.Count;
        public IReadOnlyList<HatchDefinition> Slots => slots;

        public void BeginRound(HatchDefinition[] hatches, ICollection<string> unlockedHatchIds)
        {
            BeginRound(hatches, unlockedHatchIds, null);
        }

        public void BeginRound(HatchDefinition[] hatches, ICollection<string> unlockedHatchIds, IReadOnlyList<string> allowedHatchIds)
        {
            slots.Clear();
            nextIndex = 0;
            if (hatches == null || unlockedHatchIds == null)
            {
                return;
            }

            bool anyAllowed = false;
            for (int i = 0; i < hatches.Length; i++)
            {
                var hatch = hatches[i];
                if (string.IsNullOrEmpty(hatch.Id) || !unlockedHatchIds.Contains(hatch.Id))
                {
                    continue;
                }

                slots.Add(hatch);
                if (allowedHatchIds != null && ContainsId(allowedHatchIds, hatch.Id))
                    anyAllowed = true;
            }

            if (anyAllowed)
            {
                for (int i = slots.Count - 1; i >= 0; i--)
                    if (!ContainsId(allowedHatchIds, slots[i].Id)) slots.RemoveAt(i);
            }
        }

        public bool TryGetNext(out HatchDefinition hatch)
        {
            if (slots.Count == 0)
            {
                hatch = default;
                return false;
            }

            hatch = slots[nextIndex % slots.Count];
            nextIndex++;
            return true;
        }

        /// <summary>Looks up a specific hatch in this round's eligible snapshot (fixed hatch override).</summary>
        public bool TryGetById(string hatchId, out HatchDefinition hatch)
        {
            hatch = default;
            if (string.IsNullOrEmpty(hatchId))
            {
                return false;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Id == hatchId)
                {
                    hatch = slots[i];
                    return true;
                }
            }

            return false;
        }

        public void Clear()
        {
            slots.Clear();
            nextIndex = 0;
        }

        private static bool ContainsId(IReadOnlyList<string> ids, string id)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
