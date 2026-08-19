using System;
using System.Collections.Generic;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// A deterministic Linear Congruential Generator (LCG) based random number generator.
    /// </summary>
    public class SeededRandom
    {
        private const long Multiplier = 1103515245L;
        private const long Increment = 12345L;
        private const long Modulus = 2147483648L; // 2^31

        /// <summary>
        /// Gets the original seed used to initialize this instance.
        /// </summary>
        public int Seed { get; }

        /// <summary>
        /// Gets the current state of the random number generator.
        /// </summary>
        public long CurrentState { get; private set; }

        /// <summary>
        /// Initializes a new instance of the SeededRandom class.
        /// </summary>
        public SeededRandom(int seed)
        {
            Seed = seed;
            CurrentState = seed;
        }

        private long Next()
        {
            CurrentState = (Multiplier * CurrentState + Increment) % Modulus;
            return CurrentState;
        }

        /// <summary>
        /// Returns a non-negative random integer.
        /// </summary>
        public int NextInt() => (int)Next();

        /// <summary>
        /// Returns a non-negative random integer that is less than the specified maximum.
        /// </summary>
        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            return (int)(Next() % maxExclusive);
        }

        /// <summary>
        /// Returns a random integer that is within a specified range.
        /// </summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            return minInclusive + (int)(Next() % (maxExclusive - minInclusive));
        }

        /// <summary>
        /// Returns a random floating-point number that is greater than or equal to 0.0, and less than 1.0.
        /// </summary>
        public float NextFloat() => (float)Next() / Modulus;

        /// <summary>
        /// Returns a random double-precision floating-point number that is greater than or equal to 0.0, and less than 1.0.
        /// </summary>
        public double NextDouble() => (double)Next() / Modulus;

        /// <summary>
        /// Returns a random boolean value.
        /// </summary>
        public bool NextBool() => (Next() % 2) == 0;

        /// <summary>
        /// Shuffles the specified list using the Fisher-Yates algorithm.
        /// </summary>
        public void Shuffle<T>(IList<T> list)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = NextInt(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }

        /// <summary>
        /// Creates a child random number generator from the current state.
        /// </summary>
        public SeededRandom Fork() => new SeededRandom(NextInt());
    }
}
