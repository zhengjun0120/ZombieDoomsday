// @trace DR-43 DR-51 SYS-03
namespace ZombieDoomsday.Gameplay.Stats
{
    /// <summary>One modification contributed by a named source (drink, upgrade, drop ...).</summary>
    public readonly struct StatModifier
    {
        public readonly StatId Stat;
        public readonly ModifierOp Op;
        public readonly float Value;

        public StatModifier(StatId stat, ModifierOp op, float value)
        {
            Stat = stat;
            Op = op;
            Value = value;
        }
    }
}
