// @trace DR-170 DR-172 DR-173 DR-174 FR-12-01 FR-12-03 FR-12-04 SYS-12
namespace ZombieDoomsday.Gameplay.Drops
{
    public enum DropKind
    {
        None = 0,
        DoubleDamage,
        InfiniteAmmo,
        AmmoRefill
    }

    public readonly struct DropDefinition
    {
        public readonly float DropChancePercent;
        public readonly float DoubleDamageWeight;
        public readonly float InfiniteAmmoWeight;
        public readonly float AmmoRefillWeight;
        public readonly float DoubleDamageSeconds;
        public readonly float DoubleDamageMultiplier;
        public readonly float InfiniteAmmoSeconds;
        public readonly float DropLifetimeSeconds;
        public readonly float PickupRadius;

        public DropDefinition(
            float dropChancePercent,
            float doubleDamageWeight,
            float infiniteAmmoWeight,
            float ammoRefillWeight,
            float doubleDamageSeconds,
            float doubleDamageMultiplier,
            float infiniteAmmoSeconds,
            float dropLifetimeSeconds,
            float pickupRadius)
        {
            DropChancePercent = dropChancePercent < 0f ? 0f : dropChancePercent;
            DoubleDamageWeight = doubleDamageWeight < 0f ? 0f : doubleDamageWeight;
            InfiniteAmmoWeight = infiniteAmmoWeight < 0f ? 0f : infiniteAmmoWeight;
            AmmoRefillWeight = ammoRefillWeight < 0f ? 0f : ammoRefillWeight;
            DoubleDamageSeconds = doubleDamageSeconds < 0f ? 0f : doubleDamageSeconds;
            DoubleDamageMultiplier = doubleDamageMultiplier < 0f ? 0f : doubleDamageMultiplier;
            InfiniteAmmoSeconds = infiniteAmmoSeconds < 0f ? 0f : infiniteAmmoSeconds;
            DropLifetimeSeconds = dropLifetimeSeconds < 0f ? 0f : dropLifetimeSeconds;
            PickupRadius = pickupRadius < 0f ? 0f : pickupRadius;
        }

        public float TotalWeight => DoubleDamageWeight + InfiniteAmmoWeight + AmmoRefillWeight;
    }
}
