using Beatitude.Core.Difficulty;
using Beatitude.Gameplay.Level;
using Beatitude.Systems.Settings;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Difficulty
{
    /// <summary>
    /// EditMode unit tests for PlayerPerformanceTracker, AdaptiveDifficultyEngine, and AccessibilitySettings.
    /// </summary>
    [TestFixture]
    public sealed class AdaptiveDifficultyAndAccessibilityTests
    {
        [Test]
        public void HighContrastSeparatesPathAndWallBrightnessWithoutChangingBiomeDefaults()
        {
            var original = new BiomeColorPalette
            {
                PathColor = new Color(.4f, .4f, .4f),
                WallColor = new Color(.35f, .35f, .35f),
                PrimaryBackground = new Color(.4f, .7f, .8f)
            };
            var contrast = original.WithHighContrast();
            Assert.Greater(contrast.PathColor.grayscale - contrast.WallColor.grayscale, .7f);
            Assert.Greater(contrast.EndTile.grayscale - contrast.StartTile.grayscale, .3f);
            Assert.AreEqual(original.PrimaryBackground, contrast.PrimaryBackground);
            Assert.AreEqual(.4f, original.PathColor.r);
            Assert.AreEqual(.35f, original.WallColor.r);
        }

        [Test]
        public void AdaptiveDifficultyEngine_FastCompletionWithAllCollectibles_IncreasesDifficultyAndGridSize()
        {
            var engine = new AdaptiveDifficultyEngine(initialDifficulty: 0.30f);
            float initialScore = engine.CurrentDifficultyScore;
            int initialWidth = engine.GetNextMazeSettings().MazeWidth;

            // Record 3 fast runs with all collectibles found
            for (int i = 0; i < 3; i++)
            {
                engine.RecordLevelResult(new LevelResult(
                    completionTimeSeconds: 15f,
                    targetTimeSeconds: 30f,
                    retries: 0,
                    collectiblesFound: 3,
                    totalCollectibles: 3));
            }

            Assert.Greater(engine.CurrentDifficultyScore, initialScore);
            Assert.Greater(engine.GetNextMazeSettings().MazeWidth, initialWidth);
        }

        [Test]
        public void AdaptiveDifficultyEngine_SlowCompletionAndHighRetries_DecreasesDifficulty()
        {
            var engine = new AdaptiveDifficultyEngine(initialDifficulty: 0.70f);
            float initialScore = engine.CurrentDifficultyScore;

            engine.RecordLevelResult(new LevelResult(
                completionTimeSeconds: 75f,
                targetTimeSeconds: 30f,
                retries: 4,
                collectiblesFound: 0,
                totalCollectibles: 3));

            Assert.Less(engine.CurrentDifficultyScore, initialScore);
        }

        [Test]
        public void AssistedClearsAndRetriesDoNotIncreaseDifficultyOrBuildSpeedStreaks()
        {
            var engine = new AdaptiveDifficultyEngine(initialDifficulty: .45f);
            engine.RecordLevelResult(new LevelResult(10, 30, 0, 3, 3));
            float peak = engine.CurrentDifficultyScore;
            engine.RecordLevelResult(new LevelResult(10, 30, 0, 3, 3, assisted: true));
            Assert.LessOrEqual(engine.CurrentDifficultyScore, peak);
            Assert.AreEqual(0, engine.MasteryStreak);
            engine.RecordLevelResult(new LevelResult(10, 30, 0, 3, 3, assisted: true));
            Assert.Less(engine.CurrentDifficultyScore, peak);
            float afterHints = engine.CurrentDifficultyScore;
            engine.RecordLevelResult(new LevelResult(10, 30, 2, 3, 3));
            Assert.Less(engine.CurrentDifficultyScore, afterHints);
            Assert.AreEqual(0, engine.MasteryStreak);
            for (int i = 0; i < 5; i++) engine.RecordLevelResult(new LevelResult(10, 30, 0, 3, 3));
            Assert.AreEqual(0, engine.Tracker.AssistedClears);
            Assert.Greater(engine.CurrentDifficultyScore, peak);
        }

        [Test]
        public void AccessibilitySettings_ClampsRangesAndAppliesColorBlindTransforms()
        {
            var settings = new AccessibilitySettings
            {
                GyroSensitivity = 5.0f,
                GyroSmoothing = 0.01f,
                TextScale = 2.5f,
                ReducedMotion = true,
                ColorBlindMode = ColorBlindMode.Deuteranopia
            };

            Assert.AreEqual(2.0f, settings.GyroSensitivity, 0.001f);
            Assert.AreEqual(0.1f, settings.GyroSmoothing, 0.001f);
            Assert.AreEqual(1.5f, settings.TextScale, 0.001f);
            Assert.IsTrue(settings.ReducedMotion);

            Color pureGreen = new Color(0.1f, 0.9f, 0.2f, 1.0f);
            Color transformed = AccessibilitySettings.ApplyColorBlindTransform(pureGreen, ColorBlindMode.Deuteranopia);
            Assert.AreNotEqual(pureGreen, transformed);
            Assert.Greater(transformed.r, pureGreen.r);
        }
    }
}
