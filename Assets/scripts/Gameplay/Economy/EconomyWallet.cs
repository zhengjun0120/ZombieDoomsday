// @trace DR-68 FR-06-01 FR-06-02 FR-06-03 SYS-06
namespace ZombieDoomsday.Gameplay.Economy
{
    /// <summary>
    /// Separate score and gold wallet (pure C#). Score accumulates achievement and is never
    /// spent; gold pays for purchases. Score rewards that do not say otherwise grant the same
    /// amount of gold; kill rewards may configure score and gold independently.
    /// </summary>
    public sealed class EconomyWallet
    {
        public int Score { get; private set; }
        public int Gold { get; private set; }

        public void Reset()
        {
            Score = 0;
            Gold = 0;
        }

        /// <summary>Score reward: adds the same amount to score and gold (FR-06-01).</summary>
        public void Grant(int scoreAmount)
        {
            if (scoreAmount <= 0)
            {
                return;
            }

            GrantReward(scoreAmount, scoreAmount);
        }

        /// <summary>
        /// Independent reward (zombie kill: score and gold configured separately on the
        /// zombie config): adds each positive part, ignores non-positive parts. Score is
        /// never spent.
        /// </summary>
        public void GrantReward(int scoreAmount, int goldAmount)
        {
            if (scoreAmount > 0)
            {
                Score += scoreAmount;
            }

            if (goldAmount > 0)
            {
                Gold += goldAmount;
            }
        }

        public bool CanAfford(int cost)
        {
            return cost >= 0 && Gold >= cost;
        }

        /// <summary>
        /// Debug entry: overwrites the current gold directly (negative values clamp to 0).
        /// Score is never touched. Gameplay rules still only grant gold via rewards.
        /// </summary>
        public void SetGold(int amount)
        {
            Gold = amount < 0 ? 0 : amount;
        }

        /// <summary>Spends gold only; score is never touched.</summary>
        public bool TrySpendGold(int cost)
        {
            if (cost < 0 || Gold < cost)
            {
                return false;
            }

            Gold -= cost;
            return true;
        }
    }
}
