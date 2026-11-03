using UnityEngine;

namespace Beatitude.Gameplay.Camera
{
    /// <summary>
    /// Contract for controlling the game camera, updating maze bounds clamping,
    /// and triggering trauma-based impact shake.
    /// </summary>
    public interface ICameraController
    {
        /// <summary>Gets the current world-space camera position.</summary>
        Vector3 Position { get; }

        /// <summary>Sets the world-space target position the camera smoothly follows.</summary>
        void SetTargetPosition(Vector3 targetPosition);

        /// <summary>Configures the world-space bounding box of the active maze for viewport clamping.</summary>
        void SetMazeBounds(Bounds worldBounds);

        /// <summary>Adds trauma [0, 1] to the camera shake model.</summary>
        void AddTrauma(float traumaAmount);
    }
}
