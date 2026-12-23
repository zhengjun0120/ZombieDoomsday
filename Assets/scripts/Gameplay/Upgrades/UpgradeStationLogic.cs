// @trace DR-137 DR-138 DR-139 DR-140 DR-141 FR-09-01 FR-09-02 FR-09-03 FR-09-04 SYS-09 SYS-06
namespace ZombieDoomsday.Gameplay.Upgrades
{
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Weapons;

    public enum UpgradeOfferState
    {
        Available,
        InsufficientGold,
        AlreadyUpgraded,
        NoWeapon
    }

    /// <summary>
    /// Business logic of the upgrade station (pure C#): upgrades the currently held weapon
    /// once through the unified transaction service by adding the independent source
    /// "upgrade:device". Never touches score.
    /// </summary>
    public sealed class UpgradeStationLogic
    {
        private readonly UpgradeDefinition definition;
        private readonly WeaponInventory inventory;
        private readonly WeaponUpgradeRegistry registry;
        private readonly TransactionService transactions;
        private readonly EconomyWallet wallet;

        public UpgradeStationLogic(
            UpgradeDefinition definition,
            WeaponInventory inventory,
            WeaponUpgradeRegistry registry,
            TransactionService transactions,
            EconomyWallet wallet)
        {
            this.definition = definition;
            this.inventory = inventory;
            this.registry = registry;
            this.transactions = transactions;
            this.wallet = wallet;
        }

        public UpgradeDefinition Definition => definition;
        public string Label => definition.Label;
        public int Price => definition.Price;

        public UpgradeOfferState Evaluate()
        {
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current == null)
            {
                return UpgradeOfferState.NoWeapon;
            }

            if (registry != null && registry.HasDeviceUpgrade(current))
            {
                return UpgradeOfferState.AlreadyUpgraded;
            }

            return wallet != null && wallet.CanAfford(definition.Price)
                ? UpgradeOfferState.Available
                : UpgradeOfferState.InsufficientGold;
        }

        public TransactionOutcome TryInteract(string operationId)
        {
            return transactions.TryExecute(operationId, definition.Price, Validate, Commit);
        }

        private string Validate()
        {
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current == null)
            {
                return "no_weapon";
            }

            return registry != null && registry.HasDeviceUpgrade(current) ? "already_upgraded" : null;
        }

        private void Commit()
        {
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current != null && registry != null)
            {
                registry.TryAddDeviceUpgrade(current, definition.ToModifiers());
            }
        }
    }
}
