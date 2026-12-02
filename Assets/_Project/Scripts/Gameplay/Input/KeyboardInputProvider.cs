using UnityEngine;
using UnityEngine.InputSystem;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Keyboard input provider for editor testing and debugging via Unity Input System.
    /// Maps WASD and arrow keys to a normalized tilt vector.
    /// Not intended for production mobile builds.
    /// </summary>
    public sealed class KeyboardInputProvider : IMotionInputProvider
    {
        private readonly SensorSettings _settings;
        private bool _isEnabled;

        public KeyboardInputProvider(SensorSettings settings)
        {
            _settings = settings;
        }

        public bool IsAvailable => Keyboard.current != null || Application.isEditor || SystemInfo.deviceType == DeviceType.Desktop;
        public string DisplayName => "Keyboard";
        public int Priority => Application.isEditor ? 60 : 25;
        public bool IsEnabled => _isEnabled;

        public void Enable()
        {
            _isEnabled = true;
        }

        public void Disable()
        {
            _isEnabled = false;
        }

        public Vector2 GetTiltVector()
        {
            if (!_isEnabled) return Vector2.zero;

            var keyboard = Keyboard.current;
            if (keyboard == null) return Vector2.zero;

            float x = 0f;
            float y = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                x += 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                y -= 1f;

            Vector2 raw = new Vector2(x, y);

            // Normalize diagonal input
            if (raw.sqrMagnitude > 1f)
                raw = raw.normalized;

            // Apply sensitivity
            raw *= _settings.Sensitivity;

            return new Vector2(
                Mathf.Clamp(raw.x, -1f, 1f),
                Mathf.Clamp(raw.y, -1f, 1f));
        }
    }
}
