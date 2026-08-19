using System;
using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState
{
    /// <summary>
    /// Represents a state machine that manages game states.
    /// </summary>
    public interface IGameStateMachine
    {
        /// <summary>
        /// Gets the currently active game state.
        /// </summary>
        IGameState CurrentState { get; }

        /// <summary>
        /// Checks if the state machine is currently in the specified state type.
        /// </summary>
        /// <typeparam name="T">The type of the state to check.</typeparam>
        /// <returns>True if the current state is of type T, false otherwise.</returns>
        bool IsInState<T>() where T : IGameState;

        /// <summary>
        /// Pushes a new state onto the stack, making it the current state.
        /// </summary>
        /// <typeparam name="T">The type of the state to push.</typeparam>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A task representing the asynchronous transition.</returns>
        Task PushStateAsync<T>(CancellationToken ct = default) where T : IGameState;

        /// <summary>
        /// Pops the current state off the stack, resuming the previous state.
        /// </summary>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A task representing the asynchronous transition.</returns>
        Task PopStateAsync(CancellationToken ct = default);

        /// <summary>
        /// Replaces the current state with a new state.
        /// </summary>
        /// <typeparam name="T">The type of the state to transition to.</typeparam>
        /// <param name="ct">Cancellation token.</param>
        /// <returns>A task representing the asynchronous transition.</returns>
        Task ReplaceStateAsync<T>(CancellationToken ct = default) where T : IGameState;

        /// <summary>
        /// Event fired when the state changes. Provides the previous state and the new state.
        /// </summary>
        event Action<IGameState, IGameState> StateChanged;
    }
}
