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
        private readonly MotionFreshness _fresh = new MotionFreshness();
        private bool _isEnabled;
        private Sensor _ownedSensor;

        // Reference gravity when calibrated (device held flat face-up: 0, 0, -1)
        private Vector3 _referenceGravity = new Vector3(0f, 0f, -1f);
        public bool IsCalibrated { get; private set; }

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
            Sensor sensor = GravitySensor.current != null ? (Sensor)GravitySensor.current : Accelerometer.current;
            if (sensor != null && !sensor.enabled)
            {
                InputSystem.EnableDevice(sensor);
                _ownedSensor = sensor;
            }
            _fresh.Reset(sensor?.lastUpdateTime ?? 0);
            _filter.Reset();
            _isEnabled = true;
        }

        public void ResetCalibration()
        {
            IsCalibrated = false;
            _referenceGravity = Vector3.back;
            _filter.Reset();
        }

        public void Disable()
        {
            if (_ownedSensor != null && _ownedSensor.added) InputSystem.DisableDevice(_ownedSensor);
            _ownedSensor = null;
            _isEnabled = false;
        }

        /// <summary>Calibrates using current gravity reading as the neutral position.</summary>
        public bool Calibrate()
        {
            var sensor = (Sensor)GravitySensor.current ?? Accelerometer.current;
            if (sensor == null || !_fresh.Accept(sensor.lastUpdateTime, Time.realtimeSinceStartupAsDouble)) return false;
            Vector3 gravity = ReadGravity();
            if (gravity.sqrMagnitude > 0.01f)
            {
                _referenceGravity = gravity.normalized;
                IsCalibrated = true;
                _filter.Reset();
                return true;
            }
            return false;
        }

        public Vector2 GetTiltVector()
        {
            var sensor = (Sensor)GravitySensor.current ?? Accelerometer.current;
            if (!_isEnabled || sensor == null || !sensor.enabled ||
                !_fresh.Accept(sensor.lastUpdateTime, Time.realtimeSinceStartupAsDouble))
            {
                _filter.Reset();
                return Vector2.zero;
            }

            return ProcessGravitySample(ReadGravity());
        }

        public Vector2 ProcessGravitySample(Vector3 gravity)
        {
            float magnitude = gravity.sqrMagnitude;
            if (!(magnitude >= .01f) || float.IsInfinity(magnitude))
            {
                _filter.Reset();
                return Vector2.zero;
            }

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
            return _settings.ApplyTilt(smoothed, gyro: false);
        }

        private static Vector3 ReadGravity()
        {
            if (GravitySensor.current != null && GravitySensor.current.enabled)
                return GravitySensor.current.gravity.ReadValue();
            if (Accelerometer.current != null && Accelerometer.current.enabled)
                return Accelerometer.current.acceleration.ReadValue();
            return Vector3.zero;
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
