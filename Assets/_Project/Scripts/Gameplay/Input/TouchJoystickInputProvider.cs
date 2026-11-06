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
        private bool _isDragging;
        private Vector2 _touchOrigin;
        private Vector2 _currentTilt;
        private float _joystickRadius;

        public TouchJoystickInputProvider(SensorSettings settings)
        {
            _settings = settings;
            // Joystick radius in pixels, scaled to screen DPI
            _joystickRadius = Mathf.Max(Screen.dpi * 0.5f, 80f);
        }

        public bool IsAvailable => Touchscreen.current != null || Application.isEditor;
        public string DisplayName => "Touch Joystick";
        public int Priority => 50;
        public bool IsEnabled => _isEnabled;

        /// <summary>Current touch origin position in screen space (for UI overlay).</summary>
        public Vector2 TouchOrigin => _touchOrigin;

        /// <summary>Whether the user is currently dragging the joystick.</summary>
        public bool IsDragging => _isDragging;

        public void Enable()
        {
            _isEnabled = true;
            _isDragging = false;
            _currentTilt = Vector2.zero;
        }

        public void Disable()
        {
            _isEnabled = false;
            _isDragging = false;
            _currentTilt = Vector2.zero;
        }

        public Vector2 GetTiltVector()
        {
            if (!_isEnabled) return Vector2.zero;

            UpdateTouchState();
            return _currentTilt;
        }

        private void UpdateTouchState()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.primaryTouch.press.isPressed)
            {
                Vector2 pos = touchscreen.primaryTouch.position.ReadValue();
                if (touchscreen.primaryTouch.press.wasPressedThisFrame || !_isDragging)
                {
                    _isDragging = true;
                    _touchOrigin = pos;
                    _currentTilt = Vector2.zero;
                }
                else
                {
                    UpdateTiltFromPosition(pos);
                }
                return;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed && Application.isEditor)
            {
                Vector2 mousePos = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame || !_isDragging)
                {
                    _isDragging = true;
                    _touchOrigin = mousePos;
                    _currentTilt = Vector2.zero;
                }
                else
                {
                    UpdateTiltFromPosition(mousePos);
                }
                return;
            }

            if (_isDragging)
            {
                _isDragging = false;
                _currentTilt = Vector2.zero;
            }
        }

        private void UpdateTiltFromPosition(Vector2 currentPosition)
        {
            Vector2 delta = currentPosition - _touchOrigin;
            Vector2 normalized = delta / _joystickRadius;

            if (normalized.magnitude > 1f)
            {
                normalized = normalized.normalized;
            }

            normalized *= _settings.Sensitivity;

            _currentTilt = new Vector2(
                Mathf.Clamp(normalized.x, -1f, 1f),
                Mathf.Clamp(normalized.y, -1f, 1f));
        }
    }
}
