using System;

namespace Beatitude.Core.Difficulty
{
    /// <summary>
    /// Immutable output parameters computed by <see cref="AdaptiveDifficultyEngine"/> for the next maze.
    /// </summary>
    public readonly struct DifficultySettings : IEquatable<DifficultySettings>
    {
        public int MazeWidth { get; }
        public int MazeHeight { get; }
        public string AlgorithmName { get; }
        public float TargetDifficultyScore { get; }
        public float TimeLimitSeconds { get; }
        public int CollectibleCount { get; }

        public DifficultySettings(
            int mazeWidth,
            int mazeHeight,
            string algorithmName,
            float targetDifficultyScore,
            float timeLimitSeconds,
            int collectibleCount)
        {
            MazeWidth = Math.Max(3, mazeWidth);
            MazeHeight = Math.Max(3, mazeHeight);
            AlgorithmName = algorithmName ?? "Recursive Backtracker";
            TargetDifficultyScore = targetDifficultyScore;
            TimeLimitSeconds = Math.Max(5f, timeLimitSeconds);
            CollectibleCount = Math.Max(0, collectibleCount);
        }

        public static DifficultySettings CreateDefault()
        {
            return new DifficultySettings(
                mazeWidth: 8,
                mazeHeight: 8,
                algorithmName: "Recursive Backtracker",
                targetDifficultyScore: 0.35f,
                timeLimitSeconds: 45f,
                collectibleCount: 3);
        }

        public bool Equals(DifficultySettings other)
        {
            return MazeWidth == other.MazeWidth &&
                   MazeHeight == other.MazeHeight &&
                   string.Equals(AlgorithmName, other.AlgorithmName, StringComparison.Ordinal) &&
                   QuantizeMill(TargetDifficultyScore) == QuantizeMill(other.TargetDifficultyScore);
        }

        public override bool Equals(object obj) => obj is DifficultySettings other && Equals(other);

        public override int GetHashCode()
        {
            int hash = (MazeWidth * 397) ^ MazeHeight;
            hash = (hash * 397) ^ (AlgorithmName != null ? StringComparer.Ordinal.GetHashCode(AlgorithmName) : 0);
            return (hash * 397) ^ QuantizeMill(TargetDifficultyScore);
        }

        private static int QuantizeMill(float value) => (int)Math.Round(value * 1000f);
    }

    /// <summary>
    /// Immutable summary of a player's performance on a single maze level.
    /// </summary>
    public readonly struct LevelResult
    {
        public float CompletionTimeSeconds { get; }
        public float TargetTimeSeconds { get; }
        public int Retries { get; }
        public int CollectiblesFound { get; }
        public int TotalCollectibles { get; }
        public bool Assisted { get; }

        public LevelResult(
            float completionTimeSeconds,
            float targetTimeSeconds,
            int retries,
            int collectiblesFound,
            int totalCollectibles,
            bool assisted = false)
        {
            CompletionTimeSeconds = Math.Max(0.1f, completionTimeSeconds);
            TargetTimeSeconds = Math.Max(1.0f, targetTimeSeconds);
            Retries = Math.Max(0, retries);
            CollectiblesFound = Math.Max(0, collectiblesFound);
            TotalCollectibles = Math.Max(0, totalCollectibles);
            Assisted = assisted;
        }

        public bool FoundAllCollectibles => TotalCollectibles > 0 && CollectiblesFound >= TotalCollectibles;
        public float TimeRatio => CompletionTimeSeconds / TargetTimeSeconds;
    }
}
