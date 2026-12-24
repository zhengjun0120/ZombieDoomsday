// @trace DR-68 DR-73 FR-06-01 FR-06-02 FR-06-03 SYS-06
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Economy;

    public sealed class EconomyWalletTests
    {
        [Test]
        public void StartsAtZero()
        {
            var wallet = new EconomyWallet();
            Assert.AreEqual(0, wallet.Score);
            Assert.AreEqual(0, wallet.Gold);
        }

        [Test]
        public void Grant_AddsEqualScoreAndGold()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(50);

            Assert.AreEqual(50, wallet.Score);
            Assert.AreEqual(50, wallet.Gold, "gold gain must equal score gain");
        }

        [Test]
        public void Grant_IgnoresNonPositiveAmounts()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(0);
            wallet.Grant(-20);

            Assert.AreEqual(0, wallet.Score);
            Assert.AreEqual(0, wallet.Gold);
        }

        [Test]
        public void GrantReward_AddsIndependentScoreAndGold()
        {
            var wallet = new EconomyWallet();
            wallet.GrantReward(50, 80);

            Assert.AreEqual(50, wallet.Score);
            Assert.AreEqual(80, wallet.Gold, "kill reward configures score and gold separately");
        }

        [Test]
        public void GrantReward_IgnoresNonPositiveParts()
        {
            var wallet = new EconomyWallet();
            wallet.GrantReward(0, 30);
            wallet.GrantReward(20, -5);
            wallet.GrantReward(-1, -1);

            Assert.AreEqual(20, wallet.Score);
            Assert.AreEqual(30, wallet.Gold);
        }

        [Test]
        public void SpendGold_OnlyReducesGold_NeverScore()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(500);

            Assert.IsTrue(wallet.TrySpendGold(200));
            Assert.AreEqual(300, wallet.Gold);
            Assert.AreEqual(500, wallet.Score, "spending gold must never reduce score");
        }

        [Test]
        public void SpendGold_RejectedWhenInsufficient_NoSideEffects()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(100);

            Assert.IsFalse(wallet.TrySpendGold(101));
            Assert.AreEqual(100, wallet.Gold);
            Assert.AreEqual(100, wallet.Score);
        }

        [Test]
        public void SpendGold_RejectsNegativeCost()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(100);

            Assert.IsFalse(wallet.TrySpendGold(-5));
            Assert.AreEqual(100, wallet.Gold);
        }

        [Test]
        public void CanAfford_MatchesGold()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(100);

            Assert.IsTrue(wallet.CanAfford(100));
            Assert.IsFalse(wallet.CanAfford(101));
            Assert.IsFalse(wallet.CanAfford(-1));
        }

        [Test]
        public void SetGold_OverwritesGoldOnly_AndClampsNegative()
        {
            var wallet = new EconomyWallet();
            wallet.GrantReward(70, 300);

            wallet.SetGold(1000);
            Assert.AreEqual(1000, wallet.Gold);
            Assert.AreEqual(70, wallet.Score, "debug gold edits never change score");

            wallet.SetGold(-5);
            Assert.AreEqual(0, wallet.Gold, "negative debug gold clamps to zero");
            Assert.AreEqual(70, wallet.Score);
        }

        [Test]
        public void Reset_ZeroesBoth()
        {
            var wallet = new EconomyWallet();
            wallet.Grant(300);
            wallet.TrySpendGold(100);

            wallet.Reset();

            Assert.AreEqual(0, wallet.Score);
            Assert.AreEqual(0, wallet.Gold);
        }
    }
}
