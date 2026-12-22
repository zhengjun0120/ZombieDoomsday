// @trace DR-24 SYS-01
namespace ZombieDoomsday.Session
{
    /// <summary>
    /// Per-session runtime state. Config assets are never mutated; everything that
    /// belongs to one run lives here and is reset by GameSession.Cleanup.
    /// </summary>
    public sealed class SessionRuntimeState
    {
        public string LastEndReason { get; internal set; }
        public float StartTime { get; internal set; }

        internal void Reset()
        {
            LastEndReason = null;
            StartTime = 0f;
        }
    }
}
