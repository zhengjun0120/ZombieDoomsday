// @trace DR-107 DR-121 FR-05-03 FR-05-04 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using System.Collections.Generic;

    /// <summary>
    /// Round-scoped round-robin over hatches that are unlocked when the round starts
    /// (initially available or unlocked by an opened door). Unlocking a hatch mid-round
    /// does not add it until the next BeginRound snapshot.
    /// </summary>
    public sealed class MapSpawnSelector
    {
        private readonly List<HatchDefinition> slots = new List<HatchDefinition>();
        private int nextIndex;

        public int Count => slots.Count;
        public IReadOnlyList<HatchDefinition> Slots => slots;

        public void BeginRound(HatchDefinition[] hatches, ICollection<string> unlockedHatchIds)
        {
            slots.Clear();
            nextIndex = 0;
            if (hatches == null || unlockedHatchIds == null)
            {
                return;
            }

            for (int i = 0; i < hatches.Length; i++)
            {
                var hatch = hatches[i];
                if (!string.IsNullOrEmpty(hatch.Id) && unlockedHatchIds.Contains(hatch.Id))
                {
                    slots.Add(hatch);
                }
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

        public void Clear()
        {
            slots.Clear();
            nextIndex = 0;
        }
    }
}
