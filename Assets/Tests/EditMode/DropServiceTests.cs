// @trace DR-169 DR-170 FR-12-01 SYS-12
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Common;
    using ZombieDoomsday.Gameplay.Drops;

    public sealed class DropServiceTests
    {
        private sealed class FixedRandom : IRandomSource
        {
            private readonly Queue<float> values = new Queue<float>();

            public FixedRandom(params float[] sequence)
            {
                for (int i = 0; i < sequence.Length; i++)
                {
                    values.Enqueue(sequence[i]);
                }
            }

            public float Next01()
            {
                return values.Count > 0 ? values.Dequeue() : 0f;
            }
        }

        private static DropDefinition Def(float chance = 4f, float damageWeight = 1f, float ammoWeight = 1f, float refillWeight = 1f)
        {
            return new DropDefinition(chance, damageWeight, ammoWeight, refillWeight, 15f, 2f, 15f, 25f, 0.9f);
        }

        [Test]
        public void Roll_AboveChance_ReturnsNone()
        {
            var service = new DropService(Def(), new FixedRandom(0.5f, 0.1f));
            Assert.AreEqual(DropKind.None, service.Roll(), "0.5 * 100 = 50 >= 4 chance -> no drop");
        }

        [Test]
        public void Roll_WithinChance_UsesWeights()
        {
            Assert.AreEqual(DropKind.DoubleDamage, new DropService(Def(), new FixedRandom(0.01f, 0.1f)).Roll());
            Assert.AreEqual(DropKind.InfiniteAmmo, new DropService(Def(), new FixedRandom(0.01f, 0.5f)).Roll());
            Assert.AreEqual(DropKind.AmmoRefill, new DropService(Def(), new FixedRandom(0.01f, 0.9f)).Roll());
        }

        [Test]
        public void ZeroWeightKind_IsNeverReturned()
        {
            Assert.AreEqual(DropKind.InfiniteAmmo, new DropService(Def(4f, 0f, 1f, 1f), new FixedRandom(0.01f, 0.1f)).Roll());
            Assert.AreEqual(DropKind.AmmoRefill, new DropService(Def(4f, 0f, 1f, 1f), new FixedRandom(0.01f, 0.8f)).Roll());
        }

        [Test]
        public void ZeroTotalWeight_OrZeroChance_ReturnsNone()
        {
            Assert.AreEqual(DropKind.None, new DropService(Def(4f, 0f, 0f, 0f), new FixedRandom(0.01f, 0.5f)).Roll());
            Assert.AreEqual(DropKind.None, new DropService(Def(0f), new FixedRandom(0f, 0.5f)).Roll());
        }

        [Test]
        public void NullRandom_ReturnsNone()
        {
            Assert.AreEqual(DropKind.None, new DropService(Def(), null).Roll());
        }
    }
}
