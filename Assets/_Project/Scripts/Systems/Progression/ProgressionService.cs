using System;
using System.Threading.Tasks;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Save;
using MessagePipe;

namespace Beatitude.Systems.Progression
{
    /// <summary>
    /// Production implementation of <see cref="IProgressionService"/> backed by <see cref="ISaveService"/>
    /// and <see cref="BiomeProgressionTree"/>. Publishes <see cref="LevelUnlockedEvent"/> and <see cref="BiomeUnlockedEvent"/>.
    /// </summary>
    public sealed class ProgressionService : IProgressionService
    {
        private readonly ISaveService _saveService;
        private readonly BiomeProgressionTree _progressionTree;
        private readonly IPublisher<LevelUnlockedEvent> _levelUnlockedPublisher;
        private readonly IPublisher<BiomeUnlockedEvent> _biomeUnlockedPublisher;

        private int _currentLevel;
        private int _highestUnlockedLevel;

        /// <inheritdoc />
        public int CurrentLevel => _currentLevel;

        /// <inheritdoc />
        public int HighestUnlockedLevel => _highestUnlockedLevel;

        /// <summary>Gets the biome progression tree used by this service.</summary>
        public BiomeProgressionTree ProgressionTree => _progressionTree;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProgressionService"/> class.
        /// </summary>
        public ProgressionService(
            ISaveService saveService,
            BiomeProgressionTree progressionTree = null,
            IPublisher<LevelUnlockedEvent> levelUnlockedPublisher = null,
            IPublisher<BiomeUnlockedEvent> biomeUnlockedPublisher = null)
        {
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _progressionTree = progressionTree ?? new BiomeProgressionTree();
            _levelUnlockedPublisher = levelUnlockedPublisher;
            _biomeUnlockedPublisher = biomeUnlockedPublisher;
        }

        /// <inheritdoc />
        public bool IsLevelUnlocked(int levelIndex)
        {
            return levelIndex >= 0 && levelIndex <= _highestUnlockedLevel;
        }

        /// <inheritdoc />
        public void UnlockLevel(int levelIndex)
        {
            if (levelIndex <= _highestUnlockedLevel)
            {
                return;
            }

            int previousHighest = _highestUnlockedLevel;
            _highestUnlockedLevel = levelIndex;
            _saveService.CurrentData.Progression.HighestUnlockedLevel = _highestUnlockedLevel;

            _levelUnlockedPublisher?.Publish(new LevelUnlockedEvent { LevelIndex = levelIndex });

            // Check if any new biomes crossed their unlock threshold
            foreach (var unlock in _progressionTree.Unlocks)
            {
                if (previousHighest < unlock.RequiredHighestLevel &&
                    _highestUnlockedLevel >= unlock.RequiredHighestLevel)
                {
                    if (!_saveService.CurrentData.Progression.UnlockedBiomes.Contains(unlock.BiomeIndex))
                    {
                        _saveService.CurrentData.Progression.UnlockedBiomes.Add(unlock.BiomeIndex);
                    }

                    _biomeUnlockedPublisher?.Publish(new BiomeUnlockedEvent
                    {
                        BiomeIndex = unlock.BiomeIndex,
                        BiomeName = unlock.BiomeName
                    });
                }
            }
        }

        /// <inheritdoc />
        public void RecordLevelCompletion(int levelIndex, float score, float timeSeconds)
        {
            var prog = _saveService.CurrentData.Progression;

            if (!prog.LevelBestScores.TryGetValue(levelIndex, out float bestScore) || score > bestScore)
            {
                prog.LevelBestScores[levelIndex] = score;
            }

            if (!prog.LevelBestTimes.TryGetValue(levelIndex, out float bestTime) ||
                bestTime <= 0f ||
                timeSeconds < bestTime)
            {
                prog.LevelBestTimes[levelIndex] = timeSeconds;
            }

            var stats = _saveService.CurrentData.Analytics;
            if (stats.AnalyticsConsentGranted)
            {
                stats.TotalMazesCompleted++;
                stats.TotalPlayTimeSeconds += Math.Max(0f, timeSeconds);
            }

            _currentLevel = levelIndex + 1;
            prog.CurrentLevel = _currentLevel;

            UnlockLevel(levelIndex + 1);
        }

        /// <inheritdoc />
        public async Task LoadAsync()
        {
            await _saveService.LoadAsync();
            ApplyLoadedData();
        }

        public void ApplyLoadedData()
        {
            var prog = _saveService.CurrentData.Progression;
            _currentLevel = prog.CurrentLevel;
            _highestUnlockedLevel = prog.HighestUnlockedLevel;
        }

        /// <inheritdoc />
        public async Task SaveAsync()
        {
            await _saveService.SaveAsync();
        }
    }
}
