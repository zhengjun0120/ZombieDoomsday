// @trace DR-151 DR-152 DR-154 DR-158 FR-10-06 FR-10-07 SYS-02 SYS-10
namespace ZombieDoomsday.Gameplay.Drinks
{
    /// <summary>
    /// Per-run revive rationing (pure C#). Each configured round node grants its count at
    /// most once; the survival system consumes one unit per lethal hit through TryConsume.
    /// </summary>
    public sealed class ReviveService
    {
        private readonly ReviveDefinition definition;
        private readonly bool[] granted;

        public ReviveService(ReviveDefinition definition)
        {
            this.definition = definition;
            granted = new bool[definition.Grants != null ? definition.Grants.Length : 0];
            Available = 0;
        }

        public int Available { get; private set; }
        public float InvulnerabilitySeconds => definition.InvulnerabilitySeconds;

        /// <summary>Grants every not-yet-granted node matching this round. Returns total granted.</summary>
        public int OnRoundStarted(int round)
        {
            int added = 0;
            if (definition.Grants == null)
            {
                return 0;
            }

            for (int i = 0; i < granted.Length && i < definition.Grants.Length; i++)
            {
                if (granted[i])
                {
                    continue;
                }

                ReviveGrantEntry entry = definition.Grants[i];
                if (entry.Round != round)
                {
                    continue;
                }

                granted[i] = true;
                if (entry.Count > 0)
                {
                    Available += entry.Count;
                    added += entry.Count;
                }
            }

            return added;
        }

        public bool TryConsume()
        {
            if (Available <= 0)
            {
                return false;
            }

            Available--;
            return true;
        }

        public void Reset()
        {
            Available = 0;
            for (int i = 0; i < granted.Length; i++)
            {
                granted[i] = false;
            }
        }
    }
}
