using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Overlay state for paused game.
    /// </summary>
    public class PausedState : IGameState
    {
        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "Paused";

        /// <summary>
        /// Initializes a new instance of PausedState.
        /// </summary>
        public PausedState()
        {
        }

        /// <summary>
        /// Called when the state is entered.
        /// </summary>
        public Task OnEnterAsync(CancellationToken ct = default)
        {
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
            return Task.CompletedTask;
        }
    }
}
