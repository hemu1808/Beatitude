using System;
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
            if (grid.StartCell.IsNone || grid.EndCell.IsNone) return 0;
            return GetPathLength(grid, grid.StartCell.GetOrElse(default), grid.EndCell.GetOrElse(default));
        }

        /// <summary>Count cells, including both endpoints. Return zero for unreachable endpoints.</summary>
        public int GetPathLength(MazeGrid grid, MazeCell from, MazeCell to) =>
            Search(grid, from, to, false, out _);

        /// <summary>
        /// Solves the maze between arbitrary start and end cells.
        /// </summary>
        /// <param name="grid">The maze grid.</param>
        /// <param name="from">The starting cell.</param>
        /// <param name="to">The destination cell.</param>
        /// <returns>The optimal path if one exists, otherwise None.</returns>
        public Option<IReadOnlyList<MazeCell>> SolveFrom(MazeGrid grid, MazeCell from, MazeCell to)
        {
            return Search(grid, from, to, true, out var path) == 0
                ? Option<IReadOnlyList<MazeCell>>.None
                : Option<IReadOnlyList<MazeCell>>.Some(path);
        }

        private static int Search(MazeGrid grid, MazeCell from, MazeCell to, bool includePath, out MazeCell[] path)
        {
            path = null;
            if (!grid.IsInBounds(from.X, from.Y) || !grid.IsInBounds(to.X, to.Y)) return 0;

            // Bound stack use to 3,200 bytes. Larger custom grids use heap storage.
            int count = grid.CellCount;
            Span<int> work = count <= 400 ? stackalloc int[count * 2] : new int[checked(count * 2)];
            var parents = work.Slice(0, count);
            var queue = work.Slice(count);
            parents.Fill(-1);
            int width = grid.Width;
            int start = from.Y * width + from.X;
            int goal = to.Y * width + to.X;
            parents[start] = start;
            queue[0] = start;
            int head = 0, tail = 1;
            while (head < tail)
            {
                int index = queue[head++];
                if (index == goal) break;
                var current = new MazeCell(index % width, index / width);
                // Match the neighbor order used when the original B1 layouts were generated.
                foreach (var direction in DirectionExtensions.All())
                {
                    var offset = direction.ToVector();
                    var next = new MazeCell(current.X + offset.X, current.Y + offset.Y);
                    if (!grid.IsInBounds(next.X, next.Y)) continue;
                    int neighbor = next.Y * width + next.X;
                    if (parents[neighbor] != -1 || !grid.IsConnected(current, next)) continue;
                    parents[neighbor] = index;
                    queue[tail++] = neighbor;
                }
            }

            if (parents[goal] == -1) return 0;
            int length = 1;
            for (int i = goal; i != start; i = parents[i]) length++;
            if (includePath)
            {
                path = new MazeCell[length];
                int index = goal;
                for (int i = length - 1; i >= 0; i--)
                {
                    path[i] = new MazeCell(index % width, index / width);
                    index = parents[index];
                }
            }
            return length;
        }
    }
}
