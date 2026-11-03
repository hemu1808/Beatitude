using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Scoring;
using Beatitude.Core.Utilities;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Progression;
using MessagePipe;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Coordinates active level lifecycle: generating the maze via <see cref="LevelLoader"/>,
    /// spawning collectibles, tracking elapsed time and cell visits, and publishing
    /// <see cref="LevelCompletedEvent"/> when the goal cell is reached.
    /// </summary>
    public sealed class LevelController
    {
        private readonly LevelLoader _loader;
        private readonly LevelCompleteEvaluator _evaluator;
        private readonly MazeSolver _solver;
        private readonly MazeDifficultyAnalyzer _difficultyAnalyzer;
        private readonly CollectibleSpawner _collectibleSpawner;
        private readonly CollectibleRegistry _collectibleRegistry;
        private readonly ComboMultiplier _combo;
        private readonly IProgressionService _progressionService;
        private readonly IPublisher<MazeGeneratedEvent> _mazeGeneratedPublisher;
        private readonly IPublisher<CollectiblePickedUpEvent> _collectiblePublisher;
        private readonly IPublisher<LevelCompletedEvent> _levelCompletedPublisher;

        private LevelData _currentLevelData;
        private MazeGrid _currentGrid;
        private int _optimalLength;
        private float _elapsedTimeSeconds;
        private int _movesUsed;
        private bool _isCompleted;

        public MazeGrid CurrentGrid => _currentGrid;
        public CollectibleRegistry Collectibles => _collectibleRegistry;
        public ComboMultiplier Combo => _combo;
        public float ElapsedTimeSeconds => _elapsedTimeSeconds;
        public bool IsCompleted => _isCompleted;

        public LevelController(
            IProgressionService progressionService = null,
            IPublisher<MazeGeneratedEvent> mazeGeneratedPublisher = null,
            IPublisher<CollectiblePickedUpEvent> collectiblePublisher = null,
            IPublisher<LevelCompletedEvent> levelCompletedPublisher = null)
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
        }

        /// <summary>
        /// Starts a level from the provided <paramref name="levelData"/>.
        /// </summary>
        public MazeGrid StartLevel(LevelData levelData)
        {
            _currentLevelData = levelData ?? new LevelData();
            _currentGrid = _loader.BuildMaze(_currentLevelData);
            _optimalLength = _solver.GetOptimalLength(_currentGrid);

            _collectibleRegistry.Clear();
            _collectibleSpawner.Spawn(
                _currentGrid,
                _collectibleRegistry,
                new SeededRandom(_currentLevelData.Seed ^ 0x5A5A),
                _currentLevelData.CollectibleCount);

            _combo.ResetAll();
            _elapsedTimeSeconds = 0f;
            _movesUsed = 0;
            _isCompleted = false;

            var metrics = _difficultyAnalyzer.Analyze(_currentGrid);
            var algo = LevelLoader.ResolveAlgorithm(_currentLevelData.Biome);

            _mazeGeneratedPublisher?.Publish(new MazeGeneratedEvent
            {
                Width = _currentGrid.Width,
                Height = _currentGrid.Height,
                Algorithm = algo.Name,
                Seed = _currentLevelData.Seed,
                DifficultyScore = metrics.NormalizedScore
            });

            return _currentGrid;
        }

        /// <summary>
        /// Advances level timer and combo decay by <paramref name="deltaTimeSeconds"/>.
        /// </summary>
        public void Tick(float deltaTimeSeconds)
        {
            if (_isCompleted || deltaTimeSeconds <= 0f) return;
            _elapsedTimeSeconds += deltaTimeSeconds;
            _combo.Tick(deltaTimeSeconds);
        }

        /// <summary>
        /// Processes the player entering <paramref name="cell"/>, checking collectibles and goal completion.
        /// </summary>
        public Option<ScoreRecord> OnPlayerEnteredCell(MazeCell cell)
        {
            if (_isCompleted || _currentGrid == null)
            {
                return Option<ScoreRecord>.None;
            }

            _movesUsed++;

            var collected = _collectibleRegistry.TryCollectAt(cell);
            if (collected.IsSome)
            {
                var item = collected.GetOrElse(default);
                _combo.RegisterHit();
                _collectiblePublisher?.Publish(new CollectiblePickedUpEvent
                {
                    CollectibleId = item.Id,
                    CellX = cell.X,
                    CellY = cell.Y
                });
            }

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

                _progressionService?.RecordLevelCompletion(
                    _currentLevelData.LevelIndex,
                    record.TotalScore,
                    _elapsedTimeSeconds);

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
    }
}
