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

            int countForLevel = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].LevelIndex != entry.LevelIndex)
                {
                    continue;
                }

                countForLevel++;
                if (countForLevel > _maxEntriesPerLevel)
                {
                    _entries.RemoveAt(i);
                    i--;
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
