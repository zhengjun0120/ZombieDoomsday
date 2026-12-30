// @trace DR-45 DR-46 DR-47 DR-48 DR-49 DR-51 FR-03-02 FR-03-03 FR-03-04 SYS-03
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    public sealed class WeaponRuntimeTests
    {
        private static WeaponDefinition Pistol()
        {
            return new WeaponDefinition("Pistol", 20f, 0.2f, 1.2f, 12, 60, 20f, 1f, 0.55f);
        }

        [Test]
        public void ReloadProgress_TracksActiveReloadAndResetsOnCancelOrCompletion()
        {
            var weapon = new WeaponRuntime(Pistol());
            weapon.TryFire();
            weapon.TryReload();
            weapon.Tick(0.6f);
            Assert.AreEqual(0.5f, weapon.ReloadProgress01, 0.0001f);
            weapon.CancelReload();
            Assert.AreEqual(0f, weapon.ReloadProgress01);
            weapon.TryReload();
            weapon.Tick(1.2f);
            Assert.AreEqual(0f, weapon.ReloadProgress01);
            Assert.AreEqual(12, weapon.AmmoInMagazine);
        }

        [Test]
        public void Fire_ConsumesAmmo_AndStartsCooldown()
        {
            var weapon = new WeaponRuntime(Pistol());
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            Assert.AreEqual(11, weapon.AmmoInMagazine);
            Assert.AreEqual(0.2f, weapon.CooldownRemaining, 0.0001f);
            Assert.AreEqual(FireOutcome.Cooling, weapon.TryFire(), "cannot fire again before cooldown ends");

            weapon.Tick(0.2f);
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            Assert.AreEqual(10, weapon.AmmoInMagazine);
        }

        [Test]
        public void FiringLastRound_StartsAutoReload_FromReserve()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Tiny", 10f, 0.1f, 1f, 2, 4, 20f, 1f, 0.55f));
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            weapon.Tick(0.1f);
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            Assert.AreEqual(0, weapon.AmmoInMagazine, "last round empties the magazine");
            Assert.IsTrue(weapon.IsReloading, "emptying the magazine starts the reload immediately");
            Assert.AreEqual(1f, weapon.ReloadRemaining, 0.0001f);
            Assert.AreEqual(4, weapon.ReserveAmmo, "reserve is consumed only when the reload completes");

            Assert.AreEqual(FireOutcome.Reloading, weapon.TryFire(), "cannot fire while auto reloading");
            weapon.Tick(0.99f);
            Assert.IsTrue(weapon.IsReloading);
            weapon.Tick(0.02f);
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(2, weapon.AmmoInMagazine);
            Assert.AreEqual(2, weapon.ReserveAmmo);
        }

        [Test]
        public void EmptyMagazineWithoutReserve_DoesNotAutoReload()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Dry", 10f, 0.1f, 1f, 1, 0, 20f, 1f, 0.55f));
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            Assert.AreEqual(0, weapon.AmmoInMagazine);
            Assert.IsFalse(weapon.IsReloading, "nothing to reload with an empty reserve");

            weapon.Tick(0.1f);
            Assert.AreEqual(FireOutcome.Empty, weapon.TryFire(), "empty fire never produces negative ammo");
            Assert.AreEqual(0, weapon.AmmoInMagazine);
            Assert.IsFalse(weapon.IsReloading);
        }

        [Test]
        public void EmptyMagazineWithReserve_StartsAutoReload_OnNextFireAttempt()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Tiny", 10f, 0.1f, 1f, 2, 4, 20f, 1f, 0.55f));
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            weapon.Tick(0.1f);
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire());
            Assert.IsTrue(weapon.IsReloading);
            weapon.CancelReload(); // e.g. a weapon swap cancelled the auto reload
            weapon.Tick(10f);
            Assert.IsFalse(weapon.IsReloading);

            Assert.AreEqual(FireOutcome.Reloading, weapon.TryFire(), "firing with an empty magazine starts the auto reload");
            Assert.IsTrue(weapon.IsReloading);
            weapon.Tick(1f);
            Assert.AreEqual(2, weapon.AmmoInMagazine);
            Assert.AreEqual(2, weapon.ReserveAmmo);
        }

        [Test]
        public void Reload_TransfersFromReserve_AfterDuration()
        {
            var weapon = new WeaponRuntime(Pistol());
            FireTimes(weapon, 3);
            Assert.AreEqual(9, weapon.AmmoInMagazine);

            Assert.AreEqual(ReloadOutcome.Started, weapon.TryReload());
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(FireOutcome.Reloading, weapon.TryFire(), "cannot fire while reloading");

            weapon.Tick(1.19f);
            Assert.IsTrue(weapon.IsReloading);
            weapon.Tick(0.02f);
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(12, weapon.AmmoInMagazine);
            Assert.AreEqual(57, weapon.ReserveAmmo);
        }

        [Test]
        public void Reload_Rejected_WhenMagazineFull()
        {
            var weapon = new WeaponRuntime(Pistol());
            Assert.AreEqual(ReloadOutcome.Rejected, weapon.TryReload());
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(12, weapon.AmmoInMagazine);
            Assert.AreEqual(60, weapon.ReserveAmmo);
        }

        [Test]
        public void Reload_Rejected_WhenNoReserve()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Dry", 10f, 0.1f, 1f, 4, 0, 20f, 1f, 0.55f));
            weapon.TryFire();
            Assert.AreEqual(ReloadOutcome.Rejected, weapon.TryReload());
            Assert.AreEqual(3, weapon.AmmoInMagazine);
            Assert.AreEqual(0, weapon.ReserveAmmo);
        }

        [Test]
        public void Reload_UsesPartialReserve_WhenReserveIsSmall()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Scarce", 10f, 0.1f, 1f, 12, 2, 20f, 1f, 0.55f));
            FireTimes(weapon, 5);
            Assert.AreEqual(7, weapon.AmmoInMagazine);

            Assert.AreEqual(ReloadOutcome.Started, weapon.TryReload());
            weapon.Tick(1f);
            Assert.AreEqual(9, weapon.AmmoInMagazine);
            Assert.AreEqual(0, weapon.ReserveAmmo);
        }

        [Test]
        public void CancelReload_LeavesAmmoUntouched()
        {
            var weapon = new WeaponRuntime(Pistol());
            weapon.TryFire();
            weapon.TryReload();
            weapon.CancelReload();
            weapon.Tick(5f);

            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(11, weapon.AmmoInMagazine);
            Assert.AreEqual(60, weapon.ReserveAmmo);
        }

        [Test]
        public void StatBlock_ModifiesDamageFireIntervalAndReloadTime()
        {
            var weapon = new WeaponRuntime(Pistol());
            weapon.Stats.AddSource("upgrade.test", new[]
            {
                new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.5f),
                new StatModifier(StatId.WeaponFireInterval, ModifierOp.Multiply, 0.5f),
                new StatModifier(StatId.WeaponReloadTime, ModifierOp.Add, -0.4f)
            });

            Assert.AreEqual(30f, weapon.Damage, 0.0001f);
            Assert.AreEqual(0.1f, weapon.FireInterval, 0.0001f);
            Assert.AreEqual(0.8f, weapon.ReloadSeconds, 0.0001f);

            weapon.Stats.RemoveSource("upgrade.test");
            Assert.AreEqual(20f, weapon.Damage, 0.0001f);
            Assert.AreEqual(0.2f, weapon.FireInterval, 0.0001f);
            Assert.AreEqual(1.2f, weapon.ReloadSeconds, 0.0001f);
        }

        [Test]
        public void MovementSpread_ImmediateMaximum_RecoversAcrossSwapsAndPauses()
        {
            var a = new WeaponDefinition("A", 1, 1, 1, 1, 1, 1, 1, 1, "a", 1f, 7f);
            var b = new WeaponDefinition("B", 1, 1, 1, 1, 1, 1, 1, 1, "b", 0.5f, 5f);
            var spread = new WeaponSpread();
            Assert.AreEqual(1f, spread.HalfAngle(a));
            spread.Tick(0.01f, true);
            Assert.AreEqual(7f, spread.HalfAngle(a));
            spread.Tick(WeaponSpread.RecoverySeconds / 2, false);
            Assert.AreEqual(4f, spread.HalfAngle(a));
            spread.Tick(0f, false);
            Assert.AreEqual(2.75f, spread.HalfAngle(b));
            spread.Tick(0.01f, true);
            Assert.AreEqual(5f, spread.HalfAngle(b));
            spread.Tick(1f, false);
            Assert.AreEqual(0.5f, spread.HalfAngle(b));
        }

        [Test]
        public void RefillReserve_OnlyWhenBelowMaximum()
        {
            var weapon = new WeaponRuntime(Pistol());
            Assert.IsTrue(weapon.IsReserveFull);
            Assert.IsFalse(weapon.RefillReserve(), "full reserve needs no refill");

            weapon.TryFire();
            weapon.TryReload();
            weapon.Tick(10f);
            Assert.AreEqual(59, weapon.ReserveAmmo);
            Assert.IsFalse(weapon.IsReserveFull);

            Assert.IsTrue(weapon.RefillReserve());
            Assert.AreEqual(60, weapon.ReserveAmmo);
            Assert.IsTrue(weapon.IsReserveFull);
            Assert.IsFalse(weapon.RefillReserve());
        }

        [Test]
        public void TryFireWithoutConsume_LeavesAmmoUntouched_AndStillUsesCooldown()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Tiny", 10f, 0.1f, 1f, 1, 0, 20f, 1f, 0.55f));
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire(false));
            Assert.AreEqual(1, weapon.AmmoInMagazine, "infinite ammo never consumes");
            Assert.AreEqual(FireOutcome.Cooling, weapon.TryFire(false), "cooldown still applies");

            weapon.Tick(0.1f);
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire(true), "normal fire consumes");
            Assert.AreEqual(0, weapon.AmmoInMagazine);
            weapon.Tick(0.1f);
            Assert.AreEqual(FireOutcome.Empty, weapon.TryFire(true), "empty magazine blocks normal fire");
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire(false), "infinite ammo fires from an empty magazine");
            Assert.AreEqual(0, weapon.AmmoInMagazine);
        }

        [Test]
        public void RefillAllAmmo_FillsMagazineAndReserve_AndCancelsReload()
        {
            var weapon = new WeaponRuntime(Pistol());
            FireTimes(weapon, 5);
            Assert.AreEqual(7, weapon.AmmoInMagazine);
            Assert.AreEqual(ReloadOutcome.Started, weapon.TryReload());
            Assert.IsTrue(weapon.IsReloading);

            Assert.IsTrue(weapon.RefillAllAmmo());
            Assert.AreEqual(12, weapon.AmmoInMagazine);
            Assert.AreEqual(60, weapon.ReserveAmmo);
            Assert.IsFalse(weapon.IsReloading, "refill cancels an in-progress reload");
            Assert.IsFalse(weapon.RefillAllAmmo(), "nothing left to refill");
        }

        [Test]
        public void WeaponDefinition_WeaponId_FallsBackToDisplayName_WhenNotProvided()
        {
            Assert.AreEqual("Pistol", Pistol().WeaponId);
            var identified = new WeaponDefinition("Rifle", 25f, 0.12f, 1.6f, 24, 120, 24f, 1.2f, 0.6f, "weapon.rifle");
            Assert.AreEqual("weapon.rifle", identified.WeaponId);
        }

        private static void FireTimes(WeaponRuntime weapon, int times)
        {
            for (int i = 0; i < times; i++)
            {
                weapon.Tick(10f);
                weapon.TryFire();
            }
        }
    }
}
