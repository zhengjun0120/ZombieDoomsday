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

        private static WeaponDefinition Shotgun()
        {
            // S-12: 6-round magazine, 2.4s empty-to-full reload -> 0.4s per shell, 8 pellets.
            return new WeaponDefinition("S-12", 18f, 2f / 3f, 2.4f, 6, 36, 28f, 0.42f, 0.65f,
                "weapon.shotgun", 10f, 16f, 8, true);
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
        public void ShellReload_InsertsOneShellPerInterval()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 6);
            Assert.AreEqual(0, weapon.AmmoInMagazine);
            Assert.IsFalse(weapon.IsReloading, "auto reload waits for the shot + pump cycle");

            Assert.AreEqual(0, weapon.Tick(0.3f));
            Assert.IsFalse(weapon.IsReloading, "still inside the fire cycle");
            Assert.AreEqual(0, weapon.Tick(0.4f), "reload starts right when the cooldown ends");
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(2.4f, weapon.ReloadRemaining, 0.0001f);
            Assert.AreEqual(0, weapon.AmmoInMagazine);

            Assert.AreEqual(0, weapon.Tick(0.2f), "no shell before the 0.4s interval elapses");
            Assert.AreEqual(0, weapon.AmmoInMagazine);

            Assert.AreEqual(1, weapon.Tick(0.2f), "one shell is inserted when the interval completes");
            Assert.AreEqual(1, weapon.AmmoInMagazine);
            Assert.AreEqual(35, weapon.ReserveAmmo);
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(2.0f, weapon.ReloadRemaining, 0.0001f);
            Assert.AreEqual(1f / 6f, weapon.ReloadProgress01, 0.001f);

            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.AreEqual(5, weapon.AmmoInMagazine);
            Assert.AreEqual(31, weapon.ReserveAmmo);

            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.IsFalse(weapon.IsReloading, "the reload ends after the final shell");
            Assert.AreEqual(6, weapon.AmmoInMagazine);
            Assert.AreEqual(30, weapon.ReserveAmmo);
            Assert.AreEqual(0f, weapon.ReloadRemaining, 0.0001f);
            Assert.AreEqual(0f, weapon.ReloadProgress01, 0.0001f);
        }

        [Test]
        public void ShellReload_FromPartialMagazine_OnlyLoadsMissingShells()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 2);
            Assert.AreEqual(4, weapon.AmmoInMagazine);
            weapon.Tick(10f);

            Assert.AreEqual(ReloadOutcome.Started, weapon.TryReload());
            Assert.AreEqual(0.8f, weapon.ReloadRemaining, 0.0001f, "2 missing shells take 2 x 0.4s");

            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.AreEqual(5, weapon.AmmoInMagazine);
            Assert.AreEqual(0.4f, weapon.ReloadRemaining, 0.0001f);
            Assert.AreEqual(0.5f, weapon.ReloadProgress01, 0.001f);

            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(6, weapon.AmmoInMagazine);
            Assert.AreEqual(34, weapon.ReserveAmmo, "only the 2 loaded shells left the reserve");
        }

        [Test]
        public void ShellReload_StopsWhenReserveRunsOut()
        {
            var weapon = new WeaponRuntime(new WeaponDefinition("Short", 18f, 0.6f, 2.4f, 6, 2, 28f, 0.42f, 0.65f,
                "weapon.short", 10f, 16f, 8, true));
            FireTimes(weapon, 6);
            Assert.IsFalse(weapon.IsReloading, "auto reload waits for the shot + pump cycle");
            weapon.Tick(weapon.FireInterval);
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(0.8f, weapon.ReloadRemaining, 0.0001f, "only 2 shells are available from reserve");

            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(1, weapon.AmmoInMagazine);
            Assert.AreEqual(1, weapon.ReserveAmmo);

            Assert.AreEqual(1, weapon.Tick(0.4f));
            Assert.IsFalse(weapon.IsReloading, "reload ends when reserve is empty");
            Assert.AreEqual(2, weapon.AmmoInMagazine);
            Assert.AreEqual(0, weapon.ReserveAmmo);
        }

        [Test]
        public void ShellReload_FiringInterruptsAndKeepsLoadedShells()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 4);
            weapon.Tick(10f);
            Assert.AreEqual(ReloadOutcome.Started, weapon.TryReload());
            Assert.AreEqual(1.6f, weapon.ReloadRemaining, 0.0001f);

            weapon.Tick(0.8f);
            Assert.AreEqual(4, weapon.AmmoInMagazine);
            Assert.AreEqual(34, weapon.ReserveAmmo);
            Assert.IsTrue(weapon.IsReloading);

            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire(), "firing interrupts the shell reload");
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(3, weapon.AmmoInMagazine, "the loaded shells stay and one is fired");
            Assert.AreEqual(34, weapon.ReserveAmmo, "remaining shells are not loaded");
            Assert.AreEqual(weapon.FireInterval, weapon.CooldownRemaining, 0.0001f);
        }

        [Test]
        public void ShellReload_CannotInterruptWithAnEmptyMagazine()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 6);
            weapon.Tick(weapon.FireInterval);
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(0, weapon.AmmoInMagazine);

            Assert.AreEqual(FireOutcome.Reloading, weapon.TryFire(), "no shell loaded yet, cannot fire");
            Assert.IsTrue(weapon.IsReloading, "the reload keeps going");
        }

        [Test]
        public void ShellReload_LargeDeltaTime_InsertsMultipleShells()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 6);
            weapon.Tick(weapon.FireInterval);
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(2, weapon.Tick(1f), "1.0s covers two full 0.4s shell intervals");
            Assert.AreEqual(2, weapon.AmmoInMagazine);
            Assert.AreEqual(34, weapon.ReserveAmmo);
            Assert.IsTrue(weapon.IsReloading);
        }

        [Test]
        public void ShellReload_ManualReloadDuringCooldown_WaitsForFireCycle()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 4);
            Assert.AreEqual(2, weapon.AmmoInMagazine);
            Assert.AreEqual(ReloadOutcome.Rejected, weapon.TryReload(), "queued until the shot + pump cycle ends");
            Assert.IsFalse(weapon.IsReloading);

            weapon.Tick(0.3f);
            Assert.IsFalse(weapon.IsReloading);
            weapon.Tick(0.4f);
            Assert.IsTrue(weapon.IsReloading, "the queued reload starts when the cooldown ends");
            Assert.AreEqual(1.6f, weapon.ReloadRemaining, 0.0001f, "4 missing shells x 0.4s");
            Assert.AreEqual(2, weapon.AmmoInMagazine);
        }

        [Test]
        public void ShellReload_FiringIntoEmpty_DefersNextAutoReloadUntilCooldownEnds()
        {
            var weapon = new WeaponRuntime(Shotgun());
            FireTimes(weapon, 5);
            weapon.Tick(10f);
            Assert.AreEqual(1, weapon.AmmoInMagazine);
            Assert.AreEqual(ReloadOutcome.Started, weapon.TryReload());
            weapon.Tick(0.4f);
            Assert.AreEqual(2, weapon.AmmoInMagazine);

            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire(), "firing interrupts the reload");
            Assert.IsFalse(weapon.IsReloading);
            Assert.AreEqual(1, weapon.AmmoInMagazine);
            Assert.AreEqual(FireOutcome.Cooling, weapon.TryFire());

            weapon.Tick(weapon.FireInterval);
            Assert.AreEqual(FireOutcome.Fired, weapon.TryFire(), "firing the last shell empties the magazine");
            Assert.AreEqual(0, weapon.AmmoInMagazine);
            Assert.IsFalse(weapon.IsReloading, "auto reload waits for the new shot + pump cycle");
            weapon.Tick(0.3f);
            Assert.IsFalse(weapon.IsReloading);
            weapon.Tick(0.4f);
            Assert.IsTrue(weapon.IsReloading);
            Assert.AreEqual(2.4f, weapon.ReloadRemaining, 0.0001f);
        }

        [Test]
        public void WeaponDefinition_PelletCount_DefaultsToOne_AndClampsBelowOne()
        {
            Assert.AreEqual(1, Pistol().PelletCount);
            Assert.IsFalse(Pistol().ShellByShellReload);
            Assert.AreEqual(8, Shotgun().PelletCount);
            Assert.IsTrue(Shotgun().ShellByShellReload);

            var clamped = new WeaponDefinition("Zero", 1f, 1f, 1f, 1, 1, 1f, 1f, 1f, "weapon.zero", 0f, 0f, 0);
            Assert.AreEqual(1, clamped.PelletCount);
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
