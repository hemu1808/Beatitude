using System;
using System.Threading;
using Beatitude.Core.Difficulty;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Camera;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Rendering;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Progression;
using Cysharp.Threading.Tasks;
using MessagePipe;
using UnityEngine;
using VContainer.Unity;
using RenderMode = Beatitude.Gameplay.Rendering.RenderMode;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Bridges the game state machine with active gameplay: generates and renders a maze when
    /// entering <see cref="GameplayState"/>, binds player physics and camera bounds, ticks
    /// <see cref="LevelController"/> each frame, and advances to the next level on completion.
    /// </summary>
    public sealed class GameplaySessionRunner : IStartable, ITickable, IDisposable
    {
        private const float NextLevelDelaySeconds = 1.25f;

        private readonly LevelController _levelController;
        private readonly RendererFactory _rendererFactory;
        private readonly PlayerController _playerController;
        private readonly IsometricCameraController _cameraController;
        private readonly IGameStateMachine _gameStateMachine;
        private readonly IProgressionService _progressionService;
        private readonly IDifficultyProvider _difficultyProvider;
        private readonly ISubscriber<GameStateChangedEvent> _stateChangedSubscriber;
        private readonly ISubscriber<LevelCompletedEvent> _levelCompletedSubscriber;

        private CancellationTokenSource _cts;
        private IDisposable _subscriptions;
        private BiomeDefinition _activeBiome;
        private LevelData _activeLevelData;
        private bool _levelStarted;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameplaySessionRunner"/> class.
        /// </summary>
        public GameplaySessionRunner(
            LevelController levelController,
            RendererFactory rendererFactory,
            PlayerController playerController,
            IsometricCameraController cameraController,
            IGameStateMachine gameStateMachine,
            IProgressionService progressionService,
            IDifficultyProvider difficultyProvider,
            ISubscriber<GameStateChangedEvent> stateChangedSubscriber,
            ISubscriber<LevelCompletedEvent> levelCompletedSubscriber)
        {
            _levelController = levelController;
            _rendererFactory = rendererFactory;
            _playerController = playerController;
            _cameraController = cameraController;
            _gameStateMachine = gameStateMachine;
            _progressionService = progressionService;
            _difficultyProvider = difficultyProvider;
            _stateChangedSubscriber = stateChangedSubscriber;
            _levelCompletedSubscriber = levelCompletedSubscriber;
        }

        /// <inheritdoc />
        public void Start()
        {
            _cts = new CancellationTokenSource();

            var bag = DisposableBag.CreateBuilder();
            _stateChangedSubscriber?.Subscribe(OnGameStateChanged).AddTo(bag);
            _levelCompletedSubscriber?.Subscribe(OnLevelCompleted).AddTo(bag);
            _subscriptions = bag.Build();

            if (_gameStateMachine != null && _gameStateMachine.IsInState<GameplayState>() && !_levelStarted)
            {
                int startIndex = _progressionService != null ? Math.Max(0, _progressionService.CurrentLevel) : 0;
                StartLevelAsync(startIndex, _cts.Token).Forget();
            }
        }

        /// <inheritdoc />
        public void Tick()
        {
            if (_disposed || !_levelStarted)
            {
                return;
            }

            if (_gameStateMachine == null || _gameStateMachine.IsInState<GameplayState>())
            {
                _levelController.Tick(Time.deltaTime);
            }
        }

        /// <summary>
        /// Generates, renders, and binds the specified <paramref name="levelIndex"/>.
        /// </summary>
        public async UniTask StartLevelAsync(int levelIndex, CancellationToken cancellationToken = default)
        {
            if (_disposed)
            {
                return;
            }

            _levelStarted = true;
            DifficultySettings difficulty = _difficultyProvider != null
                ? _difficultyProvider.GetNextMazeSettings()
                : DifficultySettings.CreateDefault();

            BiomeType biomeType = (BiomeType)((Math.Max(0, levelIndex) / 5) % 5);
            _activeLevelData = new LevelData
            {
                LevelIndex = Math.Max(0, levelIndex),
                Width = difficulty.MazeWidth,
                Height = difficulty.MazeHeight,
                Seed = 1001 + Math.Max(0, levelIndex) * 7919,
                Biome = biomeType,
                TargetTimeSeconds = difficulty.TimeLimitSeconds,
                CollectibleCount = difficulty.CollectibleCount
            };

            _levelController.BindPlayer(_playerController);
            MazeGrid grid = _levelController.StartLevel(_activeLevelData);

            DestroyActiveBiome();
            _activeBiome = BiomeDefinition.CreatePreset(biomeType);

            RenderMode mode = _playerController != null ? _playerController.ActiveRenderMode : RenderMode.Mode2D;
            IMazeRenderer renderer = _rendererFactory.ActiveRenderer;
            if (renderer == null || renderer.Mode != mode)
            {
                renderer = await _rendererFactory.CreateAsync(mode);
            }

            if (cancellationToken.IsCancellationRequested || _disposed)
            {
                return;
            }

            await renderer.RenderAsync(grid, _activeBiome);

            MazeCell startCell = grid.StartCell.GetOrElse(new MazeCell(0, 0));
            Vector3 startWorldPos = renderer.GetWorldPosition(startCell);

            if (_playerController != null)
            {
                _playerController.BindMazeGrid(grid);
                _playerController.TeleportTo(startWorldPos, startCell);
            }

            if (_cameraController != null)
            {
                _cameraController.ActiveRenderMode = mode;
                Vector3 minWorld = renderer.GetWorldPosition(new MazeCell(0, 0));
                Vector3 maxWorld = renderer.GetWorldPosition(new MazeCell(grid.Width - 1, grid.Height - 1));
                var bounds = new Bounds((minWorld + maxWorld) * 0.5f, (maxWorld - minWorld) + Vector3.one * renderer.CellSize);
                _cameraController.SetMazeBounds(bounds);
                _cameraController.SetTargetPosition(startWorldPos);
            }

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.backgroundColor = _activeBiome.Palette.PrimaryBackground;
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (_disposed || _levelStarted)
            {
                return;
            }

            if (string.Equals(evt.ToState, nameof(GameplayState), StringComparison.Ordinal) ||
                string.Equals(evt.ToState, "Gameplay", StringComparison.Ordinal))
            {
                int startIndex = _progressionService != null ? Math.Max(0, _progressionService.CurrentLevel) : 0;
                StartLevelAsync(startIndex, _cts != null ? _cts.Token : CancellationToken.None).Forget();
            }
        }

        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            if (_disposed)
            {
                return;
            }

            if (_difficultyProvider != null && _activeLevelData != null)
            {
                _difficultyProvider.RecordLevelResult(new LevelResult(
                    evt.CompletionTimeSeconds,
                    _activeLevelData.TargetTimeSeconds,
                    retries: 0,
                    evt.CollectiblesFound,
                    evt.CollectiblesTotal));
            }

            AdvanceAfterDelayAsync(evt.LevelIndex + 1, _cts != null ? _cts.Token : CancellationToken.None).Forget();
        }

        private async UniTaskVoid AdvanceAfterDelayAsync(int nextLevelIndex, CancellationToken cancellationToken)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(NextLevelDelaySeconds), cancellationToken: cancellationToken);
                await StartLevelAsync(nextLevelIndex, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Scope disposed during level transition
            }
        }

        private void DestroyActiveBiome()
        {
            if (_activeBiome != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_activeBiome);
                else UnityEngine.Object.DestroyImmediate(_activeBiome);
                _activeBiome = null;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _subscriptions?.Dispose();
            _subscriptions = null;
            DestroyActiveBiome();
        }
    }
}
