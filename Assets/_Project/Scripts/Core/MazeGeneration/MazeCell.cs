using System;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// Represents a single cell in the maze grid.
    /// </summary>
    public readonly struct MazeCell : IEquatable<MazeCell>
    {
        /// <summary>
        /// Gets the X coordinate of the cell.
        /// </summary>
        public int X { get; }

        /// <summary>
        /// Gets the Y coordinate of the cell.
        /// </summary>
        public int Y { get; }

        /// <summary>
        /// Gets the position of the cell as an Int2.
        /// </summary>
        public Int2 Position => new Int2(X, Y);

        /// <summary>
        /// Initializes a new instance of the <see cref="MazeCell"/> struct.
        /// </summary>
        /// <param name="x">The X coordinate.</param>
        /// <param name="y">The Y coordinate.</param>
        public MazeCell(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>
        /// Determines whether the specified <see cref="MazeCell"/> is equal to the current <see cref="MazeCell"/>.
        /// </summary>
        public bool Equals(MazeCell other)
        {
            return X == other.X && Y == other.Y;
        }

        /// <summary>
        /// Determines whether the specified object is equal to the current <see cref="MazeCell"/>.
        /// </summary>
        public override bool Equals(object obj)
        {
            return obj is MazeCell other && Equals(other);
        }

        /// <summary>
        /// Serves as the default hash function.
        /// </summary>
        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Y;
            }
        }

        /// <summary>
        /// Determines whether two specified <see cref="MazeCell"/> instances have the same value.
        /// </summary>
        public static bool operator ==(MazeCell left, MazeCell right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two specified <see cref="MazeCell"/> instances have different values.
        /// </summary>
        public static bool operator !=(MazeCell left, MazeCell right)
        {
            return !left.Equals(right);
        }

        /// <summary>
        /// Returns a string that represents the current <see cref="MazeCell"/>.
        /// </summary>
        public override string ToString()
        {
            return $"({X}, {Y})";
        }
    }
}
