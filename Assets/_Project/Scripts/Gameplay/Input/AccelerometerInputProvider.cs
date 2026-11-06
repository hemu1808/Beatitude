using UnityEngine;
using UnityEngine.InputSystem;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Reads the device accelerometer via Unity Input System.
    /// Uses gravity direction to determine device tilt.
    /// Less precise than gyroscope but available on more devices.
    /// </summary>
    public sealed class AccelerometerInputProvider : IMotionInputProvider
    {
        private readonly SensorSmoothingFilter _filter;
        private readonly SensorSettings _settings;
        private bool _isEnabled;

        // Reference gravity when calibrated (device held flat face-up: 0, 0, -1)
        private Vector3 _referenceGravity = new Vector3(0f, 0f, -1f);
        private bool _isCalibrated;

        public AccelerometerInputProvider(
            SensorSmoothingFilter filter,
            SensorSettings settings)
        {
            _filter = filter;
            _settings = settings;
        }

        public bool IsAvailable => GravitySensor.current != null || Accelerometer.current != null;
        public string DisplayName => "Accelerometer";
        public int Priority => 75;
        public bool IsEnabled => _isEnabled;

        public void Enable()
        {
            if (GravitySensor.current != null)
                InputSystem.EnableDevice(GravitySensor.current);
            else if (Accelerometer.current != null)
                InputSystem.EnableDevice(Accelerometer.current);
            _filter.Reset();
            _isEnabled = true;
        }

        public void Disable()
        {
            _isEnabled = false;
        }

        /// <summary>Calibrates using current gravity reading as the neutral position.</summary>
        public void Calibrate()
        {
            Vector3 gravity = ReadGravity();
            if (gravity.sqrMagnitude > 0.01f)
            {
                _referenceGravity = gravity.normalized;
                _isCalibrated = true;
            }
        }

        public Vector2 GetTiltVector()
        {
            if (!_isEnabled) return Vector2.zero;

            Vector3 gravity = ReadGravity();
            if (gravity.sqrMagnitude < 0.01f) return Vector2.zero;

            gravity = gravity.normalized;

            // Compute tilt relative to reference (X = roll right/left, Y = pitch forward/back)
            float tiltX = gravity.x - _referenceGravity.x;
            float tiltY = gravity.y - _referenceGravity.y;

            // Normalize
            float maxAngle = _settings.MaxTiltAngleDegrees;
            float normalizer = Mathf.Sin(maxAngle * Mathf.Deg2Rad);
            if (normalizer < 0.01f) normalizer = 0.01f;

            Vector2 rawTilt = new Vector2(
                Mathf.Clamp(tiltX / normalizer, -1f, 1f),
                Mathf.Clamp(tiltY / normalizer, -1f, 1f));

            Vector2 smoothed = _filter.Filter(rawTilt);
            smoothed = ApplyDeadZone(smoothed, _settings.DeadZone);
            smoothed *= _settings.Sensitivity;
            return new Vector2(
                Mathf.Clamp(smoothed.x, -1f, 1f),
                Mathf.Clamp(smoothed.y, -1f, 1f));
        }

        private static Vector3 ReadGravity()
        {
            if (GravitySensor.current != null && GravitySensor.current.enabled)
                return GravitySensor.current.gravity.ReadValue();
            if (Accelerometer.current != null && Accelerometer.current.enabled)
                return Accelerometer.current.acceleration.ReadValue();
            return new Vector3(0f, 0f, -1f);
        }

        private static Vector2 ApplyDeadZone(Vector2 input, float deadZone)
        {
            float magnitude = input.magnitude;
            if (magnitude < deadZone) return Vector2.zero;
            float remapped = (magnitude - deadZone) / (1f - deadZone);
            return input.normalized * remapped;
        }
    }
}
