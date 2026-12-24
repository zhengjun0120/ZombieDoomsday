// @trace DR-116 DR-117 DR-118 SYS-04
namespace ZombieDoomsday.Gameplay.Navigation
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Pure helpers on top of NavigationGrid used by zombie chase movement:
    /// - HasClearLine: straight segment stays on walkable cells with a body-radius clearance
    ///   from wall cells, so smoothed paths never clip wall corners;
    /// - Smooth: greedy string-pulling over A* cell-centre waypoints, turning the rigid
    ///   grid-aligned staircase into natural diagonal detours around walls;
    /// - NearestWalkable / TryGetClosestReachableCell: when the target stands on a blocked
    ///   or unreachable cell (closed door, void outside painted floor), the zombie routes
    ///   to the reachable cell nearest the target instead of walking straight into a wall.
    /// No engine state is touched; EditMode-testable.
    /// </summary>
    public static class NavigationPathSmoother
    {
        /// <summary>Default body clearance; zombie collider radius is 0.32.</summary>
        public const float DefaultClearance = 0.33f;
        private const float SampleStep = 0.1f;

        public static bool HasClearLine(NavigationGrid grid, Vector2 from, Vector2 to, float clearance)
        {
            if (grid == null)
            {
                return false;
            }

            if (clearance < 0f)
            {
                clearance = 0f;
            }

            Vector2 delta = to - from;
            float distance = delta.magnitude;
            int steps = distance <= 0.0001f ? 1 : Mathf.Max(1, Mathf.CeilToInt(distance / SampleStep));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                if (!IsPointClear(grid, from + delta * t, clearance))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// True when the point lies on a walkable cell and its circle of <paramref name="clearance"/>
        /// stays off every non-walkable cell square. Every cell in the surrounding 3x3 window is
        /// tested against the actual point-to-square distance, so diagonal wall corners (a wall
        /// cell touching the current cell only at a corner) are respected too. That corner case
        /// used to let smoothed lines clip one-cell hatch/door corners and wedge zombies there.
        /// </summary>
        public static bool IsPointClear(NavigationGrid grid, Vector2 point, float clearance)
        {
            if (grid == null)
            {
                return false;
            }

            Vector2Int cell = grid.WorldToCell(point);
            if (!grid.IsWalkable(cell.x, cell.y))
            {
                return false;
            }

            if (clearance <= 0f)
            {
                return true;
            }

            float px = point.x - grid.OriginX;
            float py = point.y - grid.OriginY;
            float clearanceSqr = clearance * clearance;
            for (int y = cell.y - 1; y <= cell.y + 1; y++)
            {
                for (int x = cell.x - 1; x <= cell.x + 1; x++)
                {
                    if (grid.IsWalkable(x, y))
                    {
                        continue;
                    }

                    float nearestX = Mathf.Clamp(px, x, x + 1f);
                    float nearestY = Mathf.Clamp(py, y, y + 1f);
                    float dx = px - nearestX;
                    float dy = py - nearestY;
                    if (dx * dx + dy * dy < clearanceSqr)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Greedy string pulling: starting at <paramref name="from"/>, repeatedly pick the
        /// farthest raw point reachable by a clear straight line, append it and continue
        /// from there. When no point is visible the next raw point is kept as fallback.
        /// </summary>
        public static int Smooth(NavigationGrid grid, Vector2 from, IList<Vector2> rawPoints, float clearance, List<Vector2> output)
        {
            output.Clear();
            if (grid == null || rawPoints == null || rawPoints.Count == 0)
            {
                return 0;
            }

            Vector2 anchor = from;
            int index = 0;
            while (index < rawPoints.Count)
            {
                int chosen = -1;
                for (int candidate = rawPoints.Count - 1; candidate >= index; candidate--)
                {
                    if (HasClearLine(grid, anchor, rawPoints[candidate], clearance))
                    {
                        chosen = candidate;
                        break;
                    }
                }

                if (chosen < 0)
                {
                    chosen = index;
                }

                output.Add(rawPoints[chosen]);
                anchor = rawPoints[chosen];
                index = chosen + 1;
            }

            return output.Count;
        }

        /// <summary>Nearest walkable cell to <paramref name="cell"/> scanning the whole grid (deterministic tie-break).</summary>
        public static Vector2Int NearestWalkable(NavigationGrid grid, Vector2Int cell)
        {
            if (grid == null || grid.IsWalkable(cell.x, cell.y))
            {
                return cell;
            }

            Vector2Int best = cell;
            long bestSqr = long.MaxValue;
            bool found = false;
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (!grid.IsWalkable(x, y))
                    {
                        continue;
                    }

                    long dx = x - cell.x;
                    long dy = y - cell.y;
                    long sqr = dx * dx + dy * dy;
                    if (!found || sqr < bestSqr)
                    {
                        found = true;
                        bestSqr = sqr;
                        best = new Vector2Int(x, y);
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// Floods the walkable component of <paramref name="start"/> and returns the reachable
        /// cell closest (squared Euclidean, deterministic tie-break) to <paramref name="desired"/>.
        /// Returns false when start itself is not walkable.
        /// </summary>
        public static bool TryGetClosestReachableCell(NavigationGrid grid, Vector2Int start, Vector2Int desired, out Vector2Int best)
        {
            best = start;
            if (grid == null || !grid.IsWalkable(start.x, start.y))
            {
                return false;
            }

            var queue = new Queue<Vector2Int>();
            var visited = new HashSet<int>();
            queue.Enqueue(start);
            visited.Add(start.y * grid.Width + start.x);
            long bestScore = long.MaxValue;
            bool found = false;
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                long dx = current.x - desired.x;
                long dy = current.y - desired.y;
                long score = dx * dx + dy * dy;
                if (!found || score < bestScore)
                {
                    found = true;
                    bestScore = score;
                    best = current;
                }

                TryEnqueue(grid, queue, visited, current.x + 1, current.y);
                TryEnqueue(grid, queue, visited, current.x - 1, current.y);
                TryEnqueue(grid, queue, visited, current.x, current.y + 1);
                TryEnqueue(grid, queue, visited, current.x, current.y - 1);
            }

            return found;
        }

        private static void TryEnqueue(NavigationGrid grid, Queue<Vector2Int> queue, HashSet<int> visited, int x, int y)
        {
            if (!grid.IsWalkable(x, y))
            {
                return;
            }

            int id = y * grid.Width + x;
            if (!visited.Add(id))
            {
                return;
            }

            queue.Enqueue(new Vector2Int(x, y));
        }
    }
}
