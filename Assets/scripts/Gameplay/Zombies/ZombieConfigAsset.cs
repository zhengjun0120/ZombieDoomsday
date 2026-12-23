// @trace DR-53 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>Placeholder tuning values; final numbers belong to the numeric design pass.</summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Zombie Config", fileName = "ZombieNormalConfig")]
    public sealed class ZombieConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private string displayName = "普通僵尸";
        [SerializeField] private float maxHealth = 50f;
        [SerializeField] private float moveSpeed = 1.8f;
        [SerializeField] private float attackDamage = 10f;
        [SerializeField] private float attackRange = 0.85f;
        [SerializeField] private float attackIntervalSeconds = 1f;
        [SerializeField] private int hitScore = 5;
        [SerializeField] private int killScore = 50;

        public ZombieDefinition ToDefinition()
        {
            return new ZombieDefinition(displayName, maxHealth, moveSpeed, attackDamage, attackRange, attackIntervalSeconds, hitScore, killScore);
        }
    }
}
