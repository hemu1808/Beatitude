using Beatitude.Infrastructure.Events;
using Cysharp.Threading.Tasks;
using MessagePipe;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Overlay screen displayed when gameplay is paused.
    /// Allows resuming gameplay, recalibrating the gyroscope, adjusting settings, or returning to the main menu.
    /// </summary>
    public sealed class PauseScreen : IScreen
    {
        private readonly IPublisher<ResumeRequestedEvent> _resumePublisher;
        private ScreenNavigator _navigator;

        /// <inheritdoc />
        public string ScreenName => "PauseScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        public PauseScreen(IPublisher<ResumeRequestedEvent> resumePublisher = null, ScreenNavigator navigator = null)
        {
            _resumePublisher = resumePublisher;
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

        /// <summary>Requests gameplay resume and pops the pause screen.</summary>
        public async UniTask ResumeGameplayAsync()
        {
            _resumePublisher?.Publish(new ResumeRequestedEvent());
            if (_navigator != null && _navigator.CurrentScreen == this)
            {
                await _navigator.PopAsync();
            }
        }
    }
}
