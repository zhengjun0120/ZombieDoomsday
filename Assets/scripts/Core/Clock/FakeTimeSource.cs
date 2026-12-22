// @trace DR-13
namespace ZombieDoomsday.Core.Clock
{
    /// <summary>
    /// Manually driven time source for EditMode tests. Call Advance to simulate frames.
    /// </summary>
    public sealed class FakeTimeSource : ITimeSource
    {
        private float time;
        private float unscaledTime;
        private float scale = 1f;

        public float DeltaTime { get; private set; }
        public float UnscaledDeltaTime { get; private set; }
        public float RealtimeSinceStartup => unscaledTime;
        public float TimeScale
        {
            get => scale;
            set => scale = value;
        }

        /// <summary>Simulates one frame with the given unscaled delta. Scaled delta derives from TimeScale.</summary>
        public void Advance(float unscaledDelta)
        {
            unscaledTime += unscaledDelta;
            time += unscaledDelta * scale;
            DeltaTime = unscaledDelta * scale;
            UnscaledDeltaTime = unscaledDelta;
        }

        public float ScaledTime => time;
    }
}
