// @trace DR-98 DR-107 DR-108 DR-127 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using UnityEngine;

    /// <summary>
    /// Pure map layout rules shared by the object system, scene tools and tests: fixed seed
    /// rooms A/B, the wall band around them, hatch pockets derived from hatch exit cells,
    /// door cells derived from door collider bounds, and the initial walkable bitmap. All
    /// cells are world tile cells: tile (x, y) covers [x, x+1) x [y, y+1).
    /// </summary>
    public static class MapLayout
    {
        public const int RoomAMinX = -12;
        public const int RoomAMaxX = 11;
        public const int RoomBMinX = 13;
        public const int RoomBMaxX = 28;
        public const int RoomMinY = -6;
        public const int RoomMaxY = 5;
        public const int WallBandMinX = -13;
        public const int WallBandMaxX = 29;
        public const int WallBandMinY = -7;
        public const int WallBandMaxY = 6;

        public static bool IsRoomA(int x, int y)
        {
            return x >= RoomAMinX && x <= RoomAMaxX && y >= RoomMinY && y <= RoomMaxY;
        }

        public static bool IsRoomB(int x, int y)
        {
            return x >= RoomBMinX && x <= RoomBMaxX && y >= RoomMinY && y <= RoomMaxY;
        }

        public static bool IsRoomCell(int x, int y)
        {
            return IsRoomA(x, y) || IsRoomB(x, y);
        }

        public static bool IsWallBandCell(int x, int y)
        {
            return x >= WallBandMinX && x <= WallBandMaxX && y >= WallBandMinY && y <= WallBandMaxY;
        }

        public static bool IsDoorCell(int x, int y, Vector2Int[] doorWorldCells)
        {
            return ContainsCell(doorWorldCells, x, y);
        }

        public static bool IsHatchCell(int x, int y, Vector2Int[] hatchExitCells)
        {
            return ContainsCell(hatchExitCells, x, y);
        }

        /// <summary>
        /// Outward direction (away from the adjacent room) for a hatch exit cell. Derived
        /// from the fixed room rectangles, so hatches stay data-driven.
        /// </summary>
        public static bool TryGetHatchOutward(Vector2Int exitCell, out Vector2Int outward)
        {
            // A hatch exit must sit on a wall cell; inside a room there is no outward side even
            // though every neighbour is room floor.
            if (IsRoomCell(exitCell.x, exitCell.y))
            {
                outward = Vector2Int.zero;
                return false;
            }

            if (IsRoomCell(exitCell.x + 1, exitCell.y))
            {
                outward = new Vector2Int(-1, 0);
                return true;
            }

            if (IsRoomCell(exitCell.x - 1, exitCell.y))
            {
                outward = new Vector2Int(1, 0);
                return true;
            }

            if (IsRoomCell(exitCell.x, exitCell.y + 1))
            {
                outward = new Vector2Int(0, -1);
                return true;
            }

            if (IsRoomCell(exitCell.x, exitCell.y - 1))
            {
                outward = new Vector2Int(0, 1);
                return true;
            }

            outward = Vector2Int.zero;
            return false;
        }

        public static Vector2 HatchCellCenter(Vector2Int exitCell)
        {
            return new Vector2(exitCell.x + 0.5f, exitCell.y + 0.5f);
        }

        /// <summary>Default spawn anchor: centre of the outer pocket column (exit centre + 2 outward).</summary>
        public static Vector2 DefaultHatchSpawn(Vector2Int exitCell, Vector2Int outward)
        {
            return HatchCellCenter(exitCell) + (Vector2)outward * 2f;
        }

        /// <summary>Default tear anchor: 0.8 units outside the exit cell boundary.</summary>
        public static Vector2 DefaultHatchTear(Vector2Int exitCell, Vector2Int outward)
        {
            return HatchCellCenter(exitCell) + (Vector2)outward * 1.3f;
        }

        /// <summary>
        /// Two-cell-deep, three-cell-wide pocket outside a hatch exit cell. Cells inside the
        /// pocket are walkable and floor tiles; the exit cell itself stays blocked while boards
        /// are present (CombatDirector toggles it when the boards reach zero).
        /// </summary>
        public static bool IsPocketCell(int x, int y, Vector2Int[] hatchExitCells)
        {
            if (hatchExitCells == null)
            {
                return false;
            }

            for (int i = 0; i < hatchExitCells.Length; i++)
            {
                Vector2Int exitCell = hatchExitCells[i];
                Vector2Int outward;
                if (!TryGetHatchOutward(exitCell, out outward))
                {
                    continue;
                }

                if (IsPocketCellFor(x, y, exitCell, outward))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsWallCell(int x, int y, Vector2Int[] doorWorldCells, Vector2Int[] hatchExitCells)
        {
            if (IsRoomCell(x, y) || IsDoorCell(x, y, doorWorldCells) || IsHatchCell(x, y, hatchExitCells)
                || IsPocketCell(x, y, hatchExitCells))
            {
                return false;
            }

            return IsWallBandCell(x, y);
        }

        public static bool IsFloorCell(int x, int y, Vector2Int[] doorWorldCells, Vector2Int[] hatchExitCells)
        {
            return IsRoomCell(x, y) || IsDoorCell(x, y, doorWorldCells) || IsHatchCell(x, y, hatchExitCells)
                || IsPocketCell(x, y, hatchExitCells);
        }

        public static bool IsCellInGrid(Vector2Int cell, int originX, int originY, int width, int height)
        {
            return cell.x >= originX && cell.x < originX + width && cell.y >= originY && cell.y < originY + height;
        }

        /// <summary>Upper bound for the tile cells a single door marker may cover (sanity guard).</summary>
        public const int MaxDoorCells = 16;

        private const float GridAlignEpsilon = 0.02f;

        /// <summary>
        /// Converts a door marker's world rectangle (usually a BoxCollider2D's world bounds)
        /// into the world tile cells it covers. The rectangle must be aligned to whole tile
        /// cells: every edge has to sit on an integer tile boundary. Cells are returned in a
        /// stable order (y ascending, then x ascending) covering the entire rectangle.
        /// A door marker placed as centre (12.5, 0) with a 1x2 collider gives bounds
        /// [12, 13] x [-1, 1] and maps to cells (12, -1) and (12, 0).
        /// </summary>
        public static bool TryGetDoorCells(Rect worldBounds, out Vector2Int[] cells, out string error)
        {
            cells = new Vector2Int[0];
            error = null;

            if (worldBounds.width <= GridAlignEpsilon || worldBounds.height <= GridAlignEpsilon)
            {
                error = "door collider is empty (size " + worldBounds.width.ToString("0.##") + " x " + worldBounds.height.ToString("0.##") + ")";
                return false;
            }

            float xMin = worldBounds.xMin;
            float xMax = worldBounds.xMax;
            float yMin = worldBounds.yMin;
            float yMax = worldBounds.yMax;
            if (!IsGridAligned(xMin) || !IsGridAligned(xMax) || !IsGridAligned(yMin) || !IsGridAligned(yMax))
            {
                error = "door collider is not aligned to the tile grid: bounds x["
                    + xMin.ToString("0.##") + "," + xMax.ToString("0.##") + "] y["
                    + yMin.ToString("0.##") + "," + yMax.ToString("0.##")
                    + "]; align the marker/collider to whole tile cells";
                return false;
            }

            int cellMinX = Mathf.RoundToInt(xMin);
            int cellMaxX = Mathf.RoundToInt(xMax);
            int cellMinY = Mathf.RoundToInt(yMin);
            int cellMaxY = Mathf.RoundToInt(yMax);
            int width = cellMaxX - cellMinX;
            int height = cellMaxY - cellMinY;
            if (width <= 0 || height <= 0)
            {
                error = "door collider covers no tile cells";
                return false;
            }

            if (width * height > MaxDoorCells)
            {
                error = "door collider covers " + (width * height) + " cells (max " + MaxDoorCells + "); shrink the collider";
                return false;
            }

            cells = new Vector2Int[width * height];
            int index = 0;
            for (int y = cellMinY; y < cellMaxY; y++)
            {
                for (int x = cellMinX; x < cellMaxX; x++)
                {
                    cells[index++] = new Vector2Int(x, y);
                }
            }

            return true;
        }

        public static bool IsGridAligned(float value)
        {
            return Mathf.Abs(value - Mathf.Round(value)) <= GridAlignEpsilon;
        }

        public static bool PocketOverlapsRoom(Vector2Int exitCell, Vector2Int outward)
        {
            Vector2Int tangent = new Vector2Int(-outward.y, outward.x);
            for (int d = 1; d <= 2; d++)
            {
                for (int t = -1; t <= 1; t++)
                {
                    if (IsRoomCell(exitCell.x + outward.x * d + tangent.x * t, exitCell.y + outward.y * d + tangent.y * t))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool PocketFitsGrid(Vector2Int exitCell, Vector2Int outward, int originX, int originY, int width, int height)
        {
            Vector2Int tangent = new Vector2Int(-outward.y, outward.x);
            for (int d = 1; d <= 2; d++)
            {
                for (int t = -1; t <= 1; t++)
                {
                    var cell = new Vector2Int(
                        exitCell.x + outward.x * d + tangent.x * t,
                        exitCell.y + outward.y * d + tangent.y * t);
                    if (!IsCellInGrid(cell, originX, originY, width, height))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Walkable bitmap (row-major, index = iy * width + ix) for the navigation grid:
        /// room floors and hatch pockets are open; door cells and hatch exit cells are closed
        /// until the door opens / boards reach zero (CombatDirector toggles them at runtime).
        /// </summary>
        public static bool[] ComputeInitialWalkable(
            int width,
            int height,
            int originX,
            int originY,
            Vector2Int[] doorWorldCells,
            Vector2Int[] hatchExitCells)
        {
            if (width <= 0 || height <= 0)
            {
                return new bool[0];
            }

            var walkable = new bool[width * height];
            for (int ix = 0; ix < width; ix++)
            {
                for (int iy = 0; iy < height; iy++)
                {
                    int x = originX + ix;
                    int y = originY + iy;
                    if (IsRoomCell(x, y) || IsPocketCell(x, y, hatchExitCells))
                    {
                        walkable[iy * width + ix] = true;
                    }
                }
            }

            return walkable;
        }

        private static bool IsPocketCellFor(int x, int y, Vector2Int exitCell, Vector2Int outward)
        {
            Vector2Int tangent = new Vector2Int(-outward.y, outward.x);
            for (int d = 1; d <= 2; d++)
            {
                for (int t = -1; t <= 1; t++)
                {
                    if (x == exitCell.x + outward.x * d + tangent.x * t
                        && y == exitCell.y + outward.y * d + tangent.y * t)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool ContainsCell(Vector2Int[] cells, int x, int y)
        {
            if (cells == null)
            {
                return false;
            }

            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].x == x && cells[i].y == y)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
