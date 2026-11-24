using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration.Algorithms
{
    /// <summary>
    /// Implements the Recursive Backtracker maze generation algorithm iteratively.
    /// </summary>
    public sealed class RecursiveBacktrackerAlgorithm : IMazeAlgorithm
    {
        /// <inheritdoc />
        public string Name => "Recursive Backtracker";

        /// <inheritdoc />
        public string Description => "Produces long winding corridors with few dead ends. Ideal for Monument Valley aesthetics.";

        /// <inheritdoc />
        public void Generate(MazeGrid grid, SeededRandom random)
        {
            int width = grid.Width;
            int height = grid.Height;
            if (width == 0 || height == 0) return;

            bool[,] visited = new bool[width, height];
            Stack<MazeCell> stack = new Stack<MazeCell>();

            var startCellOpt = grid.GetCell(0, 0);
            if (startCellOpt.IsNone)
            {
                return;
            }

            MazeCell startCell = startCellOpt.GetOrElse(default);
            visited[startCell.X, startCell.Y] = true;
            stack.Push(startCell);

            Direction[] allDirections = DirectionExtensions.All();
            List<Direction> unvisitedDirections = new List<Direction>(4);

            while (stack.Count > 0)
            {
                MazeCell current = stack.Peek();
                unvisitedDirections.Clear();

                foreach (Direction dir in allDirections)
                {
                    Int2 offset = dir.ToVector();
                    int nx = current.X + offset.X;
                    int ny = current.Y + offset.Y;

                    if (grid.IsInBounds(nx, ny) && !visited[nx, ny])
                    {
                        unvisitedDirections.Add(dir);
                    }
                }

                if (unvisitedDirections.Count > 0)
                {
                    Direction chosenDir = unvisitedDirections[random.NextInt(unvisitedDirections.Count)];
                    Int2 offset = chosenDir.ToVector();
                    int nx = current.X + offset.X;
                    int ny = current.Y + offset.Y;

                    grid.Connect(current, chosenDir);
                    visited[nx, ny] = true;
                    
                    var nextCellOpt = grid.GetCell(nx, ny);
                    if (nextCellOpt.IsSome)
                    {
                        stack.Push(nextCellOpt.GetOrElse(default));
                    }
                }
                else
                {
                    stack.Pop();
                }
            }

            if (grid.StartCell.IsNone) grid.SetStart(0, 0);
            if (grid.EndCell.IsNone) grid.SetEnd(width - 1, height - 1);
        }
    }
}
