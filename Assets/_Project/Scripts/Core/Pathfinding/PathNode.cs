using System;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Core.Pathfinding
{
    /// <summary>
    /// Represents a search frontier node used by <see cref="AStarPathfinder"/>.
    /// </summary>
    public readonly struct PathNode : IComparable<PathNode>
    {
        public MazeCell Cell { get; }
        public float GCost { get; }
        public float HCost { get; }
        public float FCost => GCost + HCost;

        public PathNode(MazeCell cell, float gCost, float hCost)
        {
            Cell = cell;
            GCost = gCost;
            HCost = hCost;
        }

        public int CompareTo(PathNode other)
        {
            int fCmp = FCost.CompareTo(other.FCost);
            return fCmp != 0 ? fCmp : HCost.CompareTo(other.HCost);
        }
    }
}
