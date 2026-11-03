using Beatitude.Audio;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Tiles;
using Beatitude.Infrastructure.Stubs;
using Beatitude.VFX;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Audio
{
    /// <summary>
    /// Unit tests for BiomeDefinition palettes, TileTheme color resolution, ParticleLibrary, and HapticFeedbackService.
    /// </summary>
    [TestFixture]
    public sealed class BiomeAndHapticsTests
    {
        [Test]
        public void BiomeDefinition_CreatePreset_MapsCorrectAlgorithmAndFmodIndex()
        {
            var stone = BiomeDefinition.CreatePreset(BiomeType.Stone);
            var garden = BiomeDefinition.CreatePreset(BiomeType.Garden);
            var crystal = BiomeDefinition.CreatePreset(BiomeType.Crystal);
            var voidBiome = BiomeDefinition.CreatePreset(BiomeType.Void);
            var cloud = BiomeDefinition.CreatePreset(BiomeType.Cloud);

            Assert.AreEqual(0, stone.FmodBiomeIndex);
            Assert.AreEqual("Recursive Backtracker", stone.PreferredAlgorithmName);
            Assert.IsFalse(stone.SupportsImpossibleGeometry);

            Assert.AreEqual(1, garden.FmodBiomeIndex);
            Assert.AreEqual("Prim's Algorithm", garden.PreferredAlgorithmName);

            Assert.AreEqual(2, crystal.FmodBiomeIndex);
            Assert.AreEqual("Wilson's Algorithm", crystal.PreferredAlgorithmName);

            Assert.AreEqual(3, voidBiome.FmodBiomeIndex);
            Assert.AreEqual("Kruskal's Algorithm", voidBiome.PreferredAlgorithmName);

            Assert.AreEqual(4, cloud.FmodBiomeIndex);
            Assert.IsTrue(cloud.SupportsImpossibleGeometry);

            Object.DestroyImmediate(stone);
            Object.DestroyImmediate(garden);
            Object.DestroyImmediate(crystal);
            Object.DestroyImmediate(voidBiome);
            Object.DestroyImmediate(cloud);
        }

        [Test]
        public void TileTheme_ResolveTileColor_ReturnsPaletteColors()
        {
            var palette = BiomeColorPalette.CreateStoneDefault();

            Assert.AreEqual(palette.PathColor, TileTheme.ResolveTileColor(TileKind.Floor, palette));
            Assert.AreEqual(palette.WallColor, TileTheme.ResolveTileColor(TileKind.Wall, palette));
            Assert.AreEqual(palette.StartTile, TileTheme.ResolveTileColor(TileKind.Start, palette));
            Assert.AreEqual(palette.EndTile, TileTheme.ResolveTileColor(TileKind.End, palette));
            Assert.AreEqual(palette.Portal, TileTheme.ResolveTileColor(TileKind.Portal, palette));
        }

        [Test]
        public void ParticleLibrary_TryGetPreset_FindsDefaultKeys()
        {
            var library = ScriptableObject.CreateInstance<ParticleLibrary>();

            Assert.IsTrue(library.TryGetPreset(ParticleLibrary.KeyCollectOrb, out var orbPreset));
            Assert.AreEqual(16, orbPreset.BurstCount);

            Assert.IsTrue(library.TryGetPreset(ParticleLibrary.KeyLevelComplete, out var completePreset));
            Assert.AreEqual(48, completePreset.BurstCount);

            Object.DestroyImmediate(library);
        }

        [Test]
        public void HapticFeedbackService_RespectsHapticsEnabledSetting()
        {
            var settings = new StubSettingsService { HapticsEnabled = true };
            using var haptics = new HapticFeedbackService(settings);

            haptics.Trigger(HapticIntensity.Medium);
            Assert.AreEqual(1, haptics.TriggerCount);
            Assert.AreEqual(HapticIntensity.Medium, haptics.LastTriggeredIntensity);

            settings.HapticsEnabled = false;
            haptics.Trigger(HapticIntensity.Heavy);
            Assert.AreEqual(1, haptics.TriggerCount);
        }
    }
}
