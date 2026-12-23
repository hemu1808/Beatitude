using Beatitude.Gameplay.Input;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// 3-step interactive gyroscope calibration workflow per Phase 7.3:
    /// - Step 1 (<see cref="CalibrationPhase.HoldDeviceGuide"/>): "Hold your phone comfortably and tap"
    /// - Step 2 (<see cref="CalibrationPhase.SamplingCountdown"/>): "Keep steady..." averaging quaternion samples
    /// - Step 3 (<see cref="CalibrationPhase.Confirmed"/>): "Calibrated!" confirmation + live tilt visualization
    /// </summary>
    public sealed class CalibrationScreen : IScreen
    {
        public enum CalibrationPhase
        {
            HoldDeviceGuide = 0,
            SamplingCountdown = 1,
            Confirmed = 2
        }

        private readonly GyroCalibrator _calibrator;
        private readonly IMotionInputProvider _inputProvider;

        /// <inheritdoc />
        public string ScreenName => "CalibrationScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        /// <summary>Gets the current step of the 3-step calibration workflow.</summary>
        public CalibrationPhase CurrentPhase { get; private set; } = CalibrationPhase.HoldDeviceGuide;

        /// <summary>Whether a completed reference orientation is available.</summary>
        public bool IsCalibrated => _calibrator.IsCalibrated;

        /// <summary>Fraction of the required valid samples collected.</summary>
        public float SamplingProgress => _calibrator?.Progress ?? 0f;

        /// <summary>Gets the live tilt vector for the confirmation preview reticle.</summary>
        public Vector2 LiveTiltPreview => _inputProvider?.GetTiltVector() ?? Vector2.zero;

        public CalibrationScreen(GyroCalibrator calibrator, IMotionInputProvider inputProvider = null)
        {
            _calibrator = calibrator ?? new GyroCalibrator();
            _inputProvider = inputProvider;
        }

        /// <inheritdoc />
        public UniTask OnEnterAsync(object parameter = null)
        {
            _calibrator.CancelSampling();
            IsVisible = true;
            CurrentPhase = CalibrationPhase.HoldDeviceGuide;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public UniTask OnExitAsync()
        {
            _calibrator.CancelSampling();
            IsVisible = false;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public void OrientationChanged()
        {
            _calibrator.Reset();
            CurrentPhase = CalibrationPhase.HoldDeviceGuide;
        }

        public void OnPause() => IsVisible = false;

        /// <inheritdoc />
        public void OnResume() => IsVisible = true;

        /// <summary>
        /// Advances from Step 1 (Guide) to Step 2 (Sampling Countdown) when the user taps "Calibrate".
        /// </summary>
        public void BeginSampling()
        {
            CurrentPhase = CalibrationPhase.SamplingCountdown;
            _calibrator.StartCalibration();
        }

        /// <summary>
        /// Feeds a sensor attitude sample during Step 2 and automatically transitions to Step 3 when complete.
        /// </summary>
        public void SubmitAttitudeSample(Quaternion attitude)
        {
            if (CurrentPhase != CalibrationPhase.SamplingCountdown)
            {
                return;
            }

            if (_calibrator.AddCalibrationSample(attitude))
            {
                _calibrator.FinishCalibration();
                CurrentPhase = CalibrationPhase.Confirmed;
            }
        }
    }
}
