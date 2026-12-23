// @trace DR-131 DR-132 DR-133 DR-134 FR-10-05 SYS-03
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class WeaponStatServiceTests
    {
        private static WeaponDefinition Weapon(string name)
        {
            return new WeaponDefinition(name, 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f);
        }

        [Test]
        public void AddGlobalSource_AppliesToPlayerAndAllWeapons()
        {
            var stats = new StatBlock();
            var inventory = new WeaponInventory(2);
            var a = new WeaponRuntime(Weapon("A"));
            var b = new WeaponRuntime(Weapon("B"));
            inventory.Add(a);
            inventory.Add(b);
            var service = new WeaponStatService(inventory, stats);

            Assert.IsTrue(service.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) }));
            Assert.AreEqual(24f, a.Damage, 0.0001f);
            Assert.AreEqual(24f, b.Damage, 0.0001f);
            Assert.IsTrue(service.HasGlobalSource("drink.damage"));

            Assert.IsTrue(service.AddGlobalSource("drink.health", new[] { new StatModifier(StatId.PlayerMaxHealth, ModifierOp.Multiply, 1.25f) }));
            Assert.AreEqual(125f, stats.Evaluate(StatId.PlayerMaxHealth, 100f), 0.0001f);
        }

        [Test]
        public void AttachWeapon_NewWeaponInheritsExistingGlobalSources()
        {
            var stats = new StatBlock();
            var inventory = new WeaponInventory(2);
            var service = new WeaponStatService(inventory, stats);
            service.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) });
            service.AddGlobalSource("drop:double_damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 2f) });

            var late = new WeaponRuntime(Weapon("Late"));
            inventory.Add(late);
            service.AttachWeapon(late);

            Assert.AreEqual(48f, late.Damage, 0.0001f, "20 * 1.2 * 2");
        }

        [Test]
        public void AddGlobalSource_DuplicateId_IsRefused_AndDoesNotStack()
        {
            var stats = new StatBlock();
            var inventory = new WeaponInventory(2);
            var weapon = new WeaponRuntime(Weapon("A"));
            inventory.Add(weapon);
            var service = new WeaponStatService(inventory, stats);

            Assert.IsTrue(service.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) }));
            Assert.IsFalse(service.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) }));
            Assert.AreEqual(1, service.GlobalSourceCount);
            Assert.AreEqual(24f, weapon.Damage, 0.0001f);
        }

        [Test]
        public void RemoveGlobalSource_OnlyRemovesThatSource()
        {
            var stats = new StatBlock();
            var inventory = new WeaponInventory(2);
            var weapon = new WeaponRuntime(Weapon("A"));
            inventory.Add(weapon);
            var service = new WeaponStatService(inventory, stats);
            service.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) });
            service.AddGlobalSource("drop:double_damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 2f) });
            Assert.AreEqual(48f, weapon.Damage, 0.0001f);

            Assert.IsTrue(service.RemoveGlobalSource("drop:double_damage"));
            Assert.AreEqual(24f, weapon.Damage, 0.0001f);
            Assert.IsFalse(service.HasGlobalSource("drop:double_damage"));
            Assert.IsTrue(service.HasGlobalSource("drink.damage"));
            Assert.IsFalse(service.RemoveGlobalSource("drop:double_damage"), "second remove is a no-op");
        }

        [Test]
        public void MultiSource_Evaluation_StacksCorrectly()
        {
            var stats = new StatBlock();
            var inventory = new WeaponInventory(2);
            var weapon = new WeaponRuntime(Weapon("A"));
            inventory.Add(weapon);
            var service = new WeaponStatService(inventory, stats);
            service.AddGlobalSource("drink.damage", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.2f) });
            service.AddGlobalSource("drink.fire", new[] { new StatModifier(StatId.WeaponFireInterval, ModifierOp.Multiply, 0.85f) });
            service.AddGlobalSource("drink.reload", new[] { new StatModifier(StatId.WeaponReloadTime, ModifierOp.Multiply, 0.8f) });

            Assert.AreEqual(24f, weapon.Damage, 0.0001f);
            Assert.AreEqual(0.17f, weapon.FireInterval, 0.0001f);
            Assert.AreEqual(0.96f, weapon.ReloadSeconds, 0.0001f);
        }
    }
}
