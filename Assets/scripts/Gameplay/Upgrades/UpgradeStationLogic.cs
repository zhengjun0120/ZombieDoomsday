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
    /// Business logic of the upgrade station (pure C#): every weapon follows its own
    /// multi-level upgrade track (per-weapon prices and modifiers). One interaction buys
    /// the next level of the currently held weapon through the unified transaction service
    /// (device sources "upgrade:device" / "upgrade:device:&lt;n&gt;"). Never touches score.
    /// Swapping weapons switches to that weapon's next level.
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

        /// <summary>Price of the held weapon's next level; 0 when there is no weapon or it is maxed.</summary>
        public int Price
        {
            get
            {
                int tier;
                UpgradeStepDefinition step;
                return ResolveNextStep(out tier, out step) ? step.Price : 0;
            }
        }

        /// <summary>Device levels already bought on the held weapon (next level index = CurrentTier, 0-based).</summary>
        public int CurrentTier
        {
            get
            {
                WeaponRuntime current = inventory != null ? inventory.Current : null;
                return current != null && registry != null ? registry.GetDeviceUpgradeTier(current) : 0;
            }
        }

        /// <summary>Levels configured for the held weapon's track (0 when none or no weapon).</summary>
        public int MaxTier
        {
            get
            {
                WeaponRuntime current = inventory != null ? inventory.Current : null;
                return current != null ? definition.MaxTier(current.Definition.WeaponId) : 0;
            }
        }

        public UpgradeOfferState Evaluate()
        {
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current == null)
            {
                return UpgradeOfferState.NoWeapon;
            }

            int tier;
            UpgradeStepDefinition step;
            if (!ResolveNextStep(out tier, out step))
            {
                return UpgradeOfferState.AlreadyUpgraded;
            }

            return wallet != null && wallet.CanAfford(step.Price)
                ? UpgradeOfferState.Available
                : UpgradeOfferState.InsufficientGold;
        }

        public TransactionOutcome TryInteract(string operationId)
        {
            int expectedTier;
            UpgradeStepDefinition step;
            bool hasStep = ResolveNextStep(out expectedTier, out step);
            int price = hasStep ? step.Price : 0;
            return transactions.TryExecute(
                operationId,
                price,
                () => Validate(expectedTier, hasStep),
                () => Commit(expectedTier));
        }

        /// <summary>
        /// Resolves the held weapon's next level (0-based tier + step). False when there is no
        /// weapon, the weapon is maxed, or the next configured level has no modifiers.
        /// </summary>
        private bool ResolveNextStep(out int tier, out UpgradeStepDefinition step)
        {
            tier = 0;
            step = default(UpgradeStepDefinition);
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current == null)
            {
                return false;
            }

            tier = registry != null ? registry.GetDeviceUpgradeTier(current) : 0;
            return definition.TryGetStep(current.Definition.WeaponId, tier, out step);
        }

        private string Validate(int expectedTier, bool hadStep)
        {
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current == null)
            {
                return "no_weapon";
            }

            if (!hadStep)
            {
                return "already_upgraded";
            }

            int tier;
            UpgradeStepDefinition step;
            if (!ResolveNextStep(out tier, out step) || tier != expectedTier)
            {
                return "already_upgraded";
            }

            return null;
        }

        private void Commit(int expectedTier)
        {
            WeaponRuntime current = inventory != null ? inventory.Current : null;
            if (current == null || registry == null)
            {
                return;
            }

            UpgradeStepDefinition step;
            if (definition.TryGetStep(current.Definition.WeaponId, expectedTier, out step))
            {
                registry.TryAddDeviceUpgrade(current, step.ToModifiers(), expectedTier + 1);
            }
        }
    }
}
