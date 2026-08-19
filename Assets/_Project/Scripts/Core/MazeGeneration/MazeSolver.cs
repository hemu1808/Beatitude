using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// BFS-based maze solver to find optimal paths within a maze.
    /// </summary>
    public sealed class MazeSolver
    {
        /// <summary>
        /// Solves the maze from its start cell to its end cell.
        /// </summary>
        /// <param name="grid">The maze grid to solve.</param>
        /// <returns>The optimal path if one exists, otherwise None.</returns>
        public Option<IReadOnlyList<MazeCell>> Solve(MazeGrid grid)
        {
            var startOpt = grid.StartCell;
            var endOpt = grid.EndCell;
            if (startOpt.IsNone || endOpt.IsNone)
            {
                return Option<IReadOnlyList<MazeCell>>.None;
            }

            return SolveFrom(grid, startOpt.GetOrElse(default), endOpt.GetOrElse(default));
        }

        /// <summary>
        /// Gets the length of the optimal path from start to end.
        /// </summary>
        /// <param name="grid">The maze grid.</param>
        /// <returns>The number of cells in the path, or 0 if unsolvable.</returns>
        public int GetOptimalLength(MazeGrid grid)
        {
            var pathOpt = Solve(grid);
            return pathOpt.Match(
                onSome: path => path.Count,
                onNone: () => 0
            );
        }

        /// <summary>
        /// Solves the maze between arbitrary start and end cells.
        /// </summary>
        /// <param name="grid">The maze grid.</param>
        /// <param name="from">The starting cell.</param>
        /// <param name="to">The destination cell.</param>
        /// <returns>The optimal path if one exists, otherwise None.</returns>
        public Option<IReadOnlyList<MazeCell>> SolveFrom(MazeGrid grid, MazeCell from, MazeCell to)
        {
            var queue = new Queue<MazeCell>();
            var parentMap = new Dictionary<MazeCell, MazeCell>();

            queue.Enqueue(from);
            parentMap[from] = from;

            bool found = false;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                if (current.Equals(to))
                {
                    found = true;
                    break;
                }

                var neighbors = grid.GetConnectedNeighbors(current);
                foreach (var neighborTuple in neighbors)
                {
                    var neighbor = neighborTuple.neighbor;
                    if (!parentMap.ContainsKey(neighbor))
                    {
                        parentMap[neighbor] = current;
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (!found)
            {
                return Option<IReadOnlyList<MazeCell>>.None;
            }

            var path = new List<MazeCell>();
            var currentTrace = to;
            while (!currentTrace.Equals(from))
            {
                path.Add(currentTrace);
                currentTrace = parentMap[currentTrace];
            }
            path.Add(from);
            path.Reverse();

            return Option<IReadOnlyList<MazeCell>>.Some(path);
        }
    }
}
