using System.Collections.Generic;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Pathfinding
{
    /// <summary>
    /// Contract for finding an optimal path between two <see cref="MazeCell"/> positions on a <see cref="MazeGrid"/>.
    /// </summary>
    public interface IPathfinder
    {
        /// <summary>
        /// Computes the shortest path from <paramref name="start"/> to <paramref name="goal"/>,
        /// returning <see cref="Option{T}.None"/> if no connected path exists.
        /// </summary>
        Option<IReadOnlyList<MazeCell>> FindPath(MazeGrid grid, MazeCell start, MazeCell goal);
    }
}
