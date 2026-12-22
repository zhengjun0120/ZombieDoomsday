// @trace DR-07 DR-20
namespace ZombieDoomsday.Session
{
    /// <summary>Event payloads are readonly structs - subscribers cannot mutate the sender through them.</summary>
    public readonly struct SessionStarted
    {
        public readonly float StartTime;
        public SessionStarted(float startTime) => StartTime = startTime;
    }

    public readonly struct SessionPhaseChanged
    {
        public readonly SessionPhase From;
        public readonly SessionPhase To;
        public readonly string Reason;
        public SessionPhaseChanged(SessionPhase from, SessionPhase to, string reason)
        {
            From = from;
            To = to;
            Reason = reason;
        }
    }

    public readonly struct SessionPauseChanged
    {
        public readonly bool IsPaused;
        public SessionPauseChanged(bool isPaused) => IsPaused = isPaused;
    }

    public readonly struct SessionEnded
    {
        public readonly string Reason;
        public SessionEnded(string reason) => Reason = reason;
    }

    /// <summary>Cleanup residual report. Every field must be zero/default after a correct cleanup.</summary>
    public readonly struct CleanupReport
    {
        public readonly float SessionTime;
        public readonly int SessionInternalSubscriptions;

        public CleanupReport(float sessionTime, int sessionInternalSubscriptions)
        {
            SessionTime = sessionTime;
            SessionInternalSubscriptions = sessionInternalSubscriptions;
        }

        public bool IsClean => SessionTime <= 0f && SessionInternalSubscriptions == 0;
    }

    public readonly struct SessionCleanedUp
    {
        public readonly CleanupReport Report;
        public SessionCleanedUp(CleanupReport report) => Report = report;
    }
}
