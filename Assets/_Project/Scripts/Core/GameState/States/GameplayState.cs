using System.Threading;
using System.Threading.Tasks;
using Beatitude.Systems.Analytics;
using Beatitude.Audio;
using Beatitude.Systems.Progression;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Core gameplay state.
    /// </summary>
    public class GameplayState : IGameState
    {
        private readonly IAnalyticsService _analyticsService;
        private readonly IAudioService _audioService;
        private readonly IProgressionService _progressionService;

        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "Gameplay";

        /// <summary>
        /// Initializes a new instance of GameplayState.
        /// </summary>
        public GameplayState(IAnalyticsService analyticsService, IAudioService audioService, IProgressionService progressionService)
        {
            _analyticsService = analyticsService;
            _audioService = audioService;
            _progressionService = progressionService;
        }

        /// <summary>
        /// Called when the state is entered.
        /// </summary>
        public Task OnEnterAsync(CancellationToken ct = default)
        {
            _analyticsService?.RecordEvent("gameplay_started");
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
            _analyticsService?.RecordEvent("gameplay_ended");
            return Task.CompletedTask;
        }
    }
}
