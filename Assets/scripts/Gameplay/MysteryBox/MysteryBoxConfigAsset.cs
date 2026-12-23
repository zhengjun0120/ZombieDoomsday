// @trace DR-159 DR-160 DR-163 FR-11-01 FR-11-02 FR-11-05 SYS-11
namespace ZombieDoomsday.Gameplay.MysteryBox
{
    using UnityEngine;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    /// <summary>
    /// Mystery box tuning (price, spin time, owned-weapon weight factor, duplicate upgrade
    /// modifier and weapon pool). Placeholder values, replaced by numeric design.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Mystery Box Config", fileName = "MysteryBoxConfig")]
    public sealed class MysteryBoxConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private string label = "Mystery Box";
        [SerializeField] private int price = 600;
        [SerializeField] private float spinSeconds = 2.5f;
        [SerializeField] private float ownedWeightFactor = 0.35f;
        [SerializeField] private StatId repeatStat = StatId.WeaponDamage;
        [SerializeField] private ModifierOp repeatOp = ModifierOp.Multiply;
        [SerializeField] private float repeatValue = 1.15f;
        [SerializeField] private WeaponConfigAsset[] weaponPool = new WeaponConfigAsset[0];

        public MysteryBoxDefinition ToDefinition()
        {
            var pool = new System.Collections.Generic.List<WeaponDefinition>();
            if (weaponPool != null)
            {
                for (int i = 0; i < weaponPool.Length; i++)
                {
                    if (weaponPool[i] != null)
                    {
                        pool.Add(weaponPool[i].ToDefinition());
                    }
                }
            }

            return new MysteryBoxDefinition(
                label,
                price,
                spinSeconds,
                ownedWeightFactor,
                pool.ToArray(),
                new StatModifier(repeatStat, repeatOp, repeatValue));
        }
    }
}
