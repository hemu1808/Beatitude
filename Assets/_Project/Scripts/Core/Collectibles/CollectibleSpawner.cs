using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Collectibles
{
    /// <summary>
    /// Deterministically places collectibles in dead-ends and off-path branches of a <see cref="MazeGrid"/>
    /// to reward exploration without cluttering the start or end cells.
    /// </summary>
    public sealed class CollectibleSpawner
    {
        /// <summary>
        /// Spawns up to <paramref name="desiredCount"/> collectibles into <paramref name="registry"/>
        /// prioritizing dead-end cells (cells with exactly 1 connected neighbor).
        /// </summary>
        public IReadOnlyList<ICollectible> Spawn(
            MazeGrid grid,
            CollectibleRegistry registry,
            SeededRandom random,
            int desiredCount = 3)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            if (random == null) throw new ArgumentNullException(nameof(random));

            var startCell = grid.StartCell.GetOrElse(new MazeCell(0, 0));
            var endCell = grid.EndCell.GetOrElse(new MazeCell(grid.Width - 1, grid.Height - 1));

            var deadEnds = new List<MazeCell>();
            var regularCells = new List<MazeCell>();

            foreach (MazeCell cell in grid.GetAllCells())
            {
                if (cell == startCell || cell == endCell)
                {
                    continue;
                }

                int degree = grid.GetConnectedNeighbors(cell).Count;
                if (degree == 1)
                {
                    deadEnds.Add(cell);
                }
                else
                {
                    regularCells.Add(cell);
                }
            }

            random.Shuffle(deadEnds);
            random.Shuffle(regularCells);

            var candidates = deadEnds.Concat(regularCells).Take(Math.Max(0, desiredCount)).ToList();
            var spawned = new List<ICollectible>(candidates.Count);

            for (int i = 0; i < candidates.Count; i++)
            {
                var data = new CollectibleData($"orb_{i + 1}", CollectibleType.LightOrb, 250);
                var instance = new CollectibleInstance(data, candidates[i]);
                registry.Register(instance);
                spawned.Add(instance);
            }

            return spawned;
        }
    }
}
