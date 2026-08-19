using System.Threading;
using System.Threading.Tasks;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Main menu state.
    /// </summary>
    public class MainMenuState : IGameState
    {
        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "MainMenu";

        /// <summary>
        /// Initializes a new instance of MainMenuState.
        /// </summary>
        public MainMenuState()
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
