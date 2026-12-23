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
    public sealed partial class LevelController : IDisposable
    {
        private readonly LevelLoader _loader;
        private readonly LevelCompleteEvaluator _evaluator;
        private readonly MazeSolver _solver;
        private readonly MazeDifficultyAnalyzer _difficultyAnalyzer;
        private readonly CollectibleRegistry _collectibleRegistry;
        private IReadOnlyList<ICollectible> _crystals;
        private CrystalRoute _crystalRoute;
        private CrystalRoute CollectionRoute
        {
            get
            {
                if (_crystalRoute != null) return _crystalRoute;
#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
                using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.CollectionRoute").Auto();
#endif
                return _crystalRoute = new CrystalRoute(_currentGrid, _crystals, Features.Gate, Features.Portal);
            }
        }
        private readonly List<MazeCell> _crystalHint = new List<MazeCell>(LanternField.Reach + 1);
        private ComboMultiplier _combo;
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
        private int _movesUsed;
        private bool _featuresBound;
        private bool _isCompleted;
        private bool _disposed;

        // Matches the project's fixed timestep. Derive elapsed time from the tick count to avoid drift.
        public const float SecondsPerMove = 1.45f;
        public const int StepsPerSecond = RaceClock.StepsPerSecond;
        public const float StepSeconds = RaceClock.StepSeconds;
        public int ElapsedTicks { get; private set; }
        public MazeGrid CurrentGrid => _currentGrid;
        public CollectibleRegistry Collectibles => _collectibleRegistry;
        public ComboMultiplier Combo => _combo;
        public IReadOnlyList<IMechanism> Mechanisms => _mechanisms;
        public float ElapsedTimeSeconds => RaceClock.Seconds(ElapsedTicks);
        public bool IsCompleted => _isCompleted;
        public bool HasActivePortal => _portals.Count > 0;
        public MazeFeatures Features { get; private set; }
        public GardenDuet Duet => _currentLevelData?.Duet;
        public MovingWallMechanism Gate { get; private set; }
        public RotatingPlatformMechanism Wind { get; private set; }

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
#if ENABLE_PROFILER && UNITY_5_3_OR_NEWER
            using var scope = new Unity.Profiling.ProfilerMarker("Beatitude.BuildLevel").Auto();
#endif
            _checkpoint = null;
            _currentLevelData = levelData ?? new LevelData();
            _currentGrid = _loader.BuildMaze(_currentLevelData);
            var metrics = _difficultyAnalyzer.Analyze(_currentGrid);
            _optimalLength = Duet?.Par ?? Math.Max(0, metrics.OptimalPathLength - 1);

            // Price an authored portal jump from the start so the adaptive target matches the legal route.
            if (_currentLevelData.Finale?.Features.Portal is { } jump)
                _optimalLength = new CrystalRoute(_currentGrid, Array.Empty<ICollectible>(), portal: jump).FullCollectionMoves;

            if (_currentLevelData.RouteTiming)
            {
                _currentLevelData.TargetTimeSeconds = 12f + _optimalLength * SecondsPerMove + _currentLevelData.CollectibleCount * 2f;
            }
            _player?.SetSurfaceModifiers(1f, 1f);
            _portals.Clear();
            _conveyors.Clear();
            _iceCells.Clear();
            _sandCells.Clear();
            _mechanisms.Clear();
            Features = _currentLevelData.Finale?.Features ?? (Duet != null ? new MazeFeatures() : new MazeFeatures(_currentGrid, _currentLevelData.Biome));
            _featuresBound = false;
            Gate = null;
            Wind = null;
            _crystalRoute = null;
            _crystalHint.Clear();
            _crystals = _loader.PlaceCrystals(_currentGrid, _currentLevelData, _collectibleRegistry, Features);

            _combo.ResetAll();
            ElapsedTicks = 0;
            _movesUsed = 0;
            _isCompleted = false;
            _lastPlayerCell = _currentGrid.StartCell.GetOrElse(new MazeCell(0, 0));
            Contact(_lastPlayerCell, PearlSurface.Stone);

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
                Algorithm = Duet?.Title ?? _currentLevelData.Finale?.Puzzle.Title ?? algo.Name,
                Seed = _currentLevelData.Seed,
                DifficultyScore = metrics.NormalizedScore
            });

            return _currentGrid;
        }

        /// <summary>Bind B1 mechanics once after the board can resolve a portal landing in world space.</summary>
        public MazeFeatures ConfigureFeatures(Func<MazeCell, UnityEngine.Vector3> worldPosition)
        {
            if (_featuresBound) return Features;
            if (_currentGrid == null) throw new InvalidOperationException("Start the maze before placing mechanisms.");
            var features = Features;
            if (Duet?.Door is { } door)
            {
                Gate = new MovingWallMechanism("bell", _currentGrid, door.a, door.b, openingTicks: GardenDuet.GateTicks);
                RegisterMechanism(new PressurePlateMechanism("bell-switch", door.trigger, new IMechanism[] { Gate }, tickLinked: false));
                RegisterMechanism(Gate);
            }
            else if (features.Gate.HasValue)
            {
                var (trigger, wall) = features.Gate.Value;
                Gate = new MovingWallMechanism("vine", _currentGrid, trigger, wall);
                RegisterMechanism(new PressurePlateMechanism("sun", trigger, new IMechanism[] { Gate }, tickLinked: false));
                RegisterMechanism(Gate);
            }
            foreach (var ice in features.IceCells) RegisterIceCell(ice);
            if (features.Portal.HasValue)
            {
                var (entry, landing) = features.Portal.Value;
                RegisterPortal(new PortalTile(entry, landing, worldPosition(landing)));
            }
            if (features.Wind.HasValue)
            {
                var (pivot, direction) = features.Wind.Value;
                Wind = RotatingPlatformMechanism.Wind(_currentGrid, pivot, direction);
                RegisterMechanism(Wind);
            }
            foreach (var sand in features.SandCells) RegisterSandCell(sand);
            _featuresBound = true;
            return features;
        }

        /// <summary>
        /// Advances the clock and applies mechanism forces before the pearl moves.
        /// </summary>
        public void Tick()
        {
            if (_disposed || _currentGrid == null || _isCompleted) return;
            ElapsedTicks++;
            _combo.Tick(StepSeconds);
            if (Duet?.Tick() == true) _audioService?.PlayOneShot(AudioEvents.World_BridgeLock);

            for (int i = 0; i < _mechanisms.Count; i++)
            {
                if (_mechanisms[i] is RotatingPlatformMechanism platform) platform.Tick(StepSeconds, _player);
                else _mechanisms[i]?.Tick(StepSeconds);
            }

            if (_player != null && _conveyors.TryGetValue(_player.CurrentCell, out ConveyorTile conveyor))
            {
                conveyor.ApplyStay(_player, StepSeconds);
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

            if (_currentLevelData.Authored && !_currentGrid.IsConnected(_lastPlayerCell, cell))
                return Option<ScoreRecord>.None;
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
                    portal.TryEnter(_player, ElapsedTimeSeconds, _audioService))
                {
                    // Consume the jump once so the return route and all crystals stay accessible.
                    _portals.Remove(cell);
                    CollectAt(cell);
                    if (_currentLevelData.Finale == null)
                    {
                        int skipped = Math.Max(0, _solver.GetPathLength(_currentGrid, cell, portal.DestinationCell) - 1);
                        _optimalLength = Math.Max(1, _optimalLength - skipped);
                    }
                    cell = portal.DestinationCell;
                    _lastPlayerCell = cell;
                }
            }

            Contact(cell, _iceCells.Contains(cell) ? PearlSurface.Ice : _sandCells.Contains(cell) ? PearlSurface.Sand :
                onWind ? PearlSurface.Wind : PearlSurface.Stone);
            CollectAt(cell);
            if (Duet?.Enter(cell) == true) _audioService?.PlayOneShot(AudioEvents.Collect_Key);

            if (_evaluator.HasReachedGoal(_currentGrid, cell))
            {
                _isCompleted = true;
                // Only the actual pickups choose the objective. Compass and speed records keep direct par.
                int scoringPar = _optimalLength;
                if (_crystals.Count > 0 && _crystals.Count <= MazeChallenge.MaxCrystals &&
                    _collectibleRegistry.CollectedCount == _crystals.Count)
                {
                    int fullPar = Duet?.CollectionPar ?? CollectionRoute.FullCollectionMoves;
                    if (fullPar > 0) scoringPar = fullPar;
                }
                if (_currentLevelData.RouteTiming)
                    _currentLevelData.TargetTimeSeconds = 12f + scoringPar * SecondsPerMove +
                        _currentLevelData.CollectibleCount * 2f;
                ScoreRecord record = _evaluator.EvaluateCompletion(
                    _currentLevelData,
                    ElapsedTimeSeconds,
                    _movesUsed,
                    scoringPar,
                    _collectibleRegistry,
                    _combo);

                if (_checkpoint == null && _currentLevelData.AdvancesJourney)
                {
                    _progressionService?.RecordLevelCompletion(
                        _currentLevelData.LevelIndex, record.TotalScore, ElapsedTimeSeconds);
                }

                _levelCompletedPublisher?.Publish(new LevelCompletedEvent
                {
                    LevelIndex = _currentLevelData.LevelIndex,
                    Practice = _checkpoint != null,
                    CompletionTicks = ElapsedTicks,
                    CompletionTimeSeconds = ElapsedTimeSeconds,
                    MovesUsed = _movesUsed,
                    CollectiblesFound = _collectibleRegistry.CollectedCount,
                    CollectiblesTotal = _collectibleRegistry.TotalCount,
                    OptimalLength = _optimalLength,
                    ScoringPar = scoringPar,
                    Score = record.TotalScore
                });

                return Option<ScoreRecord>.Some(record);
            }

            return Option<ScoreRecord>.None;
        }

        /// <summary>Use live gate connectivity. Stop the preview at an unspent jump, then reroute on landing.</summary>
        public IReadOnlyList<MazeCell> HintPath(bool viaCrystals = false)
        {
            if (_currentGrid == null || _isCompleted) return Array.Empty<MazeCell>();
            if (Duet != null) return Duet.Hint(_lastPlayerCell, viaCrystals);
            if (viaCrystals && _crystals.Count <= MazeChallenge.MaxCrystals)
            {
                bool activated = Gate?.IsActive == true || (Features.Portal.HasValue && !HasActivePortal);
                CollectionRoute.Hint(_lastPlayerCell, activated, _crystalHint);
                if (_crystalHint.Count > 1) return _crystalHint;
            }
            var goal = _currentGrid.EndCell.GetOrElse(_lastPlayerCell);
            var path = _solver.SolveFrom(_currentGrid, _lastPlayerCell, goal).GetOrElse(null);
            if (path == null) return Array.Empty<MazeCell>();
            foreach (var portal in _portals.Values)
            {
                var first = _solver.SolveFrom(_currentGrid, _lastPlayerCell, portal.SourceCell).GetOrElse(null);
                int last = _solver.GetPathLength(_currentGrid, portal.DestinationCell, goal);
                if (first == null || last == 0) continue;
                if (first.Count + last - 1 < path.Count) return first;
                foreach (var cell in path) if (cell == portal.SourceCell) return first;
            }
            return path;
        }

        private void OpenGate(PressurePlateMechanism plate)
        {
            if (Duet != null)
            {
                plate.Activate();
                _audioService?.PlayOneShot(AudioEvents.Collect_Key);
                return; // The authored par already accounts for the switch detour.
            }
            // A passage back toward the start cannot shorten the approach to its own switch.
            var cell = plate.TriggerCell;
            int approach = _solver.GetPathLength(_currentGrid, _currentGrid.StartCell.GetOrElse(cell), cell);
            plate.Activate();
            _audioService?.PlayOneShot(AudioEvents.Collect_Key);
            int onward = _solver.GetPathLength(_currentGrid, cell, _currentGrid.EndCell.GetOrElse(cell));
            if (approach > 0 && onward > 0)
                _optimalLength = Math.Min(_optimalLength, approach + onward - 2);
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
