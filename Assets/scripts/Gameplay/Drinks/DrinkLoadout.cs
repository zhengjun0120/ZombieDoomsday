// @trace DR-144 DR-145 DR-146 DR-149 FR-10-03 FR-10-04 SYS-10 SYS-03
namespace ZombieDoomsday.Gameplay.Drinks
{
    using System.Collections.Generic;
    using ZombieDoomsday.Gameplay.Weapons;

    /// <summary>
    /// Per-run ownership of normal drinks (pure C#). Each purchase registers one stacked
    /// source on the player and all weapons through WeaponStatService (the first uses
    /// "drink:&lt;id&gt;", later purchases "drink:&lt;id&gt;#2", "#3"...), up to the drink's
    /// configured MaxPurchases. Purchase counts reset with the loadout on a new run.
    /// </summary>
    public sealed class DrinkLoadout
    {
        private readonly Dictionary<string, int> purchases = new Dictionary<string, int>();

        /// <summary>Distinct drink kinds currently owned (one or more purchases each).</summary>
        public int Count => purchases.Count;

        public bool Owns(string drinkId)
        {
            return PurchaseCount(drinkId) > 0;
        }

        /// <summary>How many times the drink has been bought this run (0 when never bought).</summary>
        public int PurchaseCount(string drinkId)
        {
            int count;
            return !string.IsNullOrEmpty(drinkId) && purchases.TryGetValue(drinkId, out count) ? count : 0;
        }

        public bool TryGrant(DrinkDefinition drink, WeaponStatService stats)
        {
            if (stats == null || string.IsNullOrEmpty(drink.Id))
            {
                return false;
            }

            int owned = PurchaseCount(drink.Id);
            if (owned >= drink.MaxPurchases)
            {
                return false;
            }

            int next = owned + 1;
            string sourceId = next == 1 ? "drink:" + drink.Id : "drink:" + drink.Id + "#" + next;
            if (!stats.AddGlobalSource(sourceId, drink.ToModifiers()))
            {
                return false;
            }

            purchases[drink.Id] = next;
            return true;
        }

        public void Reset()
        {
            purchases.Clear();
        }
    }
}
