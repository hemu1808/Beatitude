using System;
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
            var path = _solver.Solve(grid).GetOrElse(null);
            int optimalPathLength = path?.Count ?? 0;
            int count = grid.CellCount;
            int width = grid.Width;

            // Seed one breadth-first search from the entire solution. The first visit
            // is the distance to the nearest path cell, even for mazes with loops.
            Span<int> work = count <= 400 ? stackalloc int[count * 2] : new int[checked(count * 2)];
            var distance = work.Slice(0, count);
            var queue = work.Slice(count);
            distance.Fill(-1);
            int head = 0, tail = 0;
            for (int i = 0; i < optimalPathLength; i++)
            {
                int index = path[i].Y * width + path[i].X;
                distance[index] = 0;
                queue[tail++] = index;
            }
            while (head < tail)
            {
                int index = queue[head++];
                var cell = new MazeCell(index % width, index / width);
                foreach (var direction in DirectionExtensions.All())
                {
                    if (!grid.IsConnected(cell, direction)) continue;
                    var offset = direction.ToVector();
                    int neighbor = index + offset.X + offset.Y * width;
                    if (distance[neighbor] >= 0) continue;
                    distance[neighbor] = distance[index] + 1;
                    queue[tail++] = neighbor;
                }
            }

            int deadEndCount = 0, junctionCount = 0, totalConnections = 0, longestDeadEndDepth = 0;
            // Disconnected components still contribute degrees but have no depth relative to the path.
            for (int index = 0; index < count; index++)
            {
                var cell = new MazeCell(index % width, index / width);
                int connections = 0;
                foreach (var direction in DirectionExtensions.All())
                    if (grid.IsConnected(cell, direction)) connections++;
                totalConnections += connections;
                if (connections == 1)
                {
                    deadEndCount++;
                    longestDeadEndDepth = Math.Max(longestDeadEndDepth, distance[index]);
                }
                else if (connections >= 3) junctionCount++;
            }

            float branchingFactor = count > 0 ? (float)totalConnections / count : 0f;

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

        private float Normalize(float value, float min, float max)
        {
            if (max <= min) return 0f;
            float normalized = (value - min) / (max - min);
            return MathExtensions.Clamp01(normalized);
        }
    }
}
