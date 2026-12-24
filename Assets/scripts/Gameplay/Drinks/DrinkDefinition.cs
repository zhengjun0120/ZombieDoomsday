// @trace DR-143 DR-146 FR-10-02 SYS-10
namespace ZombieDoomsday.Gameplay.Drinks
{
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>The six drink effect categories from FR-10-02 (Revive is granted, never purchased).</summary>
    public enum DrinkKind
    {
        MaxHealth,
        FireInterval,
        ReloadTime,
        MoveSpeed,
        Revive,
        Damage
    }

    public readonly struct DrinkDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly DrinkKind Kind;
        public readonly int Price;

        /// <summary>Maximum purchases per run at the drink machine (at least 1); each purchase stacks the effect.</summary>
        public readonly int MaxPurchases;
        public readonly StatModifier Modifier;

        public DrinkDefinition(string id, string displayName, DrinkKind kind, int price, StatModifier modifier, int maxPurchases = 3)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Kind = kind;
            Price = price < 0 ? 0 : price;
            MaxPurchases = maxPurchases < 1 ? 1 : maxPurchases;
            Modifier = modifier;
        }

        public StatModifier[] ToModifiers()
        {
            return new[] { Modifier };
        }
    }
}
