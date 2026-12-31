// @trace DR-55 DR-67 SYS-01 SYS-02 SYS-04 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Drops;

    /// <summary>Readonly combat event payloads published on the session event bus, once per fact.</summary>
    public readonly struct RoundStarted
    {
        public readonly int Round;
        public RoundStarted(int round) => Round = round;
    }

    public readonly struct RoundCleared
    {
        public readonly int Round;
        public RoundCleared(int round) => Round = round;
    }

    public readonly struct IntermissionStarted
    {
        public readonly int NextRound;
        public readonly float Seconds;
        public IntermissionStarted(int nextRound, float seconds)
        {
            NextRound = nextRound;
            Seconds = seconds;
        }
    }

    public readonly struct PlayerDamaged
    {
        public readonly float Health;
        public readonly float MaxHealth;
        public PlayerDamaged(float health, float maxHealth)
        {
            Health = health;
            MaxHealth = maxHealth;
        }
    }

    public readonly struct PlayerDied
    {
        public readonly int Round;
        public PlayerDied(int round) => Round = round;
    }

    public readonly struct ZombieKilled
    {
        public readonly Vector2 Position;
        public readonly int Round;
        public ZombieKilled(Vector2 position, int round)
        {
            Position = position;
            Round = round;
        }
    }

    /// <summary>Published once whenever a weapon actually fired a shot.</summary>
    public readonly struct WeaponFired
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        /// <summary>Fire interval after stat modifiers, used to line up the pump action with the cooldown.</summary>
        public readonly float FireInterval;
        public WeaponFired(string weaponId, string displayName, float fireInterval = 0f)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            FireInterval = fireInterval;
        }
    }

    /// <summary>Published once when the player successfully switched to the other owned weapon.</summary>
    public readonly struct WeaponSwitched
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        public WeaponSwitched(string weaponId, string displayName)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
        }
    }

    /// <summary>Published once for every damaging hit on a zombie, including the lethal hit.</summary>
    public readonly struct ZombieHit
    {
        public readonly Vector2 Position;
        public readonly bool Mutant;
        public readonly bool Killed;
        public ZombieHit(Vector2 position, bool mutant, bool killed)
        {
            Position = position;
            Mutant = mutant;
            Killed = killed;
        }
    }

    /// <summary>Published once whenever ammo is refilled by a purchase point or an ammo pickup.</summary>
    public readonly struct AmmoRefilled
    {
        public readonly string WeaponName;
        public AmmoRefilled(string weaponName = null)
        {
            WeaponName = weaponName ?? string.Empty;
        }
    }

    /// <summary>Published once for every shell inserted into the magazine during a shell-by-shell reload.</summary>
    public readonly struct WeaponShellLoaded
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        public readonly int AmmoInMagazine;
        public readonly bool ReloadContinues;
        /// <summary>Time one shell takes to load after reload-speed modifiers (0 for magazine reloads).</summary>
        public readonly float ShellSeconds;
        public WeaponShellLoaded(string weaponId, string displayName, int ammoInMagazine, bool reloadContinues, float shellSeconds = 0f)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            AmmoInMagazine = ammoInMagazine;
            ReloadContinues = reloadContinues;
            ShellSeconds = shellSeconds;
        }
    }

    /// <summary>Published once when a reload starts (not when it completes or is cancelled).</summary>
    public readonly struct WeaponReloadStarted
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        /// <summary>Time one shell takes to load after reload-speed modifiers (0 for magazine reloads).</summary>
        public readonly float ShellSeconds;
        public WeaponReloadStarted(string weaponId, string displayName, float shellSeconds = 0f)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            ShellSeconds = shellSeconds;
        }
    }

    /// <summary>Published once shortly before a reload finishes so the end cue can land on time.</summary>
    public readonly struct WeaponReloadEnding
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        public readonly float RemainingSeconds;
        public WeaponReloadEnding(string weaponId, string displayName, float remainingSeconds)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            RemainingSeconds = remainingSeconds;
        }
    }

    /// <summary>Published once when a started reload ends; Completed is true only for a normal finish.</summary>
    public readonly struct WeaponReloadEnded
    {
        public readonly string WeaponId;
        public readonly string DisplayName;
        public readonly bool Completed;
        public WeaponReloadEnded(string weaponId, string displayName, bool completed)
        {
            WeaponId = weaponId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Completed = completed;
        }
    }

    /// <summary>Published once whenever score/gold actually changed (reward or spend).</summary>
    public readonly struct WalletChanged
    {
        public readonly int Score;
        public readonly int Gold;
        public WalletChanged(int score, int gold)
        {
            Score = score;
            Gold = gold;
        }
    }

    /// <summary>Published once when a gold purchase was committed successfully.</summary>
    public readonly struct PurchaseCompleted
    {
        public readonly string OfferLabel;
        public readonly int Cost;
        public PurchaseCompleted(string offerLabel, int cost)
        {
            OfferLabel = offerLabel ?? string.Empty;
            Cost = cost;
        }
    }

    /// <summary>Published once when a door opens (before the HatchUnlocked events it triggers).</summary>
    public readonly struct DoorOpened
    {
        public readonly string DoorId;
        public DoorOpened(string doorId) => DoorId = doorId ?? string.Empty;
    }

    /// <summary>Published once per hatch whose UnlockedByDoorId matches the door that just opened.</summary>
    public readonly struct HatchUnlocked
    {
        public readonly string HatchId;
        public HatchUnlocked(string hatchId) => HatchId = hatchId ?? string.Empty;
    }

    /// <summary>Published once whenever a hatch's board count changed (tear, repair, reset).</summary>
    public readonly struct HatchBoardsChanged
    {
        public readonly string HatchId;
        public readonly int Boards;
        public readonly int MaxBoards;
        public HatchBoardsChanged(string hatchId, int boards, int maxBoards)
        {
            HatchId = hatchId ?? string.Empty;
            Boards = boards;
            MaxBoards = maxBoards;
        }
    }

    /// <summary>Published once when a normal drink purchase commits.</summary>
    public readonly struct DrinkPurchased
    {
        public readonly string DrinkId;
        public readonly string DisplayName;
        public readonly int Cost;
        public DrinkPurchased(string drinkId, string displayName, int cost)
        {
            DrinkId = drinkId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Cost = cost;
        }
    }

    /// <summary>Published once when a weapon was upgraded (device or mystery box).</summary>
    public readonly struct WeaponUpgraded
    {
        public readonly string WeaponName;
        public readonly bool FromMysteryBox;
        public readonly int MysteryStacks;
        public WeaponUpgraded(string weaponName, bool fromMysteryBox, int mysteryStacks)
        {
            WeaponName = weaponName ?? string.Empty;
            FromMysteryBox = fromMysteryBox;
            MysteryStacks = mysteryStacks;
        }
    }

    /// <summary>Published once when a mystery box spin finished and its fixed result was applied.</summary>
    public readonly struct MysteryBoxOpened
    {
        public readonly string WeaponName;
        public readonly bool IsNewWeapon;
        public readonly int MysteryStacks;
        public MysteryBoxOpened(string weaponName, bool isNewWeapon, int mysteryStacks)
        {
            WeaponName = weaponName ?? string.Empty;
            IsNewWeapon = isNewWeapon;
            MysteryStacks = mysteryStacks;
        }
    }

    /// <summary>Published once when a drop spawned at a valid kill position.</summary>
    public readonly struct DropSpawned
    {
        public readonly DropKind Kind;
        public readonly Vector2 Position;
        public DropSpawned(DropKind kind, Vector2 position)
        {
            Kind = kind;
            Position = position;
        }
    }

    /// <summary>Published once when the player picked up a drop.</summary>
    public readonly struct DropPickedUp
    {
        public readonly DropKind Kind;
        public readonly Vector2 Position;
        public DropPickedUp(DropKind kind, Vector2 position)
        {
            Kind = kind;
            Position = position;
        }
    }

    /// <summary>Published once when a timed drop buff starts or is refreshed.</summary>
    public readonly struct BuffApplied
    {
        public readonly DropKind Kind;
        public readonly float Seconds;
        public BuffApplied(DropKind kind, float seconds)
        {
            Kind = kind;
            Seconds = seconds;
        }
    }

    /// <summary>Published once when a timed drop buff expires.</summary>
    public readonly struct BuffExpired
    {
        public readonly DropKind Kind;
        public BuffExpired(DropKind kind)
        {
            Kind = kind;
        }
    }

    /// <summary>Published once when a configured round grants revive rations.</summary>
    public readonly struct ReviveGranted
    {
        public readonly int Round;
        public readonly int Available;
        public ReviveGranted(int round, int available)
        {
            Round = round;
            Available = available;
        }
    }

    /// <summary>Published once when a lethal hit consumed a revive and restored the player.</summary>
    public readonly struct PlayerRevived
    {
        public readonly float Health;
        public readonly int RevivesRemaining;
        public PlayerRevived(float health, int revivesRemaining)
        {
            Health = health;
            RevivesRemaining = revivesRemaining;
        }
    }

    /// <summary>Published once when a boss spawn zone triggered and its boss appeared.</summary>
    public readonly struct BossSpawned
    {
        public readonly string ZombieTypeId;
        public readonly Vector2 Position;
        public BossSpawned(string zombieTypeId, Vector2 position)
        {
            ZombieTypeId = zombieTypeId ?? string.Empty;
            Position = position;
        }
    }

    /// <summary>Published once when a boss spawned by a boss zone dies (after its kill rewards).</summary>
    public readonly struct BossDefeated
    {
        public readonly Vector2 Position;
        public readonly int Round;
        public BossDefeated(Vector2 position, int round)
        {
            Position = position;
            Round = round;
        }
    }
}
