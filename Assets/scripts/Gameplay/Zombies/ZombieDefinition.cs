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
        public readonly int KillScore;
        public readonly int KillGold;
        public readonly ZombieMechanicKind Mechanic;
        public readonly float PreferredRange;
        public readonly float ProjectileSpeed;
        public readonly float ProjectileLifetime;

        /// <summary>Seconds this zombie kind needs to tear off one hatch plank (from ZombieConfigAsset).</summary>
        public readonly float TearSecondsPerPlank;

        /// <summary>Legacy melee definition without an id (kill score/gold and optional tear time passed explicitly).</summary>
        public ZombieDefinition(string displayName, float maxHealth, float moveSpeed, float attackDamage, float attackRange, float attackIntervalSeconds, int killScore, int killGold, float tearSecondsPerPlank = 2.5f)
            : this(string.Empty, displayName, maxHealth, moveSpeed, attackDamage, attackRange, attackIntervalSeconds, killScore, killGold,
                ZombieMechanicKind.Melee, 0f, 0f, 0f, tearSecondsPerPlank)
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
            int killScore,
            int killGold,
            ZombieMechanicKind mechanic,
            float preferredRange,
            float projectileSpeed,
            float projectileLifetime,
            float tearSecondsPerPlank = 2.5f)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            AttackDamage = attackDamage;
            AttackRange = attackRange;
            AttackIntervalSeconds = attackIntervalSeconds;
            KillScore = killScore;
            KillGold = killGold;
            Mechanic = mechanic;
            PreferredRange = preferredRange;
            ProjectileSpeed = projectileSpeed;
            ProjectileLifetime = projectileLifetime;
            TearSecondsPerPlank = tearSecondsPerPlank < 0f ? 0f : tearSecondsPerPlank;
        }
    }
}
