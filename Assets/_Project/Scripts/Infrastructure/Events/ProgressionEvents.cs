using System;

namespace Beatitude.Infrastructure.Events
{
    /// <summary>
    /// Event fired when a new level is unlocked.
    /// </summary>
    public readonly struct LevelUnlockedEvent
    {
        /// <summary>
        /// Gets the index of the level that was unlocked.
        /// </summary>
        public int LevelIndex { get; init; }
    }

    /// <summary>
    /// Event fired when a new biome is unlocked.
    /// </summary>
    public readonly struct BiomeUnlockedEvent
    {
        /// <summary>
        /// Gets the index of the biome that was unlocked.
        /// </summary>
        public int BiomeIndex { get; init; }

        /// <summary>
        /// Gets the name of the biome that was unlocked.
        /// </summary>
        public string BiomeName { get; init; }
    }

    /// <summary>
    /// Event fired when an achievement is unlocked.
    /// </summary>
    public readonly struct AchievementUnlockedEvent
    {
        /// <summary>
        /// Gets the unique identifier of the unlocked achievement.
        /// </summary>
        public string AchievementId { get; init; }

        /// <summary>
        /// Gets the display name of the unlocked achievement.
        /// </summary>
        public string DisplayName { get; init; }
    }
}
