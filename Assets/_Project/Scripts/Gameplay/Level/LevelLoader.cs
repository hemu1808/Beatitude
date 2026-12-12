using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Builds a deterministic <see cref="MazeGrid"/> and <see cref="BiomeDefinition"/> from a <see cref="LevelData"/> descriptor.
    /// Selects the canonical <see cref="IMazeAlgorithm"/> associated with the level's <see cref="BiomeType"/>.
    /// </summary>
    public sealed class LevelLoader
    {
        /// <summary>
        /// Resolves the <see cref="IMazeAlgorithm"/> strategy for <paramref name="biome"/>.
        /// </summary>
        public static IMazeAlgorithm ResolveAlgorithm(BiomeType biome)
        {
            return biome switch
            {
                BiomeType.Garden => new PrimsAlgorithm(),
                BiomeType.Crystal => new WilsonsAlgorithm(),
                BiomeType.Void => new KruskalsAlgorithm(),
                BiomeType.Cloud => new RecursiveBacktrackerAlgorithm(),
                BiomeType.Stone => new RecursiveBacktrackerAlgorithm(),
                _ => new RecursiveBacktrackerAlgorithm()
            };
        }

        /// <summary>Shared by the live Garden and replay view. Keep B1 placement deterministic.</summary>
        public static (MazeCell plate, MazeCell wall)? GardenGate(MazeGrid grid,
            System.Collections.Generic.IReadOnlyList<MazeCell> path)
        {
            if (path == null || path.Count < 6) return null;
            for (int i = 2; i < path.Count - 1; i++)
            foreach (var edge in grid.GetAllNeighbors(path[i]))
            {
                if (grid.IsConnected(path[i], edge.neighbor) || edge.neighbor == path[0] ||
                    edge.neighbor == path[path.Count - 1]) continue;
                return (path[i], edge.neighbor);
            }
            return null;
        }

        /// <summary>
        /// Generates a validated <see cref="MazeGrid"/> from <paramref name="levelData"/>.
        /// </summary>
        public MazeGrid BuildMaze(LevelData levelData)
        {
            int width = levelData != null && levelData.Width > 0 ? levelData.Width : 8;
            int height = levelData != null && levelData.Height > 0 ? levelData.Height : 8;
            int seed = levelData?.Seed ?? 42;
            BiomeType biome = levelData?.Biome ?? BiomeType.Stone;

            var grid = new MazeGrid(width, height);
            var algorithm = ResolveAlgorithm(biome);
            algorithm.Generate(grid, new SeededRandom(seed));

            return grid;
        }
    }
}
