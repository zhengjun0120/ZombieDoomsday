// @trace DR-58 DR-60 DR-61 DR-62 FR-01-02 FR-01-03 FR-05-05 FR-05-06 SYS-01
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Rounds;

    public sealed class RoundFlowTests
    {
        private static RoundDefinition[] Table()
        {
            return new[]
            {
                new RoundDefinition(2, 0.5f, 2, 1f, 1f),
                new RoundDefinition(3, 0.5f, 2, 1.5f, 1.2f)
            };
        }

        [Test]
        public void RemainingEnemies_IncludesPendingSpawnsAndLivingEnemies()
        {
            var flow = new RoundFlow(2f, Table());
            flow.StartNewSession();
            Assert.AreEqual(0, flow.RemainingEnemies);
            flow.StartNextRound();
            Assert.AreEqual(2, flow.RemainingEnemies);
            flow.RequestSpawns(0f);
            Assert.AreEqual(2, flow.RemainingEnemies);
            flow.NotifyZombieDied();
            Assert.AreEqual(1, flow.RemainingEnemies);
            flow.RequestSpawns(0.5f);
            flow.NotifyZombieDied();
            Assert.AreEqual(0, flow.RemainingEnemies);
        }

        [Test]
        public void StartNewSession_BeginsRoundOneIntermission()
        {
            var flow = new RoundFlow(2f, Table());
            int startedRound = -1;
            float startedSeconds = -1f;
            flow.IntermissionStarted += (round, seconds) =>
            {
                startedRound = round;
                startedSeconds = seconds;
            };

            flow.StartNewSession();

            Assert.AreEqual(RoundPhase.Intermission, flow.Phase);
            Assert.AreEqual(1, flow.RoundNumber);
            Assert.IsTrue(flow.CanStartNextRound, "intermission waits for the start request");
            Assert.AreEqual(1, startedRound);
            Assert.AreEqual(2f, startedSeconds, 0.0001f);
        }

        [Test]
        public void Intermission_WaitsForStartNextRound()
        {
            var flow = new RoundFlow(2f, Table());
            var started = new List<int>();
            flow.RoundStarted += r => started.Add(r);
            flow.StartNewSession();

            // No timer: the rest phase never starts combat on its own.
            Assert.AreEqual(0, flow.RequestSpawns(100f), "intermission must not spawn");
            Assert.AreEqual(RoundPhase.Intermission, flow.Phase);
            Assert.AreEqual(0, started.Count);

            Assert.IsTrue(flow.StartNextRound(), "explicit start request begins the pending round");
            Assert.AreEqual(RoundPhase.Combat, flow.Phase);
            Assert.AreEqual(1, started.Count);
            Assert.AreEqual(1, started[0]);
            Assert.IsFalse(flow.CanStartNextRound);

            Assert.IsFalse(flow.StartNextRound(), "a second start request during combat is refused");
            Assert.AreEqual(1, started.Count);
        }

        [Test]
        public void Spawns_DoNotExceedTotal_AndClearNeedsAllSpawnedAndDead()
        {
            var flow = new RoundFlow(1f, Table());
            var cleared = new List<int>();
            flow.RoundCleared += r => cleared.Add(r);
            flow.StartNewSession();
            Assert.IsTrue(flow.StartNextRound());

            Assert.AreEqual(1, flow.RequestSpawns(0f), "first spawn immediate");
            Assert.AreEqual(1, flow.AliveZombies);
            Assert.AreEqual(0, flow.RequestSpawns(0.1f), "interval not elapsed");

            flow.NotifyZombieDied();
            Assert.AreEqual(RoundPhase.Combat, flow.Phase, "pending spawns remain: round must not clear");
            Assert.AreEqual(0, cleared.Count);

            Assert.AreEqual(1, flow.RequestSpawns(0.4f), "second spawn after interval");
            Assert.AreEqual(1, flow.AliveZombies, "first zombie is dead, only the second is alive");
            flow.NotifyZombieDied();

            Assert.AreEqual(1, cleared.Count);
            Assert.AreEqual(1, cleared[0]);
            Assert.AreEqual(RoundPhase.Intermission, flow.Phase);
            Assert.IsTrue(flow.CanStartNextRound, "cleared round rests until the player clicks start");
            Assert.AreEqual(2, flow.RoundNumber);
            Assert.AreEqual(0, flow.AliveZombies);

            // Resting again does not auto-start; the next round needs another explicit request.
            Assert.AreEqual(0, flow.RequestSpawns(50f), "rest phase does not spawn");
            Assert.AreEqual(RoundPhase.Intermission, flow.Phase);
            Assert.IsTrue(flow.StartNextRound());
            Assert.AreEqual(RoundPhase.Combat, flow.Phase);
        }

        [Test]
        public void NextRound_UsesNextDefinition_AndAnnouncesIntermission()
        {
            var flow = new RoundFlow(1f, Table());
            int intermissionRound = -1;
            flow.IntermissionStarted += (round, seconds) => intermissionRound = round;
            flow.StartNewSession();
            Assert.IsTrue(flow.StartNextRound());
            flow.RequestSpawns(0f);
            flow.RequestSpawns(0.5f);
            flow.NotifyZombieDied();
            flow.NotifyZombieDied();

            Assert.AreEqual(2, flow.RoundNumber);
            Assert.AreEqual(2, intermissionRound);
            Assert.AreEqual(1.5f, flow.CurrentDefinition.HealthMultiplier, 0.0001f);
            Assert.AreEqual(3, flow.CurrentDefinition.ZombieCount);
        }

        [Test]
        public void DefinitionBeyondTable_ReusesLastRow()
        {
            var flow = new RoundFlow(0f, Table());
            flow.StartNewSession();

            for (int round = 1; round <= 4; round++)
            {
                Assert.AreEqual(RoundPhase.Intermission, flow.Phase, "round " + round + " starts from the rest phase");
                Assert.IsTrue(flow.StartNextRound(), "start request begins round " + round);
                Assert.AreEqual(RoundPhase.Combat, flow.Phase);

                // Simulate a real fight: spawn when the alive cap allows, kill when zombies exist.
                int spawned = 0;
                int guard = 0;
                while (flow.Phase == RoundPhase.Combat && guard++ < 100)
                {
                    if (flow.RequestSpawns(10f) > 0)
                    {
                        spawned++;
                    }
                    else if (flow.AliveZombies > 0)
                    {
                        flow.NotifyZombieDied();
                    }
                }

                Assert.AreEqual(RoundPhase.Intermission, flow.Phase, "round " + round + " must clear");
                Assert.AreEqual(round == 1 ? 2 : 3, spawned, "round " + round + " spawns its configured total");

                if (round >= 2)
                {
                    Assert.AreEqual(1.5f, flow.CurrentDefinition.HealthMultiplier, 0.0001f, "rounds beyond the table reuse last row");
                    Assert.AreEqual(3, flow.CurrentDefinition.ZombieCount);
                }
            }

            Assert.AreEqual(5, flow.RoundNumber);
        }

        [Test]
        public void NotifyZombieDied_DuringIntermission_IsIgnored()
        {
            var flow = new RoundFlow(2f, Table());
            var cleared = 0;
            flow.RoundCleared += _ => cleared++;
            flow.StartNewSession();

            flow.NotifyZombieDied();
            flow.NotifyZombieDied();

            Assert.AreEqual(RoundPhase.Intermission, flow.Phase);
            Assert.AreEqual(0, cleared);
            Assert.AreEqual(1, flow.RoundNumber);
        }

        [Test]
        public void RequestSpawns_OutsideCombat_ReturnsZero()
        {
            var flow = new RoundFlow(2f, Table());
            flow.StartNewSession();
            Assert.AreEqual(0, flow.RequestSpawns(0.5f));
            Assert.AreEqual(0, flow.AliveZombies);
        }

        [Test]
        public void RequestSpawns_WithOutputList_EmitsZombieKindAndHatchOverrides()
        {
            var definition = new RoundDefinition(
                2,
                1f,
                0f,
                3,
                1.2f,
                1.1f,
                "zombie.normal",
                new[] { "hatch_a_1" },
                new[] { new SpawnOverride(1, true, 0.05f, "zombie.mutant", "hatch_a_1") });
            var flow = new RoundFlow(1f, new[] { definition });
            flow.StartNewSession();
            Assert.IsTrue(flow.StartNextRound());
            var output = new List<SpawnRequest>();

            Assert.AreEqual(1, flow.RequestSpawns(0.01f, output));
            Assert.AreEqual(1, output.Count);
            Assert.AreEqual(0, output[0].ZombieIndex);
            Assert.AreEqual("zombie.normal", output[0].ZombieTypeId);
            Assert.AreEqual(string.Empty, output[0].HatchId);

            Assert.AreEqual(0, flow.RequestSpawns(0.03f, output), "0.04s elapsed, override is due at 0.05s");

            output.Clear();
            Assert.AreEqual(1, flow.RequestSpawns(0.02f, output), "0.06s elapsed -> fixed-time zombie spawns");
            Assert.AreEqual(1, output[0].ZombieIndex);
            Assert.AreEqual("zombie.mutant", output[0].ZombieTypeId);
            Assert.AreEqual("hatch_a_1", output[0].HatchId);
            Assert.AreEqual(2, flow.AliveZombies);
        }
    }
}
