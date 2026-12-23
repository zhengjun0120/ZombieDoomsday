// @trace DR-44 DR-45 DR-50 SYS-03
namespace ZombieDoomsday.Gameplay.Weapons
{
    public readonly struct WeaponDefinition
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        public readonly float Damage;
        public readonly float FireInterval;
        public readonly float ReloadSeconds;
        public readonly int MagazineSize;
        public readonly int ReserveAmmo;
        public readonly float BulletSpeed;
        public readonly float BulletLifetimeSeconds;
        public readonly float MuzzleOffset;

        public WeaponDefinition(
            string displayName,
            float damage,
            float fireInterval,
            float reloadSeconds,
            int magazineSize,
            int reserveAmmo,
            float bulletSpeed,
            float bulletLifetimeSeconds,
            float muzzleOffset,
            string weaponId = null)
        {
            WeaponId = string.IsNullOrEmpty(weaponId) ? (displayName ?? string.Empty) : weaponId;
            DisplayName = displayName;
            Damage = damage;
            FireInterval = fireInterval;
            ReloadSeconds = reloadSeconds;
            MagazineSize = magazineSize;
            ReserveAmmo = reserveAmmo;
            BulletSpeed = bulletSpeed;
            BulletLifetimeSeconds = bulletLifetimeSeconds;
            MuzzleOffset = muzzleOffset;
        }
    }
}
