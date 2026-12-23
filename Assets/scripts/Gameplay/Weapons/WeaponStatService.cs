// @trace DR-131 DR-132 DR-133 DR-134 FR-10-05 SYS-03
namespace ZombieDoomsday.Gameplay.Weapons
{
    using System.Collections.Generic;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>
    /// Applies player-wide modification sources (drinks, timed drops) to the player stat
    /// block and to every owned weapon's stat block, and lets newly acquired weapons inherit
    /// all currently active global sources. Pure C#; no per-frame work.
    /// </summary>
    public sealed class WeaponStatService
    {
        private sealed class GlobalSource
        {
            public string Id;
            public StatModifier[] Modifiers;
        }

        private readonly WeaponInventory inventory;
        private readonly StatBlock playerStats;
        private readonly List<GlobalSource> globals = new List<GlobalSource>();

        public WeaponStatService(WeaponInventory inventory, StatBlock playerStats)
        {
            this.inventory = inventory;
            this.playerStats = playerStats;
        }

        public int GlobalSourceCount => globals.Count;

        /// <summary>Copies every active global source into the weapon's own StatBlock.</summary>
        public void AttachWeapon(WeaponRuntime weapon)
        {
            if (weapon == null)
            {
                return;
            }

            for (int i = 0; i < globals.Count; i++)
            {
                weapon.Stats.AddSource(globals[i].Id, globals[i].Modifiers);
            }
        }

        /// <summary>
        /// Registers a source once (duplicate ids are refused, never stacked) and applies it
        /// to the player stat block and every owned weapon.
        /// </summary>
        public bool AddGlobalSource(string sourceId, StatModifier[] modifiers)
        {
            if (string.IsNullOrEmpty(sourceId) || modifiers == null || modifiers.Length == 0)
            {
                return false;
            }

            if (HasGlobalSource(sourceId))
            {
                return false;
            }

            var copy = new StatModifier[modifiers.Length];
            for (int i = 0; i < modifiers.Length; i++)
            {
                copy[i] = modifiers[i];
            }

            globals.Add(new GlobalSource { Id = sourceId, Modifiers = copy });
            if (playerStats != null)
            {
                playerStats.AddSource(sourceId, copy);
            }

            if (inventory != null)
            {
                for (int i = 0; i < inventory.Weapons.Count; i++)
                {
                    inventory.Weapons[i].Stats.AddSource(sourceId, copy);
                }
            }

            return true;
        }

        /// <summary>Removes only this source from the player and every owned weapon.</summary>
        public bool RemoveGlobalSource(string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId))
            {
                return false;
            }

            int index = -1;
            for (int i = 0; i < globals.Count; i++)
            {
                if (globals[i].Id == sourceId)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                return false;
            }

            globals.RemoveAt(index);
            if (playerStats != null)
            {
                playerStats.RemoveSource(sourceId);
            }

            if (inventory != null)
            {
                for (int i = 0; i < inventory.Weapons.Count; i++)
                {
                    inventory.Weapons[i].Stats.RemoveSource(sourceId);
                }
            }

            return true;
        }

        public bool HasGlobalSource(string sourceId)
        {
            if (string.IsNullOrEmpty(sourceId))
            {
                return false;
            }

            for (int i = 0; i < globals.Count; i++)
            {
                if (globals[i].Id == sourceId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
