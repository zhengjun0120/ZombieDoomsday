// @trace DR-135 DR-140 DR-141 DR-163 DR-164 FR-09-03 FR-09-04 FR-11-05 SYS-03 SYS-09 SYS-11
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class WeaponUpgradeRegistryTests
    {
        private static readonly StatModifier[] DeviceMods = { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.35f) };
        private static readonly StatModifier[] MysteryMods = { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.15f) };

        private static WeaponRuntime Weapon(string name)
        {
            return new WeaponRuntime(new WeaponDefinition(name, 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SuccessfulUpgrade_RefillsOnlyOnSuccess(bool device)
        {
            var registry = new WeaponUpgradeRegistry();
            var weapon = Weapon("Pistol");
            weapon.TryFire();
            weapon.TryReload();
            weapon.Tick(2f);
            weapon.TryFire();
            weapon.TryReload();
            Assert.IsTrue(device ? registry.TryAddDeviceUpgrade(weapon, DeviceMods)
                                 : registry.AddMysteryUpgrade(weapon, MysteryMods));
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(12, weapon.AmmoInMagazine);
            Assert.AreEqual(60, weapon.ReserveAmmo);
            weapon.Tick(1f);
            weapon.TryFire();
            Assert.IsFalse(device ? registry.TryAddDeviceUpgrade(weapon, DeviceMods)
                                  : registry.AddMysteryUpgrade(weapon, null));
            Assert.AreEqual(11, weapon.AmmoInMagazine);
        }

        [Test]
        public void DeviceUpgrade_AppliedOnce_ThenRefused()
        {
            var registry = new WeaponUpgradeRegistry();
            var weapon = Weapon("Pistol");
            Assert.IsFalse(registry.HasDeviceUpgrade(weapon));
            Assert.IsTrue(registry.TryAddDeviceUpgrade(weapon, DeviceMods));
            Assert.IsTrue(registry.HasDeviceUpgrade(weapon));
            Assert.AreEqual(27f, weapon.Damage, 0.0001f, "20 * 1.35");
            Assert.IsFalse(registry.TryAddDeviceUpgrade(weapon, DeviceMods), "second device upgrade is refused");
            Assert.AreEqual(27f, weapon.Damage, 0.0001f, "no double application");
        }

        [Test]
        public void MysteryUpgrades_StackWithUniqueSources()
        {
            var registry = new WeaponUpgradeRegistry();
            var weapon = Weapon("Pistol");
            Assert.AreEqual(0, registry.GetMysteryStacks(weapon));
            Assert.IsTrue(registry.AddMysteryUpgrade(weapon, MysteryMods));
            Assert.IsTrue(registry.AddMysteryUpgrade(weapon, MysteryMods));
            Assert.AreEqual(2, registry.GetMysteryStacks(weapon));
            Assert.IsTrue(weapon.Stats.HasSource("upgrade:mystery:1"));
            Assert.IsTrue(weapon.Stats.HasSource("upgrade:mystery:2"));
            Assert.AreEqual(20f * 1.15f * 1.15f, weapon.Damage, 0.0001f);
        }

        [Test]
        public void DeviceAndMystery_Coexist_AndRemoveIndependently()
        {
            var registry = new WeaponUpgradeRegistry();
            var weapon = Weapon("Pistol");
            registry.TryAddDeviceUpgrade(weapon, DeviceMods);
            registry.AddMysteryUpgrade(weapon, MysteryMods);
            Assert.AreEqual(20f * 1.35f * 1.15f, weapon.Damage, 0.0001f);

            weapon.Stats.RemoveSource(WeaponUpgradeRegistry.DeviceSourceId);
            Assert.AreEqual(20f * 1.15f, weapon.Damage, 0.0001f, "removing device source leaves mystery intact");
        }

        [Test]
        public void DeviceUpgradeTiers_StackInOrder_WithDistinctSources_AndClearResets()
        {
            var registry = new WeaponUpgradeRegistry();
            var weapon = Weapon("Pistol");
            Assert.AreEqual(0, registry.GetDeviceUpgradeTier(weapon));
            Assert.IsFalse(registry.TryAddDeviceUpgrade(weapon, DeviceMods, 2), "cannot skip level 1");

            Assert.IsTrue(registry.TryAddDeviceUpgrade(weapon, DeviceMods, 1));
            Assert.AreEqual(1, registry.GetDeviceUpgradeTier(weapon));
            Assert.IsFalse(registry.TryAddDeviceUpgrade(weapon, DeviceMods, 1), "the same level is refused");

            Assert.IsTrue(registry.TryAddDeviceUpgrade(weapon, MysteryMods, 2));
            Assert.AreEqual(2, registry.GetDeviceUpgradeTier(weapon));
            Assert.IsTrue(weapon.Stats.HasSource(WeaponUpgradeRegistry.DeviceSourceId), "level 1 keeps the legacy source id");
            Assert.IsTrue(weapon.Stats.HasSource("upgrade:device:2"), "level 2 gets its own source id");
            Assert.AreEqual(20f * 1.35f * 1.15f, weapon.Damage, 0.0001f, "levels multiply together");
            Assert.IsFalse(registry.TryAddDeviceUpgrade(weapon, DeviceMods, 4), "levels must be sequential");

            registry.Clear();
            Assert.AreEqual(0, registry.GetDeviceUpgradeTier(weapon));
            Assert.IsFalse(registry.HasDeviceUpgrade(weapon));
        }

        [Test]
        public void Upgrades_ArePerWeaponInstance_AndClearResets()
        {
            var registry = new WeaponUpgradeRegistry();
            var a = Weapon("A");
            var b = Weapon("B");
            registry.TryAddDeviceUpgrade(a, DeviceMods);
            registry.AddMysteryUpgrade(a, MysteryMods);
            Assert.IsFalse(registry.HasDeviceUpgrade(b));
            Assert.AreEqual(0, registry.GetMysteryStacks(b));
            Assert.AreEqual(20f, b.Damage, 0.0001f);

            var replacement = Weapon("A");
            Assert.IsFalse(registry.HasDeviceUpgrade(replacement), "replacement weapon starts unupgraded");
            registry.Clear();
            Assert.IsFalse(registry.HasDeviceUpgrade(a));
            Assert.AreEqual(0, registry.GetMysteryStacks(a));
        }
    }
}
