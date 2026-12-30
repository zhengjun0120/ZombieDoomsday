// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Exploder zombie kind: melee numbers while alive plus the death explosion numbers.
    /// When the killing hit lands the director plays a particle burst and damages the player
    /// if inside ExplosionRadius. BodyScale defaults to 1.5 (150% of a normal zombie).
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Zombie Config/Exploder Zombie", fileName = "ZombieExploderConfig")]
    public sealed class ExploderZombieConfigAsset : ZombieConfigAsset
    {
        [Tooltip("Damage dealt by the close-range hit while the exploder is alive.")]
        [SerializeField] private float attackDamage = 12f;
        [SerializeField] private float attackRange = 0.85f;
        [SerializeField] private float attackIntervalSeconds = 1.1f;

        [Tooltip("Body size multiplier relative to a normal zombie (1.5 = 150%). Applies to the visual and collider radius.")]
        [SerializeField] private float bodyScale = 1.5f;

        [Tooltip("Explosion radius in world units when this zombie is killed.")]
        [SerializeField] private float explosionRadius = 2.5f;

        [Tooltip("Area damage dealt to the player inside the explosion radius.")]
        [SerializeField] private float explosionDamage = 40f;

        public override ZombieMechanicKind MechanicKind => ZombieMechanicKind.Exploder;

        public override ZombieDefinition ToDefinition()
        {
            return BuildDefinition(
                ZombieMechanicKind.Exploder,
                attackDamage,
                attackRange,
                attackIntervalSeconds,
                0f,
                0f,
                0f,
                bodyScale,
                explosionRadius,
                explosionDamage);
        }
    }
}
