using System;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// Represents a 2D integer vector.
    /// </summary>
    public readonly struct Int2 : IEquatable<Int2>
    {
        public readonly int X;
        public readonly int Y;

        public Int2(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static readonly Int2 Zero = new Int2(0, 0);
        public static readonly Int2 Up = new Int2(0, 1);
        public static readonly Int2 Down = new Int2(0, -1);
        public static readonly Int2 Left = new Int2(-1, 0);
        public static readonly Int2 Right = new Int2(1, 0);

        public bool Equals(Int2 other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Int2 other && Equals(other);
        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(Int2 left, Int2 right) => left.Equals(right);
        public static bool operator !=(Int2 left, Int2 right) => !left.Equals(right);
        public static Int2 operator +(Int2 a, Int2 b) => new Int2(a.X + b.X, a.Y + b.Y);
        public static Int2 operator -(Int2 a, Int2 b) => new Int2(a.X - b.X, a.Y - b.Y);
    }

    /// <summary>
    /// Represents a cardinal direction.
    /// </summary>
    public enum Direction
    {
        North,
        East,
        South,
        West
    }

    /// <summary>
    /// Extension methods for the Direction enum.
    /// </summary>
    public static class DirectionExtensions
    {
        private static readonly Direction[] _all = { Direction.North, Direction.East, Direction.South, Direction.West };

        /// <summary>
        /// Gets the opposite direction.
        /// </summary>
        public static Direction Opposite(this Direction d) => d switch
        {
            Direction.North => Direction.South,
            Direction.East => Direction.West,
            Direction.South => Direction.North,
            Direction.West => Direction.East,
            _ => throw new ArgumentOutOfRangeException(nameof(d))
        };

        /// <summary>
        /// Converts the direction to an Int2 vector.
        /// </summary>
        public static Int2 ToVector(this Direction d) => d switch
        {
            Direction.North => Int2.Up,
            Direction.East => Int2.Right,
            Direction.South => Int2.Down,
            Direction.West => Int2.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(d))
        };

        /// <summary>
        /// Gets an array of all cardinal directions.
        /// </summary>
        public static Direction[] All() => _all;

        /// <summary>
        /// Turns left by 90 degrees.
        /// </summary>
        public static Direction TurnLeft(this Direction d) => d switch
        {
            Direction.North => Direction.West,
            Direction.East => Direction.North,
            Direction.South => Direction.East,
            Direction.West => Direction.South,
            _ => throw new ArgumentOutOfRangeException(nameof(d))
        };

        /// <summary>
        /// Turns right by 90 degrees.
        /// </summary>
        public static Direction TurnRight(this Direction d) => d switch
        {
            Direction.North => Direction.East,
            Direction.East => Direction.South,
            Direction.South => Direction.West,
            Direction.West => Direction.North,
            _ => throw new ArgumentOutOfRangeException(nameof(d))
        };
    }
}
