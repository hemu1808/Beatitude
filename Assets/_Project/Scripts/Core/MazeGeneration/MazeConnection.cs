using System;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// Represents an undirected passage between two adjacent cells.
    /// </summary>
    public readonly struct MazeConnection : IEquatable<MazeConnection>
    {
        /// <summary>
        /// Gets the first cell in the connection.
        /// </summary>
        public MazeCell CellA { get; }

        /// <summary>
        /// Gets the second cell in the connection.
        /// </summary>
        public MazeCell CellB { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="MazeConnection"/> struct.
        /// </summary>
        /// <param name="a">The first cell.</param>
        /// <param name="b">The second cell.</param>
        private MazeConnection(MazeCell a, MazeCell b)
        {
            // Normalize order for consistent hashing and equality
            if (a.X < b.X || (a.X == b.X && a.Y < b.Y))
            {
                CellA = a;
                CellB = b;
            }
            else
            {
                CellA = b;
                CellB = a;
            }
        }

        /// <summary>
        /// Creates a new undirected connection between two cells.
        /// </summary>
        /// <param name="a">The first cell.</param>
        /// <param name="b">The second cell.</param>
        /// <returns>A new <see cref="MazeConnection"/>.</returns>
        public static MazeConnection Create(MazeCell a, MazeCell b)
        {
            return new MazeConnection(a, b);
        }

        /// <summary>
        /// Determines whether the specified <see cref="MazeConnection"/> is equal to the current <see cref="MazeConnection"/>.
        /// </summary>
        public bool Equals(MazeConnection other)
        {
            // Because constructor normalizes order, we can check A == A and B == B
            return CellA.Equals(other.CellA) && CellB.Equals(other.CellB);
        }

        /// <summary>
        /// Determines whether the specified object is equal to the current <see cref="MazeConnection"/>.
        /// </summary>
        public override bool Equals(object obj)
        {
            return obj is MazeConnection other && Equals(other);
        }

        /// <summary>
        /// Serves as the default hash function.
        /// </summary>
        public override int GetHashCode()
        {
            // Endpoints are ordered in the constructor. A plain XOR cancels the
            // shared row or column of adjacent cells, piling edges into a few buckets.
            return unchecked((CellA.GetHashCode() * 31) ^ CellB.GetHashCode());
        }

        /// <summary>
        /// Determines whether two specified <see cref="MazeConnection"/> instances have the same value.
        /// </summary>
        public static bool operator ==(MazeConnection left, MazeConnection right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Determines whether two specified <see cref="MazeConnection"/> instances have different values.
        /// </summary>
        public static bool operator !=(MazeConnection left, MazeConnection right)
        {
            return !left.Equals(right);
        }
    }
}
