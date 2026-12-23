// @trace DR-173 DR-174 DR-176 FR-12-03 FR-12-04 FR-12-06 SYS-12
namespace ZombieDoomsday.Gameplay.Drops
{
    using System;

    [Flags]
    public enum TimedBuffExpiry
    {
        None = 0,
        DoubleDamage = 1,
        InfiniteAmmo = 2
    }

    /// <summary>
    /// Timed drop buffs (pure C#): double damage and infinite ammo. Re-applying refreshes the
    /// remaining time but never stacks the effect; Tick returns once-flags for expiry.
    /// </summary>
    public sealed class TimedBuffsRuntime
    {
        private float doubleRemaining;
        private float infiniteRemaining;

        public bool DoubleDamageActive => doubleRemaining > 0f;
        public float DoubleDamageRemaining => doubleRemaining;
        public bool InfiniteAmmoActive => infiniteRemaining > 0f;
        public float InfiniteAmmoRemaining => infiniteRemaining;

        /// <summary>Starts or refreshes the timer. Returns true when the buff was not active before.</summary>
        public bool ApplyDoubleDamage(float seconds)
        {
            if (seconds <= 0f)
            {
                return false;
            }

            bool first = doubleRemaining <= 0f;
            doubleRemaining = seconds;
            return first;
        }

        /// <summary>Starts or refreshes the timer. Returns true when the buff was not active before.</summary>
        public bool ApplyInfiniteAmmo(float seconds)
        {
            if (seconds <= 0f)
            {
                return false;
            }

            bool first = infiniteRemaining <= 0f;
            infiniteRemaining = seconds;
            return first;
        }

        public TimedBuffExpiry Tick(float deltaTime)
        {
            var expired = TimedBuffExpiry.None;
            if (deltaTime <= 0f)
            {
                return expired;
            }

            if (doubleRemaining > 0f)
            {
                doubleRemaining -= deltaTime;
                if (doubleRemaining <= 0f)
                {
                    doubleRemaining = 0f;
                    expired |= TimedBuffExpiry.DoubleDamage;
                }
            }

            if (infiniteRemaining > 0f)
            {
                infiniteRemaining -= deltaTime;
                if (infiniteRemaining <= 0f)
                {
                    infiniteRemaining = 0f;
                    expired |= TimedBuffExpiry.InfiniteAmmo;
                }
            }

            return expired;
        }
    }
}
