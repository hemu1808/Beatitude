using Beatitude.Core.Utilities;

namespace Beatitude.Core.MazeGeneration
{
    /// <summary>
    /// Defines the contract for an algorithm that generates a maze on a given grid.
    /// </summary>
    public interface IMazeAlgorithm
    {
        /// <summary>
        /// Gets the human-readable name of the algorithm.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets a description of the characteristics of the mazes produced by this algorithm.
        /// </summary>
        string Description { get; }

        /// <summary>
        /// Generates the maze on the provided grid using the given random number generator.
        /// </summary>
        /// <param name="grid">The grid to generate the maze on.</param>
        /// <param name="random">The random number generator for deterministic generation.</param>
        void Generate(MazeGrid grid, SeededRandom random);
    }
}
