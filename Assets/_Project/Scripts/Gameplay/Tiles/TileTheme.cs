using System.Collections.Generic;
using Beatitude.Gameplay.Level;
using UnityEngine;

namespace Beatitude.Gameplay.Tiles
{
    /// <summary>
    /// Maps <see cref="TileKind"/> entries to their corresponding <see cref="MazeTileDefinition"/>
    /// and resolves biome-tinted colors for 2D and 3D renderers.
    /// </summary>
    [CreateAssetMenu(fileName = "TileTheme", menuName = "Beatitude/Tiles/Tile Theme")]
    public sealed class TileTheme : ScriptableObject
    {
        [SerializeField] private BiomeType _biomeType = BiomeType.Stone;
        [SerializeField] private List<MazeTileDefinition> _tileDefinitions = new List<MazeTileDefinition>();

        /// <summary>Gets the biome associated with this tile theme.</summary>
        public BiomeType BiomeType => _biomeType;

        /// <summary>Gets the registered tile definitions in this theme.</summary>
        public IReadOnlyList<MazeTileDefinition> TileDefinitions => _tileDefinitions;

        /// <summary>
        /// Resolves the canonical tint color for a given <paramref name="kind"/> from a <see cref="BiomeColorPalette"/>.
        /// </summary>
        public static Color ResolveTileColor(TileKind kind, BiomeColorPalette palette)
        {
            return kind switch
            {
                TileKind.Floor => palette.PathColor,
                TileKind.Wall => palette.WallColor,
                TileKind.Start => palette.StartTile,
                TileKind.End => palette.EndTile,
                TileKind.Portal => palette.Portal,
                TileKind.Ice => Color.Lerp(palette.PathColor, palette.PlayerGlow, 0.45f),
                TileKind.Sand => Color.Lerp(palette.PathColor, palette.WallColor, 0.35f),
                TileKind.Conveyor => Color.Lerp(palette.PathColor, palette.WallShadow, 0.25f),
                _ => palette.PathColor
            };
        }

        /// <summary>
        /// Finds the <see cref="MazeTileDefinition"/> matching <paramref name="kind"/>, or returns null if not registered.
        /// </summary>
        public MazeTileDefinition GetDefinition(TileKind kind)
        {
            for (int i = 0; i < _tileDefinitions.Count; i++)
            {
                if (_tileDefinitions[i] != null && _tileDefinitions[i].Kind == kind)
                {
                    return _tileDefinitions[i];
                }
            }

            return null;
        }
    }
}
