using System.Collections.Generic;
using UnityEngine;

namespace WastelandDominion.MapGen
{
    /// <summary>
    /// A* over <see cref="NavGrid"/> with 8-way movement, no corner cutting, a binary heap and
    /// reusable buffers (no allocation per request once warmed up). Paths are smoothed with
    /// line-of-sight string pulling so units drive in straight lines instead of stair steps.
    /// </summary>
    public class NavPathfinder
    {
        /// <summary>Hard cap on expanded nodes; keeps a pathological search from stalling a frame.</summary>
        public int MaxExpandedNodes = 20000;

        int[] cameFrom;
        float[] gScore;
        float[] fScore;
        byte[] state;          // 0 = untouched, 1 = open, 2 = closed
        int[] visitStamp;      // search id that last touched the node
        int currentSearch;

        // Binary heap of node indices ordered by fScore.
        int[] heap;
        int heapCount;

        readonly List<Vector3> raw = new List<Vector3>(256);

        public int LastExpandedNodes { get; private set; }
        public int LastPathLength { get; private set; }

        void EnsureCapacity(int cells)
        {
            if (cameFrom != null && cameFrom.Length >= cells) return;

            cameFrom = new int[cells];
            gScore = new float[cells];
            fScore = new float[cells];
            state = new byte[cells];
            visitStamp = new int[cells];
            heap = new int[cells * 4];
            currentSearch = 0;
        }

        public void Reset()
        {
            cameFrom = null;
            gScore = null;
            fScore = null;
            state = null;
            visitStamp = null;
            heap = null;
            heapCount = 0;
            currentSearch = 0;
        }

        /// <summary>
        /// Finds a path from start to goal. Returns false when no route exists or both points are
        /// already on the same cell. <paramref name="outPath"/> contains world points excluding the
        /// start cell and is only valid when this returns true.
        /// </summary>
        public bool TryFindPath(NavGrid grid, Vector3 start, Vector3 goal, List<Vector3> outPath)
        {
            outPath.Clear();
            LastPathLength = 0;

            if (grid == null) return false;
            EnsureCapacity(grid.CellCount);

            int startX, startZ, goalX, goalZ;
            if (!grid.WorldToCell(start, out startX, out startZ)) return false;

            if (!grid.TryFindNearestWalkable(startX, startZ, 6, out startX, out startZ)) return false;
            if (!grid.WorldToCell(goal, out goalX, out goalZ)) return false;
            if (!grid.TryFindNearestWalkable(goalX, goalZ, 8, out goalX, out goalZ)) return false;

            int startIndex = grid.Index(startX, startZ);
            int goalIndex = grid.Index(goalX, goalZ);
            if (startIndex == goalIndex) return false;

            BeginSearch(grid);

            cameFrom[startIndex] = -1;
            gScore[startIndex] = 0f;
            fScore[startIndex] = Heuristic(startX, startZ, goalX, goalZ);
            state[startIndex] = 1;
            visitStamp[startIndex] = currentSearch;
            HeapPush(startIndex);

            int expanded = 0;
            int bestIndex = startIndex;
            float bestHeuristic = fScore[startIndex];
            bool found = false;

            while (heapCount > 0)
            {
                int current = HeapPop();

                if (state[current] == 2) continue;
                state[current] = 2;
                expanded++;

                if (current == goalIndex)
                {
                    found = true;
                    break;
                }

                int cx, cz;
                grid.Coord(current, out cx, out cz);

                float h = Heuristic(cx, cz, goalX, goalZ);
                if (h < bestHeuristic)
                {
                    bestHeuristic = h;
                    bestIndex = current;
                }

                if (expanded >= MaxExpandedNodes) break;

                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;

                        int nx = cx + dx;
                        int nz = cz + dz;
                        if (!grid.IsWalkable(nx, nz)) continue;

                        // No diagonal squeezes between two blocked cells.
                        if (dx != 0 && dz != 0)
                        {
                            if (!grid.IsWalkable(cx + dx, cz) || !grid.IsWalkable(cx, cz + dz)) continue;
                        }

                        int neighbour = grid.Index(nx, nz);
                        if (visitStamp[neighbour] != currentSearch)
                        {
                            visitStamp[neighbour] = currentSearch;
                            state[neighbour] = 0;
                            gScore[neighbour] = float.MaxValue;
                            cameFrom[neighbour] = -1;
                        }

                        if (state[neighbour] == 2) continue;

                        float step = dx != 0 && dz != 0 ? 1.41421356f : 1f;
                        float tentative = gScore[current] + step * grid.CostAt(nx, nz);

                        if (tentative >= gScore[neighbour]) continue;

                        cameFrom[neighbour] = current;
                        gScore[neighbour] = tentative;
                        fScore[neighbour] = tentative + Heuristic(nx, nz, goalX, goalZ);
                        state[neighbour] = 1;
                        HeapPush(neighbour);
                    }
                }
            }

            LastExpandedNodes = expanded;

            // Unreachable goal: walk as far as the closest point we managed to reach.
            int endIndex = found ? goalIndex : bestIndex;
            if (endIndex == startIndex) return false;

            Reconstruct(grid, endIndex, startIndex);

            // The exact goal is replaced by the requested point so units stop where the player
            // clicked instead of the centre of the last cell.
            if (found && raw.Count > 0) raw[raw.Count - 1] = new Vector3(goal.x, 0f, goal.z);

            Smooth(grid, start, raw, outPath);

            LastPathLength = outPath.Count;
            return outPath.Count > 0;
        }

        void BeginSearch(NavGrid grid)
        {
            currentSearch++;
            heapCount = 0;

            if (currentSearch == int.MaxValue)
            {
                // Very long session: reset stamps once rather than overflowing.
                currentSearch = 1;
                for (int i = 0; i < visitStamp.Length; i++) visitStamp[i] = 0;
            }

            if (visitStamp.Length < grid.CellCount) EnsureCapacity(grid.CellCount);
        }

        void Reconstruct(NavGrid grid, int endIndex, int startIndex)
        {
            raw.Clear();

            int node = endIndex;
            int guard = 0;
            while (node != -1 && node != startIndex && guard++ < 100000)
            {
                int x, z;
                grid.Coord(node, out x, out z);
                raw.Add(grid.CellCenter(x, z));
                node = cameFrom[node];
            }

            raw.Reverse();
        }

        /// <summary>Removes intermediate points that a straight line already covers.</summary>
        public void Smooth(NavGrid grid, Vector3 start, List<Vector3> points, List<Vector3> output)
        {
            output.Clear();
            if (points.Count == 0) return;

            Vector3 anchor = new Vector3(start.x, 0f, start.z);
            int index = 0;

            while (index < points.Count)
            {
                // Furthest point still reachable in a straight line from the anchor.
                int furthest = index;
                for (int probe = points.Count - 1; probe > index; probe--)
                {
                    if (HasLineOfSight(grid, anchor, points[probe]))
                    {
                        furthest = probe;
                        break;
                    }
                }

                output.Add(points[furthest]);
                anchor = points[furthest];
                index = furthest + 1;
            }
        }

        /// <summary>True when a straight line between two world points crosses only walkable cells.</summary>
        public bool HasLineOfSight(NavGrid grid, Vector3 from, Vector3 to)
        {
            if (grid == null) return false;

            float dx = to.x - from.x;
            float dz = to.z - from.z;
            float distance = Mathf.Sqrt(dx * dx + dz * dz);
            if (distance < 0.001f) return true;

            float step = grid.CellSize * 0.45f;
            int samples = Mathf.CeilToInt(distance / step);

            for (int i = 1; i <= samples; i++)
            {
                float t = (float)i / samples;
                Vector3 p = new Vector3(from.x + dx * t, 0f, from.z + dz * t);
                if (!grid.IsWalkableWorld(p)) return false;
            }

            return true;
        }

        static float Heuristic(int x, int z, int goalX, int goalZ)
        {
            int dx = Mathf.Abs(x - goalX);
            int dz = Mathf.Abs(z - goalZ);
            int min = Mathf.Min(dx, dz);
            int max = Mathf.Max(dx, dz);
            // Octile distance: admissible for 8-way movement.
            return (max - min) + 1.41421356f * min;
        }

        // ------------------------------------------------------------- heap

        void HeapPush(int node)
        {
            if (heapCount >= heap.Length) return;

            int i = heapCount++;
            heap[i] = node;

            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (fScore[heap[parent]] <= fScore[heap[i]]) break;
                int temp = heap[parent];
                heap[parent] = heap[i];
                heap[i] = temp;
                i = parent;
            }
        }

        int HeapPop()
        {
            int top = heap[0];
            heapCount--;

            if (heapCount > 0)
            {
                heap[0] = heap[heapCount];
                int i = 0;

                while (true)
                {
                    int left = (i << 1) + 1;
                    int right = left + 1;
                    int smallest = i;

                    if (left < heapCount && fScore[heap[left]] < fScore[heap[smallest]]) smallest = left;
                    if (right < heapCount && fScore[heap[right]] < fScore[heap[smallest]]) smallest = right;
                    if (smallest == i) break;

                    int temp = heap[i];
                    heap[i] = heap[smallest];
                    heap[smallest] = temp;
                    i = smallest;
                }
            }

            return top;
        }
    }
}
