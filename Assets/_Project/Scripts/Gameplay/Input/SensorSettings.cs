using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Configuration settings for sensor-based input providers.
    /// Serializable data container — injected via VContainer.
    /// </summary>
    [System.Serializable]
    public sealed class SensorSettings
    {
        /// <summary>Sensitivity multiplier [0.3, 2.0]. Default 1.0.</summary>
        public float Sensitivity { get; set; } = 1.0f;

        /// <summary>Preserve the steering direction and keep diagonals within the same speed limit.</summary>
        internal Vector2 ApplySensitivity(Vector2 tilt) => Vector2.ClampMagnitude(tilt * Sensitivity, 1f);

        /// <summary>Dead zone radius [0.0, 0.3]. Tilt below this is ignored. Default 0.05.</summary>
        public float DeadZone { get; set; } = 0.05f;

        /// <summary>Maximum tilt angle in degrees before clamping [15, 60]. Default 35.</summary>
        public float MaxTiltAngleDegrees { get; set; } = 35f;

        /// <summary>Smoothing filter alpha [0.1, 0.9]. Lower = smoother with more lag. Default 0.35.</summary>
        public float SmoothingAlpha { get; set; } = 0.35f;

        /// <summary>Non-linear precision response curve exponent [1.0 = linear, 1.35 = soft ease-in around center]. Default 1.35.</summary>
        public float ResponseCurveExponent { get; set; } = 1.35f;

        /// <summary>Number of frames to average during calibration. Default 30.</summary>
        public int CalibrationFrameCount { get; set; } = 30;
    }
}
