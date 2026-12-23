using Beatitude.Core.Utilities;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Utilities
{
    public sealed class FrameBudgetTests
    {
        [Test]
        public void SustainedFrameMissesReduceEffectsAndRecoveryIsGradual()
        {
            var quality = new AdaptiveEffects();
            for (int i = 0; i < 240; i++) quality.Observe(.033f);
            Assert.AreEqual(2, quality.Reduction);
            for (int i = 0; i < 479; i++) quality.Observe(.016f);
            Assert.AreEqual(2, quality.Reduction);
            quality.Observe(.016f);
            Assert.AreEqual(1, quality.Reduction);
            for (int i = 0; i < 480; i++) quality.Observe(.016f);
            Assert.AreEqual(0, quality.Reduction);
        }

        [Test]
        public void HistogramShowsJankEvenWhenTheMedianIsFast()
        {
            var window = new FrameBudget();
            for (int i = 0; i < 94; i++) window.Record(.016);
            for (int i = 0; i < 5; i++) window.Record(.0333);
            window.Record(.72);
            window.Record(double.NaN);
            window.Record(double.PositiveInfinity);
            window.Record(0);
            Assert.AreEqual(100, window.Frames);
            Assert.AreEqual(6, window.OverBudget);
            Assert.AreEqual(16, window.PercentileMs(50));
            Assert.AreEqual(33.5, window.PercentileMs(95));
            Assert.AreEqual(33.5, window.PercentileMs(99));
            Assert.AreEqual(720, window.PercentileMs(100));
            Assert.Less(window.FramesPerSecond, 50);
            window.Reset();
            Assert.AreEqual(0, window.PercentileMs(99));
            Assert.AreEqual(0, window.WorstMs);
            Assert.AreEqual(0, window.OverBudget);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(90)]
        [TestCase(120)]
        public void TwentyMinuteRunBoundsDecorativeUploadsAndKeepsEveryGameplayFrame(int rate)
        {
            var cadence = new EffectCadence();
            var window = new FrameBudget();
            int uploads = 0;
            for (int i = 0; i < 1200 * rate; ++i)
            {
                window.Record(1.0 / rate);
                if (cadence.Due((i + .5f) / rate, true, false)) uploads++;
            }
            Assert.AreEqual(36000, uploads);
            Assert.AreEqual(1200, window.Seconds, .0001);
            Assert.AreEqual(rate, window.FramesPerSecond, .0001);
            Assert.AreEqual(rate == 30 ? window.Frames : 0, window.OverBudget);
        }

        [Test]
        public void ChangedStateWindAndCheckpointsBypassThrottling()
        {
            var cadence = new EffectCadence();
            Assert.IsTrue(cadence.Due(2f, true, false));
            Assert.IsFalse(cadence.Due(2.01f, true, false));
            Assert.IsTrue(cadence.Due(2.01f, true, true));
            Assert.IsTrue(cadence.Due(2.01f, false, false));
            Assert.IsTrue(cadence.Due(2.02f, false, false));
            Assert.IsTrue(cadence.Due(1f, true, false));
        }
    }
}
