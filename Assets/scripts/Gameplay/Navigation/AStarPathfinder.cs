// @trace DR-116 DR-117 DR-118 SYS-04
namespace ZombieDoomsday.Gameplay.Navigation
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// 4-neighbour A* over NavigationGrid (pure C#, deterministic). Weights are uniform (1 per
    /// step), heuristic is Manhattan distance. Scratch buffers are reused across calls; callers
    /// reuse their own path List. Returns the number of waypoints written (goal included,
    /// start excluded); 0 means unreachable / already at goal / invalid input.
    /// </summary>
    public static class AStarPathfinder
    {
        private static float[] gScore = new float[0];
        private static float[] fScore = new float[0];
        private static int[] cameFrom = new int[0];
        private static byte[] state = new byte[0]; // 0 = unseen, 1 = open, 2 = closed
        private static readonly List<int> open = new List<int>();
        private static readonly List<int> touched = new List<int>();
        private static readonly List<int> reconstruction = new List<int>();

        public static int FindPath(NavigationGrid grid, Vector2Int start, Vector2Int goal, List<Vector2> pathBuffer)
        {
            pathBuffer.Clear();
            if (grid == null)
            {
                return 0;
            }

            if (!grid.IsWalkable(start.x, start.y) || !grid.IsWalkable(goal.x, goal.y))
            {
                return 0;
            }

            if (start.x == goal.x && start.y == goal.y)
            {
                return 0;
            }

            int cellCount = grid.Width * grid.Height;
            EnsureCapacity(cellCount);
            open.Clear();
            touched.Clear();

            int startIndex = start.y * grid.Width + start.x;
            int goalIndex = goal.y * grid.Width + goal.x;

            gScore[startIndex] = 0f;
            fScore[startIndex] = Manhattan(start.x, start.y, goal.x, goal.y);
            cameFrom[startIndex] = -1;
            state[startIndex] = 1;
            open.Add(startIndex);
            touched.Add(startIndex);

            bool found = false;
            while (open.Count > 0)
            {
                int current = PopLowestF();
                if (current == goalIndex)
                {
                    found = true;
                    break;
                }

                state[current] = 2;
                int cx = current % grid.Width;
                int cy = current / grid.Width;

                Relax(grid, current, cx + 1, cy, goal);
                Relax(grid, current, cx - 1, cy, goal);
                Relax(grid, current, cx, cy + 1, goal);
                Relax(grid, current, cx, cy - 1, goal);
            }

            int count = 0;
            if (found)
            {
                reconstruction.Clear();
                int node = goalIndex;
                while (node != -1 && node != startIndex)
                {
                    reconstruction.Add(node);
                    node = cameFrom[node];
                }

                for (int i = reconstruction.Count - 1; i >= 0; i--)
                {
                    int index = reconstruction[i];
                    pathBuffer.Add(grid.CellCenter(index % grid.Width, index / grid.Width));
                }

                count = pathBuffer.Count;
            }

            for (int i = 0; i < touched.Count; i++)
            {
                state[touched[i]] = 0;
            }

            return count;
        }

        private static void Relax(NavigationGrid grid, int current, int nx, int ny, Vector2Int goal)
        {
            if (!grid.IsWalkable(nx, ny))
            {
                return;
            }

            int neighbour = ny * grid.Width + nx;
            if (state[neighbour] == 2)
            {
                return;
            }

            float tentative = gScore[current] + 1f;
            if (state[neighbour] == 1 && tentative >= gScore[neighbour])
            {
                return;
            }

            if (state[neighbour] == 0)
            {
                touched.Add(neighbour);
            }

            cameFrom[neighbour] = current;
            gScore[neighbour] = tentative;
            fScore[neighbour] = tentative + Manhattan(nx, ny, goal.x, goal.y);
            if (state[neighbour] == 0)
            {
                state[neighbour] = 1;
                open.Add(neighbour);
            }
        }

        private static int PopLowestF()
        {
            int bestIndex = 0;
            float bestF = fScore[open[0]];
            for (int i = 1; i < open.Count; i++)
            {
                float f = fScore[open[i]];
                if (f < bestF)
                {
                    bestF = f;
                    bestIndex = i;
                }
            }

            int result = open[bestIndex];
            open.RemoveAt(bestIndex);
            return result;
        }

        private static float Manhattan(int ax, int ay, int bx, int by)
        {
            int dx = ax - bx;
            int dy = ay - by;
            return (dx < 0 ? -dx : dx) + (dy < 0 ? -dy : dy);
        }

        private static void EnsureCapacity(int cellCount)
        {
            if (gScore.Length >= cellCount)
            {
                return;
            }

            gScore = new float[cellCount];
            fScore = new float[cellCount];
            cameFrom = new int[cellCount];
            state = new byte[cellCount];
        }
    }
}
