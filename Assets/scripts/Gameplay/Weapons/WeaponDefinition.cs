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
        public readonly float StandingSpread;
        public readonly float MovingSpread;
        /// <summary>Bullets spawned per shot; 1 for single-projectile weapons, 8 for the shotgun.</summary>
        public readonly int PelletCount;
        /// <summary>When true, reload inserts one shell per interval and firing can interrupt it.</summary>
        public readonly bool ShellByShellReload;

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
            string weaponId = null,
            float standingSpread = 0f,
            float movingSpread = 0f,
            int pelletCount = 1,
            bool shellByShellReload = false)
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
            StandingSpread = System.Math.Max(0f, standingSpread);
            MovingSpread = System.Math.Max(StandingSpread, movingSpread);
            PelletCount = pelletCount < 1 ? 1 : pelletCount;
            ShellByShellReload = shellByShellReload;
        }
    }
}
