using System;
using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Pathfinding
{
    /// <summary>
    /// Enterprise-grade A* pathfinder over <see cref="MazeGrid"/>.
    /// Uses a custom array-backed binary min-heap (<c>O(log N)</c> push/pop), flat 1D index lookup tables
    /// instead of dictionary hashing in the hot loop, and cross-product heuristic tie-breaking for natural paths.
    /// Pure C# — zero UnityEngine dependencies.
    /// </summary>
    public sealed class AStarPathfinder : IPathfinder
    {
        private const float TieBreakerWeight = 0.001f;

        /// <inheritdoc />
        public Option<IReadOnlyList<MazeCell>> FindPath(MazeGrid grid, MazeCell start, MazeCell goal)
        {
            if (grid == null)
            {
                return Option<IReadOnlyList<MazeCell>>.None;
            }

            if (grid.GetCell(start.X, start.Y).IsNone || grid.GetCell(goal.X, goal.Y).IsNone)
            {
                return Option<IReadOnlyList<MazeCell>>.None;
            }

            if (start == goal)
            {
                return Option<IReadOnlyList<MazeCell>>.Some(new List<MazeCell> { start });
            }

            int width = grid.Width;
            int totalCells = width * grid.Height;

            // Flat arrays indexed by (y * width + x) avoid Dictionary<MazeCell, ...> boxing/hashing overhead
            float[] gScore = new float[totalCells];
            int[] cameFrom = new int[totalCells];
            bool[] closed = new bool[totalCells];

            for (int i = 0; i < totalCells; i++)
            {
                gScore[i] = float.PositiveInfinity;
                cameFrom[i] = -1;
            }

            int startIdx = ToIndex(start.X, start.Y, width);
            int goalIdx = ToIndex(goal.X, goal.Y, width);

            gScore[startIdx] = 0f;

            var openHeap = new MinHeap(Math.Max(16, totalCells / 2));
            openHeap.Push(new PathNode(start, 0f, ComputeHeuristic(start, start, goal, totalCells)));

            while (openHeap.Count > 0)
            {
                PathNode current = openHeap.Pop();
                int currentIdx = ToIndex(current.Cell.X, current.Cell.Y, width);

                if (currentIdx == goalIdx)
                {
                    return Option<IReadOnlyList<MazeCell>>.Some(ReconstructPath(cameFrom, startIdx, goalIdx, width));
                }

                if (closed[currentIdx])
                {
                    continue;
                }

                closed[currentIdx] = true;

                var neighbors = grid.GetConnectedNeighbors(current.Cell);
                for (int i = 0; i < neighbors.Count; i++)
                {
                    MazeCell neighbor = neighbors[i].neighbor;
                    int neighborIdx = ToIndex(neighbor.X, neighbor.Y, width);

                    if (closed[neighborIdx])
                    {
                        continue;
                    }

                    float tentativeG = gScore[currentIdx] + 1f;
                    if (tentativeG < gScore[neighborIdx])
                    {
                        cameFrom[neighborIdx] = currentIdx;
                        gScore[neighborIdx] = tentativeG;
                        float h = ComputeHeuristic(neighbor, start, goal, totalCells);
                        openHeap.Push(new PathNode(neighbor, tentativeG, h));
                    }
                }
            }

            return Option<IReadOnlyList<MazeCell>>.None;
        }

        private static int ToIndex(int x, int y, int width) => (y * width) + x;

        private static MazeCell FromIndex(int index, int width)
        {
            int y = index / width;
            int x = index - (y * width);
            return new MazeCell(x, y);
        }

        /// <summary>
        /// Computes Manhattan distance plus a normalized vector cross-product tie-breaker strictly bounded in [0, 0.001)
        /// so A* remains admissible on arbitrarily large grids while preferring paths aligned with the start-to-goal vector.
        /// </summary>
        private static float ComputeHeuristic(MazeCell current, MazeCell start, MazeCell goal, int totalCells)
        {
            float manhattan = Math.Abs(current.X - goal.X) + Math.Abs(current.Y - goal.Y);

            int dx1 = current.X - goal.X;
            int dy1 = current.Y - goal.Y;
            int dx2 = start.X - goal.X;
            int dy2 = start.Y - goal.Y;
            int cross = Math.Abs((dx1 * dy2) - (dx2 * dy1));
            float normalizedCross = cross / (float)Math.Max(1, totalCells + 1);

            return manhattan + (normalizedCross * TieBreakerWeight);
        }

        private static IReadOnlyList<MazeCell> ReconstructPath(int[] cameFrom, int startIdx, int goalIdx, int width)
        {
            var path = new List<MazeCell>(32);
            int curr = goalIdx;
            while (curr != -1)
            {
                path.Add(FromIndex(curr, width));
                if (curr == startIdx)
                {
                    break;
                }

                curr = cameFrom[curr];
            }

            path.Reverse();
            return path;
        }

        /// <summary>
        /// Array-backed binary min-heap providing O(log N) insertion and extraction for <see cref="PathNode"/>.
        /// </summary>
        private sealed class MinHeap
        {
            private PathNode[] _items;
            private int _count;

            public int Count => _count;

            public MinHeap(int capacity)
            {
                _items = new PathNode[Math.Max(8, capacity)];
            }

            public void Push(PathNode node)
            {
                if (_count == _items.Length)
                {
                    Array.Resize(ref _items, _items.Length * 2);
                }

                int index = _count++;
                _items[index] = node;
                SiftUp(index);
            }

            public PathNode Pop()
            {
                PathNode root = _items[0];
                _count--;
                if (_count > 0)
                {
                    _items[0] = _items[_count];
                    SiftDown(0);
                }

                return root;
            }

            private void SiftUp(int index)
            {
                PathNode item = _items[index];
                while (index > 0)
                {
                    int parentIndex = (index - 1) >> 1;
                    PathNode parent = _items[parentIndex];
                    if (item.CompareTo(parent) >= 0)
                    {
                        break;
                    }

                    _items[index] = parent;
                    index = parentIndex;
                }

                _items[index] = item;
            }

            private void SiftDown(int index)
            {
                PathNode item = _items[index];
                int half = _count >> 1;
                while (index < half)
                {
                    int left = (index << 1) + 1;
                    int right = left + 1;
                    int smallest = left;

                    if (right < _count && _items[right].CompareTo(_items[left]) < 0)
                    {
                        smallest = right;
                    }

                    if (item.CompareTo(_items[smallest]) <= 0)
                    {
                        break;
                    }

                    _items[index] = _items[smallest];
                    index = smallest;
                }

                _items[index] = item;
            }
        }
    }
}
