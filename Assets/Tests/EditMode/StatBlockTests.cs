// @trace DR-43 DR-51 FR-03-08 SYS-03
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Stats;

    public sealed class StatBlockTests
    {
        [Test]
        public void NoSources_ReturnsBaseValue()
        {
            var block = new StatBlock();
            Assert.AreEqual(20f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);
        }

        [Test]
        public void AddAndMultiply_ComposeAsAddThenMultiply()
        {
            var block = new StatBlock();
            block.AddSource("drink.damage", new[]
            {
                new StatModifier(StatId.WeaponDamage, ModifierOp.Add, 5f)
            });
            block.AddSource("upgrade.device", new[]
            {
                new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, 1.5f)
            });

            Assert.AreEqual((20f + 5f) * 1.5f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);
        }

        [Test]
        public void MultipleSources_Coexist_AndRemoveOnlyAffectsItself()
        {
            var block = new StatBlock();
            block.AddSource("source.a", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Add, 5f) });
            block.AddSource("source.b", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Add, 10f) });
            Assert.AreEqual(35f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);

            Assert.IsTrue(block.RemoveSource("source.a"));
            Assert.AreEqual(30f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);
            Assert.IsTrue(block.HasSource("source.b"));
            Assert.IsFalse(block.HasSource("source.a"));
        }

        [Test]
        public void StatsAreIsolatedPerStat()
        {
            var block = new StatBlock();
            block.AddSource("source.a", new[] { new StatModifier(StatId.PlayerMoveSpeed, ModifierOp.Add, 1f) });

            Assert.AreEqual(5.5f, block.Evaluate(StatId.PlayerMoveSpeed, 4.5f), 0.0001f);
            Assert.AreEqual(20f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);
        }

        [Test]
        public void DuplicateSourceId_IsRejected()
        {
            var block = new StatBlock();
            Assert.IsTrue(block.AddSource("source.a", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Add, 5f) }));
            Assert.IsFalse(block.AddSource("source.a", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Add, 99f) }));
            Assert.AreEqual(25f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);
            Assert.AreEqual(1, block.SourceCount);
        }

        [Test]
        public void RemoveUnknownSource_ReturnsFalse()
        {
            var block = new StatBlock();
            Assert.IsFalse(block.RemoveSource("missing"));
            Assert.IsFalse(block.RemoveSource(null));
        }

        [Test]
        public void Clear_RemovesAllSources()
        {
            var block = new StatBlock();
            block.AddSource("source.a", new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Add, 5f) });
            block.Clear();
            Assert.AreEqual(0, block.SourceCount);
            Assert.AreEqual(20f, block.Evaluate(StatId.WeaponDamage, 20f), 0.0001f);
        }
    }
}
