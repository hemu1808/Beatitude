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
                        for (int c = 0; c < channels; c++)
                        {
                            if (!(Math.Abs(samples[i + c]) < 1)) Assert.Fail("Invalid sample");
                            if (c >= 2 && samples[i + c] != 0) Assert.Fail("Unexpected surround channel");
                        }
                        peak = Math.Max(peak, Math.Abs(samples[i]));
                        if (channels > 1) difference += Math.Abs(samples[i] - samples[i + 1]);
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
        public void IslandThemesHaveFiveNotesAndDistinctEightBeatPatterns()
        {
            var themes = new System.Collections.Generic.HashSet<string>();
            for (int biome = 0; biome < 5; biome++)
            {
                string theme = SanctuaryScore.IslandTheme(biome);
                Assert.IsTrue(SanctuaryScore.IsMelody(theme));
                Assert.AreEqual(5, theme.Replace("0", "").Length);
                Assert.IsTrue(themes.Add(theme));
            }
            Assert.IsNull(SanctuaryScore.IslandTheme(5));
        }

        [Test]
        public void FinaleAnswersAreDistinctAndRestoreAfterAudioDeviceChange()
        {
            var themes = new System.Collections.Generic.HashSet<string>();
            for (int biome = 0; biome < 5; biome++)
            {
                string notes = SanctuaryScore.FinaleTheme(biome);
                Assert.IsTrue(SanctuaryScore.IsMelody(notes));
                Assert.AreEqual(5, notes.Replace("0", "").Length);
                Assert.AreNotEqual(SanctuaryScore.IslandTheme(biome), notes);
                Assert.IsTrue(themes.Add(notes));
            }
            Assert.IsNull(SanctuaryScore.FinaleTheme(-1));
            Assert.IsNull(SanctuaryScore.FinaleTheme(5));
            var score = new SanctuaryScore(8000) { Biome = 1, Effects = 0 };
            score.SetFinale(true);
            score.Play(Strike.Arrive);
            score.Play(Strike.FullSet);
            var replacement = new SanctuaryScore(8000) { Biome = 1, Effects = 0 };
            replacement.RestoreArrangement(score);
            var a = new float[8000 * 8];
            var b = new float[a.Length];
            score.Render(a, 1);
            replacement.Render(b, 1);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(MusicOnly(Strike.FullSet), a);
        }

        [Test]
        public void FinaleCodaUsesMusicBusAndRespectsRests()
        {
            float[] Coda(bool enabled, bool mute)
            {
                var score = new SanctuaryScore(8000) { Effects = 0, Music = mute ? 0 : 1 };
                score.SetFinale(enabled);
                score.Play(Strike.Arrive);
                score.Play(Strike.Resolve);
                var samples = new float[8000 * 3];
                score.Render(samples, 1);
                return samples;
            }
            CollectionAssert.AreEqual(new float[24000], Coda(true, true));
            CollectionAssert.AreNotEqual(Coda(false, false), Coda(true, false));
        }

        private static float[] MusicOnly(params Strike[] cues)
        {
            var score = new SanctuaryScore(8000) { Biome = 1, Effects = 0 };
            score.Play(Strike.Arrive);
            foreach (var cue in cues) score.Play(cue);
            var samples = new float[8 * 8000];
            score.Render(samples, 1);
            return samples;
        }

        [Test]
        public void PickupsRevealTheAnswerAndTheArchResolvesEvenAShortcut()
        {
            var previous = MusicOnly();
            var pickups = new Strike[5];
            for (int i = 0; i < pickups.Length; i++)
            {
                pickups[i] = i == 4 ? Strike.FullSet : Strike.Gem;
                var next = MusicOnly(pickups[..(i + 1)]);
                Assert.IsFalse(previous.AsSpan().SequenceEqual(next.AsSpan()));
                previous = next;
            }
            Assert.IsTrue(previous.AsSpan().SequenceEqual(MusicOnly(Strike.Resolve).AsSpan()));
        }

        [Test]
        public void PlateChangesTheMusicAndRestartClearsBothPlateAndCrystals()
        {
            var fresh = MusicOnly();
            Assert.IsFalse(fresh.AsSpan().SequenceEqual(MusicOnly(Strike.Turn).AsSpan()));
            var reset = MusicOnly(Strike.Turn, Strike.Gem, Strike.Arrive);
            Assert.IsTrue(fresh.AsSpan().SequenceEqual(reset.AsSpan()));
        }

        [Test]
        public void ThemeDoesNotReplaceTheComposerPreviewOrLeakThroughMute()
        {
            var original = new SanctuaryScore(8000) { Effects = 0 };
            var finished = new SanctuaryScore(8000) { Effects = 0 };
            finished.Play(Strike.Arrive);
            finished.Play(Strike.FullSet);
            finished.Play(Strike.Turn);
            original.SetMelody("10000000", true);
            finished.SetMelody("10000000", true);
            var a = new float[8000];
            var b = new float[8000];
            original.Render(a, 1);
            finished.Render(b, 1);
            Assert.IsTrue(a.AsSpan().SequenceEqual(b.AsSpan()));
            var restored = new SanctuaryScore(8000) { Effects = 0, Music = 0 };
            restored.RestoreArrangement(finished);
            restored.Render(b, 1);
            Assert.IsFalse(Array.Exists(b, x => x != 0));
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

        [TestCase(PearlSurface.Ice)]
        [TestCase(PearlSurface.Sand)]
        [TestCase(PearlSurface.Wind)]
        public void Contact_CrossfadesWithoutAPopAndChangesTheRollingSound(PearlSurface surface)
        {
            var stone = new SanctuaryScore(48000) { Music = 0, Presence = 1, Speed = .85f };
            var other = new SanctuaryScore(48000) { Music = 0, Presence = 1, Speed = .85f };
            var a = new float[24000];
            var b = new float[a.Length];
            stone.Render(a, 2);
            other.Render(b, 2);
            float previous = b[b.Length - 2];
            other.Surface = surface;
            stone.Render(a, 2);
            other.Render(b, 2);
            double difference = 0;
            for (int i = 0; i < b.Length; i += 2)
            {
                float delta = b[i] - a[i];
                difference += delta * delta;
                if (Math.Abs(b[i] - previous) > .16f) Assert.Fail("Discontinuous contact");
                previous = b[i];
            }
            Assert.Greater(difference, .05);
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Roll_FollowsThePearlAndStaysSilentAtRest(float pan)
        {
            var score = new SanctuaryScore(48000) { Music = 0, Presence = 1, Pan = pan };
            var audio = new float[4800];
            score.Render(audio, 2);
            Assert.IsFalse(Array.Exists(audio, x => x != 0));
            score.Speed = 1;
            score.Render(audio, 2);
            double left = 0, right = 0;
            for (int i = 0; i < audio.Length; i += 2)
            {
                left += audio[i] * audio[i];
                right += audio[i + 1] * audio[i + 1];
            }
            Assert.Greater(pan > 0 ? right : left, 2 * (pan > 0 ? left : right));
        }

        [TestCase(0f, 1f, false)]
        [TestCase(1f, 0f, false)]
        [TestCase(.8f, 1f, true)]
        public void WallSlide_OnlyChangesAudibleMovingEffects(float speed, float effects, bool audible)
        {
            var rolling = new SanctuaryScore(48000) { Speed = speed, Effects = effects, Presence = 1 };
            var sliding = new SanctuaryScore(48000) { Speed = speed, Effects = effects, Presence = 1, WallSlide = 1 };
            var a = new float[12000];
            var b = new float[a.Length];
            rolling.Render(a, 2);
            sliding.Render(b, 2);
            double energy = 0;
            for (int i = 0; i < a.Length; i++) energy += Math.Pow(a[i] - b[i], 2);
            if (audible) Assert.Greater(energy, .001);
            else Assert.AreEqual(0, energy);
        }

        [Test]
        public void EffectFlood_LeavesSpaceForTheFinishChord()
        {
            var busy = new SanctuaryScore(16000) { Music = 0 };
            var finishing = new SanctuaryScore(16000) { Music = 0 };
            for (int i = 0; i < 100; ++i)
            {
                busy.Play(Strike.Passage);
                finishing.Play(Strike.Passage);
            }
            finishing.Play(Strike.Resolve);
            var a = new float[32000];
            var b = new float[a.Length];
            busy.Render(a, 2);
            finishing.Render(b, 2);
            double difference = 0;
            for (int i = 0; i < b.Length; i++)
            {
                difference += Math.Abs(a[i] - b[i]);
                if (!(Math.Abs(b[i]) < .90f)) Assert.Fail("No headroom during a burst");
            }
            Assert.Greater(difference / b.Length, .01);
        }

        [Test]
        public void FinalPickupAndWind_HaveDistinctMusicalResponses()
        {
            foreach (var pair in new[] { (Strike.Gem, Strike.FullSet), (Strike.Turn, Strike.Wind), (Strike.Wind, Strike.Bridge) })
            {
                var source = new SanctuaryScore(24000) { Music = 0 };
                var variant = new SanctuaryScore(24000) { Music = 0 };
                var a = new float[24000];
                var b = new float[a.Length];
                source.Play(pair.Item1);
                variant.Play(pair.Item2);
                source.Render(a, 2);
                variant.Render(b, 2);
                double difference = 0;
                for (int i = 0; i < a.Length; i++) difference += Math.Abs(a[i] - b[i]);
                Assert.Greater(difference / a.Length, .005);
            }
        }

        [Test]
        public void MasterMute_TakesEffectEvenDuringReverbAndRapidWorldChanges()
        {
            var score = new SanctuaryScore(48000) { Speed = 1, Presence = 1 };
            var buffer = new float[2048];
            for (int i = 0; i < 60; i++)
            {
                score.Biome = i % 5;
                score.Play(Strike.FullSet);
                if (i == 30) score.Master = 0;
                score.Render(buffer, 2);
            }
            Assert.IsFalse(Array.Exists(buffer, x => !(Math.Abs(x) < .000001f)));
        }

#if NET8_0_OR_GREATER
        [Test]
        public void WarmRender_DoesNotAllocatePerCallback()
        {
            var score = new SanctuaryScore(48000) { Speed = 1, Presence = 1 };
            var audio = new float[1024];
            for (int i = 0; i < 16; i++)
            {
                score.Play(Strike.Gem);
                score.Render(audio, 2);
            }
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 160; i++)
            {
                if (i % 19 == 0) score.Play(Strike.Gem);
                score.Render(audio, 2);
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(0, bytes);
        }
#endif

        [Test]
        public void WeeklyBoard_RollsOverOnMondayUtc()
        {
            var sunday = new DateTime(2026, 12, 13, 23, 59, 59, DateTimeKind.Utc);
            Assert.AreEqual("B1-CCCE-CC8E-Q8", WeeklyMaze.For(sunday).Code);
            Assert.AreNotEqual(WeeklyMaze.For(sunday).Code, WeeklyMaze.For(sunday.AddSeconds(1)).Code);
        }
    }
}
