// @trace DR-56 FR-04-07 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Progress watchdog. Samples position every sampleInterval seconds; after
    /// maxStrikes consecutive samples with less than minProgress movement it fires once
    /// and resets its counter so the caller can relocate the zombie.
    /// </summary>
    public sealed class StuckDetector
    {
        private readonly float sampleInterval;
        private readonly float minProgress;
        private readonly int maxStrikes;

        private Vector2 lastPosition;
        private float timer;
        private int strikes;
        private bool hasSample;

        public StuckDetector(float sampleInterval = 1.5f, float minProgress = 0.15f, int maxStrikes = 3)
        {
            this.sampleInterval = sampleInterval > 0f ? sampleInterval : 0.1f;
            this.minProgress = minProgress > 0f ? minProgress : 0.01f;
            this.maxStrikes = maxStrikes < 1 ? 1 : maxStrikes;
        }

        public int StrikeCount => strikes;

        public void Reset()
        {
            hasSample = false;
            timer = 0f;
            strikes = 0;
        }

        /// <summary>Feed the current position and frame delta. Returns true when the zombie should recover.</summary>
        public bool Tick(Vector2 position, float deltaTime)
        {
            if (!hasSample)
            {
                lastPosition = position;
                hasSample = true;
                timer = 0f;
                strikes = 0;
                return false;
            }

            if (deltaTime <= 0f)
            {
                return false;
            }

            timer += deltaTime;
            if (timer < sampleInterval)
            {
                return false;
            }

            timer -= sampleInterval;
            float movedSqr = (position - lastPosition).sqrMagnitude;
            if (movedSqr < minProgress * minProgress)
            {
                strikes++;
            }
            else
            {
                strikes = 0;
            }

            lastPosition = position;
            if (strikes >= maxStrikes)
            {
                strikes = 0;
                return true;
            }

            return false;
        }
    }
}
