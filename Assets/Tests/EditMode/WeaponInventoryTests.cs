// @trace DR-44 DR-48 DR-49 FR-03-05 FR-03-07 SYS-03
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class WeaponInventoryTests
    {
        private static WeaponRuntime Make(string name, int magazine)
        {
            return new WeaponRuntime(new WeaponDefinition(name, 10f, 0.1f, 1f, magazine, 30, 20f, 1f, 0.55f));
        }

        [Test]
        public void AmmoPickup_FillsBothSlotsAndCancelsReload()
        {
            var inventory = new WeaponInventory();
            inventory.Add(Make("A", 12));
            inventory.Add(Make("B", 8));
            foreach (var weapon in inventory.Weapons)
            {
                weapon.TryFire();
                weapon.TryReload();
                weapon.Tick(2f);
                weapon.TryFire();
            }
            Assert.AreEqual(ReloadOutcome.Started, inventory.Current.TryReload());

            inventory.RefillAllAmmo();
            foreach (var weapon in inventory.Weapons)
            {
                Assert.IsFalse(weapon.IsReloading);
                Assert.AreEqual(weapon.MagazineSize, weapon.AmmoInMagazine);
                Assert.AreEqual(30, weapon.ReserveAmmo);
            }
        }

        [Test]
        public void SingleWeapon_SwapDoesNothing()
        {
            var inventory = new WeaponInventory(2);
            inventory.Add(Make("A", 12));

            Assert.IsFalse(inventory.TrySwap());
            Assert.AreEqual(0, inventory.CurrentIndex);
        }

        [Test]
        public void TwoWeapons_SwapAlternates_AndAmmoStaysIndependent()
        {
            var a = Make("A", 12);
            var b = Make("B", 8);
            var inventory = new WeaponInventory(2);
            inventory.Add(a);
            inventory.Add(b);

            Assert.AreSame(a, inventory.Current);
            a.TryFire();
            Assert.AreEqual(11, a.AmmoInMagazine);

            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(b, inventory.Current);
            Assert.AreEqual(8, b.AmmoInMagazine, "second weapon keeps its own magazine");

            b.TryFire();
            b.Tick(10f); // wait out the fire cooldown before the second shot
            b.TryFire();
            Assert.AreEqual(6, b.AmmoInMagazine);

            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(a, inventory.Current);
            Assert.AreEqual(11, a.AmmoInMagazine, "first weapon state survives the swap");
        }

        [Test]
        public void Swap_CancelsReloadOfLeavingWeapon()
        {
            var a = Make("A", 12);
            var b = Make("B", 8);
            var inventory = new WeaponInventory(2);
            inventory.Add(a);
            inventory.Add(b);

            a.TryFire();
            Assert.AreEqual(ReloadOutcome.Started, a.TryReload());
            Assert.IsTrue(a.IsReloading);

            inventory.TrySwap();
            Assert.IsFalse(a.IsReloading, "swapping cancels the reload of the weapon being put away");
        }

        [Test]
        public void FullInventory_RejectsAdditionalWeapon()
        {
            var inventory = new WeaponInventory(2);
            Assert.IsTrue(inventory.Add(Make("A", 12)));
            Assert.IsTrue(inventory.Add(Make("B", 8)));
            Assert.IsFalse(inventory.Add(Make("C", 6)));
            Assert.AreEqual(2, inventory.Count);
        }

        [Test]
        public void Reset_ClearsAllWeapons()
        {
            var inventory = new WeaponInventory(2);
            inventory.Add(Make("A", 12));
            inventory.Reset();
            Assert.AreEqual(0, inventory.Count);
            Assert.IsNull(inventory.Current);
        }

        [Test]
        public void AddOrReplaceCurrent_UsesFreeSlot_AndSelectsNewWeapon()
        {
            var inventory = new WeaponInventory(2);
            inventory.Add(Make("A", 12));
            var b = Make("B", 8);

            Assert.IsTrue(inventory.AddOrReplaceCurrent(b));
            Assert.AreEqual(2, inventory.Count);
            Assert.AreSame(b, inventory.Current);
        }

        [Test]
        public void AddOrReplaceCurrent_WhenFull_ReplacesCurrentSlot()
        {
            var a = Make("A", 12);
            var b = Make("B", 8);
            var c = Make("C", 6);
            var inventory = new WeaponInventory(2);
            inventory.Add(a);
            inventory.Add(b);

            Assert.IsTrue(inventory.AddOrReplaceCurrent(c));
            Assert.AreEqual(2, inventory.Count);
            Assert.AreSame(c, inventory.Current);
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(b, inventory.Current, "the other slot is untouched");
        }

        [Test]
        public void AddOrReplaceCurrent_CancelsReloadOfReplacedWeapon()
        {
            var a = Make("A", 12);
            var b = Make("B", 8);
            var inventory = new WeaponInventory(2);
            inventory.Add(a);
            inventory.Add(b);
            a.TryFire();
            a.TryReload();
            Assert.IsTrue(a.IsReloading);

            inventory.AddOrReplaceCurrent(Make("C", 6));
            Assert.IsFalse(a.IsReloading);
        }

        [Test]
        public void AddOrReplaceCurrent_RejectsNull()
        {
            var inventory = new WeaponInventory(2);
            Assert.IsFalse(inventory.AddOrReplaceCurrent(null));
        }

        [Test]
        public void DefaultInventory_HoldsThreeWeapons_AndSwapCyclesThroughAll()
        {
            var a = Make("A", 12);
            var b = Make("B", 8);
            var c = Make("C", 6);
            var inventory = new WeaponInventory();
            Assert.AreEqual(WeaponInventory.DefaultMaxSlots, inventory.MaxSlots, "default capacity is three weapons");
            Assert.AreEqual(3, inventory.MaxSlots);

            Assert.IsTrue(inventory.Add(a));
            Assert.IsTrue(inventory.Add(b));
            Assert.IsTrue(inventory.Add(c));
            Assert.AreEqual(3, inventory.Count);
            Assert.IsFalse(inventory.Add(Make("D", 4)), "a fourth weapon is still refused by Add");
            Assert.AreEqual(3, inventory.Count);

            Assert.AreSame(a, inventory.Current);
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(b, inventory.Current);
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(c, inventory.Current);
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(a, inventory.Current, "swap cycles back to the first slot after the third weapon");
        }

        [Test]
        public void AddOrReplaceCurrent_WithThreeSlots_FillsFreeSlotsBeforeReplacing()
        {
            var a = Make("A", 12);
            var b = Make("B", 8);
            var c = Make("C", 6);
            var inventory = new WeaponInventory();
            inventory.Add(a);

            Assert.IsTrue(inventory.AddOrReplaceCurrent(b));
            Assert.IsTrue(inventory.AddOrReplaceCurrent(c));
            Assert.AreEqual(3, inventory.Count);
            Assert.AreSame(c, inventory.Current);
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(a, inventory.Current, "no weapon was replaced while free slots remained");
            Assert.IsTrue(inventory.TrySwap());
            Assert.AreSame(b, inventory.Current);

            var d = Make("D", 4);
            Assert.IsTrue(inventory.AddOrReplaceCurrent(d));
            Assert.AreEqual(3, inventory.Count);
            Assert.AreSame(d, inventory.Current, "a fourth weapon replaces the current slot only");
        }
    }
}
