using Beatitude.Infrastructure.Stubs;
using Beatitude.Systems.Analytics;
using Beatitude.Systems.Progression;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Systems
{
    /// <summary>
    /// Unit tests for AnalyticsEvents, UnityAnalyticsService, BiomeProgressionTree, and ProgressionService.
    /// </summary>
    [TestFixture]
    public sealed class AnalyticsAndProgressionTests
    {
        [Test]
        public void UnityAnalyticsService_RecordsTypedEventsAndUserProperties()
        {
            using var analytics = new UnityAnalyticsService();
            analytics.Initialize();

            analytics.SetUserProperty("device_tier", "high");
            analytics.RecordEvent(
                AnalyticsEvents.LevelStarted,
                AnalyticsEvents.LevelParams(3, "Recursive Backtracker", 10, 10, 0.42f));

            Assert.AreEqual(1, analytics.RecordedEvents.Count);
            Assert.AreEqual(AnalyticsEvents.LevelStarted, analytics.RecordedEvents[0].EventName);
            Assert.AreEqual(3, analytics.RecordedEvents[0].Parameters["level_index"]);
            Assert.AreEqual("high", analytics.UserProperties["device_tier"]);

            // Revoking consent suppresses subsequent telemetry events
            analytics.IsConsentGranted = false;
            analytics.RecordEvent(AnalyticsEvents.LevelAbandoned);
            Assert.AreEqual(1, analytics.RecordedEvents.Count);
        }

        [Test]
        public void LocalStatistics_OptInDoesNotControlJourneyProgress()
        {
            var save = new StubSaveService();
            var progression = new ProgressionService(save);
            progression.RecordLevelCompletion(0, 200f, 20f);
            Assert.AreEqual(0, save.CurrentData.Analytics.TotalMazesCompleted);
            Assert.AreEqual(1, progression.CurrentLevel);
            save.CurrentData.Analytics.AnalyticsConsentGranted = true;
            progression.RecordLevelCompletion(1, 300f, 15f);
            Assert.AreEqual(1, save.CurrentData.Analytics.TotalMazesCompleted);
            Assert.AreEqual(15f, save.CurrentData.Analytics.TotalPlayTimeSeconds);
        }

        [Test]
        public void BiomeProgressionTree_UnlocksBiomesAtExpectedLevels()
        {
            var tree = new BiomeProgressionTree();

            Assert.IsTrue(tree.IsBiomeUnlocked(0, 0));
            Assert.IsFalse(tree.IsBiomeUnlocked(1, 4));
            Assert.IsTrue(tree.IsBiomeUnlocked(1, 5));
            Assert.IsTrue(tree.IsBiomeUnlocked(2, 10));
            Assert.IsTrue(tree.IsBiomeUnlocked(3, 15));
            Assert.IsTrue(tree.IsBiomeUnlocked(4, 20));
            Assert.AreEqual(2, tree.GetBiomeForLevel(12));
        }

        [Test]
        public void ProgressionService_RecordLevelCompletion_AdvancesHighestLevelAndTracksBestScore()
        {
            var saveService = new StubSaveService();
            var progression = new ProgressionService(saveService);

            progression.RecordLevelCompletion(0, score: 850f, timeSeconds: 22.5f);
            Assert.AreEqual(1, progression.CurrentLevel);
            Assert.AreEqual(1, progression.HighestUnlockedLevel);
            Assert.IsTrue(progression.IsLevelUnlocked(1));
            Assert.AreEqual(850f, saveService.CurrentData.Progression.LevelBestScores[0], 0.001f);

            // Unlock up to level 5 and verify Garden biome (index 1) is added to UnlockedBiomes
            progression.UnlockLevel(5);
            Assert.Contains(1, saveService.CurrentData.Progression.UnlockedBiomes);
        }
    }
}
