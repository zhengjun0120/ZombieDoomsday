// @trace DR-69 DR-70 DR-71 DR-72 FR-06-01 FR-06-05 SYS-06
namespace ZombieDoomsday.Gameplay.Economy
{
    using System.Collections.Generic;

    public readonly struct RewardOutcome
    {
        public readonly bool Granted;
        public readonly int ScoreAmount;
        public readonly int GoldAmount;

        public RewardOutcome(bool granted, int scoreAmount, int goldAmount)
        {
            Granted = granted;
            ScoreAmount = scoreAmount;
            GoldAmount = goldAmount;
        }
    }

    /// <summary>
    /// Hit rewards are per damage event. A kill or board repair reward key can be
    /// granted exactly once per session, which makes double settlement impossible even if
    /// callers retry. Kill rewards carry independently configured score and gold (zombie
    /// config panel); callers that only pass score keep the equal score+gold rule.
    /// </summary>
    public sealed class RewardService
    {
        private readonly EconomyWallet wallet;
        private readonly HashSet<string> grantedKeys = new HashSet<string>();

        public RewardService(EconomyWallet wallet)
        {
            this.wallet = wallet;
        }

        public const int HitReward = 10;

        // Only a live target applying damage raises a hit. Avoid retaining a key per bullet.
        public void GrantHit() => wallet.Grant(HitReward);

        public int GrantedCount => grantedKeys.Count;

        public bool HasGranted(string rewardKey)
        {
            return !string.IsNullOrEmpty(rewardKey) && grantedKeys.Contains(rewardKey);
        }

        /// <summary>Score reward with equal gold (board repair / legacy callers).</summary>
        public RewardOutcome TryGrant(string rewardKey, int scoreAmount)
        {
            return TryGrant(rewardKey, scoreAmount, scoreAmount);
        }

        /// <summary>
        /// Independent reward settlement: score and gold may differ (zombie kill reward).
        /// Non-positive parts are ignored; a key whose parts are both non-positive is refused.
        /// </summary>
        public RewardOutcome TryGrant(string rewardKey, int scoreAmount, int goldAmount)
        {
            if (string.IsNullOrEmpty(rewardKey) || (scoreAmount <= 0 && goldAmount <= 0) || grantedKeys.Contains(rewardKey))
            {
                return new RewardOutcome(false, 0, 0);
            }

            int grantedScore = scoreAmount > 0 ? scoreAmount : 0;
            int grantedGold = goldAmount > 0 ? goldAmount : 0;
            grantedKeys.Add(rewardKey);
            wallet.GrantReward(grantedScore, grantedGold);
            return new RewardOutcome(true, grantedScore, grantedGold);
        }

        public void Reset()
        {
            grantedKeys.Clear();
        }
    }
}
