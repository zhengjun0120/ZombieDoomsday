// @trace DR-116 DR-117 SYS-04 SYS-07
namespace ZombieDoomsday.Gameplay.Navigation
{
    using UnityEngine;

    /// <summary>
    /// Walkability bitmap grid (pure C#). World (x, y) maps 1:1 to cells: origin + cell index.
    /// SetWalkable bumps Version whenever a cell actually changed, so users can invalidate
    /// cached paths without polling every cell.
    /// </summary>
    public sealed class NavigationGrid
    {
        private readonly bool[] walkable;
        private readonly int width;
        private readonly int height;
        private readonly int originX;
        private readonly int originY;

        public NavigationGrid(int width, int height, int originX, int originY, bool[] walkableCells)
        {
            this.width = width > 0 ? width : 1;
            this.height = height > 0 ? height : 1;
            this.originX = originX;
            this.originY = originY;
            walkable = new bool[this.width * this.height];
            if (walkableCells != null)
            {
                int copy = walkableCells.Length < walkable.Length ? walkableCells.Length : walkable.Length;
                for (int i = 0; i < copy; i++)
                {
                    walkable[i] = walkableCells[i];
                }
            }

            Version = 0;
        }

        public int Version { get; private set; }
        public int Width => width;
        public int Height => height;
        public int OriginX => originX;
        public int OriginY => originY;

        public bool InBounds(int x, int y)
        {
            return x >= 0 && x < width && y >= 0 && y < height;
        }

        public bool IsWalkable(int x, int y)
        {
            return InBounds(x, y) && walkable[y * width + x];
        }

        public Vector2Int WorldToCell(Vector2 world)
        {
            return new Vector2Int(Mathf.FloorToInt(world.x - originX), Mathf.FloorToInt(world.y - originY));
        }

        public Vector2 CellCenter(int x, int y)
        {
            return new Vector2(originX + x + 0.5f, originY + y + 0.5f);
        }

        /// <summary>Updates one cell. Returns true only when the value changed (Version bumped).</summary>
        public bool SetWalkable(int x, int y, bool value)
        {
            if (!InBounds(x, y))
            {
                return false;
            }

            int index = y * width + x;
            if (walkable[index] == value)
            {
                return false;
            }

            walkable[index] = value;
            Version++;
            return true;
        }
    }
}
