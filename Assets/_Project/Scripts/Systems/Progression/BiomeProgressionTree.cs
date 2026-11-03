using System.Collections.Generic;

namespace Beatitude.Systems.Progression
{
    /// <summary>
    /// Evaluates which biomes are unlocked based on the player's highest unlocked level.
    /// </summary>
    public sealed class BiomeProgressionTree
    {
        private readonly IReadOnlyList<UnlockDefinition> _unlocks;

        /// <summary>Gets all biome unlock definitions in progression order.</summary>
        public IReadOnlyList<UnlockDefinition> Unlocks => _unlocks;

        public BiomeProgressionTree(IReadOnlyList<UnlockDefinition> customUnlocks = null)
        {
            _unlocks = customUnlocks ?? new[]
            {
                new UnlockDefinition(0, "Stone Sanctuary", 0),
                new UnlockDefinition(1, "Hanging Garden", 5),
                new UnlockDefinition(2, "Crystal Cavern", 10),
                new UnlockDefinition(3, "Obsidian Void", 15),
                new UnlockDefinition(4, "Cloud Citadel", 20)
            };
        }

        /// <summary>
        /// Returns whether the biome with <paramref name="biomeIndex"/> is unlocked at <paramref name="highestUnlockedLevel"/>.
        /// </summary>
        public bool IsBiomeUnlocked(int biomeIndex, int highestUnlockedLevel)
        {
            for (int i = 0; i < _unlocks.Count; i++)
            {
                if (_unlocks[i].BiomeIndex == biomeIndex)
                {
                    return highestUnlockedLevel >= _unlocks[i].RequiredHighestLevel;
                }
            }

            return false;
        }

        /// <summary>
        /// Resolves which biome index [0..4] corresponds to a given <paramref name="levelIndex"/>.
        /// </summary>
        public int GetBiomeForLevel(int levelIndex)
        {
            int selectedBiome = 0;
            for (int i = 0; i < _unlocks.Count; i++)
            {
                if (levelIndex >= _unlocks[i].RequiredHighestLevel)
                {
                    selectedBiome = _unlocks[i].BiomeIndex;
                }
            }

            return selectedBiome;
        }
    }
}
