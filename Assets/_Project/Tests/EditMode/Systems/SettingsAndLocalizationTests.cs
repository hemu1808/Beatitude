using System.Threading.Tasks;
using Beatitude.Infrastructure.AssetManagement;
using Beatitude.Infrastructure.Stubs;
using Beatitude.Systems.Localization;
using Beatitude.Systems.Settings;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Systems
{
    /// <summary>
    /// Unit tests for SettingsService, LocalizationService, and AddressableLoader.
    /// </summary>
    [TestFixture]
    public sealed class SettingsAndLocalizationTests
    {
        [Test]
        public void SettingsService_ClampsValuesAndUpdatesSaveData()
        {
            var saveService = new StubSaveService();
            var settings = new SettingsService(saveService);

            settings.MasterVolume = 1.5f;
            settings.GyroSensitivity = 0.1f;
            settings.InputMode = "Touch Joystick";

            Assert.AreEqual(1.0f, settings.MasterVolume, 0.001f);
            Assert.AreEqual(0.3f, settings.GyroSensitivity, 0.001f);
            Assert.AreEqual("Touch Joystick", settings.InputMode);
            Assert.AreEqual("Touch Joystick", saveService.CurrentData.Settings.InputMode);
        }

        [Test]
        public void LocalizationService_SwitchesLocalesAndFormatsStrings()
        {
            var loc = new LocalizationService();

            Assert.AreEqual("en", loc.CurrentLocale);
            Assert.AreEqual("BEGIN JOURNEY", loc.GetLocalizedString("ui.play"));
            Assert.AreEqual("HARMONY RESTORED — LEVEL 3", loc.GetLocalizedString("ui.level.complete", 3));

            loc.SetLocale("ja");
            Assert.AreEqual("ja", loc.CurrentLocale);
            Assert.AreEqual("旅を始める", loc.GetLocalizedString("ui.play"));

            // Missing key falls back to key name
            Assert.AreEqual("unknown.key", loc.GetLocalizedString("unknown.key"));
        }

        [Test]
        public async Task AddressableLoader_TracksReferenceCountsAndReleases()
        {
            using var loader = new AddressableLoader();
            var dummyTex = new Texture2D(2, 2);

            loader.RegisterAsset(AddressableKeys.TileStoneFloor, dummyTex);
            var loaded1 = await loader.LoadAsync<Texture2D>(AddressableKeys.TileStoneFloor);
            var loaded2 = await loader.LoadAsync<Texture2D>(AddressableKeys.TileStoneFloor);

            Assert.AreSame(dummyTex, loaded1);
            Assert.AreSame(dummyTex, loaded2);
            Assert.AreEqual(1, loader.ActiveAssetCount);

            loader.Release(loaded1);
            Assert.AreEqual(1, loader.ActiveAssetCount); // Still 1 ref remaining

            loader.Release(loaded2);
            Assert.AreEqual(0, loader.ActiveAssetCount);

            Object.DestroyImmediate(dummyTex);
        }
    }
}
