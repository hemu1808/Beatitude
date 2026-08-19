using System.Threading.Tasks;
using Beatitude.Systems.Progression;
using UnityEngine;

namespace Beatitude.Infrastructure.Stubs
{
    /// <summary>
    /// Stub implementation of <see cref="IProgressionService"/> for development and testing.
    /// All levels are unlocked; completion is not persisted.
    /// </summary>
    public sealed class StubProgressionService : IProgressionService
    {
        /// <inheritdoc />
        public int CurrentLevel { get; private set; }

        /// <inheritdoc />
        public int HighestUnlockedLevel { get; private set; } = 99;

        /// <inheritdoc />
        public bool IsLevelUnlocked(int levelIndex) => levelIndex <= HighestUnlockedLevel;

        /// <inheritdoc />
        public void UnlockLevel(int levelIndex)
        {
            if (levelIndex > HighestUnlockedLevel)
                HighestUnlockedLevel = levelIndex;
        }

        /// <inheritdoc />
        public void RecordLevelCompletion(int levelIndex, float score, float timeSeconds)
        {
            Debug.LogWarning($"[StubProgressionService] Level {levelIndex} completed: score={score}, time={timeSeconds}s");
            CurrentLevel = levelIndex + 1;
        }

        /// <inheritdoc />
        public Task LoadAsync()
        {
            Debug.LogWarning("[StubProgressionService] LoadAsync called on stub.");
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task SaveAsync()
        {
            Debug.LogWarning("[StubProgressionService] SaveAsync called on stub.");
            return Task.CompletedTask;
        }
    }
}
