using System;

namespace Beatitude.Core.GameState.Transitions
{
    /// <summary>
    /// Represents an explicit, validated transition edge between two <see cref="States.IGameState"/> types.
    /// </summary>
    public interface IStateTransition
    {
        /// <summary>Gets the source state type.</summary>
        Type FromState { get; }

        /// <summary>Gets the destination state type.</summary>
        Type ToState { get; }

        /// <summary>Gets a value indicating whether this transition pushes an overlay rather than replacing the active state.</summary>
        bool IsOverlayPush { get; }
    }

    /// <summary>
    /// Immutable value descriptor implementing <see cref="IStateTransition"/>.
    /// </summary>
    public readonly struct StateTransition : IStateTransition, IEquatable<StateTransition>
    {
        public Type FromState { get; }
        public Type ToState { get; }
        public bool IsOverlayPush { get; }

        public StateTransition(Type fromState, Type toState, bool isOverlayPush = false)
        {
            FromState = fromState ?? throw new ArgumentNullException(nameof(fromState));
            ToState = toState ?? throw new ArgumentNullException(nameof(toState));
            IsOverlayPush = isOverlayPush;
        }

        public bool Equals(StateTransition other)
        {
            return FromState == other.FromState &&
                   ToState == other.ToState &&
                   IsOverlayPush == other.IsOverlayPush;
        }

        public override bool Equals(object obj) => obj is StateTransition other && Equals(other);

        public override int GetHashCode()
        {
            int hash = (FromState != null ? FromState.GetHashCode() : 0) * 397;
            hash ^= ToState != null ? ToState.GetHashCode() : 0;
            return (hash * 397) ^ IsOverlayPush.GetHashCode();
        }
    }
}
