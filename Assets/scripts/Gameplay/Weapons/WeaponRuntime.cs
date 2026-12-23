// @trace DR-45 DR-46 DR-47 DR-48 DR-51 FR-03-02 FR-03-03 FR-03-04 FR-03-08 SYS-03
namespace ZombieDoomsday.Gameplay.Weapons
{
    using ZombieDoomsday.Gameplay.Stats;

    public enum FireOutcome
    {
        Fired,
        Empty,
        Reloading,
        Cooling
    }

    public enum ReloadOutcome
    {
        Started,
        Rejected
    }

    /// <summary>
    /// Runtime state of one weapon: magazine, reserve, cooldown, reload. Every weapon owns
    /// its own StatBlock so modifiers (drinks/upgrades) stay per-weapon. Pure C#.
    /// </summary>
    public sealed class WeaponRuntime
    {
        private readonly WeaponDefinition definition;
        private readonly StatBlock stats = new StatBlock();
        private int ammoInMagazine;
        private int reserveAmmo;
        private bool isReloading;
        private float reloadRemaining;
        private float cooldownRemaining;

        public WeaponRuntime(WeaponDefinition definition)
        {
            this.definition = definition;
            ammoInMagazine = definition.MagazineSize;
            reserveAmmo = definition.ReserveAmmo;
        }

        public WeaponDefinition Definition => definition;
        public StatBlock Stats => stats;

        public float Damage => stats.Evaluate(StatId.WeaponDamage, definition.Damage);
        public float FireInterval => stats.Evaluate(StatId.WeaponFireInterval, definition.FireInterval);
        public float ReloadSeconds => stats.Evaluate(StatId.WeaponReloadTime, definition.ReloadSeconds);

        public int MagazineSize => definition.MagazineSize;
        public int AmmoInMagazine => ammoInMagazine;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReserveFull => reserveAmmo >= definition.ReserveAmmo;
        public bool IsReloading => isReloading;
        public float ReloadRemaining => reloadRemaining;
        public float CooldownRemaining => cooldownRemaining;

        /// <summary>Refills reserve ammo to the configured maximum. Returns false when already full.</summary>
        public bool RefillReserve()
        {
            if (reserveAmmo >= definition.ReserveAmmo)
            {
                return false;
            }

            reserveAmmo = definition.ReserveAmmo;
            return true;
        }

        public FireOutcome TryFire()
        {
            if (isReloading)
            {
                return FireOutcome.Reloading;
            }

            if (cooldownRemaining > 0f)
            {
                return FireOutcome.Cooling;
            }

            if (ammoInMagazine <= 0)
            {
                return FireOutcome.Empty;
            }

            ammoInMagazine--;
            cooldownRemaining = FireInterval;
            return FireOutcome.Fired;
        }

        public ReloadOutcome TryReload()
        {
            if (isReloading || ammoInMagazine >= MagazineSize || reserveAmmo <= 0)
            {
                return ReloadOutcome.Rejected;
            }

            isReloading = true;
            reloadRemaining = ReloadSeconds;
            return ReloadOutcome.Started;
        }

        public void CancelReload()
        {
            isReloading = false;
            reloadRemaining = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (cooldownRemaining > 0f)
            {
                cooldownRemaining -= deltaTime;
                if (cooldownRemaining < 0f)
                {
                    cooldownRemaining = 0f;
                }
            }

            if (!isReloading)
            {
                return;
            }

            reloadRemaining -= deltaTime;
            if (reloadRemaining > 0f)
            {
                return;
            }

            int need = MagazineSize - ammoInMagazine;
            int moved = need < reserveAmmo ? need : reserveAmmo;
            ammoInMagazine += moved;
            reserveAmmo -= moved;
            isReloading = false;
            reloadRemaining = 0f;
        }
    }
}
