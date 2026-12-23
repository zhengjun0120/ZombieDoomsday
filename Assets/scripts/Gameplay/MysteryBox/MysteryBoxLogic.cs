// @trace DR-159 DR-160 DR-161 DR-162 DR-163 DR-164 DR-165 DR-167 DR-168 FR-11-01 FR-11-02 FR-11-03 FR-11-04 FR-11-05 FR-11-07 FR-11-08 SYS-11 SYS-06
namespace ZombieDoomsday.Gameplay.MysteryBox
{
    using ZombieDoomsday.Gameplay.Common;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    /// <summary>
    /// Mystery box state machine (pure C#): Idle -> Spinning -> Idle. The weighted result is
    /// computed from the inventory snapshot and fixed at the moment the gold transaction
    /// commits; the spin duration only presents that fixed result. Owned weapons carry a
    /// reduced weight but are still possible; duplicates add one mystery-box upgrade source.
    /// </summary>
    public sealed class MysteryBoxLogic
    {
        private readonly MysteryBoxDefinition definition;
        private readonly WeaponInventory inventory;
        private readonly WeaponUpgradeRegistry registry;
        private readonly WeaponStatService stats;
        private readonly TransactionService transactions;
        private readonly EconomyWallet wallet;
        private readonly IRandomSource random;

        private WeaponDefinition pendingWeapon;
        private MysteryBoxResultType pendingType;

        public MysteryBoxLogic(
            MysteryBoxDefinition definition,
            WeaponInventory inventory,
            WeaponUpgradeRegistry registry,
            WeaponStatService stats,
            TransactionService transactions,
            EconomyWallet wallet,
            IRandomSource random)
        {
            this.definition = definition;
            this.inventory = inventory;
            this.registry = registry;
            this.stats = stats;
            this.transactions = transactions;
            this.wallet = wallet;
            this.random = random;
        }

        public MysteryBoxState State { get; private set; }
        public float SpinRemaining { get; private set; }
        public MysteryBoxResult LastResult { get; private set; }
        public int Price => definition.Price;
        public string Label => definition.Label;
        public float SpinSeconds => definition.SpinSeconds;

        public MysteryBoxOfferState Evaluate()
        {
            if (State == MysteryBoxState.Spinning)
            {
                return MysteryBoxOfferState.Busy;
            }

            if (definition.Pool == null || definition.Pool.Length == 0)
            {
                return MysteryBoxOfferState.None;
            }

            return wallet != null && wallet.CanAfford(definition.Price)
                ? MysteryBoxOfferState.OpenAvailable
                : MysteryBoxOfferState.OpenInsufficientGold;
        }

        public TransactionOutcome TryStart(string operationId)
        {
            return transactions.TryExecute(operationId, definition.Price, ValidateStart, CommitStart);
        }

        /// <summary>Advances the spin; returns true exactly once when the fixed result is applied.</summary>
        public bool Tick(float deltaTime)
        {
            if (State != MysteryBoxState.Spinning)
            {
                return false;
            }

            SpinRemaining -= deltaTime;
            if (SpinRemaining > 0f)
            {
                return false;
            }

            Complete();
            return true;
        }

        public void Reset()
        {
            State = MysteryBoxState.Idle;
            SpinRemaining = 0f;
            LastResult = default;
            pendingWeapon = default;
            pendingType = MysteryBoxResultType.None;
        }

        private string ValidateStart()
        {
            if (State != MysteryBoxState.Idle)
            {
                return "busy";
            }

            if (definition.Pool == null || definition.Pool.Length == 0)
            {
                return "no_pool";
            }

            return null;
        }

        private void CommitStart()
        {
            pendingWeapon = Draw();
            pendingType = inventory != null && inventory.FindById(pendingWeapon.WeaponId) != null
                ? MysteryBoxResultType.DuplicateUpgrade
                : MysteryBoxResultType.NewWeapon;
            State = MysteryBoxState.Spinning;
            SpinRemaining = definition.SpinSeconds;
        }

        private void Complete()
        {
            State = MysteryBoxState.Idle;
            SpinRemaining = 0f;

            if (pendingType == MysteryBoxResultType.NewWeapon)
            {
                var runtime = new WeaponRuntime(pendingWeapon);
                if (inventory != null)
                {
                    inventory.AddOrReplaceCurrent(runtime);
                }

                if (stats != null)
                {
                    stats.AttachWeapon(runtime);
                }

                LastResult = new MysteryBoxResult(MysteryBoxResultType.NewWeapon, pendingWeapon.DisplayName, 0);
            }
            else if (pendingType == MysteryBoxResultType.DuplicateUpgrade)
            {
                WeaponRuntime owned = inventory != null ? inventory.FindById(pendingWeapon.WeaponId) : null;
                int stacks = 0;
                if (owned != null && registry != null && registry.AddMysteryUpgrade(owned, definition.RepeatUpgradeModifiers()))
                {
                    stacks = registry.GetMysteryStacks(owned);
                }

                LastResult = new MysteryBoxResult(MysteryBoxResultType.DuplicateUpgrade, pendingWeapon.DisplayName, stacks);
            }
            else
            {
                LastResult = default;
            }

            pendingWeapon = default;
            pendingType = MysteryBoxResultType.None;
        }

        private WeaponDefinition Draw()
        {
            WeaponDefinition[] pool = definition.Pool;
            float total = 0f;
            for (int i = 0; i < pool.Length; i++)
            {
                total += WeightOf(pool[i]);
            }

            if (total <= 0f)
            {
                return pool[0];
            }

            float roll = (random != null ? random.Next01() : 0f) * total;
            int lastPositive = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                float weight = WeightOf(pool[i]);
                if (weight <= 0f)
                {
                    continue;
                }

                lastPositive = i;
                roll -= weight;
                if (roll < 0f)
                {
                    return pool[i];
                }
            }

            return pool[lastPositive];
        }

        private float WeightOf(WeaponDefinition weapon)
        {
            bool owned = inventory != null && inventory.FindById(weapon.WeaponId) != null;
            return owned ? definition.OwnedWeightFactor : 1f;
        }
    }
}
