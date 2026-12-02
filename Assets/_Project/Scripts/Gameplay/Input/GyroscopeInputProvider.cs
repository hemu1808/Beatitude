using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Reads the device gyroscope via Unity Input System's <see cref="AttitudeSensor"/>.
    /// Applies reference calibration, gimbal-lock-free vector projection tilt extraction,
    /// EMA low-pass filtering, continuous radial dead-zone remapping, and a non-linear
    /// ease-in precision sensitivity curve.
    /// </summary>
    public sealed class GyroscopeInputProvider : IMotionInputProvider, IDisposable
    {
        private readonly GyroCalibrator _calibrator;
        private readonly SensorSmoothingFilter _filter;
        private readonly SensorSettings _settings;
        private bool _isEnabled;
        private AttitudeSensor _ownedSensor;

        public GyroscopeInputProvider(
            GyroCalibrator calibrator,
            SensorSmoothingFilter filter,
            SensorSettings settings)
        {
            _calibrator = calibrator ?? throw new ArgumentNullException(nameof(calibrator));
            _filter = filter ?? throw new ArgumentNullException(nameof(filter));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsAvailable => AttitudeSensor.current != null;
        public string DisplayName => "Gyroscope";
        public int Priority => 100;
        public bool IsEnabled => _isEnabled;

        public void Enable()
        {
            var sensor = AttitudeSensor.current;
            if (sensor != null && !sensor.enabled)
            {
                InputSystem.EnableDevice(sensor);
                _ownedSensor = sensor;
            }

            _filter.Reset();
            _isEnabled = true;
        }

        public void Disable()
        {
            if (_ownedSensor != null && _ownedSensor.added) InputSystem.DisableDevice(_ownedSensor);
            _ownedSensor = null;
            _isEnabled = false;
        }

        /// <summary>Disposes this input provider and disables active sensor polling.</summary>
        public void Dispose()
        {
            Disable();
        }

        public Vector2 GetTiltVector()
        {
            if (!_isEnabled || AttitudeSensor.current == null)
            {
                return Vector2.zero;
            }

            Quaternion rawAttitude = AttitudeSensor.current.attitude.ReadValue();
            return ProcessAttitudeSample(rawAttitude);
        }

        /// <summary>
        /// Processes a raw attitude quaternion through calibration, gimbal-lock-free tilt extraction,
        /// smoothing, radial dead zone, and precision curve mapping.
        /// Exposed for deterministic EditMode testing without requiring a physical AttitudeSensor.
        /// </summary>
        public Vector2 ProcessAttitudeSample(Quaternion rawAttitude)
        {
            // 1. Apply calibration offset relative to neutral reference orientation
            Quaternion calibrated = _calibrator.ApplyCalibration(rawAttitude);

            // 2. Gimbal-lock-free tilt extraction by projecting the calibrated Up vector
            Vector3 up = calibrated * Vector3.up;
            float rollDegrees = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            float pitchDegrees = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg;

            // 3. Normalize by configured max tilt angle
            float maxAngle = Mathf.Max(5f, _settings.MaxTiltAngleDegrees);
            var rawTilt = new Vector2(
                Mathf.Clamp(rollDegrees / maxAngle, -1f, 1f),
                Mathf.Clamp(pitchDegrees / maxAngle, -1f, 1f));

            // 4. Apply EMA low-pass smoothing filter
            Vector2 smoothed = _filter.Filter(rawTilt);

            // 5. Apply continuous radial dead zone
            Vector2 deadZoned = ApplyRadialDeadZone(smoothed, _settings.DeadZone);

            // 6. Apply non-linear precision response curve (surgical precision near center, full authority at edge)
            Vector2 curved = ApplyPrecisionCurve(deadZoned, _settings.ResponseCurveExponent);

            // 7. Apply user sensitivity multiplier and clamp to unit square [-1, 1]
            curved *= _settings.Sensitivity;
            return new Vector2(
                Mathf.Clamp(curved.x, -1f, 1f),
                Mathf.Clamp(curved.y, -1f, 1f));
        }

        private static Vector2 ApplyRadialDeadZone(Vector2 input, float deadZone)
        {
            float clampedDeadZone = Mathf.Clamp(deadZone, 0f, 0.95f);
            float magnitude = input.magnitude;
            if (magnitude <= clampedDeadZone)
            {
                return Vector2.zero;
            }

            float remapped = (magnitude - clampedDeadZone) / (1f - clampedDeadZone);
            return (input / magnitude) * Mathf.Clamp01(remapped);
        }

        private static Vector2 ApplyPrecisionCurve(Vector2 input, float exponent)
        {
            float mag = input.magnitude;
            if (mag <= 0.0001f)
            {
                return Vector2.zero;
            }

            float safeExp = Mathf.Clamp(exponent, 1.0f, 2.5f);
            float curvedMag = Mathf.Pow(mag, safeExp);
            return (input / mag) * curvedMag;
        }
    }
}
