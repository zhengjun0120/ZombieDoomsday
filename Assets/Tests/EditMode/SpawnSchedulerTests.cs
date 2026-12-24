// @trace DR-59 FR-05-01 FR-05-03 SYS-01
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Rounds;

    public sealed class SpawnSchedulerTests
    {
        [Test]
        public void FirstTick_SpawnsImmediately()
        {
            var scheduler = new SpawnScheduler();
            scheduler.Begin(3, 1f, 2);

            Assert.AreEqual(1, scheduler.Tick(0.016f, 0));
            Assert.AreEqual(1, scheduler.SpawnedTotal);
            Assert.AreEqual(2, scheduler.RemainingToSpawn);
        }

        [Test]
        public void RespectsSpawnInterval()
        {
            var scheduler = new SpawnScheduler();
            scheduler.Begin(5, 1f, 5);
            scheduler.Tick(0.016f, 0); // first spawn immediate, timer = 1

            Assert.AreEqual(0, scheduler.Tick(0.5f, 1));
            Assert.AreEqual(0, scheduler.Tick(0.4f, 1));
            Assert.AreEqual(1, scheduler.Tick(0.2f, 1), "interval elapsed on this tick");
        }

        [Test]
        public void AliveCap_BlocksUntilSlotIsFree()
        {
            var scheduler = new SpawnScheduler();
            scheduler.Begin(5, 0f, 2);

            Assert.AreEqual(1, scheduler.Tick(0.016f, 0));
            Assert.AreEqual(1, scheduler.Tick(0.016f, 1));
            Assert.AreEqual(0, scheduler.Tick(0.016f, 2), "alive cap reached");
            Assert.AreEqual(0, scheduler.Tick(0.016f, 2));

            Assert.AreEqual(1, scheduler.Tick(0.016f, 1), "spawns as soon as a slot frees up");
        }

        [Test]
        public void NeverExceedsConfiguredTotal()
        {
            var scheduler = new SpawnScheduler();
            scheduler.Begin(2, 0f, 10);

            Assert.AreEqual(1, scheduler.Tick(0.016f, 0));
            Assert.AreEqual(1, scheduler.Tick(0.016f, 0));
            Assert.IsTrue(scheduler.AllSpawned);
            Assert.AreEqual(2, scheduler.SpawnedTotal);

            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(0, scheduler.Tick(0.016f, 0), "no spawns beyond total");
            }
        }

        [Test]
        public void ZeroTotal_IsAlreadyAllSpawned()
        {
            var scheduler = new SpawnScheduler();
            scheduler.Begin(0, 1f, 3);
            Assert.IsTrue(scheduler.AllSpawned);
            Assert.AreEqual(0, scheduler.Tick(0.016f, 0));
        }

        [Test]
        public void FixedTimeOverride_ReordersEvents_AndKeepsTypeAndHatch()
        {
            var definition = new RoundDefinition(
                3,
                1f,
                0f,
                5,
                1f,
                1f,
                "zombie.normal",
                new[] { "hatch_a_1", "hatch_a_2" },
                new[]
                {
                    new SpawnOverride(2, true, 0.2f, "zombie.mutant", "hatch_a_2")
                });

            var scheduler = new SpawnScheduler();
            scheduler.Begin(definition);
            var output = new List<SpawnRequest>();

            Assert.AreEqual(1, scheduler.Tick(0.1f, 0, output), "zombie #1 spawns at t=0");
            Assert.AreEqual(0, output[0].ZombieIndex);
            Assert.AreEqual("zombie.normal", output[0].ZombieTypeId);
            Assert.AreEqual(string.Empty, output[0].HatchId, "no hatch override -> rotation at spawn time");

            Assert.AreEqual(0, scheduler.Tick(0.05f, 1, output), "nothing due between 0.1s and 0.2s");

            output.Clear();
            Assert.AreEqual(1, scheduler.Tick(0.1f, 1, output), "overridden zombie #3 is due at 0.2s before the interval spawn");
            Assert.AreEqual(2, output[0].ZombieIndex);
            Assert.AreEqual("zombie.mutant", output[0].ZombieTypeId);
            Assert.AreEqual("hatch_a_2", output[0].HatchId);

            output.Clear();
            Assert.AreEqual(0, scheduler.Tick(0.5f, 2, output), "zombie #2 is due at 1.0s, not yet");
            Assert.AreEqual(1, scheduler.Tick(0.3f, 2, output), "zombie #2 at 1.0s");
            Assert.AreEqual(1, output[0].ZombieIndex);
            Assert.IsTrue(scheduler.AllSpawned);
        }

        [Test]
        public void FirstSpawnDelay_DelaysTheFirstIntervalSpawn()
        {
            var definition = new RoundDefinition(
                2, 1f, 0.5f, 3, 1f, 1f, "zombie.normal", null, null);
            var scheduler = new SpawnScheduler();
            scheduler.Begin(definition);
            var output = new List<SpawnRequest>();

            Assert.AreEqual(0, scheduler.Tick(0.2f, 0, output), "first spawn waits for the delay");
            Assert.AreEqual(1, scheduler.Tick(0.4f, 0, output), "0.6s elapsed >= 0.5s delay");
            Assert.AreEqual(1, scheduler.SpawnedTotal);
        }

        [Test]
        public void AliveCap_BlocksFixedTimeOverridesUntilASlotOpens()
        {
            var definition = new RoundDefinition(
                3,
                0.5f,
                0f,
                1,
                1f,
                1f,
                "zombie.normal",
                null,
                new[] { new SpawnOverride(1, true, 0.1f, "", "") });
            var scheduler = new SpawnScheduler();
            scheduler.Begin(definition);
            var output = new List<SpawnRequest>();

            Assert.AreEqual(1, scheduler.Tick(0.01f, 0, output));
            Assert.AreEqual(0, scheduler.Tick(0.2f, 1, output), "cap reached: overdue event stays ready");
            output.Clear();
            Assert.AreEqual(1, scheduler.Tick(0.01f, 0, output), "spawns as soon as a slot frees");
            Assert.AreEqual(1, output[0].ZombieIndex, "the fixed-time zombie is the overdue one");
        }
    }
}
