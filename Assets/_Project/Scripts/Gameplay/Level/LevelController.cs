using System;
using System.Collections.Generic;
using Beatitude.Audio;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Scoring;
using Beatitude.Core.Sound;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Mechanisms;
using Beatitude.Gameplay.Player;
using Beatitude.Gameplay.Tiles.SpecialTiles;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Progression;
using MessagePipe;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Coordinates active level lifecycle: generating the maze via <see cref="LevelLoader"/>,
    /// spawning collectibles, driving special tiles and mechanisms, tracking elapsed time and cell visits,
    /// and publishing <see cref="LevelCompletedEvent"/> and <see cref="BiomeChangedEvent"/>.
    /// </summary>
    public sealed class LevelController : IDisposable
    {
        private readonly LevelLoader _loader;
        private readonly LevelCompleteEvaluator _evaluator;
        private readonly MazeSolver _solver;
        private readonly MazeDifficultyAnalyzer _difficultyAnalyzer;
        private readonly CollectibleSpawner _collectibleSpawner;
        private readonly CollectibleRegistry _collectibleRegistry;
        private readonly ComboMultiplier _combo;
        private readonly IceTile _iceTile = new IceTile();
        private readonly SandTile _sandTile = new SandTile();
        private readonly Dictionary<MazeCell, PortalTile> _portals = new Dictionary<MazeCell, PortalTile>();
        private readonly Dictionary<MazeCell, ConveyorTile> _conveyors = new Dictionary<MazeCell, ConveyorTile>();
        private readonly HashSet<MazeCell> _iceCells = new HashSet<MazeCell>();
        private readonly HashSet<MazeCell> _sandCells = new HashSet<MazeCell>();
        private readonly List<IMechanism> _mechanisms = new List<IMechanism>();
        private readonly IProgressionService _progressionService;
        private readonly IPublisher<MazeGeneratedEvent> _mazeGeneratedPublisher;
        private readonly IPublisher<CollectiblePickedUpEvent> _collectiblePublisher;
        private readonly IPublisher<LevelCompletedEvent> _levelCompletedPublisher;
        private readonly IPublisher<BiomeChangedEvent> _biomeChangedPublisher;
        private readonly IAudioService _audioService;
        private readonly IDisposable _positionSubscription;

        private IPlayerController _player;
        private LevelData _currentLevelData;
        private MazeGrid _currentGrid;
        private MazeCell _lastPlayerCell = new MazeCell(-1, -1);
        private int _optimalLength;
        private float _elapsedTimeSeconds;
        private int _movesUsed;
        private bool _isCompleted;
        private bool _disposed;

        public MazeGrid CurrentGrid => _currentGrid;
        public CollectibleRegistry Collectibles => _collectibleRegistry;
        public ComboMultiplier Combo => _combo;
        public IReadOnlyList<IMechanism> Mechanisms => _mechanisms;
        public float ElapsedTimeSeconds => _elapsedTimeSeconds;
        public bool IsCompleted => _isCompleted;

        public LevelController(
            IProgressionService progressionService = null,
            IPublisher<MazeGeneratedEvent> mazeGeneratedPublisher = null,
            IPublisher<CollectiblePickedUpEvent> collectiblePublisher = null,
            IPublisher<LevelCompletedEvent> levelCompletedPublisher = null,
            IPublisher<BiomeChangedEvent> biomeChangedPublisher = null,
            ISubscriber<PlayerPositionChangedEvent> playerPositionSubscriber = null,
            IAudioService audioService = null)
        {
            _loader = new LevelLoader();
            _evaluator = new LevelCompleteEvaluator();
            _solver = new MazeSolver();
            _difficultyAnalyzer = new MazeDifficultyAnalyzer(_solver);
            _collectibleSpawner = new CollectibleSpawner();
            _collectibleRegistry = new CollectibleRegistry();
            _combo = new ComboMultiplier();
            _progressionService = progressionService;
            _mazeGeneratedPublisher = mazeGeneratedPublisher;
            _collectiblePublisher = collectiblePublisher;
            _levelCompletedPublisher = levelCompletedPublisher;
            _biomeChangedPublisher = biomeChangedPublisher;
            _audioService = audioService;

            if (playerPositionSubscriber != null)
            {
                _positionSubscription = playerPositionSubscriber.Subscribe(OnPlayerPositionChanged);
            }
        }

        /// <summary>Binds the active <see cref="IPlayerController"/> so special tiles and conveyors can apply surface/force effects.</summary>
        public void BindPlayer(IPlayerController player) => _player = player;

        /// <summary>Registers a <see cref="PortalTile"/> on its source cell.</summary>
        public void RegisterPortal(PortalTile portal)
        {
            if (portal != null) _portals[portal.SourceCell] = portal;
        }

        /// <summary>Registers a <see cref="ConveyorTile"/> at <paramref name="cell"/>.</summary>
        public void RegisterConveyor(MazeCell cell, ConveyorTile conveyor)
        {
            if (conveyor != null) _conveyors[cell] = conveyor;
        }

        /// <summary>Marks <paramref name="cell"/> as a slippery <see cref="IceTile"/> surface.</summary>
        public void RegisterIceCell(MazeCell cell) => _iceCells.Add(cell);

        /// <summary>Marks <paramref name="cell"/> as a high-damping <see cref="SandTile"/> surface.</summary>
        public void RegisterSandCell(MazeCell cell) => _sandCells.Add(cell);

        /// <summary>Registers an interactive <see cref="IMechanism"/> for the active level.</summary>
        public void RegisterMechanism(IMechanism mechanism)
        {
            if (mechanism != null) _mechanisms.Add(mechanism);
        }

        /// <summary>
        /// Starts a level from the provided <paramref name="levelData"/>.
        /// </summary>
        public MazeGrid StartLevel(LevelData levelData)
        {
            _currentLevelData = levelData ?? new LevelData();
            _currentGrid = _loader.BuildMaze(_currentLevelData);
            _optimalLength = Math.Max(0, _solver.GetOptimalLength(_currentGrid) - 1);

            if (_currentLevelData.RouteTiming)
            {
                _currentLevelData.TargetTimeSeconds = 12f + _optimalLength * 1.45f + _currentLevelData.CollectibleCount * 2f;
            }
            _player?.SetSurfaceModifiers(1f, 1f);
            _collectibleRegistry.Clear();
            _portals.Clear();
            _conveyors.Clear();
            _iceCells.Clear();
            _sandCells.Clear();
            _mechanisms.Clear();
            _collectibleSpawner.Spawn(
                _currentGrid,
                _collectibleRegistry,
                new SeededRandom(_currentLevelData.Seed ^ 0x5A5A),
                _currentLevelData.CollectibleCount);

            _combo.ResetAll();
            _elapsedTimeSeconds = 0f;
            _movesUsed = 0;
            _isCompleted = false;
            _lastPlayerCell = _currentGrid.StartCell.GetOrElse(new MazeCell(0, 0));
            Contact(_lastPlayerCell, PearlSurface.Stone);

            var metrics = _difficultyAnalyzer.Analyze(_currentGrid);
            var algo = LevelLoader.ResolveAlgorithm(_currentLevelData.Biome);

            _biomeChangedPublisher?.Publish(new BiomeChangedEvent
            {
                BiomeIndex = (int)_currentLevelData.Biome,
                BiomeName = _currentLevelData.Biome.ToString()
            });

            _mazeGeneratedPublisher?.Publish(new MazeGeneratedEvent
            {
                LevelIndex = _currentLevelData.LevelIndex,
                CollectiblesTotal = _collectibleRegistry.TotalCount,
                Width = _currentGrid.Width,
                Height = _currentGrid.Height,
                Algorithm = algo.Name,
                Seed = _currentLevelData.Seed,
                DifficultyScore = metrics.NormalizedScore
            });

            return _currentGrid;
        }

        /// <summary>
        /// Advances level timer, combo decay, active mechanisms, and conveyor pushes by <paramref name="deltaTimeSeconds"/>.
        /// </summary>
        public void Tick(float deltaTimeSeconds)
        {
            if (_isCompleted || deltaTimeSeconds <= 0f) return;
            _elapsedTimeSeconds += deltaTimeSeconds;
            _combo.Tick(deltaTimeSeconds);

            for (int i = 0; i < _mechanisms.Count; i++)
            {
                _mechanisms[i]?.Tick(deltaTimeSeconds);
                if (_mechanisms[i] is RotatingPlatformMechanism platform) platform.Carry(_player, deltaTimeSeconds);
            }

            if (_player != null && _conveyors.TryGetValue(_player.CurrentCell, out ConveyorTile conveyor))
            {
                conveyor.ApplyStay(_player, deltaTimeSeconds);
            }
        }

        /// <summary>
        /// Processes the player entering <paramref name="cell"/>, checking special tiles, mechanisms, collectibles, and goal completion.
        /// </summary>
        public Option<ScoreRecord> OnPlayerEnteredCell(MazeCell cell)
        {
            if (_isCompleted || _currentGrid == null)
            {
                return Option<ScoreRecord>.None;
            }

            _lastPlayerCell = cell;
            _movesUsed++;
            bool onWind = false;

            for (int i = 0; i < _mechanisms.Count; i++)
            {
                if (_mechanisms[i] is RotatingPlatformMechanism wind && wind.Pivot == cell)
                {
                    onWind = true;
                    _audioService?.PlayOneShot(AudioEvents.World_ConveyorHum);
                }
                if (_mechanisms[i] is PressurePlateMechanism plate && !plate.IsActive && plate.TriggerCell == cell)
                    OpenGate(plate);
            }

            if (_player != null)
            {
                if (_iceCells.Contains(cell))
                {
                    _iceTile.OnEnter(_player);
                }
                else if (_sandCells.Contains(cell))
                {
                    _sandTile.OnEnter(_player);
                }
                else
                {
                    _player.SetSurfaceModifiers(1.0f, 1.0f);
                }

                if (_portals.TryGetValue(cell, out PortalTile portal) &&
                    portal.TryEnter(_player, _elapsedTimeSeconds, _audioService))
                {
                    // Consume the jump once so the return route and all crystals stay accessible.
                    _portals.Remove(cell);
                    CollectAt(cell);
                    int skipped = _solver.SolveFrom(_currentGrid, cell, portal.DestinationCell)
                        .Match(path => path.Count - 1, () => 0);
                    _optimalLength = Math.Max(1, _optimalLength - skipped);
                    cell = portal.DestinationCell;
                    _lastPlayerCell = cell;
                }
            }

            Contact(cell, _iceCells.Contains(cell) ? PearlSurface.Ice : _sandCells.Contains(cell) ? PearlSurface.Sand :
                onWind ? PearlSurface.Wind : PearlSurface.Stone);
            CollectAt(cell);

            if (_evaluator.HasReachedGoal(_currentGrid, cell))
            {
                _isCompleted = true;
                ScoreRecord record = _evaluator.EvaluateCompletion(
                    _currentLevelData,
                    _elapsedTimeSeconds,
                    _movesUsed,
                    _optimalLength,
                    _collectibleRegistry,
                    _combo);

                if (_currentLevelData.AdvancesJourney)
                {
                    _progressionService?.RecordLevelCompletion(
                        _currentLevelData.LevelIndex, record.TotalScore, _elapsedTimeSeconds);
                }

                _levelCompletedPublisher?.Publish(new LevelCompletedEvent
                {
                    LevelIndex = _currentLevelData.LevelIndex,
                    CompletionTimeSeconds = _elapsedTimeSeconds,
                    MovesUsed = _movesUsed,
                    CollectiblesFound = _collectibleRegistry.CollectedCount,
                    CollectiblesTotal = _collectibleRegistry.TotalCount,
                    OptimalLength = _optimalLength,
                    Score = record.TotalScore
                });

                return Option<ScoreRecord>.Some(record);
            }

            return Option<ScoreRecord>.None;
        }

        /// <summary>Use live gate connectivity. Stop the preview at an unspent jump, then reroute on landing.</summary>
        public IReadOnlyList<MazeCell> HintPath()
        {
            if (_currentGrid == null || _isCompleted) return Array.Empty<MazeCell>();
            var goal = _currentGrid.EndCell.GetOrElse(_lastPlayerCell);
            var path = _solver.SolveFrom(_currentGrid, _lastPlayerCell, goal).GetOrElse(null);
            if (path == null) return Array.Empty<MazeCell>();
            foreach (var portal in _portals.Values)
            {
                var first = _solver.SolveFrom(_currentGrid, _lastPlayerCell, portal.SourceCell).GetOrElse(null);
                var last = _solver.SolveFrom(_currentGrid, portal.DestinationCell, goal).GetOrElse(null);
                if (first == null || last == null) continue;
                if (first.Count + last.Count - 1 < path.Count) return first;
                foreach (var cell in path) if (cell == portal.SourceCell) return first;
            }
            return path;
        }

        private void OpenGate(PressurePlateMechanism plate)
        {
            // A passage back toward the start cannot shorten the approach to its own switch.
            var cell = plate.TriggerCell;
            var approach = _solver.SolveFrom(_currentGrid, _currentGrid.StartCell.GetOrElse(cell), cell).GetOrElse(null);
            plate.Activate();
            _audioService?.PlayOneShot(AudioEvents.Collect_Key);
            var onward = _solver.SolveFrom(_currentGrid, cell, _currentGrid.EndCell.GetOrElse(cell)).GetOrElse(null);
            if (approach != null && onward != null)
                _optimalLength = Math.Min(_optimalLength, approach.Count + onward.Count - 2);
        }

        private void Contact(MazeCell cell, PearlSurface surface)
        {
            _audioService?.SetGlobalParameter(AudioEvents.Param_Surface, (float)surface);
            _audioService?.SetGlobalParameter(AudioEvents.Param_Pan,
                AudioEvents.BoardPan(cell.X, cell.Y, _currentGrid.Width, _currentGrid.Height));
        }

        private void CollectAt(MazeCell cell)
        {
            var collected = _collectibleRegistry.TryCollectAt(cell);
            if (collected.IsNone) return;
            _combo.RegisterHit();
            _collectiblePublisher?.Publish(new CollectiblePickedUpEvent
            {
                CollectibleId = collected.GetOrElse(default).Id,
                CellX = cell.X,
                CellY = cell.Y
            });
        }

        private void OnPlayerPositionChanged(PlayerPositionChangedEvent evt)
        {
            if (_disposed || _isCompleted || _currentGrid == null)
            {
                return;
            }

            var cell = new MazeCell(evt.CellX, evt.CellY);
            if (cell != _lastPlayerCell)
            {
                OnPlayerEnteredCell(cell);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _positionSubscription?.Dispose();
        }
    }
}
