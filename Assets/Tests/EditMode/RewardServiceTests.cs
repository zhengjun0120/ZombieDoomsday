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
            var outcome = rewards.TryGrant("hit:1", 5);

            Assert.IsTrue(outcome.Granted);
            Assert.AreEqual(5, outcome.ScoreAmount);
            Assert.AreEqual(5, wallet.Score);
            Assert.AreEqual(5, wallet.Gold);
            Assert.IsTrue(rewards.HasGranted("hit:1"));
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
        public void HitAndKillKeys_DoNotCollide()
        {
            rewards.TryGrant("hit:1", 5);
            rewards.TryGrant("kill:1", 50);

            Assert.AreEqual(55, wallet.Score);
            Assert.AreEqual(55, wallet.Gold);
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
