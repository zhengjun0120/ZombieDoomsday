// @trace DR-98 DR-127 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>
    /// Single map description (read-only at runtime): grid bitmap, areas, doors and spawn
    /// hatches with placeholder tuning. Authored by CombatSceneBuilder from one layout
    /// function and stored as an asset.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Map Config", fileName = "MapConfig")]
    public sealed class MapConfigAsset : RuntimeConfigAsset
    {
        [Serializable]
        public sealed class AreaEntry
        {
            public string id = "";
            public string displayName = "";
            public bool initiallyUnlocked;
        }

        [Serializable]
        public sealed class DoorEntry
        {
            public string id = "";
            public string label = "";
            public int price = 750;
            public string unlocksAreaId = "";
            public Vector2Int[] gridCells = new Vector2Int[0];
        }

        [Serializable]
        public sealed class HatchEntry
        {
            public string id = "";
            public string areaId = "";
            public Vector2Int exitCell;
            public Vector2 spawnPosition;
            public Vector2 tearPosition;
            public int maxBoards = 6;
            public float tearSecondsPerPlank = 2.5f;
            public float repairSecondsPerPlank = 1.5f;
            public int repairScore = 10;
            public float interactionRadius = 1.7f;
        }

        [SerializeField] private int gridWidth = 48;
        [SerializeField] private int gridHeight = 16;
        [SerializeField] private int gridOriginX = -16;
        [SerializeField] private int gridOriginY = -8;
        [SerializeField] private bool[] initialWalkable = new bool[0];
        [SerializeField] private AreaEntry[] areas = new AreaEntry[0];
        [SerializeField] private DoorEntry[] doors = new DoorEntry[0];
        [SerializeField] private HatchEntry[] hatches = new HatchEntry[0];

        public MapDefinition ToDefinition()
        {
            var areaDefs = new AreaDefinition[areas != null ? areas.Length : 0];
            for (int i = 0; i < areaDefs.Length; i++)
            {
                var entry = areas[i];
                areaDefs[i] = new AreaDefinition(entry.id, entry.displayName, entry.initiallyUnlocked);
            }

            var doorDefs = new DoorDefinition[doors != null ? doors.Length : 0];
            for (int i = 0; i < doorDefs.Length; i++)
            {
                var entry = doors[i];
                doorDefs[i] = new DoorDefinition(entry.id, entry.label, entry.price, entry.unlocksAreaId, entry.gridCells);
            }

            var hatchDefs = new HatchDefinition[hatches != null ? hatches.Length : 0];
            for (int i = 0; i < hatchDefs.Length; i++)
            {
                var entry = hatches[i];
                hatchDefs[i] = new HatchDefinition(
                    entry.id,
                    entry.areaId,
                    entry.exitCell,
                    entry.spawnPosition,
                    entry.tearPosition,
                    entry.maxBoards,
                    entry.tearSecondsPerPlank,
                    entry.repairSecondsPerPlank,
                    entry.repairScore,
                    entry.interactionRadius);
            }

            return new MapDefinition(
                gridWidth,
                gridHeight,
                gridOriginX,
                gridOriginY,
                initialWalkable,
                areaDefs,
                doorDefs,
                hatchDefs);
        }
    }
}
