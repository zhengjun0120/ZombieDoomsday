// @trace DR-98 DR-105 DR-106 DR-108 DR-127 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Combat
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.Tilemaps;
    using ZombieDoomsday.Gameplay.Map;
    using ZombieDoomsday.Gameplay.Navigation;

    /// <summary>
    /// Scene tilemap sampler: the authored Grid/Floor/Walls tilemaps are the only map data.
    /// Floor layers (no TilemapCollider2D/CompositeCollider2D, or not named Walls) define
    /// where characters may walk; wall layers are collision only. A wall tile painted on
    /// top of a floor tile still blocks movement (hand-painted interior walls), so the
    /// navigation grid is walkable = floor tile AND NOT wall tile, minus the world cells
    /// handed over by MapObjectSystem (door footprints and hatch exit cells). Nothing is
    /// carved or generated at runtime, so hand-painted rooms survive Play untouched.
    /// </summary>
    public sealed class MapSceneTiles
    {
        private Tilemap[] floorMaps = new Tilemap[0];
        private Tilemap[] wallMaps = new Tilemap[0];

        public bool Valid { get; private set; }
        public int OriginX { get; private set; }
        public int OriginY { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public Tilemap[] FloorMaps => floorMaps;
        public Tilemap[] WallMaps => wallMaps;

        /// <summary>Scans every Grid in the active scene and captures its floor/wall tilemaps.</summary>
        public static MapSceneTiles Capture()
        {
            var tiles = new MapSceneTiles();
            var floors = new List<Tilemap>();
            var walls = new List<Tilemap>();

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                return tiles;
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject rootGo = roots[i];
                if (rootGo == null || rootGo.GetComponent<Grid>() == null)
                {
                    continue;
                }

                Tilemap[] maps = rootGo.GetComponentsInChildren<Tilemap>(true);
                for (int m = 0; m < maps.Length; m++)
                {
                    Tilemap map = maps[m];
                    if (map == null)
                    {
                        continue;
                    }

                    bool hasWallCollider = map.GetComponent<TilemapCollider2D>() != null
                        || map.GetComponent<CompositeCollider2D>() != null;
                    if (hasWallCollider || map.name == "Walls")
                    {
                        walls.Add(map);
                    }
                    else
                    {
                        floors.Add(map);
                    }
                }
            }

            tiles.floorMaps = floors.ToArray();
            tiles.wallMaps = walls.ToArray();
            if (floors.Count == 0)
            {
                tiles.Valid = false;
                return tiles;
            }

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            bool anyTile = false;
            for (int i = 0; i < tiles.floorMaps.Length; i++)
            {
                Tilemap map = tiles.floorMaps[i];
                BoundsInt bounds = map.cellBounds;
                foreach (Vector3Int pos in bounds.allPositionsWithin)
                {
                    if (!map.HasTile(pos))
                    {
                        continue;
                    }

                    anyTile = true;
                    if (pos.x < minX) minX = pos.x;
                    if (pos.x > maxX) maxX = pos.x;
                    if (pos.y < minY) minY = pos.y;
                    if (pos.y > maxY) maxY = pos.y;
                }
            }

            if (!anyTile)
            {
                tiles.Valid = false;
                return tiles;
            }

            tiles.OriginX = minX;
            tiles.OriginY = minY;
            tiles.Width = maxX - minX + 1;
            tiles.Height = maxY - minY + 1;
            tiles.Valid = tiles.Width > 0 && tiles.Height > 0;
            return tiles;
        }

        public bool HasFloor(int worldX, int worldY)
        {
            var pos = new Vector3Int(worldX, worldY, 0);
            for (int i = 0; i < floorMaps.Length; i++)
            {
                if (floorMaps[i] != null && floorMaps[i].HasTile(pos))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when a wall tile (Walls layer, the one carrying the collider) covers the cell.</summary>
        public bool HasWall(int worldX, int worldY)
        {
            var pos = new Vector3Int(worldX, worldY, 0);
            for (int i = 0; i < wallMaps.Length; i++)
            {
                if (wallMaps[i] != null && wallMaps[i].HasTile(pos))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the cell is painted floor with no wall tile on top of it.</summary>
        public bool IsOpenFloor(int worldX, int worldY)
        {
            return HasFloor(worldX, worldY) && !HasWall(worldX, worldY);
        }

        /// <summary>
        /// Outward direction for a hatch exit cell: away from the adjacent room / open floor cell.
        /// Both sides of a wall may be painted floor (room on one side, spawn pocket on the
        /// other), so a fixed-room neighbour is resolved first; for hand-painted rooms the
        /// first adjacent floor cell decides, then the built-in layout, then west.
        /// </summary>
        public Vector2Int ResolveHatchOutward(Vector2Int exitWorldCell)
        {
            if (MapLayout.IsRoomCell(exitWorldCell.x + 1, exitWorldCell.y))
            {
                return new Vector2Int(-1, 0);
            }

            if (MapLayout.IsRoomCell(exitWorldCell.x - 1, exitWorldCell.y))
            {
                return new Vector2Int(1, 0);
            }

            if (MapLayout.IsRoomCell(exitWorldCell.x, exitWorldCell.y + 1))
            {
                return new Vector2Int(0, -1);
            }

            if (MapLayout.IsRoomCell(exitWorldCell.x, exitWorldCell.y - 1))
            {
                return new Vector2Int(0, 1);
            }

            if (Valid)
            {
                if (IsOpenFloor(exitWorldCell.x + 1, exitWorldCell.y))
                {
                    return new Vector2Int(-1, 0);
                }

                if (IsOpenFloor(exitWorldCell.x - 1, exitWorldCell.y))
                {
                    return new Vector2Int(1, 0);
                }

                if (IsOpenFloor(exitWorldCell.x, exitWorldCell.y + 1))
                {
                    return new Vector2Int(0, -1);
                }

                if (IsOpenFloor(exitWorldCell.x, exitWorldCell.y - 1))
                {
                    return new Vector2Int(0, 1);
                }
            }

            Vector2Int outward;
            if (MapLayout.TryGetHatchOutward(exitWorldCell, out outward))
            {
                return outward;
            }

            return Vector2Int.left;
        }

        /// <summary>
        /// Builds the session navigation grid: walkable = painted floor cell with no wall tile
        /// on top, and not blocked. Blocked cells are the door footprints and hatch exit cells
        /// collected by MapObjectSystem; MapObjectSystem opens them when a door opens / boards
        /// fall (SetWalkable works for wall tiles too, since door gaps and hatch exits are
        /// drawn as wall openings and may sit on wall cells).
        /// </summary>
        public NavigationGrid CreateNavigationGrid(Vector2Int[] blockedWorldCells)
        {
            if (!Valid)
            {
                return null;
            }

            var walkable = new bool[Width * Height];
            for (int ix = 0; ix < Width; ix++)
            {
                for (int iy = 0; iy < Height; iy++)
                {
                    int worldX = OriginX + ix;
                    int worldY = OriginY + iy;
                    if (HasFloor(worldX, worldY) && !HasWall(worldX, worldY))
                    {
                        walkable[iy * Width + ix] = true;
                    }
                }
            }

            if (blockedWorldCells != null)
            {
                for (int i = 0; i < blockedWorldCells.Length; i++)
                {
                    int ix = blockedWorldCells[i].x - OriginX;
                    int iy = blockedWorldCells[i].y - OriginY;
                    if (ix >= 0 && ix < Width && iy >= 0 && iy < Height)
                    {
                        walkable[iy * Width + ix] = false;
                    }
                }
            }

            return new NavigationGrid(Width, Height, OriginX, OriginY, walkable);
        }
    }
}
