// @trace DR-169 DR-170 DR-171 FR-12-01 FR-12-02 SYS-12
namespace ZombieDoomsday.Gameplay.Drops
{
    using ZombieDoomsday.Gameplay.Common;

    /// <summary>
    /// Kill-drop roll (pure C#): first a chance check, then a weighted pick across the three
    /// drop kinds. The random source is injected so tests can pin exact outcomes.
    /// </summary>
    public sealed class DropService
    {
        private readonly DropDefinition definition;
        private readonly IRandomSource random;

        public DropService(DropDefinition definition, IRandomSource random)
        {
            this.definition = definition;
            this.random = random;
        }

        public DropKind Roll()
        {
            if (random == null || definition.TotalWeight <= 0f || definition.DropChancePercent <= 0f)
            {
                return DropKind.None;
            }

            if (random.Next01() * 100f >= definition.DropChancePercent)
            {
                return DropKind.None;
            }

            float pick = random.Next01() * definition.TotalWeight;
            float damageWeight = definition.DoubleDamageWeight;
            if (pick < damageWeight && damageWeight > 0f)
            {
                return DropKind.DoubleDamage;
            }

            pick -= damageWeight;
            float ammoWeight = definition.InfiniteAmmoWeight;
            if (pick < ammoWeight && ammoWeight > 0f)
            {
                return DropKind.InfiniteAmmo;
            }

            pick -= ammoWeight;
            return definition.AmmoRefillWeight > 0f ? DropKind.AmmoRefill : DropKind.None;
        }
    }
}
