using UnityEngine;

namespace Beatitude.Gameplay.Camera
{
    /// <summary>
    /// Trauma-based camera shake model (shake magnitude = trauma²).
    /// Produces snappy, non-nauseating tactile feedback on wall collisions and respects ReducedMotion.
    /// </summary>
    public sealed class CameraShake
    {
        private readonly float _maxOffset;
        private readonly float _decayPerSecond;
        private float _trauma;
        private float _seedTime;

        /// <summary>Gets the current trauma level in [0, 1].</summary>
        public float Trauma => _trauma;

        /// <summary>Gets the current quadratic shake intensity (Trauma²).</summary>
        public float ShakeIntensity => _trauma * _trauma;

        public CameraShake(float maxOffset = 0.28f, float decayPerSecond = 1.6f)
        {
            _maxOffset = Mathf.Max(0f, maxOffset);
            _decayPerSecond = Mathf.Max(0.1f, decayPerSecond);
        }

        /// <summary>
        /// Adds trauma in [0, 1] to the current shake state.
        /// </summary>
        public void AddTrauma(float amount, bool reducedMotion = false)
        {
            if (reducedMotion || amount <= 0f)
            {
                return;
            }

            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        /// <summary>
        /// Advances trauma decay by <paramref name="deltaTime"/> and returns the world-space XY shake offset.
        /// </summary>
        public Vector3 SampleOffset(float deltaTime)
        {
            if (_trauma <= 0.0001f || deltaTime <= 0f)
            {
                _trauma = 0f;
                return Vector3.zero;
            }

            _seedTime += deltaTime * 25f;
            float intensity = ShakeIntensity * _maxOffset;
            float offsetX = (Mathf.PerlinNoise(_seedTime, 0f) * 2f - 1f) * intensity;
            float offsetY = (Mathf.PerlinNoise(0f, _seedTime) * 2f - 1f) * intensity;

            _trauma = Mathf.MoveTowards(_trauma, 0f, _decayPerSecond * deltaTime);
            return new Vector3(offsetX, offsetY, 0f);
        }

        /// <summary>Immediately zeroes all camera trauma.</summary>
        public void Reset() => _trauma = 0f;
    }
}
