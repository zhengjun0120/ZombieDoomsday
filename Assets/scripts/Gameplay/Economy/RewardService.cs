// @trace DR-69 DR-70 DR-71 DR-72 FR-06-01 FR-06-05 SYS-06
namespace ZombieDoomsday.Gameplay.Economy
{
    using System.Collections.Generic;

    public readonly struct RewardOutcome
    {
        public readonly bool Granted;
        public readonly int ScoreAmount;

        public RewardOutcome(bool granted, int scoreAmount)
        {
            Granted = granted;
            ScoreAmount = scoreAmount;
        }
    }

    /// <summary>
    /// Single entry for every score reward (hit, kill; board repair joins later through the
    /// same call with a "board:" key). A reward key can be granted exactly once per session,
    /// which makes double settlement impossible even if callers retry.
    /// </summary>
    public sealed class RewardService
    {
        private readonly EconomyWallet wallet;
        private readonly HashSet<string> grantedKeys = new HashSet<string>();

        public RewardService(EconomyWallet wallet)
        {
            this.wallet = wallet;
        }

        public int GrantedCount => grantedKeys.Count;

        public bool HasGranted(string rewardKey)
        {
            return !string.IsNullOrEmpty(rewardKey) && grantedKeys.Contains(rewardKey);
        }

        public RewardOutcome TryGrant(string rewardKey, int scoreAmount)
        {
            if (string.IsNullOrEmpty(rewardKey) || scoreAmount <= 0 || grantedKeys.Contains(rewardKey))
            {
                return new RewardOutcome(false, 0);
            }

            grantedKeys.Add(rewardKey);
            wallet.Grant(scoreAmount);
            return new RewardOutcome(true, scoreAmount);
        }

        public void Reset()
        {
            grantedKeys.Clear();
        }
    }
}
