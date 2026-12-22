// @trace DR-13
namespace ZombieDoomsday.Core.Clock
{
    /// <summary>Runtime time source backed by UnityEngine.Time.</summary>
    public sealed class UnityTimeSource : ITimeSource
    {
        public float DeltaTime => UnityEngine.Time.deltaTime;
        public float UnscaledDeltaTime => UnityEngine.Time.unscaledDeltaTime;
        public float RealtimeSinceStartup => UnityEngine.Time.realtimeSinceStartup;
        public float TimeScale
        {
            get => UnityEngine.Time.timeScale;
            set => UnityEngine.Time.timeScale = value;
        }
    }
}
