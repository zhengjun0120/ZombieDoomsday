// @trace DR-186 FR-17 SYS-14
namespace ZombieDoomsday.Audio
{
    /// <summary>Which background loop should be audible right now.</summary>
    public enum BgmTrack
    {
        Silence = 0,
        Intermission = 1,
        Combat = 2,
        Boss = 3
    }

    /// <summary>
    /// Pure rule for background music selection: intermission rests play the break loop,
    /// combat rounds play the fight loop, and a living boss overrides the phase with the
    /// boss loop; after the boss dies the selection falls back to the current phase track
    /// (fight during a round, break during intermission). Ending the session silences it.
    /// </summary>
    public sealed class BgmTrackSelector
    {
        public BgmTrack BaseTrack { get; private set; }
        public bool BossActive { get; private set; }
        public BgmTrack Current => BossActive ? BgmTrack.Boss : BaseTrack;

        public BgmTrack OnRoundStarted()
        {
            BaseTrack = BgmTrack.Combat;
            return Current;
        }

        public BgmTrack OnIntermissionStarted()
        {
            BaseTrack = BgmTrack.Intermission;
            return Current;
        }

        public BgmTrack OnBossSpawned()
        {
            BossActive = true;
            return Current;
        }

        public BgmTrack OnBossDefeated()
        {
            BossActive = false;
            return Current;
        }

        public BgmTrack OnSessionEnded()
        {
            BossActive = false;
            BaseTrack = BgmTrack.Silence;
            return Current;
        }
    }
}
