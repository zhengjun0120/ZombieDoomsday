// @trace DR-82 DR-83 DR-84 DR-85 FR-08-01 FR-08-02 FR-08-03 FR-08-04 FR-08-05 SYS-08
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class WeaponPurchasePointLogicTests
    {
        private EconomyWallet wallet;
        private TransactionService transactions;
        private WeaponInventory inventory;
        private WeaponPurchasePointLogic logic;

        private static WeaponDefinition Rifle()
        {
            return new WeaponDefinition("Rifle", 25f, 0.12f, 1.6f, 24, 120, 24f, 1.2f, 0.6f);
        }

        private static WeaponDefinition Pistol()
        {
            return new WeaponDefinition("Pistol", 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f);
        }

        [SetUp]
        public void SetUp()
        {
            wallet = new EconomyWallet();
            transactions = new TransactionService(wallet);
            inventory = new WeaponInventory(2);
            inventory.Add(new WeaponRuntime(Pistol()));
            logic = new WeaponPurchasePointLogic(Rifle(), 500, 100, inventory, transactions, wallet);
        }

        [Test]
        public void NotOwned_StatesReflectGold()
        {
            Assert.AreEqual(WeaponOfferState.BuyInsufficientGold, logic.Evaluate());

            wallet.Grant(500);
            Assert.AreEqual(WeaponOfferState.BuyAvailable, logic.Evaluate());
        }

        [Test]
        public void Buy_Succeeds_AddsWeapon_AsCurrent_AndKeepsScore()
        {
            wallet.Grant(600);

            var outcome = logic.TryInteract("interact:1");

            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(500, outcome.Cost);
            Assert.IsTrue(logic.OwnsWeapon);
            Assert.AreEqual(100, wallet.Gold);
            Assert.AreEqual(600, wallet.Score, "buying must not reduce score");
            Assert.AreEqual(2, inventory.Count);
            Assert.AreEqual("Rifle", inventory.Current.Definition.DisplayName, "bought weapon becomes current");
        }

        [Test]
        public void Buy_InsufficientGold_NoSideEffects()
        {
            wallet.Grant(499);

            var outcome = logic.TryInteract("interact:1");

            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual("insufficient_gold", outcome.ReasonId);
            Assert.IsFalse(logic.OwnsWeapon);
            Assert.AreEqual(1, inventory.Count);
            Assert.AreEqual(499, wallet.Gold);
            Assert.AreEqual(499, wallet.Score);
        }

        [Test]
        public void OwnedWithFullMagazineAndReserve_IsRefillNotNeeded_AndInteractionIsFree()
        {
            wallet.Grant(1000);
            logic.TryInteract("interact:1"); // buy
            int goldAfterBuy = wallet.Gold;

            Assert.AreEqual(WeaponOfferState.RefillNotNeeded, logic.Evaluate());
            var outcome = logic.TryInteract("interact:2");

            Assert.AreEqual(TransactionResult.RefusedCondition, outcome.Result);
            Assert.AreEqual("ammo_full", outcome.ReasonId);
            Assert.AreEqual(goldAfterBuy, wallet.Gold, "ammo full refill must not charge");
            Assert.AreEqual(1000, wallet.Score);
        }

        [Test]
        public void Refill_OnlyMagazineMissing_AlsoWorksForWeaponFromBox()
        {
            var rifle = new WeaponRuntime(Rifle());
            inventory.Add(rifle);
            wallet.Grant(100);
            rifle.TryFire();
            Assert.AreEqual(WeaponOfferState.RefillAvailable, logic.Evaluate());
            Assert.IsTrue(logic.TryInteract("refill").IsSuccess);
            Assert.AreEqual(24, rifle.AmmoInMagazine);
            Assert.AreEqual(120, rifle.ReserveAmmo);
            Assert.AreEqual(0, wallet.Gold);
            Assert.AreEqual(2, inventory.Count);
        }

        [Test]
        public void Refill_RestoresMagazineAndReserve_AndChargesRefillPrice()
        {
            wallet.Grant(1000);
            logic.TryInteract("interact:1"); // buy rifle, gold 500

            // Consume reserve: reload after firing spends reserve ammo.
            var rifle = inventory.Current;
            rifle.TryFire();
            rifle.TryReload();
            rifle.Tick(10f); // reload completes: one round moved from reserve
            Assert.AreEqual(119, rifle.ReserveAmmo);
            rifle.TryFire();
            rifle.TryReload();
            Assert.AreEqual(WeaponOfferState.RefillAvailable, logic.Evaluate());

            var outcome = logic.TryInteract("interact:2");

            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(100, outcome.Cost);
            Assert.AreEqual(400, wallet.Gold);
            Assert.AreEqual(1000, wallet.Score);
            Assert.IsFalse(rifle.IsReloading);
            Assert.AreEqual(24, rifle.AmmoInMagazine);
            Assert.AreEqual(120, rifle.ReserveAmmo, "reserve is refilled to its maximum");
            Assert.AreEqual(WeaponOfferState.RefillNotNeeded, logic.Evaluate());
        }

        [Test]
        public void Refill_InsufficientGold_NoSideEffects()
        {
            wallet.Grant(500);
            logic.TryInteract("interact:1"); // buy rifle, gold 0
            var rifle = inventory.Current;
            rifle.TryFire();
            rifle.TryReload();
            rifle.Tick(10f);

            Assert.AreEqual(WeaponOfferState.RefillInsufficientGold, logic.Evaluate());
            var outcome = logic.TryInteract("interact:2");

            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual(0, wallet.Gold);
            Assert.AreEqual(119, rifle.ReserveAmmo, "failed refill must not change ammo");
        }

        [Test]
        public void DuplicateOperation_DoesNotChargeTwice()
        {
            wallet.Grant(1000);

            var first = logic.TryInteract("interact:1");
            var second = logic.TryInteract("interact:1");

            Assert.AreEqual(TransactionResult.Success, first.Result);
            Assert.AreEqual(TransactionResult.RefusedDuplicate, second.Result);
            Assert.AreEqual(500, wallet.Gold, "single charge only");
            Assert.AreEqual(2, inventory.Count);
        }

        [Test]
        public void Buy_WhenInventoryFull_ReplacesCurrentWeapon()
        {
            wallet.Grant(1000);
            inventory.Add(new WeaponRuntime(new WeaponDefinition("Shotgun", 30f, 0.8f, 2f, 6, 30, 16f, 0.6f, 0.5f)));
            Assert.AreEqual("Pistol", inventory.Current.Definition.DisplayName, "initial weapon is still current");

            logic.TryInteract("interact:1");

            Assert.AreEqual(2, inventory.Count, "slot count stays at the cap");
            Assert.AreEqual("Rifle", inventory.Current.Definition.DisplayName, "bought weapon replaces the current slot");
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreEqual("Shotgun", inventory.Current.Definition.DisplayName, "the other slot is untouched");
        }
    }
}
