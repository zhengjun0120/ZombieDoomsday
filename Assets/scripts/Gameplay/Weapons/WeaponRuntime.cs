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
    /// Reloading is automatic: firing the last round in the magazine starts a reload at
    /// once when reserve ammo exists, and an empty magazine also starts reloading on the
    /// next fire attempt (e.g. after a weapon swap cancelled the reload). There is no
    /// manual reload input.
    /// Shell-by-shell weapons (shotgun) insert one shell per ReloadSeconds / MagazineSize
    /// interval; firing interrupts the reload and keeps the shells already inserted.
    /// </summary>
    public sealed class WeaponRuntime
    {
        private readonly WeaponDefinition definition;
        private readonly StatBlock stats = new StatBlock();
        private int ammoInMagazine;
        private int reserveAmmo;
        private bool isReloading;
        private float reloadRemaining;
        private float reloadDuration;
        private float reloadShellSeconds;
        private float shellRemaining;
        private float cooldownRemaining;
        private bool autoReloadPending;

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
        public bool IsAmmoFull => IsReserveFull && ammoInMagazine >= MagazineSize;
        public bool IsReloading => isReloading;
        public float ReloadRemaining => reloadRemaining;
        public float ReloadProgress01 => isReloading && reloadDuration > 0f ? 1f - reloadRemaining / reloadDuration : 0f;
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

        /// <summary>Refills magazine and reserve to full and cancels any reload. Returns true when something changed.</summary>
        public bool RefillAllAmmo()
        {
            bool changed = false;
            if (ammoInMagazine < definition.MagazineSize)
            {
                ammoInMagazine = definition.MagazineSize;
                changed = true;
            }

            if (reserveAmmo < definition.ReserveAmmo)
            {
                reserveAmmo = definition.ReserveAmmo;
                changed = true;
            }

            autoReloadPending = false;
            if (isReloading)
            {
                isReloading = false;
                reloadRemaining = 0f;
                shellRemaining = 0f;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Fires when cooldown is ready. consumeAmmo=false (infinite ammo drop) skips the
        /// magazine check and consumption while still honouring cooldown and reload state.
        /// Firing the last round in the magazine automatically starts a reload when reserve
        /// ammo remains; an already empty magazine with reserve also auto-reloads on this call.
        /// A shell-by-shell reload is interrupted by firing when at least one shell is loaded.
        /// For shell-by-shell weapons the automatic reload waits for the fire cycle (shot +
        /// pump) to end, so the shell-insert audio never overlaps the shot or pump audio.
        /// </summary>
        public FireOutcome TryFire(bool consumeAmmo = true)
        {
            if (isReloading)
            {
                if (!definition.ShellByShellReload || ammoInMagazine <= 0)
                {
                    return FireOutcome.Reloading;
                }

                if (cooldownRemaining > 0f)
                {
                    return FireOutcome.Cooling;
                }

                // Classic pump shotgun: firing interrupts the shell reload; shells already
                // inserted stay in the magazine and loading does not resume on its own.
                CancelReload();
            }

            if (cooldownRemaining > 0f)
            {
                return FireOutcome.Cooling;
            }

            if (consumeAmmo && ammoInMagazine <= 0)
            {
                // Empty magazine with reserve left (e.g. reload cancelled by a swap):
                // start the automatic reload instead of refusing silently.
                return TryReload() == ReloadOutcome.Started ? FireOutcome.Reloading : FireOutcome.Empty;
            }

            autoReloadPending = false;
            if (consumeAmmo)
            {
                ammoInMagazine--;
                if (ammoInMagazine <= 0 && reserveAmmo > 0)
                {
                    if (definition.ShellByShellReload)
                    {
                        // Defer until the shot + pump cycle finishes; Tick starts the reload
                        // as soon as the cooldown reaches zero.
                        autoReloadPending = true;
                    }
                    else
                    {
                        TryReload();
                    }
                }
            }

            cooldownRemaining = FireInterval;
            return FireOutcome.Fired;
        }

        public ReloadOutcome TryReload()
        {
            if (isReloading || ammoInMagazine >= MagazineSize || reserveAmmo <= 0)
            {
                return ReloadOutcome.Rejected;
            }

            if (definition.ShellByShellReload && cooldownRemaining > 0f)
            {
                // Queue the reload request until the shot + pump cycle has played out.
                autoReloadPending = true;
                return ReloadOutcome.Rejected;
            }

            autoReloadPending = false;
            isReloading = true;
            if (definition.ShellByShellReload)
            {
                // The configured reload time is the full empty-to-full duration, so each
                // shell takes an equal share of it (e.g. 2.4s / 6 = 0.4s per shell).
                float shellSeconds = MagazineSize > 0 ? ReloadSeconds / MagazineSize : 0f;
                if (shellSeconds < 0.0001f)
                {
                    shellSeconds = 0.0001f;
                }

                int toLoad = MagazineSize - ammoInMagazine;
                if (toLoad > reserveAmmo)
                {
                    toLoad = reserveAmmo;
                }

                reloadShellSeconds = shellSeconds;
                reloadDuration = shellSeconds * toLoad;
                reloadRemaining = reloadDuration;
                shellRemaining = shellSeconds;
            }
            else
            {
                reloadDuration = ReloadSeconds;
                reloadRemaining = reloadDuration;
            }

            return ReloadOutcome.Started;
        }

        public void CancelReload()
        {
            isReloading = false;
            reloadRemaining = 0f;
            shellRemaining = 0f;
            autoReloadPending = false;
        }

        /// <summary>
        /// Advances cooldown and reload. Returns how many shells were inserted this tick
        /// (always 0 for magazine-reload weapons), so the presentation layer can play one
        /// shell-insert sound per shell.
        /// </summary>
        public int Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return 0;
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
                if (autoReloadPending)
                {
                    if (cooldownRemaining > 0f)
                    {
                        return 0;
                    }

                    autoReloadPending = false;
                    if (ammoInMagazine < MagazineSize && reserveAmmo > 0
                        && TryReload() == ReloadOutcome.Started)
                    {
                        // A deferred shell reload starts the moment the fire cycle ends;
                        // do not advance its first shell timer on the same tick.
                        return 0;
                    }
                }

                return 0;
            }

            if (!definition.ShellByShellReload)
            {
                reloadRemaining -= deltaTime;
                if (reloadRemaining > 0f)
                {
                    return 0;
                }

                int need = MagazineSize - ammoInMagazine;
                int moved = need < reserveAmmo ? need : reserveAmmo;
                ammoInMagazine += moved;
                reserveAmmo -= moved;
                isReloading = false;
                reloadRemaining = 0f;
                return 0;
            }

            reloadRemaining -= deltaTime;
            if (reloadRemaining < 0f)
            {
                reloadRemaining = 0f;
            }

            shellRemaining -= deltaTime;
            int inserted = 0;
            while (shellRemaining <= 0f && ammoInMagazine < MagazineSize && reserveAmmo > 0)
            {
                ammoInMagazine++;
                reserveAmmo--;
                inserted++;
                if (ammoInMagazine >= MagazineSize || reserveAmmo <= 0)
                {
                    isReloading = false;
                    reloadRemaining = 0f;
                    shellRemaining = 0f;
                    break;
                }

                shellRemaining += reloadShellSeconds;
            }

            return inserted;
        }
    }
}
