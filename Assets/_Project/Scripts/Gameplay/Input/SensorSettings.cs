using UnityEngine;
using Beatitude.Systems.Settings;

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

        public bool InvertTiltY { get; set; }
        public SteeringProfile TiltProfile { get; set; }
        public SteeringProfile TouchProfile { get; set; }

        internal Vector2 ApplyTouch(Vector2 input) => ApplyResponse(input, TouchProfile, 1f);
        internal Vector2 ApplyTilt(Vector2 input, bool gyro) =>
            ApplyResponse(InvertTiltY ? new Vector2(input.x, -input.y) : input, TiltProfile, gyro ? Mathf.Clamp(ResponseCurveExponent, 1f, 2.5f) : 1f);

        // Shape only the radius after dead-zone removal. Keep sensitivity and the final cap
        // common to all providers, including the unmodified keyboard path.
        private Vector2 ApplyResponse(Vector2 input, SteeringProfile profile, float classicExponent)
        {
            float exponent = profile switch
            {
                SteeringProfile.Precision => 2f,
                SteeringProfile.ShortReach => 1.65f,
                _ => classicExponent
            };
            if (exponent == 1f) return ApplySensitivity(input);
            float radius = input.magnitude;
            if (!(radius > .0001f)) return Vector2.zero;
            float reach = profile == SteeringProfile.ShortReach ? .6f : 1f;
            float response = Mathf.Pow(Mathf.Clamp01(radius / reach), exponent);
            return ApplySensitivity((input / radius) * response);
        }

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
