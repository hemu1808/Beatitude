using Beatitude.Core.Scoring;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Scoring
{
    /// <summary>
    /// EditMode unit tests for ScoreCalculator and LeaderboardRepository.
    /// </summary>
    [TestFixture]
    public sealed class ScoreCalculatorTests
    {
        private ScoreCalculator _calculator;

        [SetUp]
        public void SetUp()
        {
            _calculator = new ScoreCalculator();
        }

        [Test]
        public void Calculate_PerfectRun_AwardsThreeStarsAndAllBonuses()
        {
            ScoreRecord record = _calculator.Calculate(
                completionTimeSeconds: 12f,
                targetTimeSeconds: 30f,
                movesUsed: 15,
                optimalMoves: 15,
                collectiblesFound: 3,
                totalCollectibles: 3,
                comboMultiplier: 2.0f);

            Assert.AreEqual(3, record.Stars);
            Assert.AreEqual(500f, record.TimeBonus, 0.01f);
            Assert.AreEqual(500f, record.EfficiencyBonus, 0.01f);
            Assert.AreEqual(3 * 250f + 300f, record.CollectibleBonus, 0.01f);
            Assert.Greater(record.TotalScore, 4000f);
        }

        [Test]
        public void Calculate_SlowAndInefficientRun_AwardsOneStar()
        {
            ScoreRecord record = _calculator.Calculate(
                completionTimeSeconds: 65f,
                targetTimeSeconds: 30f,
                movesUsed: 50,
                optimalMoves: 15,
                collectiblesFound: 0,
                totalCollectibles: 3,
                comboMultiplier: 1.0f);

            Assert.AreEqual(1, record.Stars);
            Assert.AreEqual(0f, record.TimeBonus, 0.01f);
            Assert.AreEqual(0f, record.CollectibleBonus, 0.01f);
        }

        [Test]
        public void LeaderboardRepository_SortsDescendingByScoreThenAscendingByTime()
        {
            var repo = new LeaderboardRepository(maxEntriesPerLevel: 3);

            repo.AddEntry(new LeaderboardEntry("p1", 1, 1500f, 25f, System.DateTime.UtcNow));
            repo.AddEntry(new LeaderboardEntry("p2", 1, 2200f, 30f, System.DateTime.UtcNow));
            repo.AddEntry(new LeaderboardEntry("p3", 1, 2200f, 19f, System.DateTime.UtcNow));
            repo.AddEntry(new LeaderboardEntry("p4", 1, 900f, 40f, System.DateTime.UtcNow));

            var top = repo.GetTopEntries(1);
            Assert.AreEqual(3, top.Count);
            Assert.AreEqual("p3", top[0].PlayerId);
            Assert.AreEqual("p2", top[1].PlayerId);
            Assert.AreEqual("p1", top[2].PlayerId);
        }

        [Test]
        public void LeaderboardRepository_DuplicatePlayerAndScore_PreservesFastestCompletionTime()
        {
            var repo = new LeaderboardRepository(maxEntriesPerLevel: 2);
            var now = System.DateTime.UtcNow;

            repo.AddEntry(new LeaderboardEntry("LocalPlayer", 1, 2000f, 15.0f, now));
            repo.AddEntry(new LeaderboardEntry("LocalPlayer", 1, 1800f, 20.0f, now.AddMinutes(1)));
            repo.AddEntry(new LeaderboardEntry("LocalPlayer", 1, 2000f, 28.0f, now.AddMinutes(2)));

            var top = repo.GetTopEntries(1);
            Assert.AreEqual(2, top.Count);
            Assert.AreEqual(15.0f, top[0].CompletionTimeSeconds, 0.001f);
            Assert.AreEqual(28.0f, top[1].CompletionTimeSeconds, 0.001f);
        }
    }
}
