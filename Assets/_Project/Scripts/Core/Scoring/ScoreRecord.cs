using System;

namespace Beatitude.Core.Scoring
{
    /// <summary>
    /// Immutable value record of a completed level's score breakdown and star rating [1..3].
    /// </summary>
    public readonly struct ScoreRecord : IEquatable<ScoreRecord>
    {
        public float BaseScore { get; }
        public float TimeBonus { get; }
        public float EfficiencyBonus { get; }
        public float CollectibleBonus { get; }
        public float ComboMultiplier { get; }
        public float TotalScore { get; }
        public int Stars { get; }

        public ScoreRecord(
            float baseScore,
            float timeBonus,
            float efficiencyBonus,
            float collectibleBonus,
            float comboMultiplier,
            float totalScore,
            int stars)
        {
            BaseScore = baseScore;
            TimeBonus = timeBonus;
            EfficiencyBonus = efficiencyBonus;
            CollectibleBonus = collectibleBonus;
            ComboMultiplier = comboMultiplier;
            TotalScore = totalScore;
            Stars = stars;
        }

        public bool Equals(ScoreRecord other)
        {
            return QuantizeMill(TotalScore) == QuantizeMill(other.TotalScore) && Stars == other.Stars;
        }

        public override bool Equals(object obj) => obj is ScoreRecord other && Equals(other);

        public override int GetHashCode() => (QuantizeMill(TotalScore) * 397) ^ Stars;

        private static int QuantizeMill(float value) => (int)Math.Round(value * 1000f);
    }
}
