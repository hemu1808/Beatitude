using UnityEngine;

namespace Beatitude.Gameplay.Tiles
{
    /// <summary>
    /// Animates individual maze tiles with Monument Valley-inspired staggered vertical entrance
    /// and gentle harmonic pulsing for emissive tiles (Start, End, Portal).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TileAnimator : MonoBehaviour
    {
        [SerializeField] private float _revealDurationSeconds = 0.45f;
        [SerializeField] private float _revealOffsetUnits = -1.2f;
        [SerializeField] private bool _enableIdlePulse;
        [SerializeField] private float _pulseFrequency = 1.2f;
        [SerializeField] private float _pulseScaleAmplitude = 0.04f;

        private Vector3 _targetPosition;
        private Vector3 _baseScale;
        private float _revealDelaySeconds;
        private float _elapsedSeconds;
        private bool _isRevealing;

        /// <summary>Gets a value indicating whether the entrance animation has completed.</summary>
        public bool IsRevealComplete => !_isRevealing;

        private void Awake()
        {
            _targetPosition = transform.localPosition;
            _baseScale = transform.localScale;
        }

        /// <summary>
        /// Starts a staggered vertical rise entrance animation for this tile.
        /// </summary>
        /// <param name="targetLocalPosition">Final resting local position.</param>
        /// <param name="delaySeconds">Stagger delay based on Manhattan distance from start cell.</param>
        public void PlayReveal(Vector3 targetLocalPosition, float delaySeconds)
        {
            _targetPosition = targetLocalPosition;
            _revealDelaySeconds = Mathf.Max(0f, delaySeconds);
            _elapsedSeconds = 0f;
            _isRevealing = true;

            transform.localPosition = _targetPosition + new Vector3(0f, _revealOffsetUnits, 0f);
        }

        /// <summary>
        /// Advances the tile animation by <paramref name="deltaTime"/> seconds.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f) return;

            _elapsedSeconds += deltaTime;

            if (_isRevealing)
            {
                if (_elapsedSeconds < _revealDelaySeconds)
                {
                    return;
                }

                float activeTime = _elapsedSeconds - _revealDelaySeconds;
                float t = _revealDurationSeconds > 0f
                    ? Mathf.Clamp01(activeTime / _revealDurationSeconds)
                    : 1f;

                // SmoothStep for Monument Valley eased architectural settling
                float smoothT = t * t * (3f - 2f * t);
                Vector3 startPos = _targetPosition + new Vector3(0f, _revealOffsetUnits, 0f);
                transform.localPosition = Vector3.LerpUnclamped(startPos, _targetPosition, smoothT);

                if (t >= 1f)
                {
                    transform.localPosition = _targetPosition;
                    _isRevealing = false;
                }
            }
            else if (_enableIdlePulse)
            {
                float scaleOffset = Mathf.Sin(_elapsedSeconds * _pulseFrequency * Mathf.PI * 2f) * _pulseScaleAmplitude;
                transform.localScale = _baseScale * (1f + scaleOffset);
            }
        }

        private void Update()
        {
            Step(Time.deltaTime);
        }
    }
}
