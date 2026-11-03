using System;

namespace Beatitude.Systems.Progression
{
    /// <summary>
    /// Defines a progression milestone that unlocks a biome at a required level threshold.
    /// </summary>
    [Serializable]
    public readonly struct UnlockDefinition
    {
        public int BiomeIndex { get; }
        public string BiomeName { get; }
        public int RequiredHighestLevel { get; }

        public UnlockDefinition(int biomeIndex, string biomeName, int requiredHighestLevel)
        {
            BiomeIndex = biomeIndex;
            BiomeName = biomeName ?? string.Empty;
            RequiredHighestLevel = requiredHighestLevel;
        }
    }
}
