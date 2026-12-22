// @trace DR-01
namespace ZombieDoomsday.Session
{
    public enum SessionPhase
    {
        Ready,
        Running,
        Paused,
        Ended
    }

    public enum SessionCommandResult
    {
        Executed,
        RefusedPhase,
        RefusedDuplicate
    }
}
