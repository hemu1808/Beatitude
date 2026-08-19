using System.Threading;
using System.Threading.Tasks;
using Beatitude.Systems.Progression;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// State when a level is completed.
    /// </summary>
    public class LevelCompleteState : IGameState
    {
        private readonly IProgressionService _progressionService;

        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "LevelComplete";

        /// <summary>
        /// Initializes a new instance of LevelCompleteState.
        /// </summary>
        public LevelCompleteState(IProgressionService progressionService)
        {
            _progressionService = progressionService;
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
