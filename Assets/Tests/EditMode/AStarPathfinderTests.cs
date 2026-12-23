// @trace DR-116 DR-117 DR-118 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Navigation;

    public sealed class AStarPathfinderTests
    {
        private static NavigationGrid OpenGrid(int width, int height)
        {
            var bitmap = new bool[width * height];
            for (int i = 0; i < bitmap.Length; i++)
            {
                bitmap[i] = true;
            }

            return new NavigationGrid(width, height, 0, 0, bitmap);
        }

        [Test]
        public void StraightLine_ReturnsWaypoints_ExcludingStartIncludingGoal()
        {
            var grid = OpenGrid(7, 5);
            var path = new List<Vector2>();

            int count = AStarPathfinder.FindPath(grid, new Vector2Int(1, 1), new Vector2Int(4, 1), path);

            Assert.AreEqual(3, count, "three steps from (1,1) to (4,1)");
            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(grid.CellCenter(2, 1), path[0]);
            Assert.AreEqual(grid.CellCenter(4, 1), path[count - 1]);
        }

        [Test]
        public void SameStartAndGoal_ReturnsZero()
        {
            var grid = OpenGrid(5, 5);
            var path = new List<Vector2> { new Vector2(99f, 99f) };

            int count = AStarPathfinder.FindPath(grid, new Vector2Int(2, 2), new Vector2Int(2, 2), path);

            Assert.AreEqual(0, count);
            Assert.AreEqual(0, path.Count, "path buffer is cleared");
        }

        [Test]
        public void BlockedStartOrGoal_ReturnsZero()
        {
            var grid = OpenGrid(5, 5);
            grid.SetWalkable(0, 0, false);
            grid.SetWalkable(4, 4, false);
            var path = new List<Vector2>();

            Assert.AreEqual(0, AStarPathfinder.FindPath(grid, new Vector2Int(0, 0), new Vector2Int(4, 4), path));
            Assert.AreEqual(0, AStarPathfinder.FindPath(grid, new Vector2Int(4, 4), new Vector2Int(0, 0), path));
        }

        [Test]
        public void WallWithGap_RoutesAroundObstacles()
        {
            // 5x3 grid, wall column x=2 blocked except gap at y=0.
            var grid = OpenGrid(5, 3);
            grid.SetWalkable(2, 1, false);
            grid.SetWalkable(2, 2, false);
            var path = new List<Vector2>();

            int count = AStarPathfinder.FindPath(grid, new Vector2Int(0, 1), new Vector2Int(4, 1), path);

            Assert.Greater(count, 0);
            Assert.Greater(count, 4, "detour must be longer than the Manhattan distance");
            Assert.AreEqual(grid.CellCenter(4, 1), path[count - 1]);
            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int cell = grid.WorldToCell(path[i]);
                Assert.IsTrue(grid.IsWalkable(cell.x, cell.y), "path must never enter a blocked cell");
            }
        }

        [Test]
        public void FullWall_IsUnreachable()
        {
            var grid = OpenGrid(5, 3);
            for (int y = 0; y < 3; y++)
            {
                grid.SetWalkable(2, y, false);
            }

            var path = new List<Vector2>();
            int count = AStarPathfinder.FindPath(grid, new Vector2Int(0, 1), new Vector2Int(4, 1), path);

            Assert.AreEqual(0, count);
            Assert.AreEqual(0, path.Count);
        }

        [Test]
        public void UnlockingCell_MakesRouteAvailable()
        {
            var grid = OpenGrid(5, 3);
            for (int y = 0; y < 3; y++)
            {
                grid.SetWalkable(2, y, false);
            }

            var path = new List<Vector2>();
            Assert.AreEqual(0, AStarPathfinder.FindPath(grid, new Vector2Int(0, 1), new Vector2Int(4, 1), path));

            int versionBefore = grid.Version;
            Assert.IsTrue(grid.SetWalkable(2, 1, true));
            Assert.AreEqual(versionBefore + 1, grid.Version);

            Assert.Greater(AStarPathfinder.FindPath(grid, new Vector2Int(0, 1), new Vector2Int(4, 1), path), 0);
            Assert.AreEqual(grid.CellCenter(4, 1), path[path.Count - 1]);
        }

        [Test]
        public void PathBuffer_IsClearedBetweenCalls()
        {
            var grid = OpenGrid(6, 3);
            var path = new List<Vector2> { new Vector2(-1f, -1f), new Vector2(-2f, -2f) };

            AStarPathfinder.FindPath(grid, new Vector2Int(0, 0), new Vector2Int(2, 0), path);
            Assert.AreEqual(2, path.Count);

            AStarPathfinder.FindPath(grid, new Vector2Int(0, 0), new Vector2Int(0, 0), path);
            Assert.AreEqual(0, path.Count);
        }
    }
}
