// @trace DR-40 DR-41 DR-42 FR-02-03 FR-02-04 FR-02-05 FR-02-06 SYS-02
namespace ZombieDoomsday.Gameplay.Player
{
    using System;
    using ZombieDoomsday.Gameplay.Stats;

    public enum DamageOutcome
    {
        Ignored,
        Damaged,
        Died
    }

    /// <summary>
    /// Player survival rules (pure C#): health, out-of-combat regeneration, lethal damage
    /// handling with a revive check seam. Batch 2 passes no revive provider, so lethal
    /// damage always results in ordinary death exactly once.
    /// </summary>
    public sealed class PlayerSurvival
    {
        private readonly PlayerDefinition definition;
        private readonly StatBlock stats;
        private readonly Func<bool> tryRevive;
        private bool dead;

        public PlayerSurvival(PlayerDefinition definition, StatBlock stats, Func<bool> tryRevive = null)
        {
            this.definition = definition;
            this.stats = stats;
            this.tryRevive = tryRevive;
            dead = false;
            Health = MaxHealth;
            TimeSinceDamage = 0f;
        }

        public float Health { get; private set; }

        public float MaxHealth
        {
            get
            {
                float baseValue = definition.MaxHealth;
                return stats != null ? stats.Evaluate(StatId.PlayerMaxHealth, baseValue) : baseValue;
            }
        }

        public bool IsDead => dead;
        public float TimeSinceDamage { get; private set; }
        public float RegenDelay => definition.RegenDelay;
        public float RegenPerSecond => definition.RegenPerSecond;
        public float BaseMoveSpeed => definition.MoveSpeed;

        public void Reset()
        {
            dead = false;
            Health = MaxHealth;
            TimeSinceDamage = 0f;
        }

        /// <summary>Applies damage. Lethal damage asks the revive check first; without revive it kills once.</summary>
        public DamageOutcome TakeDamage(float amount)
        {
            if (dead || amount <= 0f)
            {
                return DamageOutcome.Ignored;
            }

            Health -= amount;
            TimeSinceDamage = 0f;
            if (Health > 0f)
            {
                return DamageOutcome.Damaged;
            }

            Health = 0f;
            if (tryRevive != null && tryRevive())
            {
                Health = MaxHealth;
                return DamageOutcome.Damaged;
            }

            dead = true;
            return DamageOutcome.Died;
        }

        /// <summary>Out-of-combat regeneration: runs only after RegenDelay seconds without damage.</summary>
        public void Tick(float deltaTime)
        {
            if (dead || deltaTime <= 0f)
            {
                return;
            }

            TimeSinceDamage += deltaTime;
            if (TimeSinceDamage >= definition.RegenDelay && Health < MaxHealth)
            {
                Health = Math.Min(MaxHealth, Health + definition.RegenPerSecond * deltaTime);
            }
        }
    }
}
