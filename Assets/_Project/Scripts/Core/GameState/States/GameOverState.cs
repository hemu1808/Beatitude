using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Game over state.
    /// </summary>
    public class GameOverState : IGameState
    {
        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "GameOver";

        /// <summary>
        /// Initializes a new instance of GameOverState.
        /// </summary>
        public GameOverState()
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
