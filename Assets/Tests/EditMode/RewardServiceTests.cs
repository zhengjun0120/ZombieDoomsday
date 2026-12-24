// @trace DR-69 DR-70 DR-71 DR-72 FR-06-01 FR-06-05 SYS-06
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Economy;

    public sealed class RewardServiceTests
    {
        private EconomyWallet wallet;
        private RewardService rewards;

        [SetUp]
        public void SetUp()
        {
            wallet = new EconomyWallet();
            rewards = new RewardService(wallet);
        }

        [Test]
        public void FirstGrant_AddsEqualScoreAndGold()
        {
            var outcome = rewards.TryGrant("board:hatch_a_1:1", 5);

            Assert.IsTrue(outcome.Granted);
            Assert.AreEqual(5, outcome.ScoreAmount);
            Assert.AreEqual(5, outcome.GoldAmount);
            Assert.AreEqual(5, wallet.Score);
            Assert.AreEqual(5, wallet.Gold);
            Assert.IsTrue(rewards.HasGranted("board:hatch_a_1:1"));
        }

        [Test]
        public void IndependentGrant_AddsSeparateScoreAndGold()
        {
            var outcome = rewards.TryGrant("kill:9", 50, 80);

            Assert.IsTrue(outcome.Granted);
            Assert.AreEqual(50, outcome.ScoreAmount);
            Assert.AreEqual(80, outcome.GoldAmount);
            Assert.AreEqual(50, wallet.Score);
            Assert.AreEqual(80, wallet.Gold);
            Assert.IsTrue(rewards.HasGranted("kill:9"));
        }

        [Test]
        public void IndependentGrant_AllowsOnePartToBeZero_AndRefusesBothNonPositive()
        {
            var goldOnly = rewards.TryGrant("kill:10", 0, 30);
            Assert.IsTrue(goldOnly.Granted, "gold-only kill reward is valid");
            Assert.AreEqual(0, goldOnly.ScoreAmount);
            Assert.AreEqual(30, goldOnly.GoldAmount);

            Assert.IsFalse(rewards.TryGrant("kill:11", -5, 0).Granted, "both parts non-positive is refused");
            Assert.IsFalse(rewards.TryGrant("kill:12", 0, -1).Granted);
            Assert.AreEqual(0, wallet.Score);
            Assert.AreEqual(30, wallet.Gold);
            Assert.AreEqual(1, rewards.GrantedCount);
        }

        [Test]
        public void DuplicateKey_IsRefused_AndWalletUnchanged()
        {
            rewards.TryGrant("kill:7", 50);
            var second = rewards.TryGrant("kill:7", 50);

            Assert.IsFalse(second.Granted);
            Assert.AreEqual(0, second.ScoreAmount);
            Assert.AreEqual(50, wallet.Score, "duplicate reward must not add score twice");
            Assert.AreEqual(50, wallet.Gold);
            Assert.AreEqual(1, rewards.GrantedCount);
        }

        [Test]
        public void DistinctRewardKeys_DoNotCollide()
        {
            rewards.TryGrant("kill:1", 50, 80);
            rewards.TryGrant("board:hatch_a_1:1", 10);

            Assert.AreEqual(60, wallet.Score);
            Assert.AreEqual(90, wallet.Gold);
            Assert.AreEqual(2, rewards.GrantedCount);
        }

        [Test]
        public void InvalidKeyOrAmount_IsRefused()
        {
            Assert.IsFalse(rewards.TryGrant(null, 5).Granted);
            Assert.IsFalse(rewards.TryGrant("", 5).Granted);
            Assert.IsFalse(rewards.TryGrant("hit:1", 0).Granted);
            Assert.IsFalse(rewards.TryGrant("hit:1", -10).Granted);
            Assert.AreEqual(0, wallet.Score);
            Assert.AreEqual(0, rewards.GrantedCount);
        }

        [Test]
        public void Reset_AllowsTheSameKeyAgain()
        {
            rewards.TryGrant("kill:7", 50);
            rewards.Reset();

            Assert.IsFalse(rewards.HasGranted("kill:7"));
            Assert.IsTrue(rewards.TryGrant("kill:7", 50).Granted);
            Assert.AreEqual(100, wallet.Score, "wallet itself is not reset by RewardService.Reset");
        }
    }
}
