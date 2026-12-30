// @trace DR-53 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>
    /// Base zombie config asset: identity plus the numbers shared by every zombie kind
    /// (health, move speed, plank tearing time, kill reward score + gold). Concrete kinds
    /// derive from this class and add only the numeric fields their mechanic needs (e.g.
    /// melee range/cooldown vs ranged range/projectile values); the mechanic behaviour
    /// itself lives in ZombieMechanics. Kill bonuses are added to the regular hit reward.
    /// </summary>
    public abstract class ZombieConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private string displayName = "僵尸";
        [SerializeField] private float maxHealth = 50f;
        [SerializeField] private float moveSpeed = 1.8f;
        [Tooltip("Seconds this zombie kind needs to tear off one plank while tearing a spawn hatch.")]
        [SerializeField] private float tearSecondsPerPlank = 2.5f;
        [SerializeField] private int killScore = 50;
        [SerializeField] private int killGold = 50;

        public abstract ZombieMechanicKind MechanicKind { get; }
        public string DisplayName => displayName ?? string.Empty;
        public float MaxHealthValue => maxHealth;
        public float MoveSpeedValue => moveSpeed;
        public float TearSecondsPerPlankValue => tearSecondsPerPlank;

        public abstract ZombieDefinition ToDefinition();

        protected ZombieDefinition BuildDefinition(
            ZombieMechanicKind mechanic,
            float attackDamage,
            float attackRange,
            float attackIntervalSeconds,
            float preferredRange,
            float projectileSpeed,
            float projectileLifetime,
            float bodyScale = 1f,
            float explosionRadius = 0f,
            float explosionDamage = 0f,
            BossSkillDefinition boss = default)
        {
            return new ZombieDefinition(
                ConfigId,
                displayName,
                maxHealth,
                moveSpeed,
                attackDamage,
                attackRange,
                attackIntervalSeconds,
                killScore,
                killGold,
                mechanic,
                preferredRange,
                projectileSpeed,
                projectileLifetime,
                tearSecondsPerPlank,
                bodyScale,
                explosionRadius,
                explosionDamage,
                boss);
        }
    }
}
