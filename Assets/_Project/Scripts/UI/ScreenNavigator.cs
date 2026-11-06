using System;
using System.Collections.Generic;
using Beatitude.Audio;
using Beatitude.Infrastructure.Events;
using Beatitude.UI.Screens;
using Cysharp.Threading.Tasks;
using MessagePipe;

namespace Beatitude.UI
{
    /// <summary>
    /// Stack-based asynchronous screen navigator.
    /// Manages screen lifecycles (<see cref="IScreen.OnEnterAsync"/>, <see cref="IScreen.OnPause"/>,
    /// <see cref="IScreen.OnResume"/>, <see cref="IScreen.OnExitAsync"/>), plays diegetic transition audio,
    /// and publishes <see cref="ScreenPushedEvent"/> and <see cref="ScreenPoppedEvent"/>.
    /// </summary>
    public sealed class ScreenNavigator
    {
        private readonly Stack<IScreen> _stack = new Stack<IScreen>();
        private readonly Dictionary<Type, IScreen> _registry = new Dictionary<Type, IScreen>();
        private readonly IAudioService _audioService;
        private readonly IPublisher<ScreenPushedEvent> _pushedPublisher;
        private readonly IPublisher<ScreenPoppedEvent> _poppedPublisher;

        /// <summary>Gets the screen currently at the top of the navigation stack, or null if empty.</summary>
        public IScreen CurrentScreen => _stack.Count > 0 ? _stack.Peek() : null;

        /// <summary>Gets the number of screens currently on the stack.</summary>
        public int StackDepth => _stack.Count;

        /// <summary>Gets a value indicating whether the back button can pop a screen (at least 2 screens on stack).</summary>
        public bool CanGoBack => _stack.Count > 1;

        public ScreenNavigator(
            IEnumerable<IScreen> screens = null,
            IAudioService audioService = null,
            IPublisher<ScreenPushedEvent> pushedPublisher = null,
            IPublisher<ScreenPoppedEvent> poppedPublisher = null)
        {
            _audioService = audioService;
            _pushedPublisher = pushedPublisher;
            _poppedPublisher = poppedPublisher;

            if (screens != null)
            {
                foreach (var screen in screens)
                {
                    RegisterScreen(screen);
                }
            }
        }

        /// <summary>
        /// Registers a screen instance for type-safe navigation.
        /// </summary>
        public void RegisterScreen(IScreen screen)
        {
            if (screen == null) return;
            _registry[screen.GetType()] = screen;

            if (screen is MainMenuScreen mainMenu)
            {
                mainMenu.BindNavigator(this);
            }
            else if (screen is PauseScreen pauseScreen)
            {
                pauseScreen.BindNavigator(this);
            }
        }

        /// <summary>
        /// Pushes screen <typeparamref name="T"/> onto the top of the stack, pausing the previous top screen.
        /// </summary>
        public async UniTask PushAsync<T>(object parameter = null) where T : class, IScreen
        {
            if (!_registry.TryGetValue(typeof(T), out IScreen nextScreen))
            {
                throw new InvalidOperationException($"Screen of type {typeof(T).Name} is not registered in ScreenNavigator.");
            }

            if (_stack.Count > 0)
            {
                _stack.Peek().OnPause();
            }

            _stack.Push(nextScreen);
            _audioService?.PlayOneShot(AudioEvents.UI_MenuOpen);
            await nextScreen.OnEnterAsync(parameter);

            _pushedPublisher?.Publish(new ScreenPushedEvent
            {
                ScreenName = nextScreen.ScreenName
            });
        }

        /// <summary>
        /// Pops the current top screen from the stack and resumes the underlying screen.
        /// </summary>
        public async UniTask PopAsync()
        {
            if (_stack.Count == 0)
            {
                return;
            }

            IScreen popped = _stack.Pop();
            _audioService?.PlayOneShot(AudioEvents.UI_Transition);
            await popped.OnExitAsync();

            _poppedPublisher?.Publish(new ScreenPoppedEvent
            {
                ScreenName = popped.ScreenName
            });

            if (_stack.Count > 0)
            {
                _stack.Peek().OnResume();
            }
        }

        /// <summary>
        /// Replaces the current top screen with <typeparamref name="T"/>.
        /// </summary>
        public async UniTask ReplaceAsync<T>(object parameter = null) where T : class, IScreen
        {
            if (_stack.Count > 0)
            {
                IScreen old = _stack.Pop();
                await old.OnExitAsync();
                _poppedPublisher?.Publish(new ScreenPoppedEvent { ScreenName = old.ScreenName });
            }

            await PushAsync<T>(parameter);
        }
    }
}
