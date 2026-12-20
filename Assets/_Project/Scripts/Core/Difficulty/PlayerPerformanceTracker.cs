using System.Collections.Generic;
using System.Linq;

namespace Beatitude.Core.Difficulty
{
    /// <summary>
    /// Tracks a rolling window of recent <see cref="LevelResult"/> entries to compute
    /// player skill trends for <see cref="AdaptiveDifficultyEngine"/>.
    /// </summary>
    public sealed class PlayerPerformanceTracker
    {
        private readonly Queue<LevelResult> _history = new Queue<LevelResult>();
        private readonly int _windowSize;

        /// <summary>Gets the number of recorded level results in the rolling window.</summary>
        public int Count => _history.Count;

        public PlayerPerformanceTracker(int windowSize = 5)
        {
            _windowSize = windowSize > 0 ? windowSize : 5;
        }

        /// <summary>
        /// Appends a new <see cref="LevelResult"/> to the rolling window.
        /// </summary>
        public void Record(LevelResult result)
        {
            if (_history.Count >= _windowSize)
            {
                _history.Dequeue();
            }

            _history.Enqueue(result);
        }

        /// <summary>Gets the average ratio of CompletionTime / TargetTime across the rolling window.</summary>
        public float AverageTimeRatio => _history.Count > 0
            ? _history.Average(r => r.TimeRatio)
            : 1.0f;

        /// <summary>Gets the average retry count across the rolling window.</summary>
        public float AverageRetries => _history.Count > 0
            ? (float)_history.Average(r => r.Retries)
            : 0.0f;

        /// <summary>Gets the fraction of recent levels where all collectibles were found [0, 1].</summary>
        public float FullCollectibleClearRate => _history.Count > 0
            ? (float)_history.Count(r => r.FoundAllCollectibles) / _history.Count
            : 0.0f;

        public int AssistedClears => _history.Count(result => result.Assisted);

        /// <summary>Clears all recorded performance history.</summary>
        public void Clear() => _history.Clear();
    }
}
