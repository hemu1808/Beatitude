using System;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace Beatitude.Audio
{
    /// <summary>
    /// Manages environmental ambience layers and biome-specific acoustic transitions.
    /// Crossfades ambient bed intensity based on active biome and game state (e.g., ducking during pause).
    /// </summary>
    public sealed class AmbienceController : IInitializable, ITickable, IDisposable
    {
        private const string ParamAmbienceIntensity = "AmbienceIntensity";
        private const float CrossfadeSpeed = 2.5f;

        private readonly IAudioService _audioService;
        private readonly ISubscriber<BiomeChangedEvent> _biomeSubscriber;
        private readonly ISubscriber<GameStateChangedEvent> _gameStateSubscriber;

        private IDisposable _subscriptions;
        private int _activeBiomeIndex;
        private float _currentIntensity = 1.0f;
        private float _targetIntensity = 1.0f;
        private bool _disposed;

        /// <summary>Gets the currently active biome index.</summary>
        public int ActiveBiomeIndex => _activeBiomeIndex;

        /// <summary>Gets the current smoothed ambience intensity [0, 1].</summary>
        public float CurrentIntensity => _currentIntensity;

        /// <summary>
        /// Initializes a new instance of the <see cref="AmbienceController"/> class.
        /// </summary>
        public AmbienceController(
            IAudioService audioService,
            ISubscriber<BiomeChangedEvent> biomeSubscriber = null,
            ISubscriber<GameStateChangedEvent> gameStateSubscriber = null)
        {
            _audioService = audioService ?? throw new ArgumentNullException(nameof(audioService));
            _biomeSubscriber = biomeSubscriber;
            _gameStateSubscriber = gameStateSubscriber;
        }

        /// <inheritdoc />
        public void Initialize()
        {
            var bag = DisposableBag.CreateBuilder();
            _biomeSubscriber?.Subscribe(OnBiomeChanged).AddTo(bag);
            _gameStateSubscriber?.Subscribe(OnGameStateChanged).AddTo(bag);
            _subscriptions = bag.Build();

            _audioService.SetGlobalParameter(ParamAmbienceIntensity, _currentIntensity);
        }

        /// <inheritdoc />
        public void Tick()
        {
            Step(Time.deltaTime);
        }

        /// <summary>
        /// Advances ambience crossfade interpolation by <paramref name="deltaTime"/> seconds.
        /// </summary>
        public void Step(float deltaTime)
        {
            if (_disposed || deltaTime <= 0f) return;

            _currentIntensity = Mathf.MoveTowards(_currentIntensity, _targetIntensity, CrossfadeSpeed * deltaTime);
            _audioService.SetGlobalParameter(ParamAmbienceIntensity, _currentIntensity);
        }

        /// <summary>
        /// Handles biome changes by updating the active biome index.
        /// </summary>
        public void OnBiomeChanged(BiomeChangedEvent evt)
        {
            _activeBiomeIndex = Mathf.Clamp(evt.BiomeIndex, 0, 4);
            _audioService.SetBiome(_activeBiomeIndex);
        }

        /// <summary>
        /// Ducks ambient intensity when paused or in menus, and restores full presence during gameplay.
        /// </summary>
        public void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (string.Equals(evt.ToState, "PausedState", StringComparison.Ordinal) ||
                string.Equals(evt.ToState, "Paused", StringComparison.Ordinal))
            {
                _targetIntensity = 0.35f;
            }
            else if (string.Equals(evt.ToState, "GameplayState", StringComparison.Ordinal) ||
                     string.Equals(evt.ToState, "Gameplay", StringComparison.Ordinal))
            {
                _targetIntensity = 1.0f;
            }
            else
            {
                _targetIntensity = 0.65f;
            }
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
