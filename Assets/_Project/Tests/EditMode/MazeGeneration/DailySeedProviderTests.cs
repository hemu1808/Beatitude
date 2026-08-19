using NUnit.Framework;
using Beatitude.Core.MazeGeneration.Seed;
using System;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    /// <summary>
    /// Tests for the DailySeedProvider and MazeSeedGenerator classes.
    /// </summary>
    [TestFixture]
    public sealed class DailySeedProviderTests
    {
        private readonly DailySeedProvider _provider = new DailySeedProvider();

        [Test]
        public void GetDailySeed_SameDate_ReturnsSameSeed()
        {
            var date1 = new DateTime(2023, 10, 1);
            var date2 = new DateTime(2023, 10, 1);

            var seed1 = _provider.GetDailySeed(date1);
            var seed2 = _provider.GetDailySeed(date2);

            Assert.AreEqual(seed1, seed2);
        }

        [Test]
        public void GetDailySeed_DifferentDates_ReturnDifferentSeeds()
        {
            var date1 = new DateTime(2023, 10, 1);
            var date2 = new DateTime(2023, 10, 2);

            var seed1 = _provider.GetDailySeed(date1);
            var seed2 = _provider.GetDailySeed(date2);

            Assert.AreNotEqual(seed1, seed2);
        }

        [Test]
        public void GetDailySeed_IgnoresTimeComponent()
        {
            var date1 = new DateTime(2023, 10, 1, 10, 30, 0);
            var date2 = new DateTime(2023, 10, 1, 15, 45, 0);

            var seed1 = _provider.GetDailySeed(date1);
            var seed2 = _provider.GetDailySeed(date2);

            Assert.AreEqual(seed1, seed2);
        }

        [Test]
        public void IsSameDailyChallenge_MatchingSeed_ReturnsTrue()
        {
            var date = new DateTime(2023, 10, 1);
            var seed = _provider.GetDailySeed(date);

            Assert.IsTrue(_provider.IsSameDailyChallenge(seed, date));
        }

        [Test]
        public void IsSameDailyChallenge_NonMatchingSeed_ReturnsFalse()
        {
            var date = new DateTime(2023, 10, 1);
            var wrongSeed = _provider.GetDailySeed(new DateTime(2023, 10, 2));

            Assert.IsFalse(_provider.IsSameDailyChallenge(wrongSeed, date));
        }

        [Test]
        public void MazeSeedGenerator_FromString_Deterministic()
        {
            string input = "test-seed";
            var seed1 = MazeSeedGenerator.FromString(input);
            var seed2 = MazeSeedGenerator.FromString(input);

            Assert.AreEqual(seed1, seed2);
        }

        [Test]
        public void MazeSeedGenerator_FromString_NullReturnsZero()
        {
            var seed = MazeSeedGenerator.FromString(null);
            Assert.AreEqual(0, seed);
        }

        [Test]
        public void MazeSeedGenerator_FromString_EmptyReturnsZero()
        {
            var seed = MazeSeedGenerator.FromString(string.Empty);
            Assert.AreEqual(0, seed);
        }

        [Test]
        public void MazeSeedGenerator_Combine_IsDeterministic()
        {
            var seed1 = MazeSeedGenerator.Combine(123, 456);
            var seed2 = MazeSeedGenerator.Combine(123, 456);

            Assert.AreEqual(seed1, seed2);
        }
    }
}
