using System;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Scoring
{
    /// <summary>
    /// Tracks consecutive collectible pickups and smooth wall-free movement to build
    /// a score multiplier in [1.0, MaxMultiplier]. Resets on hard wall impact or decay timeout.
    /// </summary>
    public sealed class ComboMultiplier
    {
        private readonly float _maxMultiplier;
        private readonly float _stepIncrement;
        private readonly float _comboWindowSeconds;

        private float _currentMultiplier = 1.0f;
        private float _peakMultiplier = 1.0f;
        private float _timeRemainingSeconds;
        private int _streakCount;

        /// <summary>Gets the current active multiplier [1.0, MaxMultiplier].</summary>
        public float CurrentMultiplier => _currentMultiplier;

        /// <summary>Gets the highest multiplier achieved during the current session.</summary>
        public float PeakMultiplier => _peakMultiplier;

        /// <summary>Gets the current consecutive pickup/flow streak count.</summary>
        public int StreakCount => _streakCount;

        /// <summary>Gets the remaining time before the active combo expires.</summary>
        public float TimeRemainingSeconds => _timeRemainingSeconds;

        // All fields are value types. Hold an independent copy for each practice checkpoint.
        public ComboMultiplier Snapshot() => (ComboMultiplier)MemberwiseClone();

        public ComboMultiplier(
            float maxMultiplier = 3.0f,
            float stepIncrement = 0.25f,
            float comboWindowSeconds = 5.0f)
        {
            _maxMultiplier = Math.Max(1.0f, maxMultiplier);
            _stepIncrement = Math.Max(0.05f, stepIncrement);
            _comboWindowSeconds = Math.Max(0.5f, comboWindowSeconds);
        }

        /// <summary>
        /// Increments the combo streak (e.g., when collecting an orb) and refreshes the decay timer.
        /// </summary>
        public float RegisterHit()
        {
            _streakCount++;
            _timeRemainingSeconds = _comboWindowSeconds;
            _currentMultiplier = MathExtensions.Clamp(_currentMultiplier + _stepIncrement, 1.0f, _maxMultiplier);

            if (_currentMultiplier > _peakMultiplier)
            {
                _peakMultiplier = _currentMultiplier;
            }

            return _currentMultiplier;
        }

        /// <summary>
        /// Advances the combo decay timer by <paramref name="deltaTimeSeconds"/>.
        /// </summary>
        public void Tick(float deltaTimeSeconds)
        {
            if (deltaTimeSeconds <= 0f || _streakCount == 0)
            {
                return;
            }

            _timeRemainingSeconds -= deltaTimeSeconds;
            if (_timeRemainingSeconds <= 0f)
            {
                BreakCombo();
            }
        }

        /// <summary>
        /// Breaks the active combo (e.g., on a heavy wall collision or timeout), resetting current multiplier to 1.0.
        /// </summary>
        public void BreakCombo()
        {
            _streakCount = 0;
            _timeRemainingSeconds = 0f;
            _currentMultiplier = 1.0f;
        }

        /// <summary>
        /// Completely resets both current and peak multipliers for a new level.
        /// </summary>
        public void ResetAll()
        {
            BreakCombo();
            _peakMultiplier = 1.0f;
        }
    }
}
