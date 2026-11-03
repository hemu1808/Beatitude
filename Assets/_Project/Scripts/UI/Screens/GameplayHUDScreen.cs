using System;
using Beatitude.Infrastructure.Events;
using Cysharp.Threading.Tasks;
using MessagePipe;
using UnityEngine;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Minimal, diegetic Gameplay HUD following the Phase 7.2 Design Law:
    /// - No floating score numbers over the maze
    /// - Time is represented as a subtle sundial arc [0, 1] on the screen edge
    /// - Collectibles are shown as illuminated glyphs in the corner
    /// - Everything automatically fades out when the player starts moving, and fades back in when stationary
    /// </summary>
    public sealed class GameplayHUDScreen : IScreen, IDisposable
    {
        private const float MovementVelocityThreshold = 0.25f;
        private const float StationaryShowDelaySeconds = 0.6f;
        private const float FadeSpeedPerSecond = 3.5f;

        private readonly ISubscriber<PlayerPositionChangedEvent> _positionSubscriber;
        private readonly ISubscriber<CollectiblePickedUpEvent> _collectibleSubscriber;
        private readonly IPublisher<PauseRequestedEvent> _pausePublisher;

        private IDisposable _subscriptions;
        private float _canvasGroupAlpha = 1.0f;
        private float _targetAlpha = 1.0f;
        private float _stationaryTimerSeconds;
        private float _elapsedTimeSeconds;
        private float _targetTimeSeconds = 60.0f;
        private int _illuminatedGlyphs;
        private bool _disposed;

        /// <inheritdoc />
        public string ScreenName => "GameplayHUDScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        /// <summary>Gets the current HUD CanvasGroup opacity in [0, 1].</summary>
        public float CanvasGroupAlpha => _canvasGroupAlpha;

        /// <summary>Gets the normalized sundial timer arc fill [0, 1].</summary>
        public float TimerArcFill => _targetTimeSeconds > 0f
            ? Mathf.Clamp01(_elapsedTimeSeconds / _targetTimeSeconds)
            : 0f;

        /// <summary>Gets the number of collectible glyphs currently illuminated.</summary>
        public int IlluminatedGlyphs => _illuminatedGlyphs;

        public GameplayHUDScreen(
            ISubscriber<PlayerPositionChangedEvent> positionSubscriber = null,
            ISubscriber<CollectiblePickedUpEvent> collectibleSubscriber = null,
            IPublisher<PauseRequestedEvent> pausePublisher = null)
        {
            _positionSubscriber = positionSubscriber;
            _collectibleSubscriber = collectibleSubscriber;
            _pausePublisher = pausePublisher;
        }

        /// <inheritdoc />
        public UniTask OnEnterAsync(object parameter = null)
        {
            IsVisible = true;
            _canvasGroupAlpha = 1.0f;
            _targetAlpha = 1.0f;
            _stationaryTimerSeconds = 0f;
            _elapsedTimeSeconds = 0f;
            _illuminatedGlyphs = 0;

            _subscriptions?.Dispose();
            var bag = DisposableBag.CreateBuilder();
            _positionSubscriber?.Subscribe(OnPlayerPositionChanged).AddTo(bag);
            _collectibleSubscriber?.Subscribe(OnCollectiblePickedUp).AddTo(bag);
            _subscriptions = bag.Build();

            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public UniTask OnExitAsync()
        {
            IsVisible = false;
            _subscriptions?.Dispose();
            _subscriptions = null;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public void OnPause() => IsVisible = false;

        /// <inheritdoc />
        public void OnResume() => IsVisible = true;

        /// <summary>
        /// Steps the HUD timer arc and auto-hide alpha interpolation by <paramref name="deltaTime"/> seconds.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (!IsVisible || deltaTime <= 0f) return;

            _elapsedTimeSeconds += deltaTime;
            _stationaryTimerSeconds += deltaTime;

            if (_stationaryTimerSeconds >= StationaryShowDelaySeconds)
            {
                _targetAlpha = 1.0f;
            }

            _canvasGroupAlpha = Mathf.MoveTowards(_canvasGroupAlpha, _targetAlpha, FadeSpeedPerSecond * deltaTime);
        }

        /// <summary>Handles player velocity updates to auto-hide the HUD while rolling.</summary>
        public void OnPlayerPositionChanged(PlayerPositionChangedEvent evt)
        {
            if (evt.Velocity >= MovementVelocityThreshold)
            {
                _stationaryTimerSeconds = 0f;
                _targetAlpha = 0.0f;
            }
        }

        /// <summary>Illuminates a corner glyph and briefly reveals the HUD when a collectible is found.</summary>
        public void OnCollectiblePickedUp(CollectiblePickedUpEvent evt)
        {
            _illuminatedGlyphs++;
            _canvasGroupAlpha = 1.0f;
        }

        /// <summary>Publishes <see cref="PauseRequestedEvent"/> when the top-right pause glyph is tapped.</summary>
        public void RequestPause()
        {
            _pausePublisher?.Publish(new PauseRequestedEvent());
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _subscriptions?.Dispose();
        }
    }
}
