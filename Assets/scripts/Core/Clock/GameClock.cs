// @trace DR-10 DR-11 DR-12 SYS-01
namespace ZombieDoomsday.Core.Clock
{
    /// <summary>
    /// The single authoritative game clock. Gameplay code may only read it.
    /// This class is the ONLY place in the project allowed to write Time.timeScale (RL-01).
    /// </summary>
    public interface IGameClock
    {
        bool IsPaused { get; }
        float SessionTime { get; }
        float DeltaTime { get; }
        float UnscaledDeltaTime { get; }
    }

    public sealed class GameClock : IGameClock
    {
        private readonly ITimeSource source;
        private bool running;

        public GameClock(ITimeSource source)
        {
            this.source = source;
        }

        public bool IsPaused => !running;
        public float SessionTime { get; private set; }

        public float DeltaTime => running ? source.DeltaTime : 0f;
        public float UnscaledDeltaTime => source.UnscaledDeltaTime;

        /// <summary>Called by the session only. Toggles pause and writes the time scale once.</summary>
        public void SetRunning(bool value)
        {
            if (running == value)
            {
                return;
            }

            running = value;
            source.TimeScale = value ? 1f : 0f;
            Diagnostics.GameLog.Info(Diagnostics.GameLog.Clock, running ? "clock running" : "clock paused");
        }

        /// <summary>Called once per frame by the composition root.</summary>
        public void Tick()
        {
            if (running)
            {
                SessionTime += source.DeltaTime;
            }
        }

        public void ResetForNewSession()
        {
            SessionTime = 0f;
        }
    }
}
