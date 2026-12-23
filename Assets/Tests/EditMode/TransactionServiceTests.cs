// @trace DR-76 DR-77 DR-78 DR-79 DR-80 FR-06-04 FR-06-05 FR-06-06 SYS-06
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Economy;

    public sealed class TransactionServiceTests
    {
        private EconomyWallet wallet;
        private TransactionService transactions;

        [SetUp]
        public void SetUp()
        {
            wallet = new EconomyWallet();
            transactions = new TransactionService(wallet);
        }

        [Test]
        public void Success_SpendsGold_CommitsOnce_AndRecordsOperation()
        {
            wallet.Grant(500);
            int commits = 0;

            var outcome = transactions.TryExecute("op-1", 200, () => null, () => commits++);

            Assert.AreEqual(TransactionResult.Success, outcome.Result);
            Assert.IsTrue(outcome.IsSuccess);
            Assert.AreEqual(200, outcome.Cost);
            Assert.AreEqual(300, wallet.Gold);
            Assert.AreEqual(500, wallet.Score, "spending never touches score");
            Assert.AreEqual(1, commits);
            Assert.IsTrue(transactions.WasProcessed("op-1"));
        }

        [Test]
        public void ConditionRejection_LeavesEverythingUntouched()
        {
            wallet.Grant(500);
            int commits = 0;

            var outcome = transactions.TryExecute("op-1", 200, () => "ammo_full", () => commits++);

            Assert.AreEqual(TransactionResult.RefusedCondition, outcome.Result);
            Assert.AreEqual("ammo_full", outcome.ReasonId);
            Assert.AreEqual(0, commits, "commit must not run when validation fails");
            Assert.AreEqual(500, wallet.Gold);
            Assert.AreEqual(500, wallet.Score);
            Assert.IsFalse(transactions.WasProcessed("op-1"));
        }

        [Test]
        public void InsufficientGold_Refused_NoCommit_NoStateChange()
        {
            wallet.Grant(100);
            int commits = 0;

            var outcome = transactions.TryExecute("op-1", 500, () => null, () => commits++);

            Assert.AreEqual(TransactionResult.RefusedInsufficientGold, outcome.Result);
            Assert.AreEqual("insufficient_gold", outcome.ReasonId);
            Assert.AreEqual(0, commits);
            Assert.AreEqual(100, wallet.Gold);
            Assert.AreEqual(100, wallet.Score);
        }

        [Test]
        public void DuplicateOperation_IsRefused_AndNotChargedTwice()
        {
            wallet.Grant(1000);
            int commits = 0;

            var first = transactions.TryExecute("op-1", 300, () => null, () => commits++);
            var second = transactions.TryExecute("op-1", 300, () => null, () => commits++);

            Assert.AreEqual(TransactionResult.Success, first.Result);
            Assert.AreEqual(TransactionResult.RefusedDuplicate, second.Result);
            Assert.AreEqual("duplicate_operation", second.ReasonId);
            Assert.AreEqual(1, commits);
            Assert.AreEqual(700, wallet.Gold, "duplicate operation must not spend gold again");
        }

        [Test]
        public void InvalidArguments_ReturnInvalidRequest()
        {
            wallet.Grant(100);
            int commits = 0;

            Assert.AreEqual("invalid_request", transactions.TryExecute(null, 10, () => null, () => commits++).ReasonId);
            Assert.AreEqual("invalid_request", transactions.TryExecute("", 10, () => null, () => commits++).ReasonId);
            Assert.AreEqual("invalid_request", transactions.TryExecute("op-1", -1, () => null, () => commits++).ReasonId);
            Assert.AreEqual("invalid_request", transactions.TryExecute("op-1", 10, null, () => commits++).ReasonId);
            Assert.AreEqual("invalid_request", transactions.TryExecute("op-1", 10, () => null, null).ReasonId);

            Assert.AreEqual(0, commits);
            Assert.AreEqual(100, wallet.Gold);
        }

        [Test]
        public void DefaultOutcome_IsNotSuccess()
        {
            TransactionOutcome outcome = default;
            Assert.IsFalse(outcome.IsSuccess);
            Assert.AreEqual(TransactionResult.None, outcome.Result);
        }

        [Test]
        public void Reset_ClearsProcessedOperations()
        {
            wallet.Grant(1000);
            transactions.TryExecute("op-1", 100, () => null, () => { });

            transactions.Reset();

            Assert.IsFalse(transactions.WasProcessed("op-1"));
            Assert.AreEqual(0, transactions.ProcessedCount);
            Assert.AreEqual(TransactionResult.Success, transactions.TryExecute("op-1", 100, () => null, () => { }).Result);
        }
    }
}
