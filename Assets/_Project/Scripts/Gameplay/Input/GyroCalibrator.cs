using UnityEngine;
using System.Collections.Generic;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Stores a reference device orientation as the 'neutral' tilt position.
    /// All subsequent gyroscope readings are computed relative to this reference.
    /// Without calibration, gyro-based games feel broken because every device
    /// is held at a different angle.
    /// </summary>
    /// <remarks>
    /// Calibration flow:
    /// 1. UI shows "Hold your device steady and tap"
    /// 2. StartCalibration() begins collecting frames
    /// 3. Each frame, call AddCalibrationSample(attitude)
    /// 4. After CalibrationFrameCount samples, call FinishCalibration()
    /// 5. IsCalibrated becomes true
    /// </remarks>
    public sealed class GyroCalibrator
    {
        private Quaternion _referenceAttitude = Quaternion.identity;
        private Quaternion _inverseReference = Quaternion.identity;
        private readonly List<Quaternion> _samples = new List<Quaternion>();
        private readonly int _requiredSamples;
        private bool _isCollecting;
        internal int Revision { get; private set; }

        internal static bool IsUsable(Quaternion attitude)
        {
            float lengthSquared = Quaternion.Dot(attitude, attitude);
            return lengthSquared > 0.5f && lengthSquared < 1.5f;
        }

        /// <summary>Whether calibration has been completed.</summary>
        public bool IsCalibrated { get; private set; }

        /// <summary>Whether the calibrator is currently collecting samples.</summary>
        public bool IsCollecting => _isCollecting;

        /// <summary>Progress of calibration [0.0, 1.0].</summary>
        public float Progress => _requiredSamples > 0
            ? Mathf.Clamp01((float)_samples.Count / _requiredSamples)
            : 0f;

        /// <summary>The stored reference attitude (read-only, for debug display).</summary>
        public Quaternion ReferenceAttitude => _referenceAttitude;

        public GyroCalibrator(int requiredSamples = 30)
        {
            _requiredSamples = Mathf.Max(1, requiredSamples);
        }

        /// <summary>Begins the calibration collection process.</summary>
        public void StartCalibration()
        {
            _samples.Clear();
            _isCollecting = true;
        }

        /// <summary>Discard a partial sample set and retain the last completed reference.</summary>
        public void CancelSampling()
        {
            _samples.Clear();
            _isCollecting = false;
        }

        /// <summary>
        /// Adds a single attitude sample during calibration.
        /// Call this each frame while IsCollecting is true.
        /// </summary>
        /// <returns>True if enough samples have been collected (ready to finish).</returns>
        public bool AddCalibrationSample(Quaternion attitude)
        {
            if (!_isCollecting) return false;

            // A newly enabled sensor can report a zero quaternion before its first reading.
            if (!IsUsable(attitude)) return false;
            _samples.Add(attitude);
            return _samples.Count >= _requiredSamples;
        }

        /// <summary>
        /// Completes calibration by averaging up to ten recent samples.
        /// After this call, IsCalibrated is true and ApplyCalibration works.
        /// </summary>
        public void FinishCalibration()
        {
            if (_samples.Count == 0)
            {
                _isCollecting = false;
                return;
            }

            // Use the average of the last few samples for stability
            int averageCount = Mathf.Min(_samples.Count, 10);
            var sum = Vector4.zero;
            for (int i = _samples.Count - averageCount; i < _samples.Count; i++)
            {
                var q = _samples[i];
                // Ensure quaternion consistency (flip if needed for proper averaging)
                var qv = new Vector4(q.x, q.y, q.z, q.w);
                if (i > _samples.Count - averageCount && Vector4.Dot(sum, qv) < 0)
                {
                    qv = -qv;
                }
                sum += qv;
            }
            sum /= averageCount;
            CalibrateImmediate(new Quaternion(sum.x, sum.y, sum.z, sum.w).normalized);
        }

        /// <summary>
        /// Applies calibration offset to a raw attitude quaternion.
        /// Returns the attitude relative to the calibrated 'neutral' position.
        /// </summary>
        public Quaternion ApplyCalibration(Quaternion rawAttitude)
        {
            if (!IsCalibrated) return rawAttitude;
            return _inverseReference * rawAttitude;
        }

        /// <summary>
        /// Immediately calibrates using the given attitude as the reference.
        /// Skips the multi-frame collection process.
        /// Useful for quick recalibration or testing.
        /// </summary>
        public void CalibrateImmediate(Quaternion attitude)
        {
            if (!IsUsable(attitude)) return;
            var q = attitude.normalized;
            _referenceAttitude = q;
            // The inverse of a unit quaternion is its conjugate.
            _inverseReference = new Quaternion(-q.x, -q.y, -q.z, q.w);
            Revision++;
            IsCalibrated = true;
            _isCollecting = false;
            _samples.Clear();
        }

        /// <summary>Resets calibration state. IsCalibrated becomes false.</summary>
        public void Reset()
        {
            _referenceAttitude = Quaternion.identity;
            _inverseReference = Quaternion.identity;
            Revision++;
            IsCalibrated = false;
            _isCollecting = false;
            _samples.Clear();
        }
    }
}
