using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState
{
    /// <summary>
    /// Implementation of the game state machine using a stack for hierarchical states.
    /// </summary>
    public class GameStateMachine : IGameStateMachine
    {
        private readonly Stack<IGameState> _stateStack = new Stack<IGameState>();
        private readonly Dictionary<Type, IGameState> _states = new Dictionary<Type, IGameState>();
        private readonly IStateTransitionValidator _transitionValidator;
        private readonly SemaphoreSlim _transitionLock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Gets the currently active game state.
        /// </summary>
        public IGameState CurrentState => _stateStack.Count > 0 ? _stateStack.Peek() : null;

        /// <summary>
        /// Event fired when the state changes.
        /// </summary>
        public event Action<IGameState, IGameState> StateChanged;

        /// <summary>
        /// Initializes a new instance of the GameStateMachine.
        /// </summary>
        /// <param name="states">A collection of initialized game states to manage.</param>
        /// <param name="transitionValidator">Validator for state transitions.</param>
        public GameStateMachine(IEnumerable<IGameState> states, IStateTransitionValidator transitionValidator)
        {
            _transitionValidator = transitionValidator ?? throw new ArgumentNullException(nameof(transitionValidator));
            
            if (states != null)
            {
                foreach (var state in states)
                {
                    _states[state.GetType()] = state;
                }
            }
        }

        /// <summary>
        /// Checks if the state machine is currently in the specified state type.
        /// </summary>
        public bool IsInState<T>() where T : IGameState
        {
            return CurrentState is T;
        }

        /// <summary>
        /// Pushes a new state onto the stack.
        /// </summary>
        public async Task PushStateAsync<T>(CancellationToken ct = default) where T : IGameState
        {
            await _transitionLock.WaitAsync(ct);
            try
            {
                var nextState = GetState<T>();
                var currentState = CurrentState;

                if (currentState != null)
                {
                    if (!_transitionValidator.IsTransitionAllowed(currentState.GetType(), typeof(T)))
                    {
                        throw new InvalidOperationException($"Transition from {currentState.GetType().Name} to {typeof(T).Name} is not allowed.");
                    }
                }

                _stateStack.Push(nextState);
                
                if (currentState != null)
                {
                    await currentState.OnExitAsync(ct);
                }
                
                await nextState.OnEnterAsync(ct);
                StateChanged?.Invoke(currentState, nextState);
            }
            finally
            {
                _transitionLock.Release();
            }
        }

        /// <summary>
        /// Pops the current state off the stack.
        /// </summary>
        public async Task PopStateAsync(CancellationToken ct = default)
        {
            await _transitionLock.WaitAsync(ct);
            try
            {
                if (_stateStack.Count == 0)
                {
                    throw new InvalidOperationException("Cannot pop from an empty state stack.");
                }

                var currentState = _stateStack.Peek();

                if (!_transitionValidator.IsPopAllowed(currentState.GetType()))
                {
                    throw new InvalidOperationException($"State {currentState.GetType().Name} is not allowed to be popped.");
                }

                _stateStack.Pop();
                await currentState.OnExitAsync(ct);

                var nextState = CurrentState; // Now the previous one
                if (nextState != null)
                {
                    await nextState.OnEnterAsync(ct);
                }

                StateChanged?.Invoke(currentState, nextState);
            }
            finally
            {
                _transitionLock.Release();
            }
        }

        /// <summary>
        /// Replaces the current state with a new one.
        /// </summary>
        public async Task ReplaceStateAsync<T>(CancellationToken ct = default) where T : IGameState
        {
            await _transitionLock.WaitAsync(ct);
            try
            {
                var nextState = GetState<T>();
                var currentState = CurrentState;

                if (currentState != null)
                {
                    if (!_transitionValidator.IsTransitionAllowed(currentState.GetType(), typeof(T)))
                    {
                        throw new InvalidOperationException($"Replacement from {currentState.GetType().Name} to {typeof(T).Name} is not allowed.");
                    }
                    _stateStack.Pop();
                    await currentState.OnExitAsync(ct);
                }

                _stateStack.Push(nextState);
                await nextState.OnEnterAsync(ct);
                StateChanged?.Invoke(currentState, nextState);
            }
            finally
            {
                _transitionLock.Release();
            }
        }

        private IGameState GetState<T>() where T : IGameState
        {
            if (_states.TryGetValue(typeof(T), out var state))
            {
                return state;
            }
            throw new InvalidOperationException($"State of type {typeof(T).Name} is not registered in the state machine.");
        }
    }
}
