using System;
using System.Collections.Generic;

namespace Beatitude.Core.GameState
{
    /// <summary>
    /// Default implementation for state transition validation.
    /// </summary>
    public class StateTransitionValidator : IStateTransitionValidator
    {
        private readonly Dictionary<Type, HashSet<Type>> _allowedTransitions;
        private readonly HashSet<Type> _nonPoppableStates;

        /// <summary>
        /// Initializes a new instance of StateTransitionValidator with default rules.
        /// </summary>
        public StateTransitionValidator()
        {
            _allowedTransitions = new Dictionary<Type, HashSet<Type>>();
            _nonPoppableStates = new HashSet<Type>();
            
            // Default configuration
            // BootState can transition to MainMenuState
            AllowTransition(typeof(Beatitude.Core.GameState.States.BootState), typeof(Beatitude.Core.GameState.States.MainMenuState));

            // MainMenuState to GameplayState
            AllowTransition(typeof(Beatitude.Core.GameState.States.MainMenuState), typeof(Beatitude.Core.GameState.States.GameplayState));

            // Return to the menu if level initialization fails.
            AllowTransition(typeof(Beatitude.Core.GameState.States.GameplayState), typeof(Beatitude.Core.GameState.States.MainMenuState));
            AllowTransition(typeof(Beatitude.Core.GameState.States.GameplayState), typeof(Beatitude.Core.GameState.States.PausedState));
            AllowTransition(typeof(Beatitude.Core.GameState.States.GameplayState), typeof(Beatitude.Core.GameState.States.LevelCompleteState));
            AllowTransition(typeof(Beatitude.Core.GameState.States.GameplayState), typeof(Beatitude.Core.GameState.States.GameOverState));

            // PausedState can only go back to GameplayState
            AllowTransition(typeof(Beatitude.Core.GameState.States.PausedState), typeof(Beatitude.Core.GameState.States.GameplayState));

            // LevelCompleteState can go to GameplayState or MainMenuState
            AllowTransition(typeof(Beatitude.Core.GameState.States.LevelCompleteState), typeof(Beatitude.Core.GameState.States.GameplayState));
            AllowTransition(typeof(Beatitude.Core.GameState.States.LevelCompleteState), typeof(Beatitude.Core.GameState.States.MainMenuState));

            // GameOverState to MainMenuState
            AllowTransition(typeof(Beatitude.Core.GameState.States.GameOverState), typeof(Beatitude.Core.GameState.States.MainMenuState));

            // BootState is the root and cannot be popped
            _nonPoppableStates.Add(typeof(Beatitude.Core.GameState.States.BootState));
        }

        /// <summary>
        /// Adds a rule allowing transition from one state to another.
        /// </summary>
        public void AllowTransition(Type fromState, Type toState)
        {
            if (!_allowedTransitions.TryGetValue(fromState, out var toStates))
            {
                toStates = new HashSet<Type>();
                _allowedTransitions[fromState] = toStates;
            }
            toStates.Add(toState);
        }

        /// <summary>
        /// Checks if a transition is permitted based on configured rules.
        /// </summary>
        public bool IsTransitionAllowed(Type fromState, Type toState)
        {
            if (fromState == typeof(Beatitude.Core.GameState.States.BootState))
            {
                if (toState == typeof(Beatitude.Core.GameState.States.GameOverState) || 
                    toState == typeof(Beatitude.Core.GameState.States.PausedState))
                {
                    return false;
                }
                return true; // Boot can transition to most things initially
            }

            if (_allowedTransitions.TryGetValue(fromState, out var allowedStates))
            {
                return allowedStates.Contains(toState);
            }
            return false;
        }

        /// <summary>
        /// Checks if popping the state is allowed.
        /// </summary>
        public bool IsPopAllowed(Type currentState)
        {
            return !_nonPoppableStates.Contains(currentState);
        }
    }
}
