using System;
using System.Collections.Generic;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// Represents a generic 2D grid.
    /// </summary>
    public class Grid2D<T>
    {
        private readonly T[,] _data;

        /// <summary>
        /// Gets the width of the grid.
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Gets the height of the grid.
        /// </summary>
        public int Height { get; }

        /// <summary>
        /// Initializes a new instance of the Grid2D class.
        /// </summary>
        public Grid2D(int width, int height)
        {
            if (width < 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 0) throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;
            _data = new T[width, height];
        }

        /// <summary>
        /// Gets or sets the value at the specified coordinates.
        /// </summary>
        public T this[int x, int y]
        {
            get
            {
                if (!IsInBounds(x, y)) throw new ArgumentOutOfRangeException($"Coordinates ({x}, {y}) are out of bounds.");
                return _data[x, y];
            }
            set
            {
                if (!IsInBounds(x, y)) throw new ArgumentOutOfRangeException($"Coordinates ({x}, {y}) are out of bounds.");
                _data[x, y] = value;
            }
        }

        /// <summary>
        /// Checks if the coordinates are within the grid bounds.
        /// </summary>
        public bool IsInBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        /// <summary>
        /// Attempts to get the value at the specified coordinates.
        /// </summary>
        public Option<T> TryGet(int x, int y)
        {
            if (IsInBounds(x, y))
            {
                return Option<T>.Some(_data[x, y]);
            }
            return Option<T>.None;
        }

        /// <summary>
        /// Fills the entire grid with the specified value.
        /// </summary>
        public void Fill(T value)
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    _data[x, y] = value;
                }
            }
        }

        /// <summary>
        /// Executes an action for each cell in the grid.
        /// </summary>
        public void ForEach(Action<int, int, T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    action(x, y, _data[x, y]);
                }
            }
        }

        /// <summary>
        /// Gets all coordinates in the grid.
        /// </summary>
        public IEnumerable<(int x, int y)> GetAllCoordinates()
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    yield return (x, y);
                }
            }
        }
    }
}
