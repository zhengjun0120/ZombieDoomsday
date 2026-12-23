// @trace DR-138 DR-139 FR-09-01 FR-09-02 SYS-09
namespace ZombieDoomsday.Gameplay.Upgrades
{
    using ZombieDoomsday.Gameplay.Stats;

    public readonly struct UpgradeDefinition
    {
        public readonly string Label;
        public readonly int Price;
        public readonly StatId Stat;
        public readonly ModifierOp Op;
        public readonly float Value;

        public UpgradeDefinition(string label, int price, StatId stat, ModifierOp op, float value)
        {
            Label = label ?? string.Empty;
            Price = price < 0 ? 0 : price;
            Stat = stat;
            Op = op;
            Value = value;
        }

        public StatModifier[] ToModifiers()
        {
            return new[] { new StatModifier(Stat, Op, Value) };
        }
    }
}
