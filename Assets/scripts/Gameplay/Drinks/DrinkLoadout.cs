// @trace DR-144 DR-145 DR-146 DR-149 FR-10-03 FR-10-04 SYS-10 SYS-03
namespace ZombieDoomsday.Gameplay.Drinks
{
    using System.Collections.Generic;
    using ZombieDoomsday.Gameplay.Weapons;

    /// <summary>
    /// Per-run ownership of normal drinks (pure C#). Granting a drink registers its global
    /// source on the player and all weapons through WeaponStatService; duplicates are refused
    /// so the same drink never stacks.
    /// </summary>
    public sealed class DrinkLoadout
    {
        private readonly HashSet<string> owned = new HashSet<string>();

        public int Count => owned.Count;

        public bool Owns(string drinkId)
        {
            return !string.IsNullOrEmpty(drinkId) && owned.Contains(drinkId);
        }

        public bool TryGrant(DrinkDefinition drink, WeaponStatService stats)
        {
            if (stats == null || string.IsNullOrEmpty(drink.Id) || !owned.Add(drink.Id))
            {
                return false;
            }

            return stats.AddGlobalSource("drink:" + drink.Id, drink.ToModifiers());
        }

        public void Reset()
        {
            owned.Clear();
        }
    }
}
