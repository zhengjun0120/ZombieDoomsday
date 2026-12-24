// @trace DR-53 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Ranged zombie kind (mutant): keeps a preferred distance, shoots projectiles at the
    /// player inside the shoot range when line of sight is clear. All fields are numbers
    /// only; the behaviour itself is <see cref="RangedZombieMechanic"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Zombie Config/Ranged Zombie", fileName = "ZombieRangedConfig")]
    public sealed class RangedZombieConfigAsset : ZombieConfigAsset
    {
        [Tooltip("Damage dealt by one projectile hit.")]
        [SerializeField] private float attackDamage = 12f;
        [Tooltip("Maximum shooting distance.")]
        [SerializeField] private float attackRange = 7f;
        [Tooltip("Seconds between shots.")]
        [SerializeField] private float attackIntervalSeconds = 2f;
        [Tooltip("Stops approaching when the player is within this distance.")]
        [SerializeField] private float preferredRange = 4f;
        [SerializeField] private float projectileSpeed = 8f;
        [Tooltip("Projectile despawns after this many seconds.")]
        [SerializeField] private float projectileLifetime = 3f;

        public override ZombieMechanicKind MechanicKind => ZombieMechanicKind.Ranged;

        public override ZombieDefinition ToDefinition()
        {
            return BuildDefinition(
                ZombieMechanicKind.Ranged,
                attackDamage,
                attackRange,
                attackIntervalSeconds,
                preferredRange,
                projectileSpeed,
                projectileLifetime);
        }
    }
}
