using System;

namespace Beatitude.Core.MazeGeneration.Seed
{
    /// <summary>
    /// Generates reproducible seeds for maze generation.
    /// </summary>
    public static class MazeSeedGenerator
    {
        /// <summary>
        /// Generates a deterministic hash from an arbitrary string.
        /// </summary>
        public static int FromString(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return 0;
            }

            int hash = 0;
            unchecked
            {
                foreach (char c in key)
                {
                    hash = hash * 31 + c;
                }
            }
            return hash;
        }

        /// <summary>
        /// Generates a high-entropy seed.
        /// </summary>
        public static int FromEntropy()
        {
            return Environment.TickCount ^ Guid.NewGuid().GetHashCode();
        }

        /// <summary>
        /// Combines two seeds deterministically.
        /// </summary>
        public static int Combine(int seed1, int seed2)
        {
            unchecked
            {
                return (seed1 * 397) ^ seed2;
            }
        }
    }
}
