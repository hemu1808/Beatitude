using System.Threading;
using System.Threading.Tasks;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;

namespace Beatitude.Core.GameState.States
{
    /// <summary>
    /// Initial state for bootstrapping the game, loading save data and settings.
    /// </summary>
    public class BootState : IGameState
    {
        private readonly ISaveService _saveService;
        private readonly ISettingsService _settingsService;

        /// <summary>
        /// Gets the name of the state.
        /// </summary>
        public string Name => "Boot";

        /// <summary>
        /// Initializes a new instance of BootState.
        /// </summary>
        public BootState(ISaveService saveService, ISettingsService settingsService)
        {
            _saveService = saveService;
            _settingsService = settingsService;
        }

        /// <summary>
        /// Loads systems on entry.
        /// </summary>
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            if (_settingsService != null)
                await _settingsService.LoadAsync();
                
            if (_saveService != null)
                await _saveService.LoadAsync();
        }

        /// <summary>
        /// Update loop.
        /// </summary>
        public void OnUpdate(float deltaTime) { }

        /// <summary>
        /// Cleanup on exit.
        /// </summary>
        public Task OnExitAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }
}
