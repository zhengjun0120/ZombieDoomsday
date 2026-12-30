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
        [Header("Shot spread (half-angle in degrees)")]
        [SerializeField, Range(0f, 45f)] private float standingSpread = 2f;
        [SerializeField, Range(0f, 45f)] private float movingSpread = 8f;

        [Header("Pellets and reload")]
        [Tooltip("Bullets fired per shot. The shotgun fires 8 pellets; other weapons fire 1.")]
        [SerializeField, Min(1)] private int pelletCount = 1;
        [Tooltip("When enabled, reload inserts one shell per (ReloadSeconds / MagazineSize) and firing interrupts the reload.")]
        [SerializeField] private bool shellByShellReload = false;

        [Header("Shop")]
        [SerializeField] private int purchasePrice = 500;
        [SerializeField] private int refillPrice = 50;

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
                ConfigId,
                standingSpread,
                movingSpread,
                pelletCount,
                shellByShellReload);
        }
    }
}
