using System;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Serializable configuration for a single playable maze level.
    /// </summary>
    [Serializable]
    public sealed class LevelData
    {
        public bool IsDaily { get; set; }
        public bool IsChallenge { get; set; }
        public bool AdvancesJourney => !IsDaily && !IsChallenge;

        public static LevelData FromChallenge(MazeChallenge maze) => new LevelData
        {
            IsChallenge = true, Seed = maze.Seed, Biome = (BiomeType)maze.Biome,
            Width = maze.Size, Height = maze.Size, CollectibleCount = maze.Crystals, RouteTiming = true
        };

        public bool RouteTiming { get; set; }
        public int LevelIndex { get; set; }
        public int Width { get; set; } = 8;
        public int Height { get; set; } = 8;
        public int Seed { get; set; } = 1001;
        public BiomeType Biome { get; set; } = BiomeType.Stone;
        public float TargetTimeSeconds { get; set; } = 30.0f;
        public int CollectibleCount { get; set; } = 3;
    }
}
