// @trace DR-135 DR-140 DR-141 DR-163 DR-164 FR-09-03 FR-09-04 FR-11-05 SYS-03 SYS-09 SYS-11
namespace ZombieDoomsday.Gameplay.Weapons
{
    using System.Collections.Generic;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>
    /// Tracks per-weapon upgrade sources: device upgrades with one independent source per
    /// bought level ("upgrade:device" for level 1, "upgrade:device:&lt;n&gt;" for level n)
    /// and any number of mystery-box stacks (source "upgrade:mystery:&lt;n&gt;"). Keyed by
    /// the weapon runtime instance so upgrades follow the weapon and never leak to
    /// replacements. Pure C#.
    /// </summary>
    public sealed class WeaponUpgradeRegistry
    {
        public const string DeviceSourceId = "upgrade:device";
        public const string MysterySourcePrefix = "upgrade:mystery:";

        private readonly Dictionary<WeaponRuntime, int> deviceTiers = new Dictionary<WeaponRuntime, int>();
        private readonly Dictionary<WeaponRuntime, int> mysteryStacks = new Dictionary<WeaponRuntime, int>();

        public bool HasDeviceUpgrade(WeaponRuntime weapon)
        {
            return GetDeviceUpgradeTier(weapon) > 0;
        }

        /// <summary>Number of device upgrade levels bought on this weapon (0 = none).</summary>
        public int GetDeviceUpgradeTier(WeaponRuntime weapon)
        {
            if (weapon == null)
            {
                return 0;
            }

            int tier;
            return deviceTiers.TryGetValue(weapon, out tier) ? tier : 0;
        }

        /// <summary>Legacy single-level device upgrade: applies level 1 once, then refuses.</summary>
        public bool TryAddDeviceUpgrade(WeaponRuntime weapon, StatModifier[] modifiers)
        {
            return TryAddDeviceUpgrade(weapon, modifiers, 1);
        }

        /// <summary>
        /// Adds the next device upgrade level. <paramref name="tier"/> is 1-based and must be
        /// exactly current tier + 1, so levels are bought in order and never skipped or repeated.
        /// </summary>
        public bool TryAddDeviceUpgrade(WeaponRuntime weapon, StatModifier[] modifiers, int tier)
        {
            if (weapon == null || modifiers == null || modifiers.Length == 0 || tier < 1)
            {
                return false;
            }

            if (tier != GetDeviceUpgradeTier(weapon) + 1)
            {
                return false;
            }

            string sourceId = tier == 1 ? DeviceSourceId : DeviceSourceId + ":" + tier;
            if (!weapon.Stats.AddSource(sourceId, modifiers))
            {
                return false;
            }

            deviceTiers[weapon] = tier;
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
            deviceTiers.Clear();
            mysteryStacks.Clear();
        }
    }
}
