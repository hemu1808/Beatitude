using UnityEngine;
using UnityEngine.InputSystem;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Virtual joystick input provider for touch screens using Unity Input System.
    /// Provides a draggable thumb area that maps finger or pointer position to a tilt vector.
    /// The joystick visual is handled by the UI layer — this class only computes the vector.
    /// </summary>
    public sealed class TouchJoystickInputProvider : IMotionInputProvider
    {
        private readonly SensorSettings _settings;
        private bool _isEnabled;
        private Vector2 _touchOrigin;
        private Vector2 _currentTilt;
        private float _joystickRadius;

        public TouchJoystickInputProvider(SensorSettings settings)
        {
            _settings = settings;
        }

        public bool IsAvailable => Touchscreen.current != null || Application.isEditor;
        public string DisplayName => "Touch Joystick";
        public int Priority => 50;
        public bool IsEnabled => _isEnabled;

        /// <summary>Current touch origin position in screen space (for UI overlay).</summary>
        public Vector2 TouchOrigin => _touchOrigin;

        /// <summary>Whether the user is currently dragging the joystick.</summary>
        public bool IsDragging => ActivePointer.HasValue;
        public int? ActivePointer { get; private set; }

        public void Enable()
        {
            _isEnabled = true;
            CancelDrag();
        }

        public void Disable()
        {
            _isEnabled = false;
            CancelDrag();
        }

        public Vector2 GetTiltVector() => _currentTilt;

        /// <summary>Only a pointer pressed on the board can own the joystick until it lifts.</summary>
        public bool BeginDrag(int pointerId, Vector2 screenPosition, float dpi)
        {
            if (!_isEnabled || IsDragging) return false;
            ActivePointer = pointerId;
            _touchOrigin = screenPosition;
            _joystickRadius = Mathf.Max(dpi * .5f, 80f);
            return true;
        }

        public void MoveDrag(int pointerId, Vector2 screenPosition)
        {
            if (pointerId != ActivePointer) return;
            var normalized = Vector2.ClampMagnitude((screenPosition - _touchOrigin) / _joystickRadius, 1f);
            _currentTilt = _settings.ApplySensitivity(normalized);
        }

        public void CancelDrag()
        {
            ActivePointer = null;
            _currentTilt = Vector2.zero;
        }
    }
}
