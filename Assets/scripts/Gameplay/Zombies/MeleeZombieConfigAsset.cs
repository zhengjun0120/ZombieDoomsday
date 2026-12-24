// @trace DR-53 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Melee zombie kind: only close-combat numbers (damage, reach, swing interval). The
    /// melee behaviour itself is <see cref="MeleeZombieMechanic"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Zombie Config/Melee Zombie", fileName = "ZombieMeleeConfig")]
    public sealed class MeleeZombieConfigAsset : ZombieConfigAsset
    {
        [SerializeField] private float attackDamage = 10f;
        [SerializeField] private float attackRange = 0.85f;
        [SerializeField] private float attackIntervalSeconds = 1f;

        public override ZombieMechanicKind MechanicKind => ZombieMechanicKind.Melee;

        public override ZombieDefinition ToDefinition()
        {
            return BuildDefinition(
                ZombieMechanicKind.Melee,
                attackDamage,
                attackRange,
                attackIntervalSeconds,
                0f,
                0f,
                0f);
        }
    }
}
