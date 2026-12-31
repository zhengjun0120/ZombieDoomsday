// @trace DR-44 DR-48 DR-49 FR-03-05 FR-03-07 SYS-03
namespace ZombieDoomsday.Gameplay.Weapons
{
    using System.Collections.Generic;

    /// <summary>Weapon slots (default 3). Each weapon keeps its own ammo and state; swapping cancels reload.</summary>
    public sealed class WeaponInventory
    {
        public const int DefaultMaxSlots = 3;

        private readonly List<WeaponRuntime> slots = new List<WeaponRuntime>();
        private readonly int maxSlots;
        private int currentIndex;

        public WeaponInventory(int maxSlots = DefaultMaxSlots)
        {
            this.maxSlots = maxSlots < 1 ? 1 : maxSlots;
        }

        public int Count => slots.Count;
        public int MaxSlots => maxSlots;
        public int CurrentIndex => currentIndex;
        public WeaponRuntime Current => slots.Count > 0 ? slots[currentIndex] : null;
        public IReadOnlyList<WeaponRuntime> Weapons => slots;

        /// <summary>First owned weapon whose stable WeaponId matches; null when not owned.</summary>
        public WeaponRuntime FindById(string weaponId)
        {
            if (string.IsNullOrEmpty(weaponId))
            {
                return null;
            }

            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Definition.WeaponId == weaponId)
                {
                    return slots[i];
                }
            }

            return null;
        }

        public bool Add(WeaponRuntime weapon)
        {
            if (weapon == null || slots.Count >= maxSlots)
            {
                return false;
            }

            slots.Add(weapon);
            return true;
        }

        /// <summary>
        /// FR-03-06 acquisition rule: goes into a free slot and becomes current when one exists;
        /// otherwise replaces the current weapon (its reload is cancelled). The new weapon is current.
        /// </summary>
        public bool AddOrReplaceCurrent(WeaponRuntime weapon)
        {
            if (weapon == null)
            {
                return false;
            }

            if (slots.Count < maxSlots)
            {
                slots.Add(weapon);
                currentIndex = slots.Count - 1;
                return true;
            }

            if (slots.Count == 0)
            {
                return false;
            }

            slots[currentIndex].CancelReload();
            slots[currentIndex] = weapon;
            return true;
        }

        public bool TrySwap()
        {
            if (slots.Count < 2)
            {
                return false;
            }

            slots[currentIndex].CancelReload();
            currentIndex = (currentIndex + 1) % slots.Count;
            return true;
        }

        /// <summary>Ammo pickups restore every slot, including a weapon mid-reload.</summary>
        public void RefillAllAmmo()
        {
            foreach (var weapon in slots)
                weapon.RefillAllAmmo();
        }

        public void Reset()
        {
            slots.Clear();
            currentIndex = 0;
        }
    }
}
