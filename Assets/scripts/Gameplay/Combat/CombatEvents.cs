// @trace DR-55 DR-67 SYS-01 SYS-02 SYS-04 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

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

    /// <summary>Published once when a door opens (before AreaUnlocked for the same door).</summary>
    public readonly struct DoorOpened
    {
        public readonly string DoorId;
        public DoorOpened(string doorId) => DoorId = doorId ?? string.Empty;
    }

    /// <summary>Published once when an area becomes unlocked for the session.</summary>
    public readonly struct AreaUnlocked
    {
        public readonly string AreaId;
        public AreaUnlocked(string areaId) => AreaId = areaId ?? string.Empty;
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
}
