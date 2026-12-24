// @trace DR-116 DR-117 DR-118 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Navigation;

    public sealed class NavigationPathSmootherTests
    {
        private const float Clearance = NavigationPathSmoother.DefaultClearance;

        private static NavigationGrid Grid(int width, int height, params Vector2Int[] blocked)
        {
            var bitmap = new bool[width * height];
            for (int i = 0; i < bitmap.Length; i++)
            {
                bitmap[i] = true;
            }

            var grid = new NavigationGrid(width, height, 0, 0, bitmap);
            for (int i = 0; i < blocked.Length; i++)
            {
                grid.SetWalkable(blocked[i].x, blocked[i].y, false);
            }

            return grid;
        }

        [Test]
        public void HasClearLine_IsClearInOpenRoom_AndBlockedByWalls()
        {
            var grid = Grid(6, 4, new Vector2Int(3, 1), new Vector2Int(3, 2));

            Assert.IsTrue(NavigationPathSmoother.HasClearLine(grid, new Vector2(0.5f, 0.5f), new Vector2(5.5f, 0.5f), Clearance));
            Assert.IsFalse(
                NavigationPathSmoother.HasClearLine(grid, new Vector2(0.5f, 1.5f), new Vector2(5.5f, 1.5f), Clearance),
                "a straight line through the wall column is not clear");
            Assert.IsFalse(
                NavigationPathSmoother.HasClearLine(grid, new Vector2(2.5f, 1.5f), new Vector2(4.0f, 2.5f), Clearance),
                "a diagonal line cutting through a wall corner must be rejected");
        }

        [Test]
        public void IsPointClear_RejectsDiagonalWallCorner_WithinBodyRadius()
        {
            var grid = Grid(5, 5, new Vector2Int(2, 1));

            Assert.IsFalse(
                NavigationPathSmoother.IsPointClear(grid, new Vector2(1.75f, 2.2f), Clearance),
                "a point in cell (1,2) at distance 0.32 from the diagonal wall cell (2,1) clips its corner");
            Assert.IsTrue(
                NavigationPathSmoother.IsPointClear(grid, new Vector2(1.5f, 2.5f), Clearance),
                "the cell centre stays clear of the diagonal wall corner");

            var grid2 = Grid(5, 5, new Vector2Int(1, 2));
            Assert.IsFalse(
                NavigationPathSmoother.IsPointClear(grid2, new Vector2(0.8f, 1.8f), Clearance),
                "mirrored corner: point in cell (0,1) clips the diagonally adjacent wall cell (1,2)");
        }

        [Test]
        public void Smooth_RemovesStaircaseWaypoints_AndEverySegmentStaysClear()
        {
            // Wall block at (3,2): A* bends around it; string pulling shortcuts the waypoints.
            var grid = Grid(7, 5, new Vector2Int(3, 2));
            var raw = new List<Vector2>();
            AStarPathfinder.FindPath(grid, new Vector2Int(1, 2), new Vector2Int(5, 2), raw);
            Assert.Greater(raw.Count, 4, "wall forces a multi-cell detour");

            var smoothed = new List<Vector2>();
            Vector2 from = grid.CellCenter(1, 2);
            NavigationPathSmoother.Smooth(grid, from, raw, Clearance, smoothed);

            Assert.Less(smoothed.Count, raw.Count, "string pulling must skip grid-aligned staircase points");
            Assert.AreEqual(raw[raw.Count - 1].x, smoothed[smoothed.Count - 1].x, 0.0001f, "route still ends on the goal cell centre");
            Assert.AreEqual(raw[raw.Count - 1].y, smoothed[smoothed.Count - 1].y, 0.0001f);

            Vector2 anchor = from;
            for (int i = 0; i < smoothed.Count; i++)
            {
                Assert.IsTrue(
                    NavigationPathSmoother.HasClearLine(grid, anchor, smoothed[i], Clearance),
                    "smoothed segment " + i + " must not cross a wall");
                Vector2Int cell = grid.WorldToCell(smoothed[i]);
                Assert.IsTrue(grid.IsWalkable(cell.x, cell.y), "waypoint " + i + " must sit on a walkable cell");
                anchor = smoothed[i];
            }
        }

        [Test]
        public void Smooth_OpenRoom_GoesStraightForTheExactTargetInOneWaypoint()
        {
            var grid = Grid(8, 5);
            var raw = new List<Vector2>();
            AStarPathfinder.FindPath(grid, new Vector2Int(1, 2), new Vector2Int(5, 3), raw);
            var playerPos = new Vector2(5.9f, 3.4f);
            raw.Add(playerPos);

            var smoothed = new List<Vector2>();
            NavigationPathSmoother.Smooth(grid, new Vector2(1.5f, 2.5f), raw, Clearance, smoothed);

            Assert.AreEqual(1, smoothed.Count, "with a clear line the zombie should head straight for the target");
            Assert.AreEqual(playerPos.x, smoothed[0].x, 0.0001f);
            Assert.AreEqual(playerPos.y, smoothed[0].y, 0.0001f);
        }

        [Test]
        public void ClosestReachableCell_StaysOnTheNearSideOfAClosedDoor()
        {
            var grid = Grid(7, 3, new Vector2Int(3, 0), new Vector2Int(3, 1), new Vector2Int(3, 2));

            Vector2Int best;
            Assert.IsTrue(NavigationPathSmoother.TryGetClosestReachableCell(grid, new Vector2Int(1, 1), new Vector2Int(5, 1), out best));
            Assert.AreEqual(new Vector2Int(2, 1), best, "the nearest reachable cell is right in front of the closed door");

            var raw = new List<Vector2>();
            Assert.AreEqual(1, AStarPathfinder.FindPath(grid, new Vector2Int(1, 1), best, raw));
            Assert.AreEqual(grid.CellCenter(2, 1), raw[raw.Count - 1]);
        }

        [Test]
        public void ClosestReachableCell_IsTheStartItself_WhenTargetSharesItsCell()
        {
            var grid = Grid(5, 3);
            Vector2Int best;
            Assert.IsTrue(NavigationPathSmoother.TryGetClosestReachableCell(grid, new Vector2Int(2, 1), new Vector2Int(2, 1), out best));
            Assert.AreEqual(new Vector2Int(2, 1), best);
        }

        [Test]
        public void NearestWalkable_SearchesTheWholeGrid()
        {
            var grid = Grid(8, 3, new Vector2Int(4, 0), new Vector2Int(4, 1), new Vector2Int(4, 2));

            Vector2Int nearest = NavigationPathSmoother.NearestWalkable(grid, new Vector2Int(4, 1));
            Assert.IsTrue(grid.IsWalkable(nearest.x, nearest.y));
            Assert.AreEqual(1, Mathf.Abs(nearest.x - 4) + Mathf.Abs(nearest.y - 1), "adjacent cell on the nearest side of the wall");
        }
    }
}
