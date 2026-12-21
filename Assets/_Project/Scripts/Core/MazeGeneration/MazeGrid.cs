using System;
using System.Collections.Generic;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// The core graph data model representing a grid of cells with directional passage connections.
    /// </summary>
    public class MazeGrid
    {
        private readonly HashSet<MazeConnection> _connections;
        private readonly MazeCell[,] _cells;

        /// <summary>
        /// Gets the width of the maze grid.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Gets the height of the maze grid.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Gets the start cell of the maze, if any.
        /// </summary>
        public Option<MazeCell> StartCell { get; private set; }

        /// <summary>
        /// Gets the end cell of the maze, if any.
        /// </summary>
        public Option<MazeCell> EndCell { get; private set; }

        /// <summary>
        /// Gets the total number of cells in the grid.
        /// </summary>
        public int CellCount => Width * Height;

        /// <summary>
        /// Gets the total number of connections (passages) in the grid.
        /// </summary>
        public int ConnectionCount => _connections.Count;

        /// <summary>
        /// Initializes a new instance of the <see cref="MazeGrid"/> class.
        /// </summary>
        /// <param name="width">The width of the grid.</param>
        /// <param name="height">The height of the grid.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if width or height are less than or equal to 0.</exception>
        public MazeGrid(int width, int height)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Width must be greater than zero.");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), "Height must be greater than zero.");
            }

            Width = width;
            Height = height;
            _connections = new HashSet<MazeConnection>();
            _cells = new MazeCell[width, height];
            StartCell = Option<MazeCell>.None;
            EndCell = Option<MazeCell>.None;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    _cells[x, y] = new MazeCell(x, y);
                }
            }
        }

        /// <summary>
        /// Gets the cell at the specified coordinates, if it exists.
        /// </summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <returns>An <see cref="Option{MazeCell}"/> containing the cell, or None if out of bounds.</returns>
        public Option<MazeCell> GetCell(int x, int y)
        {
            if (IsInBounds(x, y))
            {
                return Option<MazeCell>.Some(_cells[x, y]);
            }

            return Option<MazeCell>.None;
        }

        /// <summary>
        /// Checks if the specified coordinates are within the grid bounds.
        /// </summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <returns>True if within bounds, false otherwise.</returns>
        public bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        /// <summary>
        /// Connects two adjacent cells with a passage.
        /// </summary>
        /// <param name="a">The first cell.</param>
        /// <param name="b">The second cell.</param>
        /// <exception cref="ArgumentException">Thrown if the cells are not adjacent.</exception>
        public void Connect(MazeCell a, MazeCell b)
        {
            int dx = Math.Abs(a.X - b.X);
            int dy = Math.Abs(a.Y - b.Y);

            if ((dx == 1 && dy == 0) || (dx == 0 && dy == 1))
            {
                _connections.Add(MazeConnection.Create(a, b));
            }
            else
            {
                throw new ArgumentException($"Cells {a} and {b} are not adjacent.");
            }
        }

        /// <summary>
        /// Connects a cell to its neighbor in the specified direction.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <param name="dir">The direction to connect.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the neighbor is out of bounds.</exception>
        public void Connect(MazeCell cell, Direction dir)
        {
            Int2 offset = dir.ToVector();
            int nx = cell.X + offset.X;
            int ny = cell.Y + offset.Y;

            Option<MazeCell> neighborOpt = GetCell(nx, ny);
            
            if (neighborOpt.IsSome)
            {
                Connect(cell, neighborOpt.GetOrElse(default));
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(dir), $"Neighbor in direction {dir} is out of bounds.");
            }
        }

        /// <summary>
        /// Checks if a cell is connected to its neighbor in the specified direction.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <param name="dir">The direction.</param>
        /// <returns>True if connected, false otherwise.</returns>
        public bool IsConnected(MazeCell cell, Direction dir)
        {
            Int2 offset = dir.ToVector();
            int nx = cell.X + offset.X;
            int ny = cell.Y + offset.Y;

            Option<MazeCell> neighborOpt = GetCell(nx, ny);
            
            if (neighborOpt.IsSome)
            {
                return IsConnected(cell, neighborOpt.GetOrElse(default));
            }

            return false;
        }

        /// <summary>
        /// Checks if there is a passage connecting two cells.
        /// </summary>
        /// <param name="a">The first cell.</param>
        /// <param name="b">The second cell.</param>
        /// <returns>True if connected, false otherwise.</returns>
        public bool IsConnected(MazeCell a, MazeCell b)
        {
            return _connections.Contains(MazeConnection.Create(a, b));
        }

        /// <summary>Close an existing passage when rewinding a moving wall or a bridge.</summary>
        public bool Disconnect(MazeCell a, MazeCell b) => _connections.Remove(MazeConnection.Create(a, b));

        /// <summary>
        /// Gets all cells connected to the specified cell with their direction.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <returns>A list of connected neighbors and their directions.</returns>
        public IReadOnlyList<(MazeCell neighbor, Direction dir)> GetConnectedNeighbors(MazeCell cell)
        {
            var result = new List<(MazeCell neighbor, Direction dir)>();

            foreach (Direction dir in DirectionExtensions.All())
            {
                Int2 offset = dir.ToVector();
                int nx = cell.X + offset.X;
                int ny = cell.Y + offset.Y;

                Option<MazeCell> neighborOpt = GetCell(nx, ny);
                if (neighborOpt.IsSome)
                {
                    MazeCell neighbor = neighborOpt.GetOrElse(default);
                    if (IsConnected(cell, neighbor))
                    {
                        result.Add((neighbor, dir));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Gets all in-bounds neighbors of the specified cell regardless of connection status.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <returns>A list of neighbors and their directions.</returns>
        public IReadOnlyList<(MazeCell neighbor, Direction dir)> GetAllNeighbors(MazeCell cell)
        {
            var result = new List<(MazeCell neighbor, Direction dir)>();

            foreach (Direction dir in DirectionExtensions.All())
            {
                Int2 offset = dir.ToVector();
                int nx = cell.X + offset.X;
                int ny = cell.Y + offset.Y;

                Option<MazeCell> neighborOpt = GetCell(nx, ny);
                if (neighborOpt.IsSome)
                {
                    result.Add((neighborOpt.GetOrElse(default), dir));
                }
            }

            return result;
        }

        /// <summary>
        /// Yields all cells in the grid row by row.
        /// </summary>
        /// <returns>An enumerable of all cells.</returns>
        public IEnumerable<MazeCell> GetAllCells()
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    yield return _cells[x, y];
                }
            }
        }

        /// <summary>
        /// Sets the start cell of the maze.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <exception cref="ArgumentException">Thrown if the cell is out of bounds.</exception>
        public void SetStart(MazeCell cell)
        {
            if (!IsInBounds(cell.X, cell.Y))
            {
                throw new ArgumentException($"Cell {cell} is out of bounds.", nameof(cell));
            }
            StartCell = Option<MazeCell>.Some(_cells[cell.X, cell.Y]);
        }

        /// <summary>
        /// Sets the end cell of the maze.
        /// </summary>
        /// <param name="cell">The cell.</param>
        /// <exception cref="ArgumentException">Thrown if the cell is out of bounds.</exception>
        public void SetEnd(MazeCell cell)
        {
            if (!IsInBounds(cell.X, cell.Y))
            {
                throw new ArgumentException($"Cell {cell} is out of bounds.", nameof(cell));
            }
            EndCell = Option<MazeCell>.Some(_cells[cell.X, cell.Y]);
        }

        /// <summary>
        /// Sets the start cell of the maze using coordinates.
        /// </summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the coordinates are out of bounds.</exception>
        public void SetStart(int x, int y)
        {
            Option<MazeCell> cellOpt = GetCell(x, y);
            if (cellOpt.IsSome)
            {
                StartCell = cellOpt;
            }
            else
            {
                throw new ArgumentOutOfRangeException($"Coordinates ({x}, {y}) are out of bounds.");
            }
        }

        /// <summary>
        /// Sets the end cell of the maze using coordinates.
        /// </summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the coordinates are out of bounds.</exception>
        public void SetEnd(int x, int y)
        {
            Option<MazeCell> cellOpt = GetCell(x, y);
            if (cellOpt.IsSome)
            {
                EndCell = cellOpt;
            }
            else
            {
                throw new ArgumentOutOfRangeException($"Coordinates ({x}, {y}) are out of bounds.");
            }
        }
    }
}
