using Beatitude.Core.MazeGeneration;
using UnityEngine;

namespace Beatitude.Gameplay.Player
{
    /// <summary>
    /// Contract for controlling the player marble orb, querying its grid/world position,
    /// and applying external tile forces (ice, sand, conveyors, portals).
    /// </summary>
    public interface IPlayerController
    {
        /// <summary>Gets the player's current world-space position.</summary>
        Vector3 WorldPosition { get; }

        /// <summary>Gets the player's current discrete <see cref="MazeCell"/>.</summary>
        MazeCell CurrentCell { get; }

        /// <summary>Gets the player's current velocity magnitude.</summary>
        float Speed { get; }

        /// <summary>Teleports the player orb immediately to the specified world position and cell.</summary>
        void TeleportTo(Vector3 worldPosition, MazeCell cell);

        /// <summary>Applies an external impulse or conveyor force to the player orb.</summary>
        void ApplyExternalForce(Vector2 force);

        /// <summary>Sets surface friction and drag multipliers from the underlying tile.</summary>
        void SetSurfaceModifiers(float frictionMultiplier, float dragMultiplier);
    }
}
