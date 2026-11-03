namespace Beatitude.Gameplay.Mechanisms
{
    /// <summary>
    /// Contract for interactive architectural mechanisms inside a maze (moving walls, rotating bridges, pressure plates).
    /// Inspired by Monument Valley's tactile world contraptions.
    /// </summary>
    public interface IMechanism
    {
        /// <summary>Gets the unique identifier for this mechanism instance.</summary>
        string Id { get; }

        /// <summary>Gets a value indicating whether the mechanism is currently in its activated state.</summary>
        bool IsActive { get; }

        /// <summary>Activates the mechanism (e.g., opens passage or rotates bridge).</summary>
        void Activate();

        /// <summary>Deactivates the mechanism, returning it to its default state.</summary>
        void Deactivate();

        /// <summary>Advances the mechanism's state or animation by <paramref name="deltaTime"/> seconds.</summary>
        void Tick(float deltaTime);
    }
}
