using System;
using Beatitude.Core.Utilities;

namespace Beatitude.Core.Scoring
{
    /// <summary>
    /// Standard implementation of <see cref="IScoreCalculator"/>.
    /// Computes base score, speed bonus, path efficiency bonus, collectible bonus, combo scaling, and 1..3 stars.
    /// </summary>
    public sealed class ScoreCalculator : IScoreCalculator
    {
        public const float DefaultBaseScore = 1000f;
        public const float MaxTimeBonus = 500f;
        public const float MaxEfficiencyBonus = 500f;
        public const float PointsPerCollectible = 250f;
        public const float AllCollectiblesBonus = 300f;

        /// <inheritdoc />
        public ScoreRecord Calculate(
            float completionTimeSeconds,
            float targetTimeSeconds,
            int movesUsed,
            int optimalMoves,
            int collectiblesFound,
            int totalCollectibles,
            float comboMultiplier = 1.0f)
        {
            float safeTargetTime = Math.Max(1f, targetTimeSeconds);
            float safeCompletionTime = Math.Max(0.1f, completionTimeSeconds);

            // 1. Time bonus: full bonus when <= 50% of target time, tapers to 0 at 2x target time
            float timeRatio = safeCompletionTime / safeTargetTime;
            float timeFactor = MathExtensions.Clamp01(1f - ((timeRatio - 0.5f) / 1.5f));
            float timeBonus = MaxTimeBonus * timeFactor;

            // 2. Efficiency bonus: optimalMoves / movesUsed
            int safeOptimal = Math.Max(1, optimalMoves);
            int safeMoves = Math.Max(safeOptimal, movesUsed);
            float efficiencyRatio = MathExtensions.Clamp01((float)safeOptimal / safeMoves);
            float efficiencyBonus = MaxEfficiencyBonus * efficiencyRatio;

            // 3. Collectible bonus
            int clampedFound = Math.Max(0, collectiblesFound);
            float collectibleBonus = clampedFound * PointsPerCollectible;
            if (totalCollectibles > 0 && clampedFound >= totalCollectibles)
            {
                collectibleBonus += AllCollectiblesBonus;
            }

            // 4. Apply combo multiplier
            float clampedMultiplier = Math.Max(1.0f, comboMultiplier);
            float rawTotal = DefaultBaseScore + timeBonus + efficiencyBonus + collectibleBonus;
            float totalScore = (float)Math.Round(rawTotal * clampedMultiplier);

            // 5. Star rating [1..3]
            int stars = 1;
            if (timeRatio <= 1.25f && efficiencyRatio >= 0.6f)
            {
                stars = 2;
            }

            if (timeRatio <= 1.0f && efficiencyRatio >= 0.8f && (totalCollectibles == 0 || clampedFound >= totalCollectibles))
            {
                stars = 3;
            }

            return new ScoreRecord(
                DefaultBaseScore,
                timeBonus,
                efficiencyBonus,
                collectibleBonus,
                clampedMultiplier,
                totalScore,
                stars);
        }
    }
}
