using System;
using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// Metrics representing the difficulty of a maze.
    /// </summary>
    public readonly struct DifficultyMetrics : IEquatable<DifficultyMetrics>
    {
        /// <summary>
        /// Normalized score [0.0, 1.0] where 0.0 is trivial and 1.0 is brutal.
        /// </summary>
        public float NormalizedScore { get; }
        
        /// <summary>
        /// Number of cells with exactly 1 connection.
        /// </summary>
        public int DeadEndCount { get; }
        
        /// <summary>
        /// Number of cells with 3 or more connections.
        /// </summary>
        public int JunctionCount { get; }
        
        /// <summary>
        /// Average number of connections per cell.
        /// </summary>
        public float BranchingFactor { get; }
        
        /// <summary>
        /// The depth of the deepest dead-end branch from the optimal path.
        /// </summary>
        public int LongestDeadEndDepth { get; }
        
        /// <summary>
        /// Length of the shortest path from start to end.
        /// </summary>
        public int OptimalPathLength { get; }

        public DifficultyMetrics(float normalizedScore, int deadEndCount, int junctionCount, float branchingFactor, int longestDeadEndDepth, int optimalPathLength)
        {
            NormalizedScore = normalizedScore;
            DeadEndCount = deadEndCount;
            JunctionCount = junctionCount;
            BranchingFactor = branchingFactor;
            LongestDeadEndDepth = longestDeadEndDepth;
            OptimalPathLength = optimalPathLength;
        }

        public bool Equals(DifficultyMetrics other) =>
            NormalizedScore.Equals(other.NormalizedScore) &&
            DeadEndCount == other.DeadEndCount &&
            JunctionCount == other.JunctionCount &&
            BranchingFactor.Equals(other.BranchingFactor) &&
            LongestDeadEndDepth == other.LongestDeadEndDepth &&
            OptimalPathLength == other.OptimalPathLength;

        public override bool Equals(object obj) => obj is DifficultyMetrics other && Equals(other);

        public override int GetHashCode()
        {
            int hash = NormalizedScore.GetHashCode();
            hash = (hash * 397) ^ DeadEndCount;
            hash = (hash * 397) ^ JunctionCount;
            hash = (hash * 397) ^ BranchingFactor.GetHashCode();
            hash = (hash * 397) ^ LongestDeadEndDepth;
            return (hash * 397) ^ OptimalPathLength;
        }

        public static bool operator ==(DifficultyMetrics left, DifficultyMetrics right) => left.Equals(right);
        public static bool operator !=(DifficultyMetrics left, DifficultyMetrics right) => !left.Equals(right);
    }

    /// <summary>
    /// Analyzes a generated maze and produces a difficulty score.
    /// </summary>
    public sealed class MazeDifficultyAnalyzer
    {
        private readonly MazeSolver _solver;

        public MazeDifficultyAnalyzer(MazeSolver solver)
        {
            _solver = solver ?? throw new ArgumentNullException(nameof(solver));
        }

        /// <summary>
        /// Computes difficulty metrics for the given grid.
        /// </summary>
        public DifficultyMetrics Analyze(MazeGrid grid)
        {
            int optimalPathLength = _solver.GetOptimalLength(grid);
            
            var optimalPathOpt = _solver.Solve(grid);
            var optimalPathSet = new HashSet<MazeCell>();
            optimalPathOpt.Match(
                onSome: path => {
                    foreach (var cell in path) optimalPathSet.Add(cell);
                    return 0;
                },
                onNone: () => 0
            );

            int deadEndCount = 0;
            int junctionCount = 0;
            int totalConnections = 0;
            int longestDeadEndDepth = 0;

            var allCells = grid.GetAllCells();
            var deadEnds = new List<MazeCell>();

            foreach (var cell in allCells)
            {
                int connections = grid.GetConnectedNeighbors(cell).Count;
                totalConnections += connections;

                if (connections == 1)
                {
                    deadEndCount++;
                    if (!optimalPathSet.Contains(cell))
                    {
                        deadEnds.Add(cell);
                    }
                }
                else if (connections >= 3)
                {
                    junctionCount++;
                }
            }

            float branchingFactor = grid.CellCount > 0 ? (float)totalConnections / grid.CellCount : 0f;

            foreach (var deadEnd in deadEnds)
            {
                int depth = CalculateDeadEndDepth(grid, deadEnd, optimalPathSet);
                if (depth > longestDeadEndDepth)
                {
                    longestDeadEndDepth = depth;
                }
            }

            float score1 = Normalize(optimalPathLength, grid.CellCount * 0.2f, grid.CellCount * 0.8f);
            float score2 = Normalize(deadEndCount, 0, grid.CellCount * 0.4f);
            float score3 = Normalize(longestDeadEndDepth, 0, grid.Width + grid.Height);
            float score4 = Normalize(junctionCount, 0, grid.CellCount * 0.3f);
            float score5 = 1.0f - Normalize(branchingFactor, 1.0f, 3.0f);

            float normalizedScore = 0.30f * score1 +
                                    0.25f * score2 +
                                    0.20f * score3 +
                                    0.15f * score4 +
                                    0.10f * score5;

            normalizedScore = MathExtensions.Clamp01(normalizedScore);

            return new DifficultyMetrics(normalizedScore, deadEndCount, junctionCount, branchingFactor, longestDeadEndDepth, optimalPathLength);
        }

        private int CalculateDeadEndDepth(MazeGrid grid, MazeCell deadEnd, HashSet<MazeCell> optimalPathSet)
        {
            if (optimalPathSet.Count == 0) return 0;
            
            var queue = new Queue<(MazeCell cell, int depth)>();
            var visited = new HashSet<MazeCell>();

            queue.Enqueue((deadEnd, 0));
            visited.Add(deadEnd);

            while (queue.Count > 0)
            {
                var currentItem = queue.Dequeue();
                var current = currentItem.cell;
                var depth = currentItem.depth;

                if (optimalPathSet.Contains(current))
                {
                    return depth;
                }

                var neighbors = grid.GetConnectedNeighbors(current);
                foreach (var tuple in neighbors)
                {
                    if (!visited.Contains(tuple.neighbor))
                    {
                        visited.Add(tuple.neighbor);
                        queue.Enqueue((tuple.neighbor, depth + 1));
                    }
                }
            }

            return 0;
        }

        private float Normalize(float value, float min, float max)
        {
            if (max <= min) return 0f;
            float normalized = (value - min) / (max - min);
            return MathExtensions.Clamp01(normalized);
        }
    }
}
