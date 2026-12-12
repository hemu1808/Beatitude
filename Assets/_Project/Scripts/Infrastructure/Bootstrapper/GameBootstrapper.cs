using Beatitude.Audio;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;

namespace Beatitude.Infrastructure.Bootstrapper
{
    /// <summary>
    /// Entry point component attached to the boot scene.
    /// Initializes services in dependency order, then hands off to the game state machine.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameBootstrapper : MonoBehaviour
    {
        [SerializeField] private bool _skipToGameplay;

        private IGameStateMachine _gameStateMachine;
        private ISaveService _saveService;
        private ISettingsService _settingsService;
        private IAudioService _audioService;

        /// <summary>
        /// Method injection endpoint for VContainer DI container.
        /// </summary>
        [Inject]
        public void Construct(
            IGameStateMachine gameStateMachine,
            ISaveService saveService,
            ISettingsService settingsService,
            IAudioService audioService)
        {
            _gameStateMachine = gameStateMachine;
            _saveService = saveService;
            _settingsService = settingsService;
            _audioService = audioService;
        }

        private async void Start()
        {
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
            await BootstrapAsync();
        }

        private async UniTask BootstrapAsync()
        {
            // BootState loads save data, settings, and progression in dependency order
            await _gameStateMachine.PushStateAsync<BootState>();
            if (_gameStateMachine.CurrentState is BootState boot && boot.LoadError != null) return;

            if (_skipToGameplay)
            {
                await _gameStateMachine.ReplaceStateAsync<GameplayState>();
            }
            else
            {
                await _gameStateMachine.ReplaceStateAsync<MainMenuState>();
            }
        }
    }
}
