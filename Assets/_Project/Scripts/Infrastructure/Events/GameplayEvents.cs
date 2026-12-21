using System;

namespace Beatitude.Infrastructure.Events
{
    /// <summary>
    /// Event fired when the player's position changes.
    /// </summary>
    public readonly struct PlayerPositionChangedEvent
    {
        /// <summary>
        /// Gets the X coordinate in the grid cell system.
        /// </summary>
        public int CellX { get; init; }

        /// <summary>
        /// Gets the Y coordinate in the grid cell system.
        /// </summary>
        public int CellY { get; init; }

        /// <summary>
        /// Gets the X coordinate in world space.
        /// </summary>
        public float WorldX { get; init; }

        /// <summary>
        /// Gets the Y coordinate in world space.
        /// </summary>
        public float WorldY { get; init; }

        /// <summary>
        /// Gets the Z coordinate in world space.
        /// </summary>
        public float WorldZ { get; init; }

        /// <summary>
        /// Gets the current velocity of the player.
        /// </summary>
        public float Velocity { get; init; }
    }

    /// <summary>
    /// Event fired when the player collides with a wall.
    /// </summary>
    public readonly struct WallCollisionEvent
    {
        /// <summary>
        /// Gets the X coordinate of the wall in the grid cell system.
        /// </summary>
        public int CellX { get; init; }

        /// <summary>
        /// Gets the Y coordinate of the wall in the grid cell system.
        /// </summary>
        public int CellY { get; init; }

        /// <summary>
        /// Gets the X component of the collision normal.
        /// </summary>
        public float NormalX { get; init; }

        /// <summary>
        /// Gets the Y component of the collision normal.
        /// </summary>
        public float NormalY { get; init; }

        /// <summary>
        /// Gets the force of the impact.
        /// </summary>
        public float ImpactForce { get; init; }
    }

    /// <summary>
    /// Event fired when a collectible is picked up.
    /// </summary>
    public readonly struct CollectiblePickedUpEvent
    {
        /// <summary>
        /// Gets the unique identifier of the collectible.
        /// </summary>
        public string CollectibleId { get; init; }

        /// <summary>
        /// Gets the X coordinate where the collectible was picked up.
        /// </summary>
        public int CellX { get; init; }

        /// <summary>
        /// Gets the Y coordinate where the collectible was picked up.
        /// </summary>
        public int CellY { get; init; }
    }

    /// <summary>
    /// Event fired when a level is completed.
    /// </summary>
    public readonly struct LevelCompletedEvent
    {
        public bool Practice { get; init; }

        /// <summary>
        /// Gets the index of the completed level.
        /// </summary>
        public int LevelIndex { get; init; }

        /// <summary>
        /// Gets the time taken to complete the level in seconds.
        /// </summary>
        public float CompletionTimeSeconds { get; init; }

        /// <summary>Exact finishing step of the fixed-rate simulation.</summary>
        public int CompletionTicks { get; init; }

        /// <summary>
        /// Gets the number of moves used to complete the level.
        /// </summary>
        public int MovesUsed { get; init; }

        /// <summary>
        /// Gets the number of collectibles found in the level.
        /// </summary>
        public int CollectiblesFound { get; init; }

        /// <summary>
        /// Gets the total number of collectibles available in the level.
        /// </summary>
        public int CollectiblesTotal { get; init; }

        /// <summary>
        /// Gets the optimal length to complete the level.
        /// </summary>
        public int OptimalLength { get; init; }

        /// <summary>Move target used for efficiency, including required detours on a full collection.</summary>
        public int ScoringPar { get; init; }

        /// <summary>
        /// Gets the score achieved for completing the level.
        /// </summary>
        public float Score { get; init; }
    }

    /// <summary>
    /// Event fired when the game state changes.
    /// </summary>
    public readonly struct GameStateChangedEvent
    {
        /// <summary>
        /// Gets the previous game state.
        /// </summary>
        public string FromState { get; init; }

        /// <summary>
        /// Gets the new game state.
        /// </summary>
        public string ToState { get; init; }
    }

    /// <summary>
    /// Event fired when a new maze is generated.
    /// </summary>
    public readonly struct MazeGeneratedEvent
    {
        /// <summary>Number of crystals placed in this maze.</summary>
        public int CollectiblesTotal { get; init; }

        /// <summary>
        /// Gets the index of the level for which the maze was generated.
        /// </summary>
        public int LevelIndex { get; init; }

        /// <summary>
        /// Gets the width of the generated maze.
        /// </summary>
        public int Width { get; init; }

        /// <summary>
        /// Gets the height of the generated maze.
        /// </summary>
        public int Height { get; init; }

        /// <summary>
        /// Gets the algorithm used to generate the maze.
        /// </summary>
        public string Algorithm { get; init; }

        /// <summary>
        /// Gets the random seed used for generation.
        /// </summary>
        public int Seed { get; init; }

        /// <summary>
        /// Gets the calculated difficulty score of the generated maze.
        /// </summary>
        public float DifficultyScore { get; init; }
    }
}
