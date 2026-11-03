using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Scoring;

namespace Beatitude.Gameplay.Level
{
    /// <summary>
    /// Evaluates whether the player has reached the maze's EndCell and computes the final <see cref="ScoreRecord"/>.
    /// </summary>
    public sealed class LevelCompleteEvaluator
    {
        private readonly IScoreCalculator _scoreCalculator;

        public LevelCompleteEvaluator(IScoreCalculator scoreCalculator = null)
        {
            _scoreCalculator = scoreCalculator ?? new ScoreCalculator();
        }

        /// <summary>
        /// Returns true if <paramref name="playerCell"/> matches the <paramref name="grid"/>'s EndCell.
        /// </summary>
        public bool HasReachedGoal(MazeGrid grid, MazeCell playerCell)
        {
            if (grid == null || grid.EndCell.IsNone)
            {
                return false;
            }

            return grid.EndCell.GetOrElse(default) == playerCell;
        }

        /// <summary>
        /// Computes the final <see cref="ScoreRecord"/> upon reaching the goal.
        /// </summary>
        public ScoreRecord EvaluateCompletion(
            LevelData levelData,
            float elapsedTimeSeconds,
            int movesUsed,
            int optimalMoves,
            CollectibleRegistry collectibles,
            ComboMultiplier combo)
        {
            float targetTime = levelData?.TargetTimeSeconds ?? 30.0f;
            int found = collectibles?.CollectedCount ?? 0;
            int total = collectibles?.TotalCount ?? 0;
            float multiplier = combo?.PeakMultiplier ?? 1.0f;

            return _scoreCalculator.Calculate(
                elapsedTimeSeconds,
                targetTime,
                movesUsed,
                optimalMoves,
                found,
                total,
                multiplier);
        }
    }
}
