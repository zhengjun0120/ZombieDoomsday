// @trace DR-98 DR-105 DR-106 DR-108 DR-127 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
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
    /// handed over by MapObjectSystem (door footprints and hatch exit cells). Scene objects
    /// named "Environment" act like walls too: their sprite/tile descendants get colliders
    /// via EnvironmentObstacles and the covered cells are added to the blocked wall cells.
    /// Nothing is carved or generated at runtime, so hand-painted rooms survive Play
    /// untouched.
    /// </summary>
    public sealed class MapSceneTiles
    {
        private Tilemap[] floorMaps = new Tilemap[0];
        private Tilemap[] wallMaps = new Tilemap[0];
        private readonly HashSet<Vector2Int> obstacleCells = new HashSet<Vector2Int>();
        private int environmentRootCount;
        private int environmentColliderCount;

        public bool Valid { get; private set; }
        public int OriginX { get; private set; }
        public int OriginY { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public Tilemap[] FloorMaps => floorMaps;
        public Tilemap[] WallMaps => wallMaps;

        /// <summary>Objects named Environment found in the scene (any depth).</summary>
        public int EnvironmentRootCount => environmentRootCount;

        /// <summary>Colliders auto-added below Environment objects (runtime or editor).</summary>
        public int EnvironmentColliderCount => environmentColliderCount;

        /// <summary>World cells blocked by Environment sprite colliders.</summary>
        public int ObstacleCellCount => obstacleCells.Count;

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

            // Environment objects behave like walls: make sure their descendants have
            // colliders first so tilemap layers below are classified as wall layers.
            var environmentRoots = new List<GameObject>();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null)
                {
                    EnvironmentObstacles.CollectEnvironmentRoots(roots[i], environmentRoots);
                }
            }

            tiles.environmentRootCount = environmentRoots.Count;
            for (int i = 0; i < environmentRoots.Count; i++)
            {
                tiles.environmentColliderCount += EnvironmentObstacles.EnsureColliders(environmentRoots[i]);
            }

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

                    // Decoration layers (blood decals etc.) are painted over the map but are
                    // neither floor nor walls: never let them expand the navigation grid or
                    // count as walkable ground.
                    if (IsDecorationLayerName(map.name))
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
            if (tiles.Valid && environmentRoots.Count > 0)
            {
                Physics2D.SyncTransforms();
                var boundsList = new List<Bounds>();
                var cells = new List<Vector2Int>();
                for (int i = 0; i < environmentRoots.Count; i++)
                {
                    boundsList.Clear();
                    EnvironmentObstacles.CollectBlockerBounds(environmentRoots[i], boundsList);
                    for (int b = 0; b < boundsList.Count; b++)
                    {
                        cells.Clear();
                        EnvironmentObstacles.AppendCoveredCells(boundsList[b], cells);
                        for (int c = 0; c < cells.Count; c++)
                        {
                            tiles.obstacleCells.Add(cells[c]);
                        }
                    }
                }
            }

            return tiles;
        }

        /// <summary>
        /// World cell center mapped into a tilemap's own cell space. A wall layer may be
        /// offset from the Grid (the hand-painted H2F walls sit at (0.05,-1.83)), so
        /// sampling the tilemap with raw world cell coordinates would block cells ~2 rows
        /// above the wall the player actually sees and collides with.
        /// </summary>
        private static Vector3Int WorldCellToMapCell(Tilemap map, int worldX, int worldY)
        {
            Vector3 center = new Vector3(worldX + 0.5f, worldY + 0.5f, 0f);
            Vector3Int cell = map.WorldToCell(center);
            cell.z = 0;
            return cell;
        }

        /// <summary>
        /// True for purely visual Tilemap layers that must be ignored by navigation capture.
        /// Matches common decoration names (Blood / Decal / Stain / 血迹) so a decal layer under
        /// the Grid can be painted freely without becoming floor or walls.
        /// </summary>
        public static bool IsDecorationLayerName(string layerName)
        {
            if (string.IsNullOrEmpty(layerName))
            {
                return false;
            }

            return layerName.IndexOf("blood", StringComparison.OrdinalIgnoreCase) >= 0
                || layerName.IndexOf("decal", StringComparison.OrdinalIgnoreCase) >= 0
                || layerName.IndexOf("stain", StringComparison.OrdinalIgnoreCase) >= 0
                || layerName.IndexOf("血迹", StringComparison.Ordinal) >= 0;
        }

        public bool HasFloor(int worldX, int worldY)
        {
            for (int i = 0; i < floorMaps.Length; i++)
            {
                Tilemap map = floorMaps[i];
                if (map != null && map.HasTile(WorldCellToMapCell(map, worldX, worldY)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True when a wall cell blocks the cell: a tile painted on a wall layer whose
        /// collider type is not None, or a cell covered by an Environment sprite collider.
        /// </summary>
        public bool HasWall(int worldX, int worldY)
        {
            if (obstacleCells.Count > 0 && obstacleCells.Contains(new Vector2Int(worldX, worldY)))
            {
                return true;
            }

            for (int i = 0; i < wallMaps.Length; i++)
            {
                Tilemap map = wallMaps[i];
                if (map == null)
                {
                    continue;
                }

                Vector3Int pos = WorldCellToMapCell(map, worldX, worldY);
                if (!map.HasTile(pos))
                {
                    continue;
                }

                // The authored Walls layer keeps its layer-wide behaviour; other wall
                // layers (e.g. a Tilemap under Environment) block only tiles whose
                // collider type actually generates a collider.
                if (map.name == "Walls" || IsBlockingTile(map.GetTile(pos)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Tile colliderType decides whether a painted wall tile blocks: None (floor tiles
        /// or decoration tiles mixed into a wall layer) does not; Grid/Sprite do. A custom
        /// TileBase without a collider type keeps the old layer-based behaviour.
        /// </summary>
        private static bool IsBlockingTile(TileBase tile)
        {
            if (tile == null)
            {
                return false;
            }

            var unityTile = tile as Tile;
            return unityTile == null || unityTile.colliderType != Tile.ColliderType.None;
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
