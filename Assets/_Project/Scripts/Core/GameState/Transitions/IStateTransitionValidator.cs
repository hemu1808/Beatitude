using System;

namespace Beatitude.Core.GameState
{
    /// <summary>
    /// Validates transitions between game states.
    /// </summary>
    public interface IStateTransitionValidator
    {
        /// <summary>
        /// Checks if a transition between two states is allowed.
        /// </summary>
        /// <param name="fromState">The state to transition from.</param>
        /// <param name="toState">The state to transition to.</param>
        /// <returns>True if allowed, false otherwise.</returns>
        bool IsTransitionAllowed(Type fromState, Type toState);

        /// <summary>
        /// Checks if popping the given state is allowed.
        /// </summary>
        /// <param name="currentState">The state to pop.</param>
        /// <returns>True if popping is allowed, false otherwise.</returns>
        bool IsPopAllowed(Type currentState);
    }
}
