// @trace DR-44 DR-45 DR-50 SYS-03
namespace ZombieDoomsday.Gameplay.Weapons
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>Placeholder tuning values; final numbers belong to the numeric design pass.</summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Weapon Config", fileName = "WeaponPistolConfig")]
    public sealed class WeaponConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private string displayName = "手枪";
        [SerializeField] private float damage = 20f;
        [SerializeField] private float fireInterval = 0.2f;
        [SerializeField] private float reloadSeconds = 1.2f;
        [SerializeField] private int magazineSize = 12;
        [SerializeField] private int reserveAmmo = 60;
        [SerializeField] private float bulletSpeed = 30f;
        [SerializeField] private float bulletLifetimeSeconds = 2f / 3f;
        [SerializeField] private float muzzleOffset = 0.55f;
        [SerializeField] private int purchasePrice = 500;
        [SerializeField] private int refillPrice = 100;

        public int PurchasePrice => purchasePrice;
        public int RefillPrice => refillPrice;

        public WeaponDefinition ToDefinition()
        {
            return new WeaponDefinition(
                displayName,
                damage,
                fireInterval,
                reloadSeconds,
                magazineSize,
                reserveAmmo,
                bulletSpeed,
                bulletLifetimeSeconds,
                muzzleOffset,
                ConfigId);
        }
    }
}
