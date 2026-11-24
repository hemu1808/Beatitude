using System;
using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration.Algorithms
{
    /// <summary>
    /// Implements Randomized Kruskal's algorithm using a Disjoint Set Union (Union-Find) data structure.
    /// </summary>
    public sealed class KruskalsAlgorithm : IMazeAlgorithm
    {
        /// <inheritdoc />
        public string Name => "Randomized Kruskal's";

        /// <inheritdoc />
        public string Description => "Produces short winding paths and many dead ends, resulting in an open feel.";

        private int[] _parent = Array.Empty<int>();
        private int[] _rank = Array.Empty<int>();

        /// <inheritdoc />
        public void Generate(MazeGrid grid, SeededRandom random)
        {
            int width = grid.Width;
            int height = grid.Height;
            if (width == 0 || height == 0) return;

            int cellCount = width * height;
            _parent = new int[cellCount];
            _rank = new int[cellCount];

            for (int i = 0; i < cellCount; i++)
            {
                _parent[i] = i;
                _rank[i] = 0;
            }

            List<(MazeCell a, MazeCell b)> edges = new List<(MazeCell a, MazeCell b)>();

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var cellOpt = grid.GetCell(x, y);
                    if (cellOpt.IsNone) continue;
                    
                    MazeCell cell = cellOpt.GetOrElse(default);

                    // Add rightward edge
                    if (grid.IsInBounds(x + 1, y))
                    {
                        var rightOpt = grid.GetCell(x + 1, y);
                        if (rightOpt.IsSome) edges.Add((cell, rightOpt.GetOrElse(default)));
                    }

                    // Add upward edge
                    if (grid.IsInBounds(x, y + 1))
                    {
                        var upOpt = grid.GetCell(x, y + 1);
                        if (upOpt.IsSome) edges.Add((cell, upOpt.GetOrElse(default)));
                    }
                }
            }

            random.Shuffle(edges);

            foreach (var edge in edges)
            {
                int idA = edge.a.Y * width + edge.a.X;
                int idB = edge.b.Y * width + edge.b.X;

                if (Find(idA) != Find(idB))
                {
                    grid.Connect(edge.a, edge.b);
                    Union(idA, idB);
                }
            }
            
            // Clean up
            _parent = Array.Empty<int>();
            _rank = Array.Empty<int>();

            if (grid.StartCell.IsNone) grid.SetStart(0, 0);
            if (grid.EndCell.IsNone) grid.SetEnd(width - 1, height - 1);
        }

        private int Find(int id)
        {
            if (_parent[id] != id)
            {
                _parent[id] = Find(_parent[id]);
            }
            return _parent[id];
        }

        private void Union(int idA, int idB)
        {
            int rootA = Find(idA);
            int rootB = Find(idB);

            if (rootA != rootB)
            {
                if (_rank[rootA] < _rank[rootB])
                {
                    _parent[rootA] = rootB;
                }
                else if (_rank[rootA] > _rank[rootB])
                {
                    _parent[rootB] = rootA;
                }
                else
                {
                    _parent[rootB] = rootA;
                    _rank[rootA]++;
                }
            }
        }
    }
}
