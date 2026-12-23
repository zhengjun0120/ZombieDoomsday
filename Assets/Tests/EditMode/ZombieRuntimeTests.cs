// @trace DR-53 DR-54 DR-57 FR-04-03 FR-04-04 FR-04-05 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class ZombieRuntimeTests
    {
        private static ZombieDefinition Normal()
        {
            return new ZombieDefinition("Normal", 50f, 1.8f, 10f, 0.85f, 1f, 5, 50);
        }

        [Test]
        public void RoundMultipliers_ScaleHealthAndSpeed()
        {
            var zombie = new ZombieRuntime(Normal(), 1.5f, 1.2f);
            Assert.AreEqual(75f, zombie.MaxHealth, 0.0001f);
            Assert.AreEqual(75f, zombie.Health, 0.0001f);
            Assert.AreEqual(2.16f, zombie.MoveSpeed, 0.0001f);
        }

        [Test]
        public void TakeDamage_ReturnsTrueOnlyForTheKillingHit()
        {
            var zombie = new ZombieRuntime(Normal(), 1f, 1f);
            Assert.IsFalse(zombie.TakeDamage(30f));
            Assert.AreEqual(20f, zombie.Health, 0.0001f);
            Assert.IsFalse(zombie.IsDead);

            Assert.IsTrue(zombie.TakeDamage(20f), "the hit that reaches zero health is the death hit");
            Assert.IsTrue(zombie.IsDead);
            Assert.AreEqual(0f, zombie.Health, 0.0001f);
        }

        [Test]
        public void DeadZombie_IgnoresFurtherDamageAndAttacks()
        {
            var zombie = new ZombieRuntime(Normal(), 1f, 1f);
            zombie.TakeDamage(999f);

            Assert.IsFalse(zombie.TakeDamage(10f), "repeated hits on a dead zombie never settle death twice");
            Assert.IsFalse(zombie.TryAttack());
            Assert.AreEqual(0f, zombie.Health, 0.0001f);
        }

        [Test]
        public void NonPositiveDamage_IsIgnored()
        {
            var zombie = new ZombieRuntime(Normal(), 1f, 1f);
            Assert.IsFalse(zombie.TakeDamage(0f));
            Assert.IsFalse(zombie.TakeDamage(-5f));
            Assert.AreEqual(50f, zombie.Health, 0.0001f);
        }

        [Test]
        public void Attack_RespectsCooldown()
        {
            var zombie = new ZombieRuntime(Normal(), 1f, 1f);
            Assert.IsTrue(zombie.TryAttack());
            Assert.IsFalse(zombie.TryAttack(), "cannot attack again during the cooldown");

            zombie.Tick(0.5f);
            Assert.IsFalse(zombie.TryAttack());

            zombie.Tick(0.5f);
            Assert.IsTrue(zombie.TryAttack(), "cooldown finished after the full interval");
        }

        [Test]
        public void AttackDamageComesFromDefinition()
        {
            var zombie = new ZombieRuntime(Normal(), 1f, 1f);
            Assert.AreEqual(10f, zombie.AttackDamage, 0.0001f);
            Assert.AreEqual(0.85f, zombie.AttackRange, 0.0001f);
        }
    }
}
