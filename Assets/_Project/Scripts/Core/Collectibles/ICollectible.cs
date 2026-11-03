using Beatitude.Core.MazeGeneration;

namespace Beatitude.Core.Collectibles
{
    /// <summary>
    /// Contract for an interactive collectible item placed in a <see cref="MazeCell"/>.
    /// </summary>
    public interface ICollectible
    {
        /// <summary>Gets the immutable collectible descriptor.</summary>
        CollectibleData Data { get; }

        /// <summary>Gets the grid cell where this collectible is located.</summary>
        MazeCell Cell { get; }

        /// <summary>Gets a value indicating whether this collectible has already been picked up.</summary>
        bool IsCollected { get; }

        /// <summary>Marks this collectible as collected and returns true if it was previously uncollected.</summary>
        bool TryCollect();
    }
}
