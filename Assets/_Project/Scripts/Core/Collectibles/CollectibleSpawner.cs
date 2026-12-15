using System;
using System.Collections.Generic;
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
        /// prioritizing dead ends that can be visited before the run finishes.
        /// </summary>
        public IReadOnlyList<ICollectible> Spawn(
            MazeGrid grid,
            CollectibleRegistry registry,
            SeededRandom random,
            int desiredCount = 3,
            (MazeCell plate, MazeCell wall)? gate = null)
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

                int degree = 0;
                foreach (var direction in DirectionExtensions.All())
                    if (grid.IsConnected(cell, direction)) degree++;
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

            // Keep the B1 shuffle, then replace only the slots that cannot be collected.
            // Filtering before the shuffle would move reachable crystals and change their IDs.
            var candidates = deadEnds;
            candidates.AddRange(regularCells);
            int count = Math.Min(candidates.Count, Math.Max(0, desiredCount));
            var spawned = new List<ICollectible>(count);
            if (count == 0) return spawned;
            var reachable = BeforeExit(grid, startCell, endCell, gate);
            int spare = count;
            for (int i = 0; i < count; i++)
            {
                var cell = candidates[i];
                while (!reachable[cell.X, cell.Y] && spare < candidates.Count)
                    cell = candidates[spare++];
                if (!reachable[cell.X, cell.Y]) continue;
                var data = new CollectibleData($"orb_{i + 1}", CollectibleType.LightOrb, 250);
                var instance = new CollectibleInstance(data, cell);
                registry.Register(instance);
                spawned.Add(instance);
            }

            return spawned;
        }

        private static bool[,] BeforeExit(MazeGrid grid, MazeCell start, MazeCell exit,
            (MazeCell plate, MazeCell wall)? gate)
        {
            var seen = new bool[grid.Width, grid.Height];
            var queue = new Queue<MazeCell>();
            void Visit(MazeCell cell)
            {
                if (cell == exit || seen[cell.X, cell.Y]) return;
                seen[cell.X, cell.Y] = true;
                queue.Enqueue(cell);
            }

            Visit(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                // The plate opens this edge on arrival. Leave the live wall closed during placement.
                if (gate.HasValue && cell == gate.Value.plate) Visit(gate.Value.wall);
                foreach (var direction in DirectionExtensions.All())
                {
                    if (!grid.IsConnected(cell, direction)) continue;
                    var offset = direction.ToVector();
                    Visit(new MazeCell(cell.X + offset.X, cell.Y + offset.Y));
                }
            }
            return seen;
        }
    }
}
