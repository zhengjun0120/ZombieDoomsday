// @trace DR-53 DR-54 DR-57 FR-04-03 FR-04-04 FR-04-05 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using System;

    /// <summary>
    /// Zombie combat rules (pure C#): health scaled by round multiplier, attack cooldown,
    /// one-shot death settlement. Movement and physics live in ZombieView.
    /// </summary>
    public sealed class ZombieRuntime
    {
        private readonly ZombieDefinition definition;
        private float attackCooldown;

        public ZombieRuntime(ZombieDefinition definition, float healthMultiplier, float speedMultiplier)
        {
            this.definition = definition;
            MaxHealth = Math.Max(0f, definition.MaxHealth * healthMultiplier);
            MoveSpeed = Math.Max(0f, definition.MoveSpeed * speedMultiplier);
            Health = MaxHealth;
            attackCooldown = 0f;
            IsDead = false;
        }

        public ZombieDefinition Definition => definition;
        public float Health { get; private set; }
        public float MaxHealth { get; }
        public float MoveSpeed { get; }
        public float AttackDamage => definition.AttackDamage;
        public float AttackRange => definition.AttackRange;
        public float AttackInterval => definition.AttackIntervalSeconds;
        public int KillScore => definition.KillScore;
        public int KillGold => definition.KillGold;
        public float TearSecondsPerPlank => definition.TearSecondsPerPlank;
        public bool IsDead { get; private set; }
        public float AttackCooldown => attackCooldown;

        public void Tick(float deltaTime)
        {
            if (IsDead || deltaTime <= 0f || attackCooldown <= 0f)
            {
                return;
            }

            attackCooldown -= deltaTime;
            if (attackCooldown < 0f)
            {
                attackCooldown = 0f;
            }
        }

        /// <summary>Returns true when the attack cooldown was ready; resets the cooldown.</summary>
        public bool TryAttack()
        {
            if (IsDead || attackCooldown > 0f)
            {
                return false;
            }

            attackCooldown = definition.AttackIntervalSeconds;
            return true;
        }

        /// <summary>Returns true only for the hit that kills; any later hit on a dead zombie returns false.</summary>
        public bool TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f)
            {
                return false;
            }

            Health -= amount;
            if (Health > 0f)
            {
                return false;
            }

            Health = 0f;
            IsDead = true;
            return true;
        }
    }
}
