using System;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Difficulty
{
    /// <summary>
    /// Proportional-Derivative (PD) + Exponentially Weighted Moving Average (EWMA) Flow-State Controller.
    /// Dynamically adapts next-maze difficulty in [0.1, 1.0] based on player telemetry:
    /// - Speed mastery (<c>CompletionTime &lt; TargetTime</c>): proportional boost + streak momentum
    /// - Frustration protection (<c>CompletionTime &gt; 2x TargetTime</c> or <c>Retries &gt; 3</c>): rapid dampening
    /// - Exploration mastery (<c>FoundAllCollectibles</c>): bonus increment
    /// - Derivative damping prevents oscillating difficulty spikes between consecutive levels.
    /// Pure C# — zero UnityEngine dependencies.
    /// </summary>
    public sealed class AdaptiveDifficultyEngine : IDifficultyProvider
    {
        private const float MinDifficulty = 0.10f;
        private const float MaxDifficulty = 1.00f;
        private const float DerivativeDamping = 0.25f;
        private const float MaxStepUpPerLevel = 0.045f;
        private const float MaxStepDownPerLevel = 0.28f;

        private readonly PlayerPerformanceTracker _tracker;
        private float _normalizedDifficulty;
        private float _previousDelta;
        private int _masteryStreak;
        private DifficultySettings _currentSettings;

        /// <summary>Gets the current normalized difficulty rating in [0.1, 1.0].</summary>
        public float CurrentDifficultyScore => _normalizedDifficulty;

        /// <summary>Gets the current consecutive mastery streak count.</summary>
        public int MasteryStreak => _masteryStreak;

        /// <summary>Gets the underlying performance tracker.</summary>
        public PlayerPerformanceTracker Tracker => _tracker;

        public AdaptiveDifficultyEngine(PlayerPerformanceTracker tracker = null, float initialDifficulty = 0.35f)
        {
            _tracker = tracker ?? new PlayerPerformanceTracker();
            Restore(initialDifficulty);
        }

        public void Restore(float score)
        {
            _normalizedDifficulty = MathExtensions.Clamp(score, MinDifficulty, MaxDifficulty);
            _tracker.Clear();
            _previousDelta = 0f;
            _masteryStreak = 0;
            _currentSettings = BuildSettingsFromScore(_normalizedDifficulty);
        }

        /// <inheritdoc />
        public DifficultySettings GetNextMazeSettings()
        {
            return _currentSettings;
        }

        /// <inheritdoc />
        public void RecordLevelResult(LevelResult result)
        {
            _tracker.Record(result);

            float rawSignal = 0f;
            float timeRatio = result.TimeRatio;

            // 1. Proportional time error signal
            if (result.Assisted || result.Retries >= 2)
            {
                // A fast finish after guidance or repeated restarts is not a new speed streak.
                _masteryStreak = 0;
                if (timeRatio > 2f) rawSignal -= .08f;
                if (result.Assisted && _tracker.AssistedClears >= 2) rawSignal -= .025f;
                if (result.Retries >= 2) rawSignal -= .04f;
            }
            else if (timeRatio < 1.0f)
            {
                // Beat target time -> positive signal scaled by how fast they solved it
                float speedMargin = MathExtensions.Clamp01(1.0f - timeRatio);
                rawSignal += 0.004f + (0.041f * speedMargin);
                _masteryStreak++;
            }
            else if (timeRatio > 2.0f)
            {
                // Exceeded 2x target time -> frustration relief
                float struggleMargin = MathExtensions.Clamp01((timeRatio - 2.0f) / 2.0f);
                rawSignal -= 0.12f + (0.06f * struggleMargin);
                _masteryStreak = 0;
            }
            else
            {
                _masteryStreak = Math.Max(0, _masteryStreak - 1);
            }

            // 2. Retry penalty (anti-frustration circuit breaker)
            if (result.Retries > 3)
            {
                rawSignal -= 0.15f + Math.Min(0.10f, (result.Retries - 3) * 0.03f);
                _masteryStreak = 0;
            }

            // Exploration alone should never force bigger boards.
            if (timeRatio < .85f && result.FoundAllCollectibles && !result.Assisted && result.Retries < 2)
            {
                rawSignal += 0.003f;
            }

            // 4. Mastery streak momentum + rolling tracker trend
            if (_masteryStreak >= 3)
            {
                rawSignal += 0.004f;
            }

            if (_tracker.Count >= 2)
            {
                float trendTimeRatio = _tracker.AverageTimeRatio;
                if (_tracker.AssistedClears == 0 && trendTimeRatio < 0.85f && _tracker.FullCollectibleClearRate >= 0.5f)
                {
                    rawSignal += 0.002f;
                }
                else if (trendTimeRatio > 1.75f || _tracker.AverageRetries > 2.0f)
                {
                    rawSignal -= 0.02f;
                }
            }

            // 5. Derivative damping to prevent sawtooth oscillation: u = e - Kd * (e - e_prev)
            float dampedDelta = rawSignal - (DerivativeDamping * (rawSignal - _previousDelta));
            dampedDelta = MathExtensions.Clamp(dampedDelta, -MaxStepDownPerLevel, MaxStepUpPerLevel);

            if (result.Assisted || result.Retries >= 2) dampedDelta = Math.Min(0f, dampedDelta);
            _previousDelta = dampedDelta;
            _normalizedDifficulty = MathExtensions.Clamp(_normalizedDifficulty + dampedDelta, MinDifficulty, MaxDifficulty);
            _currentSettings = BuildSettingsFromScore(_normalizedDifficulty);
        }

        private static DifficultySettings BuildSettingsFromScore(float score)
        {
            // Scale grid size from 5x5 (score 0.1) up to 20x20 (score 1.0)
            int dimension = 5 + (int)Math.Round(((score - MinDifficulty) / (MaxDifficulty - MinDifficulty)) * 15.0);
            dimension = Math.Max(5, Math.Min(20, dimension));

            string algorithm = score switch
            {
                < 0.35f => "Recursive Backtracker",
                < 0.60f => "Prim's Algorithm",
                < 0.80f => "Kruskal's Algorithm",
                _ => "Wilson's Algorithm"
            };

            float timeLimit = Math.Max(15f, dimension * 4.5f * (1.25f - (score * 0.35f)));
            int collectibles = score < 0.4f ? 2 : (score < 0.75f ? 3 : 5);

            return new DifficultySettings(
                mazeWidth: dimension,
                mazeHeight: dimension,
                algorithmName: algorithm,
                targetDifficultyScore: score,
                timeLimitSeconds: timeLimit,
                collectibleCount: collectibles);
        }
    }
}
