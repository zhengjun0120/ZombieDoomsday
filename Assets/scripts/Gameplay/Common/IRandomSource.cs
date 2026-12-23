// @trace DR-161 DR-170 SYS-11 SYS-12
namespace ZombieDoomsday.Gameplay.Common
{
    using System;

    /// <summary>Injectable random source so weighted draws become deterministic in tests.</summary>
    public interface IRandomSource
    {
        /// <summary>Returns a value in [0, 1).</summary>
        float Next01();
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random rng;

        public SystemRandomSource(int? seed = null)
        {
            rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public float Next01()
        {
            return (float)rng.NextDouble();
        }
    }
}
