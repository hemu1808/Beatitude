namespace Beatitude.Core.Scoring
{
    /// <summary>
    /// Contract for calculating a player's level completion score and star rating.
    /// Pure C# — zero UnityEngine dependencies.
    /// </summary>
    public interface IScoreCalculator
    {
        /// <summary>
        /// Calculates a comprehensive <see cref="ScoreRecord"/> from completion metrics.
        /// </summary>
        /// <param name="completionTimeSeconds">Elapsed time to solve the maze in seconds.</param>
        /// <param name="targetTimeSeconds">Par / target time for the maze in seconds.</param>
        /// <param name="movesUsed">Total cell transitions taken by the player.</param>
        /// <param name="optimalMoves">Shortest BFS path length from Start to End.</param>
        /// <param name="collectiblesFound">Number of collectibles picked up.</param>
        /// <param name="totalCollectibles">Total collectibles spawned in the maze.</param>
        /// <param name="comboMultiplier">Peak or active combo multiplier.</param>
        /// <returns>Calculated immutable <see cref="ScoreRecord"/>.</returns>
        ScoreRecord Calculate(
            float completionTimeSeconds,
            float targetTimeSeconds,
            int movesUsed,
            int optimalMoves,
            int collectiblesFound,
            int totalCollectibles,
            float comboMultiplier = 1.0f);
    }
}
