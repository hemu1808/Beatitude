using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Virtual joystick input provider for touch screens.
    /// Provides a draggable thumb area that maps finger position to a tilt vector.
    /// The joystick visual is handled by the UI layer — this class only computes the vector.
    /// </summary>
    /// <remarks>
    /// Architecture: This reads touch position directly via UnityEngine.Input
    /// (legacy API, simpler for virtual joystick). The visual joystick prefab
    /// is a separate UI component that syncs position from this provider.
    /// </remarks>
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

        public bool IsAvailable => UnityEngine.Input.touchSupported || Application.isEditor;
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
            if (UnityEngine.Input.touchCount > 0)
            {
                Touch touch = UnityEngine.Input.GetTouch(0);

                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        _isDragging = true;
                        _touchOrigin = touch.position;
                        _currentTilt = Vector2.zero;
                        break;

                    case TouchPhase.Moved:
                    case TouchPhase.Stationary:
                        if (_isDragging)
                        {
                            Vector2 delta = touch.position - _touchOrigin;
                            Vector2 normalized = delta / _joystickRadius;

                            // Clamp magnitude to 1.0
                            if (normalized.magnitude > 1f)
                                normalized = normalized.normalized;

                            // Apply sensitivity
                            normalized *= _settings.Sensitivity;

                            _currentTilt = new Vector2(
                                Mathf.Clamp(normalized.x, -1f, 1f),
                                Mathf.Clamp(normalized.y, -1f, 1f));
                        }
                        break;

                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        _isDragging = false;
                        _currentTilt = Vector2.zero;
                        break;
                }
            }
            else if (UnityEngine.Input.GetMouseButton(0) && Application.isEditor)
            {
                // Editor mouse fallback
                Vector2 mousePos = (Vector2)UnityEngine.Input.mousePosition;
                if (UnityEngine.Input.GetMouseButtonDown(0))
                {
                    _isDragging = true;
                    _touchOrigin = mousePos;
                    _currentTilt = Vector2.zero;
                }
                else if (_isDragging)
                {
                    Vector2 delta = mousePos - _touchOrigin;
                    Vector2 normalized = delta / _joystickRadius;
                    if (normalized.magnitude > 1f)
                        normalized = normalized.normalized;
                    normalized *= _settings.Sensitivity;
                    _currentTilt = new Vector2(
                        Mathf.Clamp(normalized.x, -1f, 1f),
                        Mathf.Clamp(normalized.y, -1f, 1f));
                }
            }
            else
            {
                if (_isDragging)
                {
                    _isDragging = false;
                    _currentTilt = Vector2.zero;
                }
            }
        }
    }
}
