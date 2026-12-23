// @trace DR-68 FR-06-01 FR-06-02 FR-06-03 SYS-06
namespace ZombieDoomsday.Gameplay.Economy
{
    /// <summary>
    /// Separate score and gold wallet (pure C#). Score accumulates achievement and is never
    /// spent; gold pays for purchases. Granting score always grants the same amount of gold.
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

            Score += scoreAmount;
            Gold += scoreAmount;
        }

        public bool CanAfford(int cost)
        {
            return cost >= 0 && Gold >= cost;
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
