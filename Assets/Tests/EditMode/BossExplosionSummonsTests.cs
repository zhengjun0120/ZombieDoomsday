// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Common;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class BossExplosionSummonsTests
    {
        private sealed class SequenceRandom : IRandomSource
        {
            private readonly float[] values;
            private int index;

            public SequenceRandom(params float[] values)
            {
                this.values = values;
            }

            public float Next01()
            {
                float value = values[index % values.Length];
                index++;
                return value;
            }
        }

        private static ZombieDefinition Def(string id, ZombieMechanicKind kind)
        {
            return new ZombieDefinition(
                id, id, 50f, 1.8f, 12f, 1f, 1f, 50, 30, kind, 0f, 0f, 0f);
        }

        private static ZombieDefinition[] Candidates()
        {
            return new[]
            {
                Def("zombie.normal", ZombieMechanicKind.Melee),
                Def("zombie.mutant", ZombieMechanicKind.Ranged),
                Def("zombie.exploder", ZombieMechanicKind.Exploder),
                Def("zombie.boss", ZombieMechanicKind.Boss)
            };
        }

        [Test]
        public void SummonCount_IsTwo()
        {
            Assert.AreEqual(2, BossExplosionSummons.Count);
        }

        [Test]
        public void PickTypeIds_ExcludesBoss_AndPicksRandomNonBossKinds()
        {
            string[] picks = BossExplosionSummons.PickTypeIds(Candidates(), new SequenceRandom(0f, 0.5f));
            Assert.AreEqual(2, picks.Length);
            Assert.AreEqual("zombie.normal", picks[0], "roll 0 picks the first non-boss kind");
            Assert.AreEqual("zombie.mutant", picks[1], "roll 0.5 picks the middle non-boss kind");

            string[] repeated = BossExplosionSummons.PickTypeIds(Candidates(), new SequenceRandom(0.999f, 0.999f));
            Assert.AreEqual("zombie.exploder", repeated[0], "roll near 1 clamps to the last kind");
            Assert.AreEqual("zombie.exploder", repeated[1], "repeats are allowed: both summons may share a kind");
        }

        [Test]
        public void PickTypeIds_WithoutNonBossKinds_ReturnsEmpty()
        {
            var onlyBoss = new[] { Def("zombie.boss", ZombieMechanicKind.Boss) };
            Assert.AreEqual(0, BossExplosionSummons.PickTypeIds(onlyBoss, new SequenceRandom(0f)).Length);
            Assert.AreEqual(0, BossExplosionSummons.PickTypeIds(null, new SequenceRandom(0f)).Length);
            Assert.AreEqual(0, BossExplosionSummons.PickTypeIds(Candidates(), new SequenceRandom(0f), 0).Length);
        }

        [Test]
        public void PickSpawnPositions_PicksTwoDistinctOpenRingCells_AndSkipsBlockedOnes()
        {
            var center = new Vector2(10f, 10f);
            Vector2[] picks = BossExplosionSummons.PickSpawnPositions(
                center, 2, p => p.x < center.x || p.y < center.y, new SequenceRandom(0f));

            Assert.AreEqual(2, picks.Length);
            Assert.AreEqual(new Vector2(8.5f, 10f), picks[0], "first open ring point west of the blast");
            Assert.AreEqual(new Vector2(10f, 8.5f), picks[1], "second open ring point south of the blast");
            Assert.AreNotEqual(picks[0], picks[1], "the two summons never share one spawn point");
        }

        [Test]
        public void PickSpawnPositions_RotatesStartWithRandom_AndFallsBackToCenter()
        {
            var center = new Vector2(5f, 5f);
            Vector2[] rotated = BossExplosionSummons.PickSpawnPositions(
                center, 2, p => true, new SequenceRandom(0.5f));
            Assert.AreEqual(6.1f, rotated[0].x, 0.0001f, "random start rotates the ring order");
            Assert.AreEqual(6.1f, rotated[0].y, 0.0001f);
            Assert.AreEqual(3.9f, rotated[1].x, 0.0001f);
            Assert.AreEqual(6.1f, rotated[1].y, 0.0001f);

            Vector2[] blocked = BossExplosionSummons.PickSpawnPositions(
                center, 2, p => false, new SequenceRandom(0f));
            Assert.AreEqual(center, blocked[0], "fully blocked ring falls back to the blast center");
            Assert.AreEqual(center, blocked[1]);
        }
    }
}
