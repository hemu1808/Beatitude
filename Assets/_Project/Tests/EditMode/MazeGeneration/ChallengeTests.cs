using System;
using Beatitude.Core.MazeGeneration;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    [TestFixture]
    public sealed class ChallengeTests
    {
        [TestCase(1001, 0, 5, 2, "B1-0000-7T80-5K")]
        [TestCase(203562789, 3, 8, 3, "B1-1GH1-Y9BD-3Z")]
        public void Code_HasStableWireFormat(int seed, int biome, int size, int crystals, string expected)
        {
            var original = new MazeChallenge(seed, biome, size, crystals);
            Assert.AreEqual(expected, original.Code);
            Assert.IsTrue(MazeChallenge.TryParse(expected.ToLowerInvariant().Replace("-", " "), out var decoded));
            Assert.AreEqual(original.Code, decoded.Code);
        }

        [Test]
        public void Code_RoundTripsAllOptionsAndSignedSeeds()
        {
            foreach (int seed in new[] { int.MinValue, -1, 0, 1001, int.MaxValue })
            for (int biome = 0; biome < 5; biome++)
            for (int size = 5; size <= 12; size++)
            for (int crystals = 2; crystals <= 5; crystals++)
            {
                var code = new MazeChallenge(seed, biome, size, crystals).Code;
                Assert.IsTrue(MazeChallenge.TryParse(code, out var decoded));
                Assert.AreEqual(seed, decoded.Seed);
                Assert.AreEqual(biome, decoded.Biome);
                Assert.AreEqual(size, decoded.Size);
                Assert.AreEqual(crystals, decoded.Crystals);
            }
        }

        [Test]
        public void Code_SingleCharacterTyposAreRejected()
        {
            string code = new MazeChallenge(-197, 3, 10, 5).Code.Replace("-", "");
            for (int i = 0; i < code.Length; ++i)
            foreach (char c in "0123456789ABCDEFGHJKMNPQRSTVWXYZ")
            {
                if (code[i] != c)
                    Assert.IsFalse(MazeChallenge.TryParse(code.Remove(i, 1).Insert(i, c.ToString()), out _));
            }
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("B2-0000-7T80-5K")]
        [TestCase("B1-1GH1-Y9BD-3Z-2")]
        [TestCase("B1-0000-7T80-5O")]
        [TestCase("B1-0000-7T80")]
        public void Code_RejectsInvalidInput(string code)
        {
            Assert.IsFalse(MazeChallenge.TryParse(code, out var maze));
            Assert.IsNull(maze);
        }

        [Test]
        public void Ghost_SamplesIndependentOfFrameRate_AndDoesNotSlideThroughPortals()
        {
            foreach (int rate in new[] { 15, 30, 60, 90, 120 })
            {
                var ghost = new GhostTrack();
                for (int frame = 0; frame <= rate; ++frame)
                {
                    float t = (float)frame / rate;
                    ghost.Record(t, t * 3f, 0f);
                }
                ghost.Record(1.25f, 3f, 3f);
                var playback = GhostTrack.Decode(ghost.Encode(), 1.25f, 5);
                Assert.IsNotNull(playback);
                Assert.AreEqual(0.75f, playback.At(0.25f).x, 0.04f);
                Assert.AreEqual(0f, playback.At(1.22f).y, 0.04f);
                Assert.AreEqual(3f, playback.At(1.25f).y, 0.04f);
            }
        }

        [Test]
        public void ReviewClock_CanScrubWhilePausedAndReplayAtMultipleSpeeds()
        {
            var clock = new ReplayClock(10, false);
            clock.Step(2);
            Assert.AreEqual(0, clock.Cursor);
            clock.Toggle();
            clock.CycleSpeed();
            clock.Step(2);
            Assert.AreEqual(4, clock.Cursor);
            clock.Seek(9);
            Assert.IsFalse(clock.Playing);
            clock.CycleSpeed();
            clock.Toggle();
            clock.Step(1);
            Assert.AreEqual(9.5f, clock.Cursor);
            clock.Step(40);
            Assert.AreEqual(10, clock.Cursor);
            Assert.IsFalse(clock.Playing);
            clock.Toggle();
            Assert.AreEqual(0, clock.Cursor);
            clock.Seek(float.NaN);
            Assert.AreEqual(0, clock.Cursor);
            Assert.Throws<ArgumentOutOfRangeException>(() => new ReplayClock(200, false));
        }

        [Test]
        public void Ghost_TracksGateTimingAndSkipsCellsCrossedByTeleport()
        {
            var ghost = new GhostTrack();
            ghost.Record(0, 0, 0);
            ghost.Record(1, 1, 0);
            ghost.Record(2, 4, 0);
            var playback = GhostTrack.Decode(ghost.Encode(), 2, 5);
            Assert.AreEqual(.5f, playback.FirstVisit(new MazeCell(1, 0)), .001f);
            Assert.AreEqual(float.PositiveInfinity, playback.FirstVisit(new MazeCell(2, 0)));
            Assert.AreEqual(2, playback.FirstVisit(new MazeCell(4, 0)));
        }

        [Test]
        public void Ghost_LastSampleIncludesTheActualFinishBetweenTicks()
        {
            var ghost = new GhostTrack();
            ghost.Record(0, 0, 0);
            ghost.Record(1, 3.25f, 4);
            ghost.Record(1.06f, 3.6f, 4);
            var playback = GhostTrack.Decode(ghost.Finish(3.6f, 4), 1.06f, 5);
            Assert.AreEqual(3.25f, playback.At(1f).x, .001f);
            Assert.AreEqual(3.4375f, playback.At(1.03f).x, .001f);
            Assert.GreaterOrEqual(playback.At(1.06f).x, 3.5f);
            Assert.AreEqual(1.06f, playback.FirstVisit(new MazeCell(4, 4)), .001f);
        }

        [Test]
        public void Ghost_LegacyFinishHoldsALastJumpUntilTheRecordedTime()
        {
            // Older saves replaced the last whole tick with the end point.
            var points = new byte[26];
            points[24] = points[25] = 72;
            var playback = GhostTrack.Decode(Convert.ToBase64String(points), 1.06f, 5);
            Assert.AreEqual(-.5f, playback.At(1.05f).x);
            Assert.AreEqual(4, playback.At(1.06f).x);
            Assert.AreEqual(4, playback.At(1.5f).y);
        }

        [TestCase(1f, 13)]
        [TestCase(1.06f, 14)]
        [TestCase(179.99f, 2161)]
        [TestCase(180f, 2161)]
        public void Ghost_FinishFitsExistingSampleBudget(float seconds, int count)
        {
            var ghost = new GhostTrack();
            ghost.Record(0, 0, 0);
            ghost.Record(seconds, 4, 4);
            string encoded = ghost.Finish(4, 4);
            Assert.AreEqual(count * 2, Convert.FromBase64String(encoded).Length);
            Assert.AreEqual(encoded, ghost.Finish(4, 4));
            var playback = GhostTrack.Decode(encoded, seconds, 5);
            Assert.AreEqual(4, playback.At(seconds).x);
            Assert.AreEqual(0, playback.At(seconds - .001f).x);
        }

        [Test]
        public void Ghost_BoundsStorageAndRejectsInvalidSamples()
        {
            var ghost = new GhostTrack();
            ghost.Record(0f, 0f, 0f);
            ghost.Record(GhostTrack.MaxSeconds, 0f, 0f);
            string text = ghost.Encode();
            Assert.Less(text.Length, 6000);
            Assert.IsNotNull(GhostTrack.Decode(text, GhostTrack.MaxSeconds, 5));
            Assert.IsNull(GhostTrack.Decode(text, 2f, 5));
            Assert.IsNull(GhostTrack.Decode(Convert.ToBase64String(new byte[] { 0, 0, 255, 255 }), 0.1f, 5));
            Assert.IsNull(GhostTrack.Decode("bad bytes", 1f, 5));
            Assert.IsNull(GhostTrack.Decode(new string('a', 8000), 1f, 5));
        }
    }
}
