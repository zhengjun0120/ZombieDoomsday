// @trace DR-98 DR-99 DR-108 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Navigation;

    public readonly struct AreaDefinition
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly bool InitiallyUnlocked;

        public AreaDefinition(string id, string displayName, bool initiallyUnlocked)
        {
            Id = id ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            InitiallyUnlocked = initiallyUnlocked;
        }
    }

    public readonly struct DoorDefinition
    {
        public readonly string Id;
        public readonly string Label;
        public readonly int Price;
        public readonly string UnlocksAreaId;
        public readonly Vector2Int[] GridCells;

        public DoorDefinition(string id, string label, int price, string unlocksAreaId, Vector2Int[] gridCells)
        {
            Id = id ?? string.Empty;
            Label = label ?? string.Empty;
            Price = price;
            UnlocksAreaId = unlocksAreaId ?? string.Empty;
            GridCells = gridCells ?? new Vector2Int[0];
        }
    }

    public readonly struct HatchDefinition
    {
        public readonly string Id;
        public readonly string AreaId;
        public readonly Vector2Int ExitCell;
        public readonly Vector2 SpawnPosition;
        public readonly Vector2 TearPosition;
        public readonly int MaxBoards;
        public readonly float TearSecondsPerPlank;
        public readonly float RepairSecondsPerPlank;
        public readonly int RepairScore;
        public readonly float InteractionRadius;

        public HatchDefinition(
            string id,
            string areaId,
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
            AreaId = areaId ?? string.Empty;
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

    /// <summary>Immutable runtime view of MapConfigAsset (pure data).</summary>
    public sealed class MapDefinition
    {
        public readonly int GridWidth;
        public readonly int GridHeight;
        public readonly int GridOriginX;
        public readonly int GridOriginY;
        public readonly bool[] InitialWalkable;
        public readonly AreaDefinition[] Areas;
        public readonly DoorDefinition[] Doors;
        public readonly HatchDefinition[] Hatches;

        public MapDefinition(
            int gridWidth,
            int gridHeight,
            int gridOriginX,
            int gridOriginY,
            bool[] initialWalkable,
            AreaDefinition[] areas,
            DoorDefinition[] doors,
            HatchDefinition[] hatches)
        {
            GridWidth = gridWidth;
            GridHeight = gridHeight;
            GridOriginX = gridOriginX;
            GridOriginY = gridOriginY;
            InitialWalkable = initialWalkable ?? new bool[0];
            Areas = areas ?? new AreaDefinition[0];
            Doors = doors ?? new DoorDefinition[0];
            Hatches = hatches ?? new HatchDefinition[0];
        }

        public NavigationGrid CreateNavigationGrid()
        {
            return new NavigationGrid(GridWidth, GridHeight, GridOriginX, GridOriginY, InitialWalkable);
        }

        public bool IsAreaInitiallyUnlocked(string areaId)
        {
            for (int i = 0; i < Areas.Length; i++)
            {
                if (Areas[i].Id == areaId)
                {
                    return Areas[i].InitiallyUnlocked;
                }
            }

            return false;
        }
    }
}
