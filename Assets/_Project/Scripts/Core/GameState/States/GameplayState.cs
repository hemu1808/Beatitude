using System;
using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Core gameplay state.
    /// Pure C# — invokes enter/exit hooks configured by the DI composition root.
    /// </summary>
    public class GameplayState : IGameState
    {
        private readonly Action _onEnter;
        private readonly Action _onExit;

        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "Gameplay";

        /// <summary>
        /// Initializes a new instance of <see cref="GameplayState"/>.
        /// </summary>
        /// <param name="onEnter">Optional callback invoked when gameplay begins.</param>
        /// <param name="onExit">Optional callback invoked when gameplay exits.</param>
        public GameplayState(Action onEnter = null, Action onExit = null)
        {
            _onEnter = onEnter;
            _onExit = onExit;
        }

        /// <summary>
        /// Called when the state is entered.
        /// </summary>
        public Task OnEnterAsync(CancellationToken ct = default)
        {
            _onEnter?.Invoke();
            return Task.CompletedTask;
        }

        /// <summary>
        /// Called every frame while the state is active.
        /// </summary>
        public void OnUpdate(float deltaTime) { }

        /// <summary>
        /// Called when the state is exited.
        /// </summary>
        public Task OnExitAsync(CancellationToken ct = default)
        {
            _onExit?.Invoke();
            return Task.CompletedTask;
        }
    }
}
