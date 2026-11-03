using System.Collections.Generic;

namespace Beatitude.Systems.Analytics
{
    /// <summary>
    /// Typed analytics event constants and strongly-typed parameter dictionary builders.
    /// Eliminates magic string keys across telemetry calls.
    /// </summary>
    public static class AnalyticsEvents
    {
        public const string LevelStarted = "level_started";
        public const string LevelCompleted = "level_completed";
        public const string LevelAbandoned = "level_abandoned";
        public const string PlayerDiedInDeadEnd = "player_dead_end";
        public const string CollectibleFound = "collectible_found";
        public const string DailyChallengeStarted = "daily_started";
        public const string DailyChallengeCompleted = "daily_completed";
        public const string RendererModeChanged = "renderer_mode_changed";

        /// <summary>
        /// Builds a typed parameter dictionary for <see cref="LevelStarted"/>.
        /// </summary>
        public static Dictionary<string, object> LevelParams(
            int levelIndex,
            string algorithm,
            int mazeWidth,
            int mazeHeight,
            float difficulty)
        {
            return new Dictionary<string, object>
            {
                ["level_index"] = levelIndex,
                ["algorithm"] = algorithm ?? "Unknown",
                ["maze_width"] = mazeWidth,
                ["maze_height"] = mazeHeight,
                ["difficulty"] = difficulty
            };
        }

        /// <summary>
        /// Builds a typed parameter dictionary for <see cref="LevelCompleted"/>.
        /// </summary>
        public static Dictionary<string, object> LevelCompletedParams(
            int levelIndex,
            float completionTimeSeconds,
            int movesUsed,
            int collectiblesFound,
            int optimalLength,
            float score)
        {
            return new Dictionary<string, object>
            {
                ["level_index"] = levelIndex,
                ["completion_time_sec"] = completionTimeSeconds,
                ["moves_used"] = movesUsed,
                ["collectibles_found"] = collectiblesFound,
                ["optimal_length"] = optimalLength,
                ["score"] = score
            };
        }

        /// <summary>
        /// Builds a typed parameter dictionary for <see cref="CollectibleFound"/>.
        /// </summary>
        public static Dictionary<string, object> CollectibleParams(string collectibleId, int cellX, int cellY)
        {
            return new Dictionary<string, object>
            {
                ["collectible_id"] = collectibleId ?? string.Empty,
                ["cell_x"] = cellX,
                ["cell_y"] = cellY
            };
        }

        /// <summary>
        /// Builds a typed parameter dictionary for <see cref="RendererModeChanged"/>.
        /// </summary>
        public static Dictionary<string, object> RendererModeParams(string fromMode, string toMode)
        {
            return new Dictionary<string, object>
            {
                ["from_mode"] = fromMode ?? "Mode2D",
                ["to_mode"] = toMode ?? "Mode3D"
            };
        }
    }
}
