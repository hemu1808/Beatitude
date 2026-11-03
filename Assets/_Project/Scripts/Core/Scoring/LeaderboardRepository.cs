using System.Collections.Generic;
using System.Linq;

namespace Beatitude.Core.Scoring
{
    /// <summary>
    /// In-memory repository for sorting, filtering, and capping per-level <see cref="LeaderboardEntry"/> records.
    /// </summary>
    public sealed class LeaderboardRepository
    {
        private readonly List<LeaderboardEntry> _entries = new List<LeaderboardEntry>();
        private readonly int _maxEntriesPerLevel;

        public LeaderboardRepository(int maxEntriesPerLevel = 10)
        {
            _maxEntriesPerLevel = maxEntriesPerLevel > 0 ? maxEntriesPerLevel : 10;
        }

        /// <summary>
        /// Adds a new entry and trims the level's leaderboard to the top <c>MaxEntriesPerLevel</c> scores.
        /// </summary>
        public void AddEntry(LeaderboardEntry entry)
        {
            _entries.Add(entry);
            _entries.Sort();

            var levelEntries = _entries.Where(e => e.LevelIndex == entry.LevelIndex).ToList();
            if (levelEntries.Count > _maxEntriesPerLevel)
            {
                var toRemove = levelEntries.Skip(_maxEntriesPerLevel).ToList();
                foreach (var excess in toRemove)
                {
                    _entries.Remove(excess);
                }
            }
        }

        /// <summary>
        /// Returns the sorted top entries for <paramref name="levelIndex"/>.
        /// </summary>
        public IReadOnlyList<LeaderboardEntry> GetTopEntries(int levelIndex)
        {
            return _entries
                .Where(e => e.LevelIndex == levelIndex)
                .OrderBy(e => e)
                .ToList();
        }

        /// <summary>Clears all entries in the repository.</summary>
        public void Clear() => _entries.Clear();
    }
}
