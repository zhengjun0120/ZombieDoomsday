// @trace DR-98 DR-99 DR-107 DR-108 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using UnityEngine;

    /// <summary>
    /// How a door opens. Paid doors are unlocked by paying gold through the interaction
    /// prompt; FixedRound (special) doors have no interaction and open automatically when the
    /// configured round starts.
    /// </summary>
    public enum DoorOpeningMode
    {
        Paid = 0,
        FixedRound = 1
    }

    /// <summary>
    /// Runtime door definition built by MapObjectSystem from a scene door object (DoorView):
    /// id/label/price/opening mode come from the component, GridCells are the navigation-grid
    /// index cells covered by the door's blocking collider bounds.
    /// </summary>
    public readonly struct DoorDefinition
    {
        public readonly string Id;
        public readonly string Label;
        public readonly int Price;
        public readonly Vector2Int[] GridCells;
        public readonly DoorOpeningMode Mode;

        /// <summary>1-based round that opens a FixedRound door; 0 for Paid doors.</summary>
        public readonly int OpenRound;

        public DoorDefinition(string id, string label, int price, Vector2Int[] gridCells)
            : this(id, label, price, gridCells, DoorOpeningMode.Paid, 0)
        {
        }

        public DoorDefinition(string id, string label, int price, Vector2Int[] gridCells, DoorOpeningMode mode, int openRound)
        {
            Id = id ?? string.Empty;
            Label = label ?? string.Empty;
            Price = price;
            GridCells = gridCells ?? new Vector2Int[0];
            Mode = mode;
            OpenRound = mode == DoorOpeningMode.FixedRound ? (openRound < 1 ? 1 : openRound) : 0;
        }
    }

    /// <summary>
    /// Runtime hatch definition built by MapObjectSystem from a scene spawn hatch object
    /// (SpawnHatchView): tuning fields live on the component, exit/spawn/tear positions are
    /// derived from the object's own transform and the surrounding painted floor tiles.
    /// </summary>
    public readonly struct HatchDefinition
    {
        public readonly string Id;

        /// <summary>
        /// Door id that unlocks this hatch (the linked DoorView's id). Empty means the hatch
        /// is spawn-eligible from round 1; otherwise it joins the eligible set only after that
        /// door opens (and therefore from the next round snapshot on).
        /// </summary>
        public readonly string UnlockedByDoorId;

        /// <summary>Navigation-grid index cell of the hatch object.</summary>
        public readonly Vector2Int ExitCell;
        public readonly Vector2 SpawnPosition;
        public readonly Vector2 TearPosition;
        public readonly int MaxBoards;
        /// <summary>
        /// Fallback seconds per plank for callers that do not supply a per-zombie time
        /// (gameplay tearing uses ZombieDefinition.TearSecondsPerPlank from the zombie config).
        /// </summary>
        public readonly float TearSecondsPerPlank;
        public readonly float RepairSecondsPerPlank;
        public readonly int RepairScore;
        public readonly float InteractionRadius;

        public HatchDefinition(
            string id,
            string unlockedByDoorId,
            Vector2Int exitCell,
            Vector2 spawnPosition,
            Vector2 tearPosition,
            int maxBoards,
            float tearSecondsPerPlank,
            float repairSecondsPerPlank,
            int repairScore,
            float interactionRadius)
        {
            Id = id ?? string.Empty;
            UnlockedByDoorId = unlockedByDoorId ?? string.Empty;
            ExitCell = exitCell;
            SpawnPosition = spawnPosition;
            TearPosition = tearPosition;
            MaxBoards = maxBoards;
            TearSecondsPerPlank = tearSecondsPerPlank;
            RepairSecondsPerPlank = repairSecondsPerPlank;
            RepairScore = repairScore;
            InteractionRadius = interactionRadius;
        }
    }
}
