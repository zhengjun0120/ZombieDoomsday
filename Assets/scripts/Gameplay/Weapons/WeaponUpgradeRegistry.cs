// @trace DR-135 DR-140 DR-141 DR-163 DR-164 FR-09-03 FR-09-04 FR-11-05 SYS-03 SYS-09 SYS-11
namespace ZombieDoomsday.Gameplay.Weapons
{
    using System.Collections.Generic;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>
    /// Tracks per-weapon upgrade sources: one device upgrade (source "upgrade:device") and
    /// any number of mystery-box stacks (source "upgrade:mystery:&lt;n&gt;"). Keyed by the
    /// weapon runtime instance so upgrades follow the weapon and never leak to replacements.
    /// Pure C#.
    /// </summary>
    public sealed class WeaponUpgradeRegistry
    {
        public const string DeviceSourceId = "upgrade:device";
        public const string MysterySourcePrefix = "upgrade:mystery:";

        private readonly HashSet<WeaponRuntime> deviceUpgraded = new HashSet<WeaponRuntime>();
        private readonly Dictionary<WeaponRuntime, int> mysteryStacks = new Dictionary<WeaponRuntime, int>();

        public bool HasDeviceUpgrade(WeaponRuntime weapon)
        {
            return weapon != null && deviceUpgraded.Contains(weapon);
        }

        public bool TryAddDeviceUpgrade(WeaponRuntime weapon, StatModifier[] modifiers)
        {
            if (weapon == null || modifiers == null || modifiers.Length == 0 || deviceUpgraded.Contains(weapon))
            {
                return false;
            }

            if (!weapon.Stats.AddSource(DeviceSourceId, modifiers))
            {
                return false;
            }

            deviceUpgraded.Add(weapon);
            weapon.RefillAllAmmo();
            return true;
        }

        public int GetMysteryStacks(WeaponRuntime weapon)
        {
            if (weapon == null)
            {
                return 0;
            }

            int stacks;
            return mysteryStacks.TryGetValue(weapon, out stacks) ? stacks : 0;
        }

        /// <summary>Adds one more mystery-box stack as its own source id. Returns true on success.</summary>
        public bool AddMysteryUpgrade(WeaponRuntime weapon, StatModifier[] modifiers)
        {
            if (weapon == null || modifiers == null || modifiers.Length == 0)
            {
                return false;
            }

            int stacks;
            if (!mysteryStacks.TryGetValue(weapon, out stacks))
            {
                stacks = 0;
            }

            int next = stacks + 1;
            if (!weapon.Stats.AddSource(MysterySourcePrefix + next, modifiers))
            {
                return false;
            }

            mysteryStacks[weapon] = next;
            weapon.RefillAllAmmo();
            return true;
        }

        public void Clear()
        {
            deviceUpgraded.Clear();
            mysteryStacks.Clear();
        }
    }
}
