// @trace DR-53 DR-54 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class ZombieMechanicsTests
    {
        private sealed class FakeHost : IZombieAttackHost
        {
            public float Distance;
            public bool LineOfSight = true;
            public float LastMeleeDamage = -1f;
            public int MeleeHits;
            public int ProjectileShots;
            public float LastProjectileSpeed;
            public float LastProjectileDamage;
            public float LastProjectileLifetime;

            public float DistanceToTarget => Distance;
            public bool HasLineOfSight => LineOfSight;

            public void DealMeleeDamage(float damage)
            {
                MeleeHits++;
                LastMeleeDamage = damage;
            }

            public void FireProjectileAtTarget(float speed, float damage, float lifetime)
            {
                ProjectileShots++;
                LastProjectileSpeed = speed;
                LastProjectileDamage = damage;
                LastProjectileLifetime = lifetime;
            }
        }

        private static ZombieDefinition MeleeDefinition()
        {
            return new ZombieDefinition(
                "zombie.normal", "Normal", 50f, 1.8f, 10f, 0.85f, 1f, 50, 50,
                ZombieMechanicKind.Melee, 0f, 0f, 0f);
        }

        private static ZombieDefinition RangedDefinition()
        {
            return new ZombieDefinition(
                "zombie.mutant", "Mutant", 80f, 1.5f, 12f, 7f, 2f, 80, 80,
                ZombieMechanicKind.Ranged, 4f, 8f, 3f);
        }

        [Test]
        public void Melee_AttacksInRange_OnCooldown()
        {
            var definition = MeleeDefinition();
            var runtime = new ZombieRuntime(definition, 1f, 1f);
            var mechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Melee);
            var host = new FakeHost { Distance = 1.2f };

            Assert.AreEqual(0.85f, mechanic.StopDistance(definition), 0.0001f);
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "out of melee range");
            Assert.AreEqual(0, host.MeleeHits);

            host.Distance = 0.6f;
            Assert.IsTrue(mechanic.TryAttack(definition, runtime, host));
            Assert.AreEqual(1, host.MeleeHits);
            Assert.AreEqual(10f, host.LastMeleeDamage, 0.0001f);

            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "cooldown blocks an immediate second hit");
            runtime.Tick(1f);
            Assert.IsTrue(mechanic.TryAttack(definition, runtime, host), "cooldown elapsed");
            Assert.AreEqual(2, host.MeleeHits);
        }

        [Test]
        public void Ranged_FiresProjectile_WhenInRangeWithLineOfSight()
        {
            var definition = RangedDefinition();
            var runtime = new ZombieRuntime(definition, 1f, 1f);
            var mechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Ranged);
            var host = new FakeHost { Distance = 3f, LineOfSight = true };

            Assert.AreEqual(4f, mechanic.StopDistance(definition), 0.0001f, "stops at the preferred range");
            Assert.AreEqual(7f, mechanic.MaxAttackDistance(definition), 0.0001f, "shoot range");

            Assert.IsTrue(mechanic.TryAttack(definition, runtime, host));
            Assert.AreEqual(1, host.ProjectileShots);
            Assert.AreEqual(8f, host.LastProjectileSpeed, 0.0001f);
            Assert.AreEqual(12f, host.LastProjectileDamage, 0.0001f);
            Assert.AreEqual(3f, host.LastProjectileLifetime, 0.0001f);
            Assert.AreEqual(0, host.MeleeHits, "ranged never deals instant melee damage");

            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "shot cooldown blocks");
            runtime.Tick(2f);
            host.LineOfSight = false;
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "no line of sight -> no shot");

            host.LineOfSight = true;
            host.Distance = 8f;
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "beyond shoot range");
            Assert.AreEqual(1, host.ProjectileShots);
        }

        [Test]
        public void Ranged_FallsBackToAttackRange_WhenPreferredRangeIsZero()
        {
            var definition = new ZombieDefinition(
                "zombie.mutant", "Mutant", 80f, 1.5f, 12f, 6f, 2f, 80, 80,
                ZombieMechanicKind.Ranged, 0f, 8f, 3f);
            var mechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Ranged);
            Assert.AreEqual(6f, mechanic.StopDistance(definition), 0.0001f);
        }

        [Test]
        public void Registry_ResolvesKnownKinds_AndFallsBackToMelee()
        {
            Assert.AreEqual(ZombieMechanicKind.Melee, ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Melee).Kind);
            Assert.AreEqual(ZombieMechanicKind.Ranged, ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Ranged).Kind);
            Assert.AreEqual(
                ZombieMechanicKind.Melee,
                ZombieMechanicRegistry.Resolve((ZombieMechanicKind)99).Kind,
                "unknown kinds fall back to melee instead of failing");
        }

        [Test]
        public void LegacyDefinitionConstructor_DefaultsToMeleeWithoutId()
        {
            var definition = new ZombieDefinition("Normal", 50f, 1.8f, 10f, 0.85f, 1f, 50, 60);
            Assert.AreEqual(ZombieMechanicKind.Melee, definition.Mechanic);
            Assert.AreEqual(string.Empty, definition.Id);
            Assert.AreEqual(0f, definition.PreferredRange, 0.0001f);
            Assert.AreEqual(50, definition.KillScore);
            Assert.AreEqual(60, definition.KillGold, "kill score and kill gold are independent values");
            Assert.AreEqual(2.5f, definition.TearSecondsPerPlank, 0.0001f, "legacy overload defaults the plank tear time");
        }

        [Test]
        public void Definition_CarriesZombieKindsTearSecondsPerPlank_IntoRuntime()
        {
            var definition = new ZombieDefinition(
                "zombie.fast", "Fast", 50f, 1.8f, 10f, 0.85f, 1f, 50, 50,
                ZombieMechanicKind.Melee, 0f, 0f, 0f, 1.75f);
            Assert.AreEqual(1.75f, definition.TearSecondsPerPlank, 0.0001f);

            var runtime = new ZombieRuntime(definition, 1f, 1f);
            Assert.AreEqual(1.75f, runtime.TearSecondsPerPlank, 0.0001f, "runtime exposes the zombie kind's tear time");
        }

        [Test]
        public void Ranged_CannotEngageWithoutLineOfSight_ButMeleeCan()
        {
            var ranged = RangedDefinition();
            var rangedMechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Ranged);
            var host = new FakeHost { Distance = 2f, LineOfSight = false };

            Assert.IsFalse(rangedMechanic.CanEngage(ranged, host), "blocked by a wall: keep chasing instead of shooting");
            host.LineOfSight = true;
            Assert.IsTrue(rangedMechanic.CanEngage(ranged, host));

            var melee = MeleeDefinition();
            var meleeMechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Melee);
            host.Distance = 0.5f;
            host.LineOfSight = false;
            Assert.IsTrue(meleeMechanic.CanEngage(melee, host), "melee only depends on distance");
        }
    }
}
