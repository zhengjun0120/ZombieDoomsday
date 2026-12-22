// @trace DR-13
namespace ZombieDoomsday.Core.Clock
{
    /// <summary>
    /// Time abstraction so clock logic can be unit tested without Play Mode.
    /// Unity implementation reads UnityEngine.Time; tests use FakeTimeSource.
    /// </summary>
    public interface ITimeSource
    {
        float DeltaTime { get; }
        float UnscaledDeltaTime { get; }
        float RealtimeSinceStartup { get; }
        float TimeScale { get; set; }
    }
}
