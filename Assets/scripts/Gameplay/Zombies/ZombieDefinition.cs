// @trace DR-53 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    public readonly struct ZombieDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly float MaxHealth;
        public readonly float MoveSpeed;
        public readonly float AttackDamage;
        public readonly float AttackRange;
        public readonly float AttackIntervalSeconds;
        public readonly int HitScore;
        public readonly int KillScore;
        public readonly ZombieMechanicKind Mechanic;
        public readonly float PreferredRange;
        public readonly float ProjectileSpeed;
        public readonly float ProjectileLifetime;

        /// <summary>Legacy melee definition without an id.</summary>
        public ZombieDefinition(string displayName, float maxHealth, float moveSpeed, float attackDamage, float attackRange, float attackIntervalSeconds, int hitScore, int killScore)
            : this(string.Empty, displayName, maxHealth, moveSpeed, attackDamage, attackRange, attackIntervalSeconds, hitScore, killScore,
                ZombieMechanicKind.Melee, 0f, 0f, 0f)
        {
        }

        public ZombieDefinition(
            string id,
            string displayName,
            float maxHealth,
            float moveSpeed,
            float attackDamage,
            float attackRange,
            float attackIntervalSeconds,
            int hitScore,
            int killScore,
            ZombieMechanicKind mechanic,
            float preferredRange,
            float projectileSpeed,
            float projectileLifetime)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            AttackDamage = attackDamage;
            AttackRange = attackRange;
            AttackIntervalSeconds = attackIntervalSeconds;
            HitScore = hitScore;
            KillScore = killScore;
            Mechanic = mechanic;
            PreferredRange = preferredRange;
            ProjectileSpeed = projectileSpeed;
            ProjectileLifetime = projectileLifetime;
        }
    }
}
