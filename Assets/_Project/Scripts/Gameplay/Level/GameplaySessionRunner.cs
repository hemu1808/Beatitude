using System;
using System.Threading;
using Beatitude.Core.Difficulty;
using Beatitude.Core.GameState;
using Beatitude.Core.GameState.States;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Camera;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Mechanisms;
using Beatitude.Gameplay.Tiles.SpecialTiles;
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
    /// <see cref="LevelController"/> each frame, and enters the results state on completion.
    /// </summary>
    public sealed class GameplaySessionRunner : IStartable, ITickable, IDisposable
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
        private RotatingPlatformMechanism _wind;
        private float _hintUntil;
        private MazeCell _hintOrigin;
        private bool _loading;
        private bool _levelStarted;
        private bool _disposed;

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
            ISubscriber<CollectiblePickedUpEvent> pickupSubscriber)
        {
            _plan = plan;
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
                var position = _playerController.PhysicsBody.Position;
                var race = _plan.Race;
                race.Sample(_levelController.ElapsedTimeSeconds, position.x, position.y);
                if (_rendererFactory.ActiveRenderer is MeshMazeRenderer3D board)
                {
                    board.TickGate();
                    if (_plan.HintRequested || (_hintUntil > race.Elapsed && _hintOrigin != _playerController.CurrentCell))
                    {
                        if (_plan.HintRequested) _hintUntil = race.Elapsed + 5f;
                        _plan.HintRequested = false;
                        race.Assisted = true;
                        _hintOrigin = _playerController.CurrentCell;
                        board.Decor.Hint(_levelController.HintPath());
                    }
                    board.Decor.Step(race.Elapsed, _playerController.WorldPosition, _wind,
                        _plan.ReducedMotion, _plan.Mastery.Trail, race.Elapsed < _hintUntil);
                    board.SetPearl(_playerController.WorldPosition, _playerController.CurrentCell, _plan.UseLantern);
                    if (race.ShowingGhost)
                    {
                        var ghost = race.GhostPosition;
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
                ConfigureStage(stage, grid, biomeType);
            await renderer.RenderAsync(grid, _activeBiome);
            if (_disposed || cancellationToken.IsCancellationRequested) return;

            if (renderer is MeshMazeRenderer3D board)
            {
                board.Decor.Begin(grid.Width, (int)biomeType, _activeBiome.Palette.PrimaryBackground,
                    _activeLevelData.Seed, UnityEngine.Camera.main);
                board.PlaceCrystals(_levelController.Collectibles.GetAll());
            }

            MazeCell startCell = grid.StartCell.GetOrElse(new MazeCell(0, 0));
            Vector3 startWorldPos = renderer.GetWorldPosition(startCell);
            if (renderer is MeshMazeRenderer3D surface)
                surface.SetPearl(startWorldPos, startCell, _plan.UseLantern);

            if (_playerController != null)
            {
                _playerController.ActiveRenderMode = mode;
                _playerController.GetComponent<PlayerVisuals>()?.ShowMarble(_activeBiome.Palette, _plan.Mastery.Pearl);
                _playerController.BindMazeGrid(grid);
                _playerController.TeleportTo(startWorldPos, startCell);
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

        private void ConfigureStage(MeshMazeRenderer3D board, MazeGrid grid, BiomeType biome)
        {
            board.ResetFeatures();
            _hintUntil = 0;
            _wind = null;
            if (biome == BiomeType.Stone) return;
            var path = new MazeSolver().Solve(grid).GetOrElse(null);
            if (path == null || path.Count < 6) return;
            int middle = path.Count / 2;
            var tile = path[middle];
            switch (biome)
            {
                case BiomeType.Garden:
                    var opening = LevelLoader.GardenGate(grid, path);
                    if (opening.HasValue)
                    {
                        var (trigger, wall) = opening.Value;
                        var gate = new MovingWallMechanism("vine", grid, trigger, wall);
                        var plate = new PressurePlateMechanism("sun", trigger, new IMechanism[] { gate }, tickLinked: false);
                        _levelController.RegisterMechanism(plate);
                        _levelController.RegisterMechanism(gate);
                        board.SetGate(trigger, wall, gate);
                    }
                    break;
                case BiomeType.Crystal:
                    _levelController.RegisterIceCell(tile);
                    board.Mark(tile, new Color(0.27f, 0.85f, 0.98f));
                    break;
                case BiomeType.Void:
                    var destination = path[middle + 2];
                    _levelController.RegisterPortal(new PortalTile(tile, destination, board.GetWorldPosition(destination)));
                    board.Mark(tile, new Color(0.77f, 0.48f, 1f));
                    board.Mark(destination, new Color(0.77f, 0.48f, 1f));
                    break;
                case BiomeType.Cloud:
                    foreach (var edge in grid.GetConnectedNeighbors(tile))
                        if (edge.neighbor == path[middle + 1])
                        {
                            _wind = RotatingPlatformMechanism.Wind(grid, tile, edge.dir);
                            _levelController.RegisterMechanism(_wind);
                            break;
                        }
                    board.Mark(tile, new Color(0.26f, 0.69f, 0.68f));
                    _levelController.RegisterSandCell(path[middle + 2]);
                    board.Mark(path[middle + 2], new Color(0.91f, 0.64f, 0.32f));
                    break;
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (_disposed)
            {
                return;
            }

            if (_gameStateMachine.IsInState<MainMenuState>())
            {
                _levelStarted = false;
                _rendererFactory.ActiveRenderer?.Clear();
                DestroyActiveBiome();
            }
            bool playing = _gameStateMachine.IsInState<GameplayState>();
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

            if (_plan.Campaign && _difficultyProvider != null && _activeLevelData != null)
            {
                _difficultyProvider.RecordLevelResult(new LevelResult(
                    evt.CompletionTimeSeconds,
                    _activeLevelData.TargetTimeSeconds,
                    retries: _plan.Retries,
                    evt.CollectiblesFound,
                    evt.CollectiblesTotal));
            }

            var position = _playerController.PhysicsBody.Position;
            _plan.Race.Finish(evt.CompletionTimeSeconds, evt.MovesUsed, position.x, position.y);
            if (_rendererFactory.ActiveRenderer is MeshMazeRenderer3D board) board.HideGhost();
            var race = _plan.Race;
            _plan.Awards = _plan.Mastery.Award(race.Board, _plan.Campaign ? evt.LevelIndex : -1,
                evt.CollectiblesTotal > 0 && evt.CollectiblesFound == evt.CollectiblesTotal,
                !race.Assisted && evt.MovesUsed <= evt.OptimalLength, _plan.Daily, race.Improved && race.Previous != null);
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
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _subscriptions?.Dispose();
            _subscriptions = null;
            DestroyActiveBiome();
        }
    }
}
