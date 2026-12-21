using System;
using Beatitude.Core.MazeGeneration;

namespace Beatitude.Core.Collectibles
{
    /// <summary>
    /// Categories of collectibles that can spawn in a maze.
    /// </summary>
    public enum CollectibleType
    {
        /// <summary>Luminous harmonic orb that grants bonus score and relieves musical tension.</summary>
        LightOrb = 0,

        /// <summary>Resonant key that unlocks a gate or mechanism.</summary>
        ResonantKey = 1,

        /// <summary>Rare star shard found in deep dead ends.</summary>
        StarShard = 2
    }

    /// <summary>
    /// Immutable descriptor for a collectible item in the Core layer.
    /// </summary>
    public readonly struct CollectibleData : IEquatable<CollectibleData>
    {
        public string Id { get; }
        public CollectibleType Type { get; }
        public int PointValue { get; }

        public CollectibleData(string id, CollectibleType type, int pointValue = 250)
        {
            Id = id ?? string.Empty;
            Type = type;
            PointValue = pointValue;
        }

        public bool Equals(CollectibleData other)
        {
            return string.Equals(Id, other.Id, StringComparison.Ordinal) &&
                   Type == other.Type &&
                   PointValue == other.PointValue;
        }

        public override bool Equals(object obj) => obj is CollectibleData other && Equals(other);

        public override int GetHashCode() => (Id != null ? Id.GetHashCode() : 0) ^ ((int)Type * 397);
    }

    /// <summary>
    /// Pure C# runtime instance of <see cref="ICollectible"/> placed on a <see cref="MazeGrid"/>.
    /// </summary>
    public sealed class CollectibleInstance : ICollectible
    {
        public CollectibleData Data { get; }
        public MazeCell Cell { get; }
        public bool IsCollected { get; private set; }

        public CollectibleInstance(CollectibleData data, MazeCell cell)
        {
            Data = data;
            Cell = cell;
        }

        public void RestoreCollected(bool collected) => IsCollected = collected;

        public bool TryCollect()
        {
            if (IsCollected) return false;
            IsCollected = true;
            return true;
        }
    }
}
