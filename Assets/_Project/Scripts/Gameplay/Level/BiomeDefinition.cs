using System;
using UnityEngine;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Discrete biome themes matching the FMOD "Biome" parameter (0..4).
    /// Each biome pairs a Monument Valley color palette shift with a signature maze algorithm.
    /// </summary>
    public enum BiomeType
    {
        /// <summary>Biome 1 — Warm parchment, sand, and terracotta clay. Algorithm: RecursiveBacktracker.</summary>
        Stone = 0,

        /// <summary>Biome 2 — Lush sage greens and blossom pinks. Algorithm: Prims (organic branching).</summary>
        Garden = 1,

        /// <summary>Biome 3 — Glacial blues and amethyst purples. Algorithm: Wilsons (unbiased crystalline).</summary>
        Crystal = 2,

        /// <summary>Biome 4 — Dark inverted obsidian and gold palette. Algorithm: Kruskals (sparse).</summary>
        Void = 3,

        /// <summary>Biome 5 — Ethereal whites and soft sky pastels. Algorithm: RecursiveBacktracker + impossible geometry.</summary>
        Cloud = 4
    }

    /// <summary>
    /// Complete color palette for a biome following the Monument Valley art direction spec.
    /// </summary>
    [Serializable]
    public struct BiomeColorPalette
    {
        public Color PrimaryBackground;
        public Color PathColor;
        public Color WallColor;
        public Color WallShadow;
        public Color PlayerOrb;
        public Color PlayerGlow;
        public Color Collectible;
        public Color StartTile;
        public Color EndTile;
        public Color Portal;
        public Color UiBackground;
        public Color UiText;
        public Color UiAccent;

        /// <summary>
        /// Creates the canonical Stone biome palette defined in the master art direction spec.
        /// </summary>
        public static BiomeColorPalette CreateStoneDefault()
        {
            return new BiomeColorPalette
            {
                PrimaryBackground = ParseHex("#F5EFE6"), // Warm off-white parchment
                PathColor = ParseHex("#E8D5C4"),         // Warm sand
                WallColor = ParseHex("#C58A6A"),         // Warm terracotta clay
                WallShadow = ParseHex("#925943"),        // Deep terracotta
                PlayerOrb = ParseHex("#55B9BA"),         // Soft cyan
                PlayerGlow = ParseHex("#A8DFEF"),        // Light cyan
                Collectible = ParseHex("#FFD166"),       // Warm gold
                StartTile = ParseHex("#B8E1C3"),         // Mint green
                EndTile = ParseHex("#F4A259"),           // Warm amber
                Portal = ParseHex("#C77DFF"),            // Soft violet
                UiBackground = new Color(20f / 255f, 15f / 255f, 10f / 255f, 0.85f),
                UiText = ParseHex("#FAF0E6"),            // Cream
                UiAccent = ParseHex("#FFD166")           // Gold
            };
        }

        /// <summary>
        /// Creates the palette preset for any <see cref="BiomeType"/>.
        /// </summary>
        public static BiomeColorPalette CreateForBiome(BiomeType biome)
        {
            var basePalette = CreateStoneDefault();
            switch (biome)
            {
                case BiomeType.Garden:
                    basePalette.PrimaryBackground = ParseHex("#EDF5EC");
                    basePalette.PathColor = ParseHex("#D8ECD4");
                    basePalette.WallColor = ParseHex("#8FB996");
                    basePalette.WallShadow = ParseHex("#5B8C65");
                    basePalette.EndTile = ParseHex("#F497B6");
                    return basePalette;

                case BiomeType.Crystal:
                    basePalette.PrimaryBackground = ParseHex("#EEF2FA");
                    basePalette.PathColor = ParseHex("#D5E1F7");
                    basePalette.WallColor = ParseHex("#9BB1E5");
                    basePalette.WallShadow = ParseHex("#6C82C4");
                    basePalette.EndTile = ParseHex("#B892FF");
                    return basePalette;

                case BiomeType.Void:
                    basePalette.PrimaryBackground = ParseHex("#16141C");
                    basePalette.PathColor = ParseHex("#262230");
                    basePalette.WallColor = ParseHex("#3D364D");
                    basePalette.WallShadow = ParseHex("#0D0B12");
                    basePalette.StartTile = ParseHex("#4EA8DE");
                    basePalette.EndTile = ParseHex("#FFD166");
                    return basePalette;

                case BiomeType.Cloud:
                    basePalette.PrimaryBackground = ParseHex("#FAFBFD");
                    basePalette.PathColor = ParseHex("#F0F4F8");
                    basePalette.WallColor = ParseHex("#D9E2EC");
                    basePalette.WallShadow = ParseHex("#BCCCDC");
                    basePalette.EndTile = ParseHex("#FFADAD");
                    return basePalette;

                case BiomeType.Stone:
                default:
                    return basePalette;
            }
        }

        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color color) ? color : Color.white;
        }
    }

    /// <summary>
    /// URP 2D lighting parameters for a biome.
    /// </summary>
    [Serializable]
    public struct BiomeLightingSettings
    {
        public Color GlobalAmbientColor;
        public float GlobalAmbientIntensity;
        public float PlayerPointLightRadiusTiles;
        public Color PlayerPointLightColor;
        public float CollectibleFlickerFrequency;
        public float EndTilePulseFrequency;

        public static BiomeLightingSettings CreateDefault()
        {
            return new BiomeLightingSettings
            {
                GlobalAmbientColor = new Color(1.0f, 0.98f, 0.94f, 1.0f),
                GlobalAmbientIntensity = 0.85f,
                PlayerPointLightRadiusTiles = 3.0f,
                PlayerPointLightColor = new Color(0.66f, 0.87f, 0.94f, 1.0f),
                CollectibleFlickerFrequency = 2.2f,
                EndTilePulseFrequency = 1.2f
            };
        }
    }

    /// <summary>
    /// URP Post-Processing Volume profile parameters per the Phase 3.1 specification.
    /// </summary>
    [Serializable]
    public struct BiomePostProcessingSettings
    {
        public float BloomIntensity;
        public float BloomThreshold;
        public float BloomScatter;
        public float VignetteIntensity;
        public bool VignetteRounded;
        public float ContrastDelta;
        public float SaturationDelta;

        public static BiomePostProcessingSettings CreateDefault()
        {
            return new BiomePostProcessingSettings
            {
                BloomIntensity = 0.4f,
                BloomThreshold = 0.9f,
                BloomScatter = 0.7f,
                VignetteIntensity = 0.3f,
                VignetteRounded = true,
                ContrastDelta = 10f,
                SaturationDelta = -5f
            };
        }
    }

    /// <summary>
    /// ScriptableObject defining a biome's visual palette, preferred maze generation algorithm,
    /// URP 2D lighting configuration, post-processing settings, and acoustic index.
    /// </summary>
    [CreateAssetMenu(fileName = "BiomeDefinition", menuName = "Beatitude/Level/Biome Definition")]
    public sealed class BiomeDefinition : ScriptableObject
    {
        [SerializeField] private BiomeType _biomeType = BiomeType.Stone;
        [SerializeField] private string _displayName = "Stone Sanctuary";
        [SerializeField] private string _preferredAlgorithmName = "Recursive Backtracker";
        [SerializeField] private BiomeColorPalette _palette = BiomeColorPalette.CreateStoneDefault();
        [SerializeField] private BiomeLightingSettings _lighting = BiomeLightingSettings.CreateDefault();
        [SerializeField] private BiomePostProcessingSettings _postProcessing = BiomePostProcessingSettings.CreateDefault();
        [SerializeField] private bool _supportsImpossibleGeometry;

        /// <summary>Gets the biome enumeration type.</summary>
        public BiomeType BiomeType => _biomeType;

        /// <summary>Gets the integer index [0..4] used by FMOD's "Biome" parameter.</summary>
        public int FmodBiomeIndex => (int)_biomeType;

        /// <summary>Gets the human-readable display name of the biome.</summary>
        public string DisplayName => _displayName;

        /// <summary>Gets the preferred maze generation algorithm name for this biome.</summary>
        public string PreferredAlgorithmName => _preferredAlgorithmName;

        /// <summary>Gets the color palette for this biome.</summary>
        public BiomeColorPalette Palette => _palette;

        /// <summary>Gets the URP 2D lighting configuration for this biome.</summary>
        public BiomeLightingSettings Lighting => _lighting;

        /// <summary>Gets the URP post-processing configuration for this biome.</summary>
        public BiomePostProcessingSettings PostProcessing => _postProcessing;

        /// <summary>Gets a value indicating whether this biome enables impossible geometry transforms.</summary>
        public bool SupportsImpossibleGeometry => _supportsImpossibleGeometry;

        /// <summary>
        /// Creates a runtime <see cref="BiomeDefinition"/> configured with the canonical preset for <paramref name="biomeType"/>.
        /// </summary>
        public static BiomeDefinition CreatePreset(BiomeType biomeType)
        {
            var definition = CreateInstance<BiomeDefinition>();
            definition._biomeType = biomeType;
            definition._palette = BiomeColorPalette.CreateForBiome(biomeType);
            definition._lighting = BiomeLightingSettings.CreateDefault();
            definition._postProcessing = BiomePostProcessingSettings.CreateDefault();

            switch (biomeType)
            {
                case BiomeType.Stone:
                    definition._displayName = "Stone Sanctuary";
                    definition._preferredAlgorithmName = "Recursive Backtracker";
                    definition._supportsImpossibleGeometry = false;
                    break;
                case BiomeType.Garden:
                    definition._displayName = "Hanging Garden";
                    definition._preferredAlgorithmName = "Prim's Algorithm";
                    definition._supportsImpossibleGeometry = false;
                    break;
                case BiomeType.Crystal:
                    definition._displayName = "Crystal Cavern";
                    definition._preferredAlgorithmName = "Wilson's Algorithm";
                    definition._supportsImpossibleGeometry = false;
                    break;
                case BiomeType.Void:
                    definition._displayName = "Obsidian Void";
                    definition._preferredAlgorithmName = "Kruskal's Algorithm";
                    definition._supportsImpossibleGeometry = false;
                    break;
                case BiomeType.Cloud:
                    definition._displayName = "Cloud Citadel";
                    definition._preferredAlgorithmName = "Recursive Backtracker";
                    definition._supportsImpossibleGeometry = true;
                    break;
            }

            return definition;
        }
    }
}
