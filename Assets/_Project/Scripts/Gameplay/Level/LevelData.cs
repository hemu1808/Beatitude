using System;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Gameplay.Level
{
    /// <summary>Stable IDs shared by B1 codes, saves, biome presets and the audio engine.</summary>
    public enum BiomeType { Stone = 0, Garden = 1, Crystal = 2, Void = 3, Cloud = 4 }

    /// <summary>
    /// Serializable configuration for a single playable maze level.
    /// </summary>
    [Serializable]
    public sealed class LevelData
    {
        public bool IsDaily { get; set; }
        public bool IsChallenge { get; set; }
        public GardenDuet Duet { get; internal set; }
        public FinaleLayout Finale { get; internal set; }
        public bool Authored => Duet != null || Finale != null;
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
