// @trace DR-170 DR-171 DR-173 DR-174 FR-12-01 FR-12-03 FR-12-04 SYS-12
namespace ZombieDoomsday.Gameplay.Drops
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>Zombie drop table tuning. Placeholder values (4% chance from the art spec note).</summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Drop Config", fileName = "DropConfig")]
    public sealed class DropConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private float dropChancePercent = 4f;
        [SerializeField] private float doubleDamageWeight = 1f;
        [SerializeField] private float infiniteAmmoWeight = 1f;
        [SerializeField] private float ammoRefillWeight = 1f;
        [SerializeField] private float doubleDamageSeconds = 15f;
        [SerializeField] private float doubleDamageMultiplier = 2f;
        [SerializeField] private float infiniteAmmoSeconds = 15f;
        [SerializeField] private float dropLifetimeSeconds = 25f;
        [SerializeField] private float pickupRadius = 0.9f;

        public DropDefinition ToDefinition()
        {
            return new DropDefinition(
                dropChancePercent,
                doubleDamageWeight,
                infiniteAmmoWeight,
                ammoRefillWeight,
                doubleDamageSeconds,
                doubleDamageMultiplier,
                infiniteAmmoSeconds,
                dropLifetimeSeconds,
                pickupRadius);
        }
    }
}
