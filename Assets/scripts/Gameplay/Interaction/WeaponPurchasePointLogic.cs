// @trace DR-81 DR-82 DR-83 DR-84 DR-85 FR-03-06 FR-08-02 FR-08-03 FR-08-04 SYS-08
namespace ZombieDoomsday.Gameplay.Interaction
{
    using System;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Weapons;

    public enum WeaponOfferState
    {
        BuyAvailable,
        BuyInsufficientGold,
        RefillAvailable,
        RefillInsufficientGold,
        RefillNotNeeded
    }

    /// <summary>
    /// Business logic of one weapon purchase point (pure C#). Not owned -> buy; owned ->
    /// refill magazine and reserve. All gold spending goes through TransactionService and never touches
    /// score. Acquired weapons follow FR-03-06 via WeaponInventory.AddOrReplaceCurrent.
    /// </summary>
    public sealed class WeaponPurchasePointLogic
    {
        private readonly WeaponDefinition offer;
        private readonly int purchasePrice;
        private readonly int refillPrice;
        private readonly WeaponInventory inventory;
        private readonly TransactionService transactions;
        private readonly EconomyWallet wallet;
        private readonly Action<WeaponRuntime> onWeaponCreated;
        // The same weapon can also be obtained from a mystery box, or replaced later.
        private WeaponRuntime OwnedWeapon => inventory.FindById(offer.WeaponId);

        public WeaponPurchasePointLogic(
            WeaponDefinition offer,
            int purchasePrice,
            int refillPrice,
            WeaponInventory inventory,
            TransactionService transactions,
            EconomyWallet wallet,
            Action<WeaponRuntime> onWeaponCreated = null)
        {
            this.offer = offer;
            this.purchasePrice = purchasePrice < 0 ? 0 : purchasePrice;
            this.refillPrice = refillPrice < 0 ? 0 : refillPrice;
            this.inventory = inventory;
            this.transactions = transactions;
            this.wallet = wallet;
            this.onWeaponCreated = onWeaponCreated;
        }

        public string OfferLabel => offer.DisplayName ?? string.Empty;
        public int PurchasePrice => purchasePrice;
        public int RefillPrice => refillPrice;
        public bool OwnsWeapon => OwnedWeapon != null;

        public WeaponOfferState Evaluate()
        {
            if (!OwnsWeapon)
            {
                return wallet.CanAfford(purchasePrice)
                    ? WeaponOfferState.BuyAvailable
                    : WeaponOfferState.BuyInsufficientGold;
            }

            if (OwnedWeapon.IsAmmoFull)
            {
                return WeaponOfferState.RefillNotNeeded;
            }

            return wallet.CanAfford(refillPrice)
                ? WeaponOfferState.RefillAvailable
                : WeaponOfferState.RefillInsufficientGold;
        }

        /// <summary>Runs the buy or refill transaction through the unified transaction service.</summary>
        public TransactionOutcome TryInteract(string operationId)
        {
            if (!OwnsWeapon)
            {
                return transactions.TryExecute(operationId, purchasePrice, ValidatePurchase, CommitPurchase);
            }

            return transactions.TryExecute(operationId, refillPrice, ValidateRefill, CommitRefill);
        }

        private string ValidatePurchase()
        {
            return OwnsWeapon ? "already_owned" : null;
        }

        private void CommitPurchase()
        {
            var runtime = new WeaponRuntime(offer);
            inventory.AddOrReplaceCurrent(runtime);
            if (onWeaponCreated != null)
            {
                onWeaponCreated(runtime);
            }
        }

        private string ValidateRefill()
        {
            if (!OwnsWeapon)
            {
                return "not_owned";
            }

            return OwnedWeapon.IsAmmoFull ? "ammo_full" : null;
        }

        private void CommitRefill()
        {
            OwnedWeapon.RefillAllAmmo();
        }
    }
}
