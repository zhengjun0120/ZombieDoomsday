// @trace DR-143 DR-144 DR-146 FR-10-01 FR-10-02 SYS-10 SYS-07
namespace ZombieDoomsday.Gameplay.Drinks
{
    using UnityEngine;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>
    /// One purchasable normal drink (config read-only at runtime). Its configId is the drink id
    /// used in source ids ("drink:&lt;id&gt;") and machine bindings. Revive is not a purchasable
    /// drink and lives in ReviveConfigAsset instead.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Drink Config", fileName = "DrinkHealthConfig")]
    public sealed class DrinkConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private string displayName = "生命饮料";
        [SerializeField] private DrinkKind kind = DrinkKind.MaxHealth;
        [SerializeField] private int price = 300;
        [Tooltip("Maximum times this drink can be bought at its machine per run; each purchase stacks the effect.")]
        [SerializeField] private int maxPurchases = 3;
        [SerializeField] private StatId stat = StatId.PlayerMaxHealth;
        [SerializeField] private ModifierOp op = ModifierOp.Multiply;
        [SerializeField] private float value = 1.25f;

        public int MaxPurchases => maxPurchases < 1 ? 1 : maxPurchases;

        public DrinkDefinition ToDefinition()
        {
            return new DrinkDefinition(ConfigId, displayName, kind, price, new StatModifier(stat, op, value), maxPurchases);
        }
    }
}
