using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Keyboard input provider for editor testing and debugging.
    /// Maps WASD and arrow keys to a tilt vector.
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

        public bool IsAvailable => Application.isEditor || SystemInfo.deviceType == DeviceType.Desktop;
        public string DisplayName => "Keyboard";
        public int Priority => 25;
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

            float x = 0f;
            float y = 0f;

            // WASD
            if (UnityEngine.Input.GetKey(KeyCode.A) || UnityEngine.Input.GetKey(KeyCode.LeftArrow))
                x -= 1f;
            if (UnityEngine.Input.GetKey(KeyCode.D) || UnityEngine.Input.GetKey(KeyCode.RightArrow))
                x += 1f;
            if (UnityEngine.Input.GetKey(KeyCode.W) || UnityEngine.Input.GetKey(KeyCode.UpArrow))
                y += 1f;
            if (UnityEngine.Input.GetKey(KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.DownArrow))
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
