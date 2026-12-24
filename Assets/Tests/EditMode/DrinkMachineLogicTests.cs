// @trace DR-137 DR-144 DR-145 DR-146 DR-148 DR-150 FR-10-01 FR-10-03 FR-10-04 FR-10-05 SYS-10 SYS-06
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Drinks;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Player;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class DrinkMachineLogicTests
    {
        private static WeaponDefinition WeaponDef(string name)
        {
            return new WeaponDefinition(name, 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f);
        }

        private static DrinkDefinition Drink(string id, string name, DrinkKind kind, int price, StatId stat, ModifierOp op, float value, int maxPurchases = 3)
        {
            return new DrinkDefinition(id, name, kind, price, new StatModifier(stat, op, value), maxPurchases);
        }

        private static DrinkMachineLogic HealthDrink(Fixture f)
        {
            return Make(f, Drink("drink.health", "Health Drink", DrinkKind.MaxHealth, 300, StatId.PlayerMaxHealth, ModifierOp.Multiply, 1.25f));
        }

        private static DrinkMachineLogic Make(Fixture f, DrinkDefinition definition)
        {
            return new DrinkMachineLogic(definition, f.transactions, f.wallet, f.loadout, f.stats);
        }

        private sealed class Fixture
        {
            public readonly EconomyWallet wallet = new EconomyWallet();
            public readonly TransactionService transactions;
            public readonly StatBlock playerStats = new StatBlock();
            public readonly WeaponInventory inventory = new WeaponInventory(2);
            public readonly WeaponStatService stats;
            public readonly DrinkLoadout loadout = new DrinkLoadout();
            public readonly WeaponRuntime pistol;
            public readonly PlayerSurvival player;

            public Fixture()
            {
                transactions = new TransactionService(wallet);
                stats = new WeaponStatService(inventory, playerStats);
                pistol = new WeaponRuntime(WeaponDef("Pistol"));
                inventory.Add(pistol);
                stats.AttachWeapon(pistol);
                player = new PlayerSurvival(new PlayerDefinition(100f, 4.5f, 3.5f, 10f), playerStats);
            }
        }

        [Test]
        public void Evaluate_ReportsBuyAvailable_WhenGoldEnough()
        {
            var f = new Fixture();
            f.wallet.Grant(300);
            Assert.AreEqual(DrinkOfferState.BuyAvailable, HealthDrink(f).Evaluate());
        }

        [Test]
        public void InsufficientGold_RefusesWithoutSideEffects()
        {
            var f = new Fixture();
            f.wallet.Grant(299);
            var logic = HealthDrink(f);
            Assert.AreEqual(DrinkOfferState.BuyInsufficientGold, logic.Evaluate());

            var outcome = logic.TryInteract("op-1");
            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual(299, f.wallet.Gold);
            Assert.AreEqual(299, f.wallet.Score, "score untouched");
            Assert.IsFalse(f.loadout.Owns("drink.health"));
            Assert.AreEqual(100f, f.player.MaxHealth, 0.0001f);
        }

        [Test]
        public void BuyingHealthDrink_MultipleTimes_StacksMaxHealth_UntilLimit_ThenRefuses()
        {
            var f = new Fixture();
            f.wallet.Grant(1000);
            var logic = HealthDrink(f);

            Assert.IsTrue(logic.TryInteract("op-1").IsSuccess);
            Assert.AreEqual(700, f.wallet.Gold);
            Assert.AreEqual(1000, f.wallet.Score, "purchase never spends score");
            Assert.IsTrue(f.loadout.Owns("drink.health"));
            Assert.AreEqual(1, f.loadout.Count, "distinct drink kinds owned");
            Assert.AreEqual(1, logic.PurchaseCount);
            Assert.AreEqual(125f, f.player.MaxHealth, 0.0001f);
            Assert.AreEqual(100f, f.player.Health, 0.0001f, "current health is not healed on purchase");

            Assert.AreEqual(DrinkOfferState.BuyAvailable, logic.Evaluate(), "limit not reached yet");
            Assert.IsTrue(logic.TryInteract("op-2").IsSuccess);
            Assert.AreEqual(400, f.wallet.Gold);
            Assert.AreEqual(2, logic.PurchaseCount);
            Assert.AreEqual(156.25f, f.player.MaxHealth, 0.0001f, "second purchase stacks the drink effect");

            Assert.IsTrue(logic.TryInteract("op-3").IsSuccess, "third purchase reaches the default configured limit");
            Assert.AreEqual(100, f.wallet.Gold);
            Assert.AreEqual(3, logic.PurchaseCount);
            Assert.AreEqual(195.3125f, f.player.MaxHealth, 0.0001f);

            Assert.AreEqual(DrinkOfferState.LimitReached, logic.Evaluate());
            var capped = logic.TryInteract("op-4");
            Assert.AreEqual(TransactionResult.RefusedCondition, capped.Result);
            Assert.AreEqual("limit_reached", capped.ReasonId);
            Assert.AreEqual(100, f.wallet.Gold, "limit reached refuses further charges");
            Assert.AreEqual(195.3125f, f.player.MaxHealth, 0.0001f, "no extra stack after the limit");
        }

        [Test]
        public void SecondPurchase_WithInsufficientGold_IsRefusedWithoutExtraStack()
        {
            var f = new Fixture();
            f.wallet.Grant(350);
            var logic = HealthDrink(f);

            Assert.IsTrue(logic.TryInteract("buy-1").IsSuccess);
            Assert.AreEqual(50, f.wallet.Gold);
            Assert.AreEqual(125f, f.player.MaxHealth, 0.0001f);

            Assert.AreEqual(DrinkOfferState.BuyInsufficientGold, logic.Evaluate());
            var second = logic.TryInteract("buy-2");
            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, second.Result);
            Assert.AreEqual(50, f.wallet.Gold);
            Assert.AreEqual(125f, f.player.MaxHealth, 0.0001f);
            Assert.AreEqual(1, logic.PurchaseCount);
        }

        [Test]
        public void PurchaseLimit_IsConfigurablePerDrink_AndRepeatedDamageStacksApplyToFutureWeapons()
        {
            var f = new Fixture();
            f.wallet.Grant(1200);
            var damage = Make(f, Drink("drink.damage", "Damage Drink", DrinkKind.Damage, 400, StatId.WeaponDamage, ModifierOp.Multiply, 1.2f, 2));
            Assert.AreEqual(2, damage.MaxPurchases);

            Assert.IsTrue(damage.TryInteract("d-1").IsSuccess);
            Assert.IsTrue(damage.TryInteract("d-2").IsSuccess);
            Assert.AreEqual(400, f.wallet.Gold);
            Assert.AreEqual(24f * 1.2f, f.pistol.Damage, 0.0001f, "two purchases stack: 20 * 1.2 * 1.2");

            Assert.AreEqual(DrinkOfferState.LimitReached, damage.Evaluate());
            Assert.AreEqual(TransactionResult.RefusedCondition, damage.TryInteract("d-3").Result);
            Assert.AreEqual(400, f.wallet.Gold);

            var rifle = new WeaponRuntime(WeaponDef("Rifle"));
            f.inventory.Add(rifle);
            f.stats.AttachWeapon(rifle);
            Assert.AreEqual(24f * 1.2f, rifle.Damage, 0.0001f, "new weapon inherits every stacked purchase source");
        }

        [Test]
        public void DifferentDrinkKinds_KeepIndependentPurchaseCounts_AndLoadoutResetClearsThem()
        {
            var f = new Fixture();
            f.wallet.Grant(2000);
            var health = HealthDrink(f);
            var damage = Make(f, Drink("drink.damage", "Damage Drink", DrinkKind.Damage, 400, StatId.WeaponDamage, ModifierOp.Multiply, 1.2f, 1));

            Assert.IsTrue(health.TryInteract("h-1").IsSuccess);
            Assert.IsTrue(damage.TryInteract("d-1").IsSuccess);
            Assert.AreEqual(DrinkOfferState.LimitReached, damage.Evaluate(), "max 1 reached for the damage drink");
            Assert.AreEqual(DrinkOfferState.BuyAvailable, health.Evaluate(), "health still has purchases left");
            Assert.AreEqual(1, f.loadout.PurchaseCount("drink.damage"));
            Assert.AreEqual(1, f.loadout.PurchaseCount("drink.health"));
            Assert.AreEqual(2, f.loadout.Count, "two distinct drink kinds owned");

            f.loadout.Reset();
            Assert.AreEqual(0, f.loadout.Count);
            Assert.AreEqual(0, f.loadout.PurchaseCount("drink.health"));
            Assert.IsFalse(f.loadout.Owns("drink.health"));
        }

        [Test]
        public void DuplicateOperationId_IsRefused_WithoutCharge()
        {
            var f = new Fixture();
            f.wallet.Grant(1000);
            var logic = HealthDrink(f);
            Assert.IsTrue(logic.TryInteract("same-op").IsSuccess);
            int goldAfter = f.wallet.Gold;

            var duplicate = logic.TryInteract("same-op");
            Assert.AreEqual(TransactionResult.RefusedDuplicate, duplicate.Result);
            Assert.AreEqual(goldAfter, f.wallet.Gold);
        }

        [Test]
        public void DamageFireReloadMoveDrinks_AffectCurrentAndFutureWeapons()
        {
            var f = new Fixture();
            f.wallet.Grant(2000);
            var damage = Make(f, Drink("drink.damage", "Damage Drink", DrinkKind.Damage, 400, StatId.WeaponDamage, ModifierOp.Multiply, 1.2f));
            var fire = Make(f, Drink("drink.fire_rate", "Fire Drink", DrinkKind.FireInterval, 350, StatId.WeaponFireInterval, ModifierOp.Multiply, 0.85f));
            var reload = Make(f, Drink("drink.reload", "Reload Drink", DrinkKind.ReloadTime, 300, StatId.WeaponReloadTime, ModifierOp.Multiply, 0.8f));
            var move = Make(f, Drink("drink.move_speed", "Move Drink", DrinkKind.MoveSpeed, 250, StatId.PlayerMoveSpeed, ModifierOp.Multiply, 1.12f));

            Assert.IsTrue(damage.TryInteract("op-d").IsSuccess);
            Assert.IsTrue(fire.TryInteract("op-f").IsSuccess);
            Assert.IsTrue(reload.TryInteract("op-r").IsSuccess);
            Assert.IsTrue(move.TryInteract("op-m").IsSuccess);

            Assert.AreEqual(24f, f.pistol.Damage, 0.0001f);
            Assert.AreEqual(0.17f, f.pistol.FireInterval, 0.0001f);
            Assert.AreEqual(0.96f, f.pistol.ReloadSeconds, 0.0001f);
            Assert.AreEqual(4.5f * 1.12f, f.playerStats.Evaluate(StatId.PlayerMoveSpeed, 4.5f), 0.0001f);

            var rifle = new WeaponRuntime(WeaponDef("Rifle"));
            f.inventory.Add(rifle);
            f.stats.AttachWeapon(rifle);
            Assert.AreEqual(24f, rifle.Damage, 0.0001f, "future weapon inherits drink sources");
            Assert.AreEqual(0.17f, rifle.FireInterval, 0.0001f);
            Assert.AreEqual(0.96f, rifle.ReloadSeconds, 0.0001f);
        }
    }
}
