using System;
using System.IO;
using System.Threading.Tasks;
using Beatitude.Systems.Progression;
using Beatitude.Systems.Save;
using Beatitude.Systems.Settings;
using NUnit.Framework;

namespace Beatitude.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests verifying full save/load persistence across SettingsService and ProgressionService.
    /// </summary>
    [TestFixture]
    public sealed class SaveLoadTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "BeatitudePlayModeSave_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [Test]
        public async Task MissingPrimary_RecoversMostRecentBackup()
        {
            using var writer = new LocalSaveService(new MigrationService(), _tempDir);
            writer.CurrentData.Progression.CurrentLevel = 4;
            await writer.SaveAsync();
            writer.CurrentData.Progression.CurrentLevel = 5;
            await writer.SaveAsync();
            File.Delete(writer.SaveFilePath);

            using var reader = new LocalSaveService(new MigrationService(), _tempDir);
            Assert.IsTrue(await reader.HasSaveDataAsync());
            Assert.IsTrue((await reader.LoadResultAsync()).IsSuccess);
            Assert.AreEqual(4, reader.CurrentData.Progression.CurrentLevel);
        }

        [Test]
        public async Task SettingsAndProgression_PersistAcrossSaveServiceInstances()
        {
            var save1 = new LocalSaveService(new MigrationService(), _tempDir);
            var settings1 = new SettingsService(save1);
            var progression1 = new ProgressionService(save1);

            settings1.GyroSensitivity = 1.45f;
            settings1.ReducedMotion = true;
            progression1.RecordLevelCompletion(0, 1850f, 18.0f);
            await save1.SaveAsync();

            var save2 = new LocalSaveService(new MigrationService(), _tempDir);
            var settings2 = new SettingsService(save2);
            var progression2 = new ProgressionService(save2);

            await settings2.LoadAsync();
            await progression2.LoadAsync();

            Assert.AreEqual(1.45f, settings2.GyroSensitivity, 0.001f);
            Assert.IsTrue(settings2.ReducedMotion);
            Assert.AreEqual(1, progression2.HighestUnlockedLevel);
        }
    }
}
