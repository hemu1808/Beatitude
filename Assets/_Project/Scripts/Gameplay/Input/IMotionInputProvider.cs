using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Abstracts all motion input behind a single interface.
    /// Consumers never know if they're reading gyro, touch, or keyboard.
    /// All values are normalized [-1, 1] gravity-compensated tilt vectors.
    /// </summary>
    public interface IMotionInputProvider
    {
        /// <summary>Whether this input source is available on the current device.</summary>
        bool IsAvailable { get; }

        /// <summary>Human-readable name for UI display (e.g., "Gyroscope", "Touch Joystick").</summary>
        string DisplayName { get; }

        /// <summary>Priority for auto-selection. Higher = preferred. Gyro=100, Accel=75, Touch=50, Keyboard=25.</summary>
        int Priority { get; }

        /// <summary>
        /// Normalized tilt vector. X = left/right, Y = forward/back.
        /// Range [-1, 1]. Dead zone applied internally.
        /// </summary>
        Vector2 GetTiltVector();

        /// <summary>Enable this input source (activate sensor, show joystick, etc.).</summary>
        void Enable();

        /// <summary>Disable this input source (deactivate sensor, hide joystick, etc.).</summary>
        void Disable();

        /// <summary>Whether this provider is currently enabled and actively reading input.</summary>
        bool IsEnabled { get; }
    }
}
