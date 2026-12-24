// @trace DR-100 DR-101 DR-102 FR-07-02 FR-07-04 SYS-07
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class DoorLogicTests
    {
        private DoorLogic logic;
        private int openedCount;

        private static DoorDefinition Definition(int openRound = 2)
        {
            return new DoorDefinition("door_a_b", "A-B Door", openRound, new[] { new Vector2Int(28, 7), new Vector2Int(28, 8) });
        }

        [SetUp]
        public void SetUp()
        {
            openedCount = 0;
            logic = new DoorLogic(Definition(), () => openedCount++);
        }

        [Test]
        public void OpenIfDue_BeforeConfiguredRound_StaysClosedWithoutCallback()
        {
            Assert.IsFalse(logic.OpenIfDue(1));
            Assert.IsFalse(logic.IsOpen);
            Assert.AreEqual(0, openedCount);
            Assert.AreEqual(2, logic.OpenRound);
        }

        [Test]
        public void OpenIfDue_AtConfiguredRound_OpensOnceAndInvokesCallback()
        {
            Assert.IsTrue(logic.OpenIfDue(2));
            Assert.IsTrue(logic.IsOpen);
            Assert.AreEqual(1, openedCount);

            Assert.IsFalse(logic.OpenIfDue(2), "already open");
            Assert.IsFalse(logic.OpenIfDue(3), "already open");
            Assert.AreEqual(1, openedCount, "callback fires only on the closed -> open transition");
        }

        [Test]
        public void OpenIfDue_LaterRound_OpensWhenEarlierRoundsWereSkipped()
        {
            Assert.IsTrue(logic.OpenIfDue(4));
            Assert.IsTrue(logic.IsOpen);
            Assert.AreEqual(1, openedCount);
        }

        [Test]
        public void SetOpenRound_ChangesThreshold_AndClampsBelowOne()
        {
            logic.SetOpenRound(3);
            Assert.AreEqual(3, logic.OpenRound);
            Assert.IsFalse(logic.OpenIfDue(2));
            Assert.IsTrue(logic.OpenIfDue(3));

            var other = new DoorLogic(Definition(0), null);
            Assert.AreEqual(1, other.OpenRound, "definition Open Round clamps to 1");
            other.SetOpenRound(-5);
            Assert.AreEqual(1, other.OpenRound, "panel Open Round clamps to 1");
            Assert.IsTrue(other.OpenIfDue(1));
        }

        [Test]
        public void DefinitionProperties_AreExposed()
        {
            Assert.AreEqual("door_a_b", logic.DoorId);
            Assert.AreEqual("A-B Door", logic.Label);
            Assert.AreEqual(2, logic.OpenRound);
            Assert.AreEqual(2, logic.Definition.OpenRound);
            Assert.AreEqual(2, logic.Definition.GridCells.Length);
        }
    }
}
