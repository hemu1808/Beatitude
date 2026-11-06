using System;

namespace Beatitude.Core.Scoring
{
    /// <summary>
    /// Immutable value type representing a single leaderboard score entry in the Core layer.
    /// </summary>
    public readonly struct LeaderboardEntry : IEquatable<LeaderboardEntry>, IComparable<LeaderboardEntry>
    {
        public string PlayerId { get; }
        public int LevelIndex { get; }
        public float Score { get; }
        public float CompletionTimeSeconds { get; }
        public DateTime TimestampUtc { get; }

        public LeaderboardEntry(
            string playerId,
            int levelIndex,
            float score,
            float completionTimeSeconds,
            DateTime timestampUtc)
        {
            PlayerId = playerId ?? "LocalPlayer";
            LevelIndex = levelIndex;
            Score = score;
            CompletionTimeSeconds = completionTimeSeconds;
            TimestampUtc = timestampUtc;
        }

        /// <summary>
        /// Sorts higher scores first; ties broken by faster completion time.
        /// </summary>
        public int CompareTo(LeaderboardEntry other)
        {
            int scoreCompare = other.Score.CompareTo(Score);
            if (scoreCompare != 0)
            {
                return scoreCompare;
            }

            return CompletionTimeSeconds.CompareTo(other.CompletionTimeSeconds);
        }

        public bool Equals(LeaderboardEntry other)
        {
            return string.Equals(PlayerId, other.PlayerId, StringComparison.Ordinal) &&
                   LevelIndex == other.LevelIndex &&
                   QuantizeMill(Score) == QuantizeMill(other.Score) &&
                   QuantizeMill(CompletionTimeSeconds) == QuantizeMill(other.CompletionTimeSeconds) &&
                   TimestampUtc.Equals(other.TimestampUtc);
        }

        public override bool Equals(object obj) => obj is LeaderboardEntry other && Equals(other);

        public override int GetHashCode()
        {
            int hash = PlayerId != null ? StringComparer.Ordinal.GetHashCode(PlayerId) : 0;
            hash = (hash * 397) ^ LevelIndex;
            hash = (hash * 397) ^ QuantizeMill(Score);
            hash = (hash * 397) ^ QuantizeMill(CompletionTimeSeconds);
            return (hash * 397) ^ TimestampUtc.GetHashCode();
        }

        private static int QuantizeMill(float value) => (int)Math.Round(value * 1000f);
    }
}
