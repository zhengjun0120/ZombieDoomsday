// @trace DR-137 DR-144 DR-145 DR-150 FR-10-01 FR-10-04 FR-06-04 FR-06-05 SYS-10 SYS-06
namespace ZombieDoomsday.Gameplay.Drinks
{
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Weapons;

    public enum DrinkOfferState
    {
        BuyAvailable,
        BuyInsufficientGold,
        LimitReached
    }

    /// <summary>
    /// Business logic of one drink machine (pure C#): buys its drink through the unified
    /// transaction service (gold only, never score). Drinks can be bought repeatedly up to
    /// the configured purchase limit (drink config Max Purchases); each purchase stacks the
    /// drink's effect. Reaching the limit refuses further charges.
    /// </summary>
    public sealed class DrinkMachineLogic
    {
        private readonly DrinkDefinition drink;
        private readonly TransactionService transactions;
        private readonly EconomyWallet wallet;
        private readonly DrinkLoadout loadout;
        private readonly WeaponStatService stats;

        public DrinkMachineLogic(
            DrinkDefinition drink,
            TransactionService transactions,
            EconomyWallet wallet,
            DrinkLoadout loadout,
            WeaponStatService stats)
        {
            this.drink = drink;
            this.transactions = transactions;
            this.wallet = wallet;
            this.loadout = loadout;
            this.stats = stats;
        }

        public DrinkDefinition Drink => drink;
        public string DrinkId => drink.Id;
        public string DisplayName => drink.DisplayName;
        public int Price => drink.Price;
        public int MaxPurchases => drink.MaxPurchases;
        public int PurchaseCount => loadout != null ? loadout.PurchaseCount(drink.Id) : 0;

        public DrinkOfferState Evaluate()
        {
            if (PurchaseCount >= drink.MaxPurchases)
            {
                return DrinkOfferState.LimitReached;
            }

            return wallet != null && wallet.CanAfford(drink.Price)
                ? DrinkOfferState.BuyAvailable
                : DrinkOfferState.BuyInsufficientGold;
        }

        public TransactionOutcome TryInteract(string operationId)
        {
            return transactions.TryExecute(operationId, drink.Price, Validate, Commit);
        }

        private string Validate()
        {
            return PurchaseCount >= drink.MaxPurchases ? "limit_reached" : null;
        }

        private void Commit()
        {
            if (loadout != null)
            {
                loadout.TryGrant(drink, stats);
            }
        }
    }
}
