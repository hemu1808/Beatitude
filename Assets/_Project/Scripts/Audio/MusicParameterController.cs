using System;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;

namespace Beatitude.Audio
{
    /// <summary>
    /// Drives adaptive FMOD music parameters based on real-time gameplay events.
    /// Listens to MessagePipe events and smoothly interpolates Tension, Progress, and Speed over time
    /// so the musical score reacts organically without abrupt jumps.
    /// </summary>
    public sealed class MusicParameterController : IInitializable, ITickable, IDisposable
    {
        private const float DefaultLerpSpeed = 4.0f;
        private const float MaxExpectedVelocity = 8.0f;
        private const float TensionDecayPerSecond = 0.15f;
        private const float CollisionTensionSpike = 0.18f;
        private const float CollectibleTensionRelief = 0.25f;

        private readonly IAudioService _audioService;
        private readonly ISubscriber<PlayerPositionChangedEvent> _positionSubscriber;
        private readonly ISubscriber<WallCollisionEvent> _collisionSubscriber;
        private readonly ISubscriber<CollectiblePickedUpEvent> _collectibleSubscriber;
        private readonly ISubscriber<BiomeChangedEvent> _biomeSubscriber;
        private readonly ISubscriber<LevelCompletedEvent> _levelCompletedSubscriber;
        private readonly ISubscriber<MazeGeneratedEvent> _mazeGeneratedSubscriber;

        private IDisposable _subscriptions;
        private int _mazeWidth = 10;
        private int _mazeHeight = 10;
        private int _remainingCrystals;

        private float _targetTension;
        private float _targetProgress;
        private float _targetSpeed;

        private float _currentTension;
        private float _currentProgress;
        private float _currentSpeed;
        private bool _disposed;

        /// <summary>Gets the current smoothed Tension value [0, 1].</summary>
        public float CurrentTension => _currentTension;

        /// <summary>Gets the current smoothed Progress value [0, 1].</summary>
        public float CurrentProgress => _currentProgress;

        /// <summary>Gets the current smoothed Speed value [0, 1].</summary>
        public float CurrentSpeed => _currentSpeed;

        /// <summary>Gets the target Tension value before smoothing [0, 1].</summary>
        public float TargetTension => _targetTension;

        /// <summary>Gets the target Progress value before smoothing [0, 1].</summary>
        public float TargetProgress => _targetProgress;

        /// <summary>Gets the target Speed value before smoothing [0, 1].</summary>
        public float TargetSpeed => _targetSpeed;

        /// <summary>
        /// Initializes a new instance of the <see cref="MusicParameterController"/> class.
        /// </summary>
        public MusicParameterController(
            IAudioService audioService,
            ISubscriber<PlayerPositionChangedEvent> positionSubscriber = null,
            ISubscriber<WallCollisionEvent> collisionSubscriber = null,
            ISubscriber<CollectiblePickedUpEvent> collectibleSubscriber = null,
            ISubscriber<BiomeChangedEvent> biomeSubscriber = null,
            ISubscriber<LevelCompletedEvent> levelCompletedSubscriber = null,
            ISubscriber<MazeGeneratedEvent> mazeGeneratedSubscriber = null)
        {
            _audioService = audioService ?? throw new ArgumentNullException(nameof(audioService));
            _positionSubscriber = positionSubscriber;
            _collisionSubscriber = collisionSubscriber;
            _collectibleSubscriber = collectibleSubscriber;
            _biomeSubscriber = biomeSubscriber;
            _levelCompletedSubscriber = levelCompletedSubscriber;
            _mazeGeneratedSubscriber = mazeGeneratedSubscriber;
        }

        /// <summary>
        /// Subscribes to gameplay events when initialized by VContainer.
        /// </summary>
        public void Initialize()
        {
            var bag = DisposableBag.CreateBuilder();

            _positionSubscriber?.Subscribe(OnPlayerPositionChanged).AddTo(bag);
            _collisionSubscriber?.Subscribe(OnWallCollision).AddTo(bag);
            _collectibleSubscriber?.Subscribe(OnCollectiblePickedUp).AddTo(bag);
            _biomeSubscriber?.Subscribe(OnBiomeChanged).AddTo(bag);
            _levelCompletedSubscriber?.Subscribe(OnLevelCompleted).AddTo(bag);
            _mazeGeneratedSubscriber?.Subscribe(OnMazeGenerated).AddTo(bag);

            _subscriptions = bag.Build();
        }

        /// <summary>
        /// Advances smoothed parameter interpolation using Unity's frame delta time.
        /// </summary>
        public void Tick()
        {
            Step(Time.deltaTime);
        }

        /// <summary>
        /// Steps the parameter interpolation by an explicit <paramref name="deltaTime"/> in seconds.
        /// Exposed for deterministic unit testing in EditMode.
        /// </summary>
        /// <param name="deltaTime">Elapsed time in seconds.</param>
        public void Step(float deltaTime)
        {
            if (_disposed || deltaTime <= 0f)
            {
                return;
            }

            // Natural tension decay over time when no collisions occur
            _targetTension = Mathf.MoveTowards(_targetTension, 0f, TensionDecayPerSecond * deltaTime);

            float t = Mathf.Clamp01(deltaTime * DefaultLerpSpeed);
            _currentTension = Mathf.Lerp(_currentTension, _targetTension, t);
            _currentProgress = Mathf.Lerp(_currentProgress, _targetProgress, t);
            _currentSpeed = Mathf.Lerp(_currentSpeed, _targetSpeed, t);

            _audioService.SetMusicTension(_currentTension);
            _audioService.SetMusicProgress(_currentProgress);
            _audioService.SetMusicSpeed(_currentSpeed);
        }

        /// <summary>
        /// Handles player movement updates to adjust Speed and Progress parameters.
        /// </summary>
        public void OnPlayerPositionChanged(PlayerPositionChangedEvent evt)
        {
            _targetSpeed = Mathf.Clamp01(evt.Velocity / MaxExpectedVelocity);

            // Estimate normalized Manhattan progress toward opposite corner (Width-1, Height-1)
            float maxManhattan = Mathf.Max(1f, (_mazeWidth - 1) + (_mazeHeight - 1));
            float currentManhattan = Mathf.Max(0, evt.CellX) + Mathf.Max(0, evt.CellY);
            _targetProgress = Mathf.Clamp01(currentManhattan / maxManhattan);
        }

        /// <summary>
        /// Handles wall collisions by spiking musical tension and triggering wall impact audio.
        /// </summary>
        public void OnWallCollision(WallCollisionEvent evt)
        {
            float forceFactor = Mathf.Clamp01(evt.ImpactForce / 5.0f);
            _targetTension = Mathf.Clamp01(_targetTension + CollisionTensionSpike * Mathf.Max(0.25f, forceFactor));
            _audioService.PlayOneShot(AudioEvents.World_WallHit, evt.CellX, 0f, evt.CellY,
                Pan(evt.CellX, evt.CellY), forceFactor);
        }

        /// <summary>
        /// Handles collectible pickups by relieving tension and playing the pickup chime.
        /// </summary>
        public void OnCollectiblePickedUp(CollectiblePickedUpEvent evt)
        {
            _targetTension = Mathf.Clamp01(_targetTension - CollectibleTensionRelief);
            bool complete = _remainingCrystals > 0 && --_remainingCrystals == 0;
            _audioService.PlayOneShot(complete ? AudioEvents.Collect_FullSet : AudioEvents.Collect_Orb,
                evt.CellX, 0f, evt.CellY, Pan(evt.CellX, evt.CellY));
        }

        public void RestorePractice(int remaining)
        {
            _remainingCrystals = remaining;
            _targetTension = _currentTension = 0;
            _targetSpeed = _currentSpeed = 0;
            _targetProgress = _currentProgress = 0;
        }

        private float Pan(int x, int y) => AudioEvents.BoardPan(x, y, _mazeWidth, _mazeHeight);

        /// <summary>
        /// Handles biome changes by immediately updating the FMOD Biome parameter.
        /// </summary>
        public void OnBiomeChanged(BiomeChangedEvent evt)
        {
            _audioService.SetBiome(evt.BiomeIndex);
        }

        /// <summary>
        /// Handles level completion by resolving tension to 0, progress to 1, and playing the completion chord.
        /// </summary>
        public void OnLevelCompleted(LevelCompletedEvent evt)
        {
            _targetTension = 0f;
            _targetProgress = 1f;
            _targetSpeed = 0f;
            _audioService.PlayOneShot(AudioEvents.Level_Complete);
        }

        /// <summary>
        /// Resets parameters when a new maze is generated.
        /// </summary>
        public void OnMazeGenerated(MazeGeneratedEvent evt)
        {
            _remainingCrystals = evt.CollectiblesTotal;
            _mazeWidth = Mathf.Max(1, evt.Width);
            _mazeHeight = Mathf.Max(1, evt.Height);
            _targetTension = 0f;
            _targetProgress = 0f;
            _targetSpeed = 0f;
            _audioService.PlayOneShot(AudioEvents.Level_Start);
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
