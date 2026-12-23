// @trace DR-53 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    public readonly struct ZombieDefinition
    {
        public readonly string DisplayName;
        public readonly float MaxHealth;
        public readonly float MoveSpeed;
        public readonly float AttackDamage;
        public readonly float AttackRange;
        public readonly float AttackIntervalSeconds;
        public readonly int HitScore;
        public readonly int KillScore;

        public ZombieDefinition(string displayName, float maxHealth, float moveSpeed, float attackDamage, float attackRange, float attackIntervalSeconds, int hitScore, int killScore)
        {
            DisplayName = displayName;
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            AttackDamage = attackDamage;
            AttackRange = attackRange;
            AttackIntervalSeconds = attackIntervalSeconds;
            HitScore = hitScore;
            KillScore = killScore;
        }
    }
}
