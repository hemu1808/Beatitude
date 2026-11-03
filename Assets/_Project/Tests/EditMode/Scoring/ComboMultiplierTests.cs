using Beatitude.Core.Scoring;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Scoring
{
    /// <summary>
    /// EditMode unit tests for ComboMultiplier streak building, clamping, decay, and reset.
    /// </summary>
    [TestFixture]
    public sealed class ComboMultiplierTests
    {
        [Test]
        public void RegisterHit_IncrementsMultiplierUpToCap()
        {
            var combo = new ComboMultiplier(maxMultiplier: 2.0f, stepIncrement: 0.5f, comboWindowSeconds: 4.0f);

            Assert.AreEqual(1.0f, combo.CurrentMultiplier, 0.001f);
            Assert.AreEqual(1.5f, combo.RegisterHit(), 0.001f);
            Assert.AreEqual(2.0f, combo.RegisterHit(), 0.001f);
            Assert.AreEqual(2.0f, combo.RegisterHit(), 0.001f); // Clamped at maxMultiplier
            Assert.AreEqual(3, combo.StreakCount);
        }

        [Test]
        public void Tick_ExpiresComboAfterWindowWhilePreservingPeak()
        {
            var combo = new ComboMultiplier(maxMultiplier: 3.0f, stepIncrement: 0.5f, comboWindowSeconds: 2.0f);
            combo.RegisterHit();
            combo.RegisterHit();
            Assert.AreEqual(2.0f, combo.CurrentMultiplier, 0.001f);

            combo.Tick(2.5f);

            Assert.AreEqual(1.0f, combo.CurrentMultiplier, 0.001f);
            Assert.AreEqual(0, combo.StreakCount);
            Assert.AreEqual(2.0f, combo.PeakMultiplier, 0.001f);
        }
    }
}
