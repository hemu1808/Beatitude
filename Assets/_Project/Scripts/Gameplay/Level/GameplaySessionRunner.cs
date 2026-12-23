using System;
using System.Threading;
using Beatitude.Audio;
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
    /// <see cref="LevelController"/> at the fixed simulation rate, and enters the results state on completion.
    /// </summary>
    public sealed class GameplaySessionRunner : IStartable, IFixedTickable, ITickable, IDisposable
    {
        private readonly LevelController _levelController;
        private readonly RendererFactory _rendererFactory;
        private readonly PlayerController _playerController;
        private readonly IsometricCameraController _cameraController;
        private readonly IGameStateMachine _gameStateMachine;
        private readonly IProgressionService _progressionService;
        private readonly IDifficultyProvider _difficultyProvider;
        private readonly ISubscriber<GameStateChangedEvent> _stateChangedSubscriber;
        private readonly ISubscriber<CollectiblePickedUpEvent> _pickupSubscriber;
        private readonly ISubscriber<LevelCompletedEvent> _levelCompletedSubscriber;

        private CancellationTokenSource _cts;
        private IDisposable _subscriptions;
        private BiomeDefinition _activeBiome;
        private LevelData _activeLevelData;
        private readonly JourneyPlan _plan;
        private readonly MusicParameterController _music;
        private readonly SanctuaryChimes _chimes;
        private bool _showingHint;
        private MazeCell _hintOrigin;
        private bool _viaCrystals;
        private GardenDuet.Stage? _hintStage;
        private bool _hintDoorOpen;
        private bool _loading;
        private bool _levelStarted;
        private bool _disposed;
#if DEVELOPMENT_BUILD && (UNITY_ANDROID || UNITY_IOS)
        private readonly MobileFrameReport _frames = new MobileFrameReport();
#endif

        /// <summary>
        /// Initializes a new instance of the <see cref="GameplaySessionRunner"/> class.
        /// </summary>
        public GameplaySessionRunner(
            JourneyPlan plan,
            LevelController levelController,
            RendererFactory rendererFactory,
            PlayerController playerController,
            IsometricCameraController cameraController,
            IGameStateMachine gameStateMachine,
            IProgressionService progressionService,
            IDifficultyProvider difficultyProvider,
            ISubscriber<GameStateChangedEvent> stateChangedSubscriber,
            ISubscriber<LevelCompletedEvent> levelCompletedSubscriber,
            ISubscriber<CollectiblePickedUpEvent> pickupSubscriber,
            MusicParameterController music, SanctuaryChimes chimes)
        {
            _plan = plan;
            _music = music;
            _chimes = chimes;
            _levelController = levelController;
            _rendererFactory = rendererFactory;
            _playerController = playerController;
            _cameraController = cameraController;
            _gameStateMachine = gameStateMachine;
            _progressionService = progressionService;
            _difficultyProvider = difficultyProvider;
            _stateChangedSubscriber = stateChangedSubscriber;
            _levelCompletedSubscriber = levelCompletedSubscriber;
            _pickupSubscriber = pickupSubscriber;
        }

        /// <inheritdoc />
        public void Start()
        {
            _cts = new CancellationTokenSource();
            _playerController.enabled = false;

            var bag = DisposableBag.CreateBuilder();
            _stateChangedSubscriber?.Subscribe(OnGameStateChanged).AddTo(bag);
            _levelCompletedSubscriber?.Subscribe(OnLevelCompleted).AddTo(bag);
            _pickupSubscriber.Subscribe(evt =>
            {
                if (_rendererFactory.ActiveRenderer is MeshMazeRenderer3D board)
                    board.RemoveCrystal(new MazeCell(evt.CellX, evt.CellY));
            }).AddTo(bag);
            _subscriptions = bag.Build();

            if (_gameStateMachine != null && _gameStateMachine.IsInState<GameplayState>() && !_levelStarted)
            {
                int startIndex = _progressionService != null ? Math.Max(0, _progressionService.CurrentLevel) : 0;
                StartLevelAsync(startIndex, _cts.Token).Forget();
            }
        }

        private bool Playing => !_disposed && _levelStarted && _playerController.isActiveAndEnabled &&
            (_gameStateMachine == null || _gameStateMachine.IsInState<GameplayState>());

        /// <summary>Movement publishes cell entries synchronously, including the finish on this tick.</summary>
        public void FixedTick()
        {
            if (!Playing || _levelController.IsCompleted) return;

            _levelController.Tick();
            _playerController.StepPhysics(LevelController.StepSeconds);
            if (_levelController.IsCompleted) return; // Finish already recorded the final position.

            var position = _playerController.PhysicsBody.Position;
            _plan.Race.Sample(_levelController.ElapsedTimeSeconds, position.x, position.y);
            _plan.Practice?.Remember();
        }

        /// <inheritdoc />
        public void Tick()
        {
            bool playing = Playing;
#if DEVELOPMENT_BUILD && (UNITY_ANDROID || UNITY_IOS)
            _frames.Sample(playing);
#endif
            if (playing)
            {
                var race = _plan.Race;
                if (_rendererFactory.ActiveRenderer is MeshMazeRenderer3D board)
                {
                    float blend = RaceClock.Blend(Time.timeAsDouble, Time.fixedTimeAsDouble);
                    var pearl = _playerController.Present(blend);
                    float displayTime = RaceClock.PresentationSeconds(_levelController.ElapsedTicks, blend);
                    board.TickGate();
                    board.TickBridge(_plan.ReducedMotion);
                    bool doorOpen = _levelController.Gate?.Passable == true;
                    if (_plan.HintActive && (_hintDoorOpen != doorOpen || !_showingHint || _hintOrigin != _playerController.CurrentCell ||
                        _viaCrystals != _plan.HintViaCrystals || _hintStage != _plan.Duet?.Phase))
                    {
                        _hintDoorOpen = doorOpen;
                        _hintStage = _plan.Duet?.Phase;
                        _viaCrystals = _plan.HintViaCrystals;
                        _hintOrigin = _playerController.CurrentCell;
                        board.Decor.Hint(_levelController.HintPath(_viaCrystals));
                    }
                    _showingHint = _plan.HintActive;
                    board.LightIsland(_plan.ReducedMotion);
                    board.Decor.Step(displayTime, pearl, _levelController.Wind,
                        _levelController.HasActivePortal ? _levelController.Features.Portal : null,
                        _plan.ReducedMotion, _plan.Mastery.Trail, _showingHint);
                    board.SetPearl(pearl, _playerController.CurrentCell, _plan.UseLantern);
                    if (race.ShowingGhost)
                    {
                        var ghost = race.GhostAt(displayTime);
                        board.ShowGhost(ghost.x, ghost.y);
                    }
                    else board.HideGhost();
                }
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

            if (_loading) return;
            _loading = true;
            _levelStarted = false;
            _playerController.enabled = false;
            try
            {
                await PrepareAsync(levelIndex, cancellationToken);
                if (_disposed || cancellationToken.IsCancellationRequested) return;
                _levelStarted = true;
                _playerController.enabled = _gameStateMachine.IsInState<GameplayState>();
            }
            catch (OperationCanceledException) when (_disposed || cancellationToken.IsCancellationRequested) { }
            catch (Exception error)
            {
                Debug.LogException(error);
                _plan.StartError = "The maze could not open. Try again.";
                _rendererFactory.ActiveRenderer?.Clear();
                DestroyActiveBiome();
                await UniTask.Yield();
                if (!_disposed && _gameStateMachine.IsInState<GameplayState>())
                    await _gameStateMachine.ReplaceStateAsync<MainMenuState>();
            }
            finally { _loading = false; }
        }

        private async UniTask PrepareAsync(int levelIndex, CancellationToken cancellationToken)
        {
            _activeLevelData = _plan.Create(levelIndex, _difficultyProvider.GetNextMazeSettings());
            _plan.Race.Begin(_activeLevelData);
            _chimes.SetFinale(_plan.ActivePuzzle?.Finale == true);
            BiomeType biomeType = _activeLevelData.Biome;
            _levelController.BindPlayer(_playerController);
            MazeGrid grid = _levelController.StartLevel(_activeLevelData);

            DestroyActiveBiome();
            _activeBiome = BiomeDefinition.CreatePreset(biomeType);

            RenderMode mode = RenderMode.Mode3D;
            IMazeRenderer renderer = _rendererFactory.ActiveRenderer;
            if (renderer == null || renderer.Mode != mode)
            {
                renderer = await _rendererFactory.CreateAsync(mode);
            }

            if (cancellationToken.IsCancellationRequested || _disposed)
            {
                return;
            }

            if (renderer is MeshMazeRenderer3D stage)
                ConfigureStage(stage);
            await renderer.RenderAsync(grid, _activeBiome);
            if (_disposed || cancellationToken.IsCancellationRequested) return;

            if (renderer is MeshMazeRenderer3D board)
            {
                board.Decor.Begin(grid.Width, (int)biomeType, _activeBiome.Palette.PrimaryBackground,
                    _activeLevelData.Seed, UnityEngine.Camera.main);
                board.PlaceCrystals(_levelController.Collectibles.GetAll(), _levelController.Features);
            }

            MazeCell startCell = grid.StartCell.GetOrElse(new MazeCell(0, 0));
            Vector3 startWorldPos = renderer.GetWorldPosition(startCell);
            if (renderer is MeshMazeRenderer3D surface)
                surface.SetPearl(startWorldPos, startCell, _plan.UseLantern);

            if (_playerController != null)
            {
                _playerController.ActiveRenderMode = mode;
                _playerController.GetComponent<PlayerVisuals>()?.ShowMarble(_activeBiome.Palette, _plan.Mastery.Pearl);
                _playerController.RecordInput = _plan.Race.RecordInput;
                _playerController.BindMazeGrid(grid);
                _playerController.TeleportTo(startWorldPos, startCell);
                _plan.BindPractice(_levelController, _playerController.PhysicsBody, PresentCheckpoint);
            }

            if (_cameraController != null)
            {
                _cameraController.ActiveRenderMode = mode;
                Vector3 minWorld = renderer.GetWorldPosition(new MazeCell(0, 0));
                Vector3 maxWorld = renderer.GetWorldPosition(new MazeCell(grid.Width - 1, grid.Height - 1));
                var bounds = new Bounds((minWorld + maxWorld) * 0.5f, (maxWorld - minWorld) + Vector3.one * renderer.CellSize);
                _cameraController.Arrive((int)biomeType);
                _cameraController.SetMazeBounds(bounds);
                _cameraController.SetTargetPosition(startWorldPos);
            }

            if (!(renderer is MeshMazeRenderer3D) && UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.backgroundColor = _activeBiome.Palette.PrimaryBackground;
            }
        }

        private void ConfigureStage(MeshMazeRenderer3D board)
        {
            board.ResetFeatures(_plan.HighContrast);
            _showingHint = false;
            var features = _levelController.ConfigureFeatures(board.GetWorldPosition);
            if (_levelController.Duet != null) board.SetBridge(_levelController.Duet);
            if (_levelController.Duet?.Door is { } door)
                board.SetGate(door.a, door.b, _levelController.Gate, door.trigger);
            else if (features.Gate.HasValue)
            {
                var (trigger, wall) = features.Gate.Value;
                board.SetGate(trigger, wall, _levelController.Gate);
            }
            foreach (var fork in features.Forks) board.MarkSun(fork);
            foreach (var ice in features.IceCells)
                board.Mark(ice, new Color(0.27f, 0.85f, 0.98f));
            if (features.Wind.HasValue)
                board.Mark(features.Wind.Value.pivot, new Color(0.26f, 0.69f, 0.68f));
            foreach (var sand in features.SandCells)
                board.Mark(sand, new Color(0.91f, 0.64f, 0.32f));
        }

        private void PresentCheckpoint()
        {
            _showingHint = false;
            _playerController.PresentCheckpoint(_levelController.CheckpointCell, _levelController.CheckpointMoves);
            if (_rendererFactory.ActiveRenderer is MeshMazeRenderer3D board)
            {
                board.RestoreCheckpoint(_levelController, _plan.ReducedMotion);
                board.SetPearl(_playerController.WorldPosition, _playerController.CurrentCell, _plan.UseLantern);
            }
            var crystals = _levelController.Collectibles;
            _music.RestorePractice(crystals.TotalCount - crystals.CollectedCount);
            bool plate = _levelController.Gate?.IsActive == true ||
                _plan.Duet?.Phase == GardenDuet.Stage.Turning || _plan.Duet?.Phase == GardenDuet.Stage.Open;
            _chimes.RestorePractice(crystals.CollectedCount, crystals.TotalCount, plate);
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (_disposed)
            {
                return;
            }

            if (_gameStateMachine.IsInState<MainMenuState>())
            {
                _chimes.SetFinale(false);
                _plan.EndAttempt();
                _levelStarted = false;
                _rendererFactory.ActiveRenderer?.Clear();
                DestroyActiveBiome();
            }
            bool playing = _gameStateMachine.IsInState<GameplayState>();
            // Retry from practice results reuses the loaded board, including its collision grid.
            if (playing && !_levelStarted && _levelController.IsCompleted && _plan.Practicing)
                _levelStarted = _plan.Practice.Retry();
            if (playing && _levelStarted && _rendererFactory.ActiveRenderer is MeshMazeRenderer3D stage)
                stage.SetHighContrast(_plan.HighContrast);
            _playerController.enabled = playing && _levelStarted;
            if (playing && !_levelStarted)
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

#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
            using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.Results").Auto();
#endif
            if (_plan.Campaign && _difficultyProvider != null && _activeLevelData != null)
            {
                // Scoring and adaptation share the target for the completed objective.
                _difficultyProvider.RecordLevelResult(new LevelResult(
                    evt.CompletionTimeSeconds,
                    _activeLevelData.TargetTimeSeconds,
                    _plan.Retries,
                    evt.CollectiblesFound,
                    evt.CollectiblesTotal,
                    _plan.UsedAssistance));
            }

            var position = _playerController.PhysicsBody.Position;
            if (_plan.Authored || evt.Practice) _plan.Race.Sample(evt.CompletionTimeSeconds, position.x, position.y);
            else _plan.Race.FinishAtTick(evt.CompletionTicks, evt.MovesUsed, position.x, position.y);
            if (_rendererFactory.ActiveRenderer is MeshMazeRenderer3D board)
            {
                board.HideGhost();
                board.LightIsland(_plan.ReducedMotion, complete: true);
            }
            _plan.AwardClear(evt);
            _plan.Complete(_activeLevelData.Seed, _difficultyProvider.GetNextMazeSettings().TargetDifficultyScore);
            _levelStarted = false;
            _playerController.enabled = false;
            _gameStateMachine.ReplaceStateAsync<LevelCompleteState>(_cts.Token).AsUniTask().Forget();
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
            if (_playerController != null) _playerController.RecordInput = null;
#if DEVELOPMENT_BUILD && (UNITY_ANDROID || UNITY_IOS)
            _frames.Dispose();
#endif
            _plan.EndAttempt();
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _subscriptions?.Dispose();
            _subscriptions = null;
            DestroyActiveBiome();
        }
    }
}
