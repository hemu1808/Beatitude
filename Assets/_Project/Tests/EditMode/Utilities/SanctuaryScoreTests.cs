using System;
using Beatitude.Core.Sound;
using Beatitude.Core.MazeGeneration;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Utilities
{
    public sealed class SanctuaryScoreTests
    {
        [TestCase(8000, 1)]
        [TestCase(22050, 2)]
        [TestCase(44100, 2)]
        [TestCase(48000, 6)]
        public void Render_HandlesAllBiomesAndSpeakerLayouts(int rate, int channels)
        {
            var score = new SanctuaryScore(rate) { Presence = 1, Speed = .78f };
            var samples = new float[channels * 512];
            float peak = 0, difference = 0;
            for (int world = 0; world < 5; world++)
            {
                score.Biome = world;
                foreach (Strike strike in Enum.GetValues(typeof(Strike))) score.Play(strike);
                for (int j = 0; j < 24; j++)
                {
                    score.Render(samples, channels);
                    for (int i = 0; i < samples.Length; i += channels)
                    {
                        if (!(Math.Abs(samples[i]) < 1)) Assert.Fail("Invalid sample");
                        peak = Math.Max(peak, Math.Abs(samples[i]));
                        if (channels > 1) difference += Math.Abs(samples[i] - samples[i + 1]);
                        if (channels > 2 && samples[i + 2] != 0) Assert.Fail("Unexpected center channel");
                    }
                }
            }
            Assert.Greater(peak, .01f);
            if (channels > 1) Assert.Greater(difference, 1);
        }

        [Test]
        public void MutingOneBusAlsoMutesItsReflections()
        {
            var clean = new SanctuaryScore(24000);
            var muted = new SanctuaryScore(24000) { Effects = 0 };
            var a = new float[24000];
            var b = new float[a.Length];
            muted.Play(Strike.Resolve);
            clean.Render(a, 2);
            muted.Render(b, 2);
            CollectionAssert.AreEqual(a, b);
            muted.Music = 0;
            muted.Render(b, 2);
            Assert.Less(Math.Abs(b[b.Length - 1]), .000001f);
            muted.Effects = 1;
            muted.Play(Strike.Gem);
            muted.Render(b, 2);
            Assert.IsTrue(Array.Exists(b, x => Math.Abs(x) > .01f));
        }

        [Test]
        public void CallbackSizeDoesNotChangeTheScore()
        {
            var one = new SanctuaryScore(16000);
            var many = new SanctuaryScore(16000);
            var full = new float[65536];
            var small = new float[512];
            one.Render(full, 2);
            for (int i = 0; i < full.Length; i += small.Length)
            {
                many.Render(small, 2);
                for (int j = 0; j < small.Length; j++) if (small[j] != full[i + j]) Assert.Fail("Discontinuity");
            }
        }

        [TestCase("12345000", true)]
        [TestCase("00000000", true)]
        [TestCase("12345678", false)]
        [TestCase("12", false)]
        [TestCase(null, false)]
        public void Melodies_AcceptOnlyEightPentatonicSteps(string notes, bool valid) =>
            Assert.AreEqual(valid, SanctuaryScore.IsMelody(notes));

        [Test]
        public void PlayerMelody_ChangesTheMusicButObeysItsFader()
        {
            var a = new SanctuaryScore(8000) { Effects = 0 };
            var b = new SanctuaryScore(8000) { Effects = 0 };
            var original = new float[1024];
            var custom = new float[1024];
            b.SetMelody("10005000", true);
            a.Render(original, 2);
            b.Render(custom, 2);
            Assert.AreEqual(0, b.CurrentStep);
            CollectionAssert.AreNotEqual(original, custom);
            for (int i = 0; i < 15; i++) b.Render(custom, 2);
            Assert.AreEqual(1, b.CurrentStep);
            b.SetMelody(null);
            b.Render(custom, 2);
            Assert.AreEqual(0, b.CurrentStep);
            b.Music = 0;
            b.Audition(5);
            for (int i = 0; i < 6; i++) b.Render(custom, 2);
            Assert.IsFalse(Array.Exists(custom, value => Math.Abs(value) > .000001f));
        }

        [Test]
        public void WeeklyBoard_RollsOverOnMondayUtc()
        {
            var sunday = new DateTime(2026, 12, 13, 23, 59, 59, DateTimeKind.Utc);
            Assert.AreEqual("B1-CCCE-CC8E-Q8", WeeklyMaze.For(sunday).Code);
            Assert.AreNotEqual(WeeklyMaze.For(sunday).Code, WeeklyMaze.For(sunday.AddSeconds(1)).Code);
        }
    }
}
