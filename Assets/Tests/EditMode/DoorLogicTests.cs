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
            return new DoorDefinition("door_a_b", "A-B Door", 750, new[] { new Vector2Int(28, 7), new Vector2Int(28, 8) });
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
            Assert.AreEqual(2, logic.Definition.GridCells.Length);
        }

        private static DoorDefinition FixedRoundDefinition(int round)
        {
            return new DoorDefinition(
                "door3",
                "Special Door",
                500,
                new[] { new Vector2Int(1, 1) },
                DoorOpeningMode.FixedRound,
                round);
        }

        [Test]
        public void FixedRoundDoor_OffersNoPurchase_AndRefusesTryOpen()
        {
            var roundLogic = new DoorLogic(FixedRoundDefinition(3), transactions, wallet, () => openedCount++);
            wallet.Grant(5000);

            Assert.AreEqual(DoorOpeningMode.FixedRound, roundLogic.OpeningMode);
            Assert.AreEqual(3, roundLogic.OpenRound);
            Assert.IsFalse(roundLogic.IsPaid, "fixed-round doors are not purchasable");
            Assert.AreEqual(DoorOfferState.None, roundLogic.Evaluate(), "no prompt is offered even with enough gold");

            var outcome = roundLogic.TryOpen("interact:1");

            Assert.AreEqual(TransactionResult.RefusedCondition, outcome.Result);
            Assert.AreEqual("fixed_round_door", outcome.ReasonId);
            Assert.AreEqual(5000, wallet.Gold, "a fixed-round door never charges gold");
            Assert.IsFalse(roundLogic.IsOpen);
            Assert.AreEqual(0, openedCount);
        }

        [Test]
        public void FixedRoundDoor_OpensWhenRoundStarts_WithoutCharge_AndOnlyOnce()
        {
            var roundLogic = new DoorLogic(FixedRoundDefinition(3), transactions, wallet, () => openedCount++);
            wallet.Grant(1000);

            Assert.IsFalse(roundLogic.OpenIfDue(1), "not due before the configured round");
            Assert.IsFalse(roundLogic.OpenIfDue(2));
            Assert.IsFalse(roundLogic.IsOpen);
            Assert.AreEqual(0, openedCount);

            Assert.IsTrue(roundLogic.OpenIfDue(3), "opens when the configured round starts");
            Assert.IsTrue(roundLogic.IsOpen);
            Assert.AreEqual(1, openedCount);
            Assert.AreEqual(1000, wallet.Gold, "opening a fixed-round door is free");
            Assert.AreEqual(1000, wallet.Score);
            Assert.AreEqual(DoorOfferState.None, roundLogic.Evaluate(), "an open door offers nothing");

            Assert.IsFalse(roundLogic.OpenIfDue(3), "same round never fires twice");
            Assert.IsFalse(roundLogic.OpenIfDue(5), "later rounds never fire twice");
            Assert.AreEqual(1, openedCount);
        }

        [Test]
        public void PaidDoor_IgnoresRoundTransitions_AndPaidDefinitionHasNoOpenRound()
        {
            Assert.AreEqual(DoorOpeningMode.Paid, logic.OpeningMode);
            Assert.IsTrue(logic.IsPaid);
            Assert.IsFalse(logic.OpenIfDue(99), "paid doors never open by round");
            Assert.IsFalse(logic.IsOpen);
            Assert.AreEqual(0, openedCount);

            Assert.IsFalse(logic.Definition.OpenRound > 0, "paid definitions carry no opening round");
            Assert.AreEqual(1, new DoorDefinition("d", "D", 10, new Vector2Int[0], DoorOpeningMode.FixedRound, 0).OpenRound,
                "fixed-round definitions clamp invalid rounds to 1");
        }
    }
}
