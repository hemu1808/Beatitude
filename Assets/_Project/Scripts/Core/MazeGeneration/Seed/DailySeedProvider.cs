using System;

namespace Beatitude.Core.MazeGeneration.Seed
{
    /// <summary>
    /// Date-based daily challenge seed provider.
    /// </summary>
    public sealed class DailySeedProvider
    {
        /// <summary>
        /// Gets a deterministic seed for the given UTC date (ignoring time).
        /// </summary>
        public int GetDailySeed(DateTime utcDate)
        {
            string dateString = utcDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return MazeSeedGenerator.FromString(dateString);
        }

        /// <summary>
        /// Gets the seed for today's daily challenge.
        /// </summary>
        public int GetTodaySeed()
        {
            return GetDailySeed(DateTime.UtcNow);
        }

        /// <summary>
        /// Checks if a given seed matches the daily challenge seed for a specific date.
        /// </summary>
        public bool IsSameDailyChallenge(int seed, DateTime utcDate)
        {
            return seed == GetDailySeed(utcDate);
        }
    }
}
