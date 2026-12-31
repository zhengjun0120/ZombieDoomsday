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
    /// handling with a revive check seam and optional short post-revive invulnerability.
    /// Without a revive provider lethal damage kills exactly once.
    /// </summary>
    public sealed class PlayerSurvival
    {
        private PlayerDefinition definition;
        private readonly StatBlock stats;
        private readonly Func<bool> tryRevive;
        private readonly float reviveInvulnerabilitySeconds;
        private float invulnerableRemaining;
        private bool dead;

        public PlayerSurvival(PlayerDefinition definition, StatBlock stats, Func<bool> tryRevive = null, float reviveInvulnerabilitySeconds = 0f)
        {
            this.definition = definition;
            this.stats = stats;
            this.tryRevive = tryRevive;
            this.reviveInvulnerabilitySeconds = reviveInvulnerabilitySeconds < 0f ? 0f : reviveInvulnerabilitySeconds;
            invulnerableRemaining = 0f;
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
        public float InvulnerableRemaining => invulnerableRemaining;
        public float RegenDelay => definition.RegenDelay;
        public float RegenPerSecond => definition.RegenPerSecond;
        public float BaseMoveSpeed => definition.MoveSpeed;

        /// <summary>
        /// Live tuning entry (editor Inspector): swaps the base definition while keeping the
        /// run state. Max health follows the stat block; current health is clamped when the
        /// new max is lower and otherwise left for regeneration to fill.
        /// </summary>
        public void UpdateDefinition(PlayerDefinition value)
        {
            definition = value;
            ClampHealthToMax();
        }

        /// <summary>Keeps current health within the (possibly lowered) max health after tuning.</summary>
        public void ClampHealthToMax()
        {
            float max = MaxHealth;
            if (Health > max)
            {
                Health = max;
            }
        }

        public void Reset()
        {
            dead = false;
            Health = MaxHealth;
            TimeSinceDamage = 0f;
            invulnerableRemaining = 0f;
        }

        /// <summary>
        /// Restores health to MaxHealth (entering intermission tops the player back up).
        /// A dead player is left untouched. Returns true when health actually changed.
        /// </summary>
        public bool RestoreFullHealth()
        {
            if (dead)
            {
                return false;
            }

            float max = MaxHealth;
            bool changed = Health < max;
            Health = max;
            return changed;
        }

        /// <summary>
        /// Applies damage. Invulnerability ignores damage without touching timers; lethal
        /// damage asks the revive check first, which restores full health and starts the
        /// post-revive protection window. Without revive it kills once.
        /// </summary>
        public DamageOutcome TakeDamage(float amount)
        {
            if (dead || amount <= 0f)
            {
                return DamageOutcome.Ignored;
            }

            if (invulnerableRemaining > 0f)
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
                invulnerableRemaining = reviveInvulnerabilitySeconds;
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

            if (invulnerableRemaining > 0f)
            {
                invulnerableRemaining -= deltaTime;
                if (invulnerableRemaining < 0f)
                {
                    invulnerableRemaining = 0f;
                }
            }

            TimeSinceDamage += deltaTime;
            if (TimeSinceDamage >= RegenDelay && Health < MaxHealth)
            {
                Health = Math.Min(MaxHealth, Health + RegenPerSecond * deltaTime);
            }
        }
    }
}
