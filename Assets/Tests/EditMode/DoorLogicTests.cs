// @trace DR-100 DR-101 DR-102 FR-07-02 FR-07-04 SYS-07
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class DoorLogicTests
    {
        private EconomyWallet wallet;
        private TransactionService transactions;
        private DoorLogic logic;
        private int openedCount;

        private static DoorDefinition Definition()
        {
            return new DoorDefinition("door_a_b", "A-B Door", 750, "area_b", new[] { new Vector2Int(28, 7), new Vector2Int(28, 8) });
        }

        [SetUp]
        public void SetUp()
        {
            wallet = new EconomyWallet();
            transactions = new TransactionService(wallet);
            openedCount = 0;
            logic = new DoorLogic(Definition(), transactions, wallet, () => openedCount++);
        }

        [Test]
        public void Evaluate_ReflectsGoldAndOpenState()
        {
            Assert.AreEqual(DoorOfferState.OpenInsufficientGold, logic.Evaluate());

            wallet.Grant(750);
            Assert.AreEqual(DoorOfferState.OpenAvailable, logic.Evaluate());
        }

        [Test]
        public void Open_Succeeds_DeductsGold_KeepsScore_InvokesCallbackOnce()
        {
            wallet.Grant(1000);

            var outcome = logic.TryOpen("interact:1");

            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(750, outcome.Cost);
            Assert.IsTrue(logic.IsOpen);
            Assert.AreEqual(1, openedCount);
            Assert.AreEqual(250, wallet.Gold);
            Assert.AreEqual(1000, wallet.Score, "opening a door must never reduce score");
            Assert.AreEqual(DoorOfferState.None, logic.Evaluate(), "an open door offers nothing");
        }

        [Test]
        public void Open_InsufficientGold_NoSideEffects()
        {
            wallet.Grant(700);

            var outcome = logic.TryOpen("interact:1");

            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual("insufficient_gold", outcome.ReasonId);
            Assert.IsFalse(logic.IsOpen);
            Assert.AreEqual(0, openedCount);
            Assert.AreEqual(700, wallet.Gold);
            Assert.AreEqual(700, wallet.Score);
        }

        [Test]
        public void Open_AlreadyOpen_IsRefusedWithoutCharge()
        {
            wallet.Grant(2000);
            logic.TryOpen("interact:1");

            var second = logic.TryOpen("interact:2");

            Assert.AreEqual(TransactionResult.RefusedCondition, second.Result);
            Assert.AreEqual("already_open", second.ReasonId);
            Assert.AreEqual(1, openedCount);
            Assert.AreEqual(1250, wallet.Gold, "re-opening must not charge again");
        }

        [Test]
        public void DuplicateOperationId_ChargesOnlyOnce()
        {
            wallet.Grant(1000);

            var first = logic.TryOpen("interact:1");
            var second = logic.TryOpen("interact:1");

            Assert.AreEqual(TransactionResult.Success, first.Result);
            Assert.AreEqual(TransactionResult.RefusedDuplicate, second.Result);
            Assert.AreEqual(250, wallet.Gold);
            Assert.AreEqual(1, openedCount);
        }

        [Test]
        public void DefinitionProperties_AreExposed()
        {
            Assert.AreEqual("door_a_b", logic.DoorId);
            Assert.AreEqual("A-B Door", logic.Label);
            Assert.AreEqual(750, logic.Price);
            Assert.AreEqual("area_b", logic.UnlocksAreaId);
            Assert.AreEqual(2, logic.Definition.GridCells.Length);
        }
    }
}
