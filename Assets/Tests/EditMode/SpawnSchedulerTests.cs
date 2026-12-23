// @trace DR-59 FR-05-01 SYS-01
namespace ZombieDoomsday.EditModeTests
{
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
    }
}
