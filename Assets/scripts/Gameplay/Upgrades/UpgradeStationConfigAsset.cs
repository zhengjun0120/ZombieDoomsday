// @trace DR-138 DR-139 FR-09-01 FR-09-02 SYS-09
namespace ZombieDoomsday.Gameplay.Upgrades
{
    using UnityEngine;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>Device upgrade tuning (price and modifier). Placeholder values, replaced by numeric design.</summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Upgrade Station Config", fileName = "UpgradeStationConfig")]
    public sealed class UpgradeStationConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private string label = "Upgrade Station";
        [SerializeField] private int price = 400;
        [SerializeField] private StatId stat = StatId.WeaponDamage;
        [SerializeField] private ModifierOp op = ModifierOp.Multiply;
        [SerializeField] private float value = 1.35f;

        public UpgradeDefinition ToDefinition()
        {
            return new UpgradeDefinition(label, price, stat, op, value);
        }
    }
}
