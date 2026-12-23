// @trace DR-137 DR-138 DR-139 DR-140 DR-141 FR-09-01 FR-09-02 FR-09-03 FR-09-04 SYS-09 SYS-06
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Upgrades;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class UpgradeStationLogicTests
    {
        private static WeaponRuntime Weapon(string name)
        {
            return new WeaponRuntime(new WeaponDefinition(name, 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f));
        }

        private sealed class Fixture
        {
            public readonly EconomyWallet wallet = new EconomyWallet();
            public readonly TransactionService transactions;
            public readonly WeaponInventory inventory = new WeaponInventory(2);
            public readonly WeaponUpgradeRegistry registry = new WeaponUpgradeRegistry();
            public readonly UpgradeStationLogic logic;

            public Fixture()
            {
                transactions = new TransactionService(wallet);
                logic = new UpgradeStationLogic(
                    new UpgradeDefinition("Upgrade Station", 400, StatId.WeaponDamage, ModifierOp.Multiply, 1.35f),
                    inventory,
                    registry,
                    transactions,
                    wallet);
            }
        }

        [Test]
        public void NoWeapon_EvaluatesNoWeapon_AndRefusesInteraction()
        {
            var f = new Fixture();
            f.wallet.Grant(1000);
            Assert.AreEqual(UpgradeOfferState.NoWeapon, f.logic.Evaluate());
            var outcome = f.logic.TryInteract("op-0");
            Assert.AreEqual(TransactionResult.RefusedCondition, outcome.Result);
            Assert.AreEqual(1000, f.wallet.Gold);
        }

        [Test]
        public void InsufficientGold_RefusesWithoutSideEffects()
        {
            var f = new Fixture();
            var pistol = Weapon("Pistol");
            f.inventory.Add(pistol);
            f.wallet.Grant(399);
            Assert.AreEqual(UpgradeOfferState.InsufficientGold, f.logic.Evaluate());

            var outcome = f.logic.TryInteract("op-1");
            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual(399, f.wallet.Gold);
            Assert.AreEqual(399, f.wallet.Score, "score untouched");
            Assert.IsFalse(f.registry.HasDeviceUpgrade(pistol));
            Assert.AreEqual(20f, pistol.Damage, 0.0001f);
        }

        [Test]
        public void Upgrade_SpendsGoldOnly_AndImprovesCurrentWeapon_Once()
        {
            var f = new Fixture();
            var pistol = Weapon("Pistol");
            f.inventory.Add(pistol);
            f.wallet.Grant(500);
            Assert.AreEqual(UpgradeOfferState.Available, f.logic.Evaluate());

            var outcome = f.logic.TryInteract("op-1");
            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(100, f.wallet.Gold);
            Assert.AreEqual(500, f.wallet.Score, "score is never spent");
            Assert.IsTrue(f.registry.HasDeviceUpgrade(pistol));
            Assert.AreEqual(27f, pistol.Damage, 0.0001f);
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate());

            var again = f.logic.TryInteract("op-2");
            Assert.AreEqual(TransactionResult.RefusedCondition, again.Result);
            Assert.AreEqual(100, f.wallet.Gold, "already upgraded refuses charge");
            Assert.AreEqual(27f, pistol.Damage, 0.0001f);
        }

        [Test]
        public void Upgrade_FollowsCurrentWeapon_NotOtherSlots()
        {
            var f = new Fixture();
            var pistol = Weapon("Pistol");
            var rifle = Weapon("Rifle");
            f.inventory.Add(pistol);
            f.inventory.Add(rifle);
            f.inventory.TrySwap(); // current = Rifle
            Assert.AreEqual("Rifle", f.inventory.Current.Definition.DisplayName);
            f.wallet.Grant(1000);

            Assert.IsTrue(f.logic.TryInteract("op-1").IsSuccess);
            Assert.IsTrue(f.registry.HasDeviceUpgrade(rifle));
            Assert.IsFalse(f.registry.HasDeviceUpgrade(pistol), "unheld weapon is untouched");
            Assert.AreEqual(20f, pistol.Damage, 0.0001f);
            Assert.AreEqual(UpgradeOfferState.AlreadyUpgraded, f.logic.Evaluate());

            f.inventory.TrySwap(); // current = Pistol
            Assert.AreEqual(UpgradeOfferState.Available, f.logic.Evaluate(), "unupgraded weapon can be upgraded after swap");
            Assert.IsTrue(f.logic.TryInteract("op-2").IsSuccess);
            Assert.IsTrue(f.registry.HasDeviceUpgrade(pistol));
            Assert.AreEqual(200, f.wallet.Gold);

            var replacement = Weapon("Replacement");
            Assert.IsFalse(f.registry.HasDeviceUpgrade(replacement), "a replaced/new weapon carries no upgrade");
        }
    }
}
