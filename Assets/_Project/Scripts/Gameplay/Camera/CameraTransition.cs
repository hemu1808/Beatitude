using UnityEngine;

namespace Beatitude.Gameplay.Camera
{
    /// <summary>
    /// Smoothly interpolates camera rotation and projection parameters when transitioning
    /// between 2D top-down and 3D isometric modes or during level intro/outro sweeps.
    /// </summary>
    public sealed class CameraTransition
    {
        private Quaternion _fromRotation = Quaternion.identity;
        private Quaternion _toRotation = Quaternion.identity;
        private float _durationSeconds = 0.6f;
        private float _elapsedSeconds;
        private bool _isTransitioning;

        /// <summary>Gets a value indicating whether a transition is currently in progress.</summary>
        public bool IsTransitioning => _isTransitioning;

        /// <summary>Gets the normalized progress [0, 1] of the current transition.</summary>
        public float Progress => _durationSeconds > 0f
            ? Mathf.Clamp01(_elapsedSeconds / _durationSeconds)
            : 1f;

        /// <summary>
        /// Starts a smooth rotation transition between two orientations.
        /// </summary>
        public void BeginRotationTransition(Quaternion from, Quaternion to, float durationSeconds = 0.6f)
        {
            _fromRotation = from;
            _toRotation = to;
            _durationSeconds = Mathf.Max(0.01f, durationSeconds);
            _elapsedSeconds = 0f;
            _isTransitioning = true;
        }

        /// <summary>
        /// Advances the transition by <paramref name="deltaTime"/> and returns the interpolated rotation.
        /// </summary>
        public Quaternion Step(float deltaTime)
        {
            if (!_isTransitioning)
            {
                return _toRotation;
            }

            _elapsedSeconds += Mathf.Max(0f, deltaTime);
            float t = Progress;
            float smoothT = t * t * (3f - 2f * t);

            if (t >= 1f)
            {
                _isTransitioning = false;
                return _toRotation;
            }

            return Quaternion.Slerp(_fromRotation, _toRotation, smoothT);
        }
    }
}
