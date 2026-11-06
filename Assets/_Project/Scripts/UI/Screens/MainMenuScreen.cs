using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Cysharp.Threading.Tasks;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Minimalist Monument Valley-inspired main menu screen.
    /// Provides entry points to Story Journey, Daily Sanctuary, Calibration, Settings, and Leaderboards.
    /// </summary>
    public sealed class MainMenuScreen : IScreen
    {
        private readonly IGameStateMachine _stateMachine;
        private ScreenNavigator _navigator;

        /// <inheritdoc />
        public string ScreenName => "MainMenuScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        public MainMenuScreen(IGameStateMachine stateMachine = null, ScreenNavigator navigator = null)
        {
            _stateMachine = stateMachine;
            _navigator = navigator;
        }

        /// <summary>Binds the parent <see cref="ScreenNavigator"/> after registration to avoid circular DI resolution.</summary>
        public void BindNavigator(ScreenNavigator navigator)
        {
            _navigator = navigator;
        }

        /// <inheritdoc />
        public UniTask OnEnterAsync(object parameter = null)
        {
            IsVisible = true;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public UniTask OnExitAsync()
        {
            IsVisible = false;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public void OnPause() => IsVisible = false;

        /// <inheritdoc />
        public void OnResume() => IsVisible = true;

        /// <summary>Transitions to <see cref="GameplayState"/> when the player taps Begin Journey.</summary>
        public async UniTask StartJourneyAsync()
        {
            if (_stateMachine != null)
            {
                await _stateMachine.ReplaceStateAsync<GameplayState>();
            }
        }

        /// <summary>Opens the <see cref="SettingsScreen"/> overlay.</summary>
        public async UniTask OpenSettingsAsync()
        {
            if (_navigator != null)
            {
                await _navigator.PushAsync<SettingsScreen>();
            }
        }
    }
}
