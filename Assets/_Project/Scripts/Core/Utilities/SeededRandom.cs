using System;
using System.Collections.Generic;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// A deterministic Linear Congruential Generator (LCG) based random number generator.
    /// </summary>
    public class SeededRandom
    {
        // 64-bit LCG (Knuth MMIX constants); taking the top 31 bits avoids the
        // classic power-of-2 LCG low-bit periodicity (e.g. Next() % 4 cycling 0,1,2,3).
        private const ulong Multiplier = 6364136223846793005UL;
        private const ulong Increment = 1442695040888963407UL;
        private const double Divisor = 2147483648.0; // 2^31

        private ulong _state;

        /// <summary>
        /// Gets the original seed used to initialize this instance.
        /// </summary>
        public int Seed { get; }

        /// <summary>
        /// Gets the current state of the random number generator.
        /// </summary>
        public long CurrentState => unchecked((long)_state);

        /// <summary>
        /// Initializes a new instance of the SeededRandom class.
        /// </summary>
        public SeededRandom(int seed)
        {
            Seed = seed;
            _state = unchecked((ulong)(uint)seed);
            // Warm up one step so adjacent seeds diverge immediately in the top bits.
            Next();
        }

        private long Next()
        {
            _state = unchecked(_state * Multiplier + Increment);
            return (long)((_state >> 33) & 0x7FFFFFFFUL);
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
        public float NextFloat() => (float)(Next() / Divisor);

        /// <summary>
        /// Returns a random double-precision floating-point number that is greater than or equal to 0.0, and less than 1.0.
        /// </summary>
        public double NextDouble() => Next() / Divisor;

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
