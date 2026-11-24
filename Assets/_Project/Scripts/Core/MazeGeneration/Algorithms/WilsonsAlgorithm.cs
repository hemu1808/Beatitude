using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration.Algorithms
{
    /// <summary>
    /// Implements Wilson's Loop-Erased Random Walk algorithm for maze generation.
    /// </summary>
    public sealed class WilsonsAlgorithm : IMazeAlgorithm
    {
        /// <inheritdoc />
        public string Name => "Wilson's Algorithm";

        /// <inheritdoc />
        public string Description => "Produces perfectly unbiased uniform spanning trees.";

        /// <inheritdoc />
        public void Generate(MazeGrid grid, SeededRandom random)
        {
            int width = grid.Width;
            int height = grid.Height;
            if (width == 0 || height == 0) return;

            bool[,] inMaze = new bool[width, height];
            Direction?[,] walk = new Direction?[width, height];

            int remaining = width * height;

            // Step 1: Mark a random cell as part of the maze
            int startX = random.NextInt(width);
            int startY = random.NextInt(height);
            inMaze[startX, startY] = true;
            remaining--;

            Direction[] allDirections = DirectionExtensions.All();

            // Step 5: Repeat until all cells are in the maze
            while (remaining > 0)
            {
                // Step 2: Pick any unvisited cell as walk start
                int cx = 0, cy = 0;
                bool foundUnvisited = false;
                for (int y = 0; y < height && !foundUnvisited; y++)
                {
                    for (int x = 0; x < width && !foundUnvisited; x++)
                    {
                        if (!inMaze[x, y])
                        {
                            cx = x;
                            cy = y;
                            foundUnvisited = true;
                        }
                    }
                }

                if (!foundUnvisited) break;

                int walkStartX = cx;
                int walkStartY = cy;

                // Step 3: Perform random walk
                while (!inMaze[cx, cy])
                {
                    Direction dir;
                    int nx, ny;
                    do
                    {
                        dir = allDirections[random.NextInt(allDirections.Length)];
                        Int2 offset = dir.ToVector();
                        nx = cx + offset.X;
                        ny = cy + offset.Y;
                    } while (!grid.IsInBounds(nx, ny));

                    walk[cx, cy] = dir;
                    cx = nx;
                    cy = ny;
                }

                // Step 4: Trace back from walk start adding to maze
                cx = walkStartX;
                cy = walkStartY;
                while (!inMaze[cx, cy])
                {
                    var cellOpt = grid.GetCell(cx, cy);
                    if (cellOpt.IsNone) break;
                    
                    Direction dir = walk[cx, cy].Value;
                    grid.Connect(cellOpt.GetOrElse(default), dir);
                    inMaze[cx, cy] = true;
                    remaining--;
                    
                    Int2 offset = dir.ToVector();
                    cx += offset.X;
                    cy += offset.Y;
                }
            }

            if (grid.StartCell.IsNone) grid.SetStart(0, 0);
            if (grid.EndCell.IsNone) grid.SetEnd(width - 1, height - 1);
        }
    }
}
