using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration.Algorithms
{
    /// <summary>
    /// Implements a randomized version of Prim's algorithm for maze generation.
    /// </summary>
    public sealed class PrimsAlgorithm : IMazeAlgorithm
    {
        /// <inheritdoc />
        public string Name => "Randomized Prim's";

        /// <inheritdoc />
        public string Description => "Produces organic branching mazes with many short dead ends.";

        /// <inheritdoc />
        public void Generate(MazeGrid grid, SeededRandom random)
        {
            int width = grid.Width;
            int height = grid.Height;
            if (width == 0 || height == 0) return;

            bool[,] inMaze = new bool[width, height];
            List<(MazeCell from, Direction dir, MazeCell to)> frontier = new List<(MazeCell, Direction, MazeCell)>();

            var startCellOpt = grid.GetCell(0, 0);
            if (startCellOpt.IsNone)
            {
                return;
            }

            MazeCell startCell = startCellOpt.GetOrElse(default);
            inMaze[startCell.X, startCell.Y] = true;
            AddFrontierEdges(startCell, grid, inMaze, frontier);

            while (frontier.Count > 0)
            {
                int index = random.NextInt(frontier.Count);
                var edge = frontier[index];
                
                // Swap remove for O(1)
                frontier[index] = frontier[frontier.Count - 1];
                frontier.RemoveAt(frontier.Count - 1);

                if (!inMaze[edge.to.X, edge.to.Y])
                {
                    grid.Connect(edge.from, edge.dir);
                    inMaze[edge.to.X, edge.to.Y] = true;
                    AddFrontierEdges(edge.to, grid, inMaze, frontier);
                }
            }

            if (grid.StartCell.IsNone) grid.SetStart(0, 0);
            if (grid.EndCell.IsNone) grid.SetEnd(width - 1, height - 1);
        }

        private void AddFrontierEdges(MazeCell cell, MazeGrid grid, bool[,] inMaze, List<(MazeCell, Direction, MazeCell)> frontier)
        {
            Direction[] allDirections = DirectionExtensions.All();
            foreach (Direction dir in allDirections)
            {
                Int2 offset = dir.ToVector();
                int nx = cell.X + offset.X;
                int ny = cell.Y + offset.Y;

                if (grid.IsInBounds(nx, ny) && !inMaze[nx, ny])
                {
                    var neighborOpt = grid.GetCell(nx, ny);
                    if (neighborOpt.IsSome)
                    {
                        frontier.Add((cell, dir, neighborOpt.GetOrElse(default)));
                    }
                }
            }
        }
    }
}
