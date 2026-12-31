// @trace DR-40 DR-41 DR-42 FR-02-03 FR-02-04 FR-02-05 FR-02-06 SYS-02
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Player;
    using ZombieDoomsday.Gameplay.Stats;

    public sealed class PlayerSurvivalTests
    {
        private static PlayerDefinition Definition()
        {
            return new PlayerDefinition(100f, 4.5f, 3.5f, 10f);
        }

        [Test]
        public void StartsFullHealth()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            Assert.AreEqual(100f, player.Health, 0.0001f);
            Assert.IsFalse(player.IsDead);
        }

        [Test]
        public void Damage_ReducesHealth_AndResetsRegenTimer()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.Tick(10f);
            Assert.AreEqual(100f, player.Health, 0.0001f, "full health does not overheal");

            var outcome = player.TakeDamage(30f);
            Assert.AreEqual(DamageOutcome.Damaged, outcome);
            Assert.AreEqual(70f, player.Health, 0.0001f);
            Assert.AreEqual(0f, player.TimeSinceDamage, 0.0001f);
        }

        [Test]
        public void LethalDamage_KillsExactlyOnce()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            Assert.AreEqual(DamageOutcome.Damaged, player.TakeDamage(60f));
            Assert.AreEqual(DamageOutcome.Died, player.TakeDamage(60f));
            Assert.IsTrue(player.IsDead);
            Assert.AreEqual(0f, player.Health, 0.0001f);

            Assert.AreEqual(DamageOutcome.Ignored, player.TakeDamage(10f), "hits on a dead player are ignored");
        }

        [Test]
        public void ReviveSeam_SavesLethalDamage_WhenItReturnsTrue()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock(), () => true);
            var outcome = player.TakeDamage(999f);
            Assert.AreEqual(DamageOutcome.Damaged, outcome);
            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(100f, player.Health, 0.0001f);
        }

        [Test]
        public void ReviveSeam_AllowsOrdinaryDeath_WhenItReturnsFalse()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock(), () => false);
            Assert.AreEqual(DamageOutcome.Died, player.TakeDamage(999f));
            Assert.IsTrue(player.IsDead);
        }

        [Test]
        public void Regen_OnlyAfterDelay_AndCapsAtMax()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.TakeDamage(30f);

            player.Tick(3f);
            Assert.AreEqual(70f, player.Health, 0.0001f, "no regen before the delay elapses");

            player.Tick(0.5f);
            Assert.AreEqual(75f, player.Health, 0.0001f, "regen starts once delay is reached");

            player.Tick(100f);
            Assert.AreEqual(100f, player.Health, 0.0001f, "regen never exceeds max health");
        }

        [Test]
        public void DamageDuringRegen_StopsRegen_AndRestartsDelay()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.TakeDamage(30f);
            player.Tick(3.4f);
            player.Tick(0.2f);
            Assert.Greater(player.Health, 70f, "regen has started");

            var healthAfterRegen = player.Health;
            player.TakeDamage(5f);
            Assert.AreEqual(healthAfterRegen - 5f, player.Health, 0.0001f);
            Assert.AreEqual(0f, player.TimeSinceDamage, 0.0001f, "taking damage resets the regen delay");

            player.Tick(3f);
            Assert.AreEqual(healthAfterRegen - 5f, player.Health, 0.0001f, "regen must not resume before delay again");
        }

        [Test]
        public void DeadPlayer_DoesNotRegen()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.TakeDamage(200f);
            player.Tick(100f);
            Assert.AreEqual(0f, player.Health, 0.0001f);
        }

        [Test]
        public void RestoreFullHealth_HealsLivingPlayer_AndIgnoresDeadPlayer()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            Assert.IsFalse(player.RestoreFullHealth(), "already at full health reports no change");
            Assert.AreEqual(100f, player.Health, 0.0001f);

            player.TakeDamage(40f);
            Assert.AreEqual(60f, player.Health, 0.0001f);
            Assert.IsTrue(player.RestoreFullHealth());
            Assert.AreEqual(100f, player.Health, 0.0001f);
            Assert.IsFalse(player.RestoreFullHealth(), "full health again: no further change");

            var dead = new PlayerSurvival(Definition(), new StatBlock());
            dead.TakeDamage(999f);
            Assert.IsTrue(dead.IsDead);
            Assert.IsFalse(dead.RestoreFullHealth(), "dead players are left untouched");
            Assert.AreEqual(0f, dead.Health, 0.0001f);
            Assert.IsTrue(dead.IsDead);
        }

        [Test]
        public void MaxHealth_EvaluatesThroughStatBlock()
        {
            var stats = new StatBlock();
            stats.AddSource("drink.health", new[] { new StatModifier(StatId.PlayerMaxHealth, ModifierOp.Add, 50f) });
            var player = new PlayerSurvival(Definition(), stats);
            Assert.AreEqual(150f, player.MaxHealth, 0.0001f);
        }

        [Test]
        public void Revive_StartsInvulnerabilityWindow_ThatIgnoresDamage()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock(), () => true, 1.5f);
            var outcome = player.TakeDamage(999f);
            Assert.AreEqual(DamageOutcome.Damaged, outcome);
            Assert.AreEqual(100f, player.Health, 0.0001f);
            Assert.AreEqual(1.5f, player.InvulnerableRemaining, 0.0001f, "revive starts the protection window");

            Assert.AreEqual(DamageOutcome.Ignored, player.TakeDamage(50f), "damage is ignored during protection");
            Assert.AreEqual(100f, player.Health, 0.0001f);
            Assert.AreEqual(0f, player.TimeSinceDamage, 0.0001f, "ignored damage does not reset timers");

            player.Tick(1.4f);
            Assert.Greater(player.InvulnerableRemaining, 0f);
            player.Tick(0.2f);
            Assert.AreEqual(0f, player.InvulnerableRemaining, 0.0001f);
            Assert.AreEqual(DamageOutcome.Damaged, player.TakeDamage(10f), "damage applies once protection expires");
            Assert.AreEqual(90f, player.Health, 0.0001f);
        }

        [Test]
        public void ReviveInvulnerability_Zero_DisablesProtection()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock(), () => true, 0f);
            player.TakeDamage(999f);
            Assert.AreEqual(0f, player.InvulnerableRemaining, 0.0001f);
            Assert.AreEqual(DamageOutcome.Damaged, player.TakeDamage(10f));
            Assert.AreEqual(90f, player.Health, 0.0001f);
        }

        [Test]
        public void Reset_ClearsInvulnerability()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock(), () => true, 1.5f);
            player.TakeDamage(999f);
            Assert.Greater(player.InvulnerableRemaining, 0f);
            player.Reset();
            Assert.AreEqual(0f, player.InvulnerableRemaining, 0.0001f);
        }

        [Test]
        public void Reset_RestoresFullHealth()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.TakeDamage(999f);
            player.Reset();
            Assert.IsFalse(player.IsDead);
            Assert.AreEqual(100f, player.Health, 0.0001f);
        }

        [Test]
        public void UpdateDefinition_AppliesNewBaseAttributes_AndKeepsCurrentHealth()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.TakeDamage(30f);
            Assert.AreEqual(70f, player.Health, 0.0001f);

            player.UpdateDefinition(new PlayerDefinition(200f, 7f, 1f, 25f));
            Assert.AreEqual(200f, player.MaxHealth, 0.0001f, "max health follows the new definition");
            Assert.AreEqual(7f, player.BaseMoveSpeed, 0.0001f, "move speed follows the new definition");
            Assert.AreEqual(1f, player.RegenDelay, 0.0001f);
            Assert.AreEqual(25f, player.RegenPerSecond, 0.0001f);
            Assert.AreEqual(70f, player.Health, 0.0001f, "raising the max does not heal by itself");

            player.Tick(1f);
            Assert.AreEqual(95f, player.Health, 0.0001f, "regen uses the tuned delay and rate");
        }

        [Test]
        public void UpdateDefinition_ClampsCurrentHealth_WhenMaxHealthIsLowered()
        {
            var player = new PlayerSurvival(Definition(), new StatBlock());
            player.UpdateDefinition(new PlayerDefinition(40f, 4.5f, 3.5f, 10f));
            Assert.AreEqual(40f, player.MaxHealth, 0.0001f);
            Assert.AreEqual(40f, player.Health, 0.0001f, "current health is clamped to the lowered max");
            Assert.IsFalse(player.IsDead, "clamping never kills the player");
        }
    }
}
