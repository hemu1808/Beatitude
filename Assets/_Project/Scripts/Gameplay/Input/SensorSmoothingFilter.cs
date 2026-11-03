using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Exponential Moving Average (EMA) low-pass filter for sensor data.
    /// Removes high-frequency jitter while preserving intentional tilt.
    /// Formula: output[n] = α × input[n] + (1 - α) × output[n-1]
    /// </summary>
    /// <remarks>
    /// α controls smoothing:
    ///   α = 0.1 → very smooth, noticeable lag (slow puzzle feel)
    ///   α = 0.35 → balanced (default)
    ///   α = 0.5 → responsive
    ///   α = 0.9 → almost raw, some jitter
    /// </remarks>
    public sealed class SensorSmoothingFilter
    {
        private Vector2 _previousOutput;
        private float _alpha;
        private bool _initialized;

        public SensorSmoothingFilter(float alpha = 0.35f)
        {
            _alpha = Mathf.Clamp01(alpha);
            _previousOutput = Vector2.zero;
            _initialized = false;
        }

        /// <summary>Current smoothing alpha value.</summary>
        public float Alpha => _alpha;

        /// <summary>
        /// Applies the EMA filter to a raw input sample.
        /// On the first call after construction or reset, the raw input is used directly
        /// to avoid lerping from zero.
        /// </summary>
        public Vector2 Filter(Vector2 rawInput)
        {
            if (!_initialized)
            {
                _previousOutput = rawInput;
                _initialized = true;
                return rawInput;
            }

            var smoothed = new Vector2(
                _alpha * rawInput.x + (1f - _alpha) * _previousOutput.x,
                _alpha * rawInput.y + (1f - _alpha) * _previousOutput.y);
            _previousOutput = smoothed;
            return smoothed;
        }

        /// <summary>Updates the alpha value at runtime (e.g., from settings).</summary>
        public void SetAlpha(float alpha)
        {
            _alpha = Mathf.Clamp01(alpha);
        }

        /// <summary>Resets the filter state. Next call will initialize from the new input.</summary>
        public void Reset()
        {
            _previousOutput = Vector2.zero;
            _initialized = false;
        }
    }
}
