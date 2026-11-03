using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Collectibles
{
    /// <summary>
    /// Tracks all active <see cref="ICollectible"/> instances in the current maze and resolves pickups by cell.
    /// </summary>
    public sealed class CollectibleRegistry
    {
        private readonly Dictionary<MazeCell, ICollectible> _byCell = new Dictionary<MazeCell, ICollectible>();

        /// <summary>Gets the total number of registered collectibles in the current maze.</summary>
        public int TotalCount => _byCell.Count;

        /// <summary>Gets the number of collectibles collected so far.</summary>
        public int CollectedCount => _byCell.Values.Count(c => c.IsCollected);

        /// <summary>
        /// Registers a collectible at its designated cell.
        /// </summary>
        public void Register(ICollectible collectible)
        {
            if (collectible == null) return;
            _byCell[collectible.Cell] = collectible;
        }

        /// <summary>
        /// Attempts to collect an uncollected item at <paramref name="cell"/>.
        /// </summary>
        public Option<CollectibleData> TryCollectAt(MazeCell cell)
        {
            if (_byCell.TryGetValue(cell, out ICollectible item) && item.TryCollect())
            {
                return Option<CollectibleData>.Some(item.Data);
            }

            return Option<CollectibleData>.None;
        }

        /// <summary>Gets all registered collectibles.</summary>
        public IReadOnlyCollection<ICollectible> GetAll() => _byCell.Values;

        /// <summary>Clears all collectibles from the registry.</summary>
        public void Clear() => _byCell.Clear();
    }
}
