using System;
using System.IO;
using System.Threading.Tasks;
using Beatitude.Systems.Save;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Systems
{
    /// <summary>
    /// EditMode unit tests for SaveData serialization, MigrationService (v1 -> v2),
    /// LocalSaveService atomic writes, 3-backup rotation, corrupt-save fallback recovery,
    /// and AES-256 + HMAC-SHA256 authenticated encryption.
    /// </summary>
    [TestFixture]
    public sealed class SaveAndMigrationTests
    {
        private string _tempDirectory;
        private MigrationService _migrationService;
        private LocalSaveService _saveService;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "BeatitudeSaveTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDirectory);
            _migrationService = new MigrationService();
            _saveService = new LocalSaveService(_migrationService, _tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            _saveService?.Dispose();
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
        }

        [Test]
        public void MigrationService_UpgradesV1ToV2Schema()
        {
            const string v1Json = @"{
                ""version"": 1,
                ""progression"": {
                    ""currentLevel"": 4,
                    ""highestUnlockedLevel"": 6
                },
                ""settings"": {
                    ""masterVolume"": 0.9,
                    ""gyroSensitivity"": 1.25
                }
            }";

            var result = _migrationService.MigrateAndDeserialize(v1Json);

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(SaveDataVersion.Current, result.Value.Version);
            Assert.AreEqual(4, result.Value.Progression.CurrentLevel);
            Assert.AreEqual(6, result.Value.Progression.HighestUnlockedLevel);
            Assert.AreEqual(0.35f, result.Value.Settings.GyroSmoothing, 0.001f);
            Assert.AreEqual("en", result.Value.Settings.Locale);
            Assert.IsNotNull(result.Value.DailyChallenge);
            Assert.IsNotNull(result.Value.Analytics);
        }

        [Test]
        public async Task LocalSaveService_SaveAndLoad_RoundTripsAndRotatesBackups()
        {
            Assert.IsFalse(await _saveService.HasSaveDataAsync());

            var data1 = new SaveData();
            data1.Progression.HighestUnlockedLevel = 3;
            var save1 = await _saveService.SaveResultAsync(data1);
            Assert.IsTrue(save1.IsSuccess);
            Assert.IsTrue(await _saveService.HasSaveDataAsync());
            Assert.IsFalse(File.Exists(_saveService.GetBackupPath(1)));

            // Second save rotates first save into backup1
            var data2 = new SaveData();
            data2.Progression.HighestUnlockedLevel = 7;
            await _saveService.SaveResultAsync(data2);
            Assert.IsTrue(File.Exists(_saveService.GetBackupPath(1)));

            // Third save rotates into backup1 and backup2
            var data3 = new SaveData();
            data3.Progression.HighestUnlockedLevel = 12;
            await _saveService.SaveResultAsync(data3);
            Assert.IsTrue(File.Exists(_saveService.GetBackupPath(2)));

            var loaded = await _saveService.LoadResultAsync();
            Assert.IsTrue(loaded.IsSuccess);
            Assert.AreEqual(12, loaded.Value.Progression.HighestUnlockedLevel);

            await _saveService.DeleteSaveAsync();
            Assert.IsFalse(await _saveService.HasSaveDataAsync());
            Assert.IsFalse(File.Exists(_saveService.GetBackupPath(1)));
        }

        [Test]
        public async Task LocalSaveService_EncryptedMode_EncryptsWithHmacAndRecoversFromCorruptPrimary()
        {
            using var encryptedService = new LocalSaveService(_migrationService, _tempDirectory, enableEncryption: true);

            var firstSave = new SaveData();
            firstSave.Progression.HighestUnlockedLevel = 9;
            await encryptedService.SaveResultAsync(firstSave);

            var secondSave = new SaveData();
            secondSave.Progression.HighestUnlockedLevel = 14;
            await encryptedService.SaveResultAsync(secondSave);

            string rawOnDisk = File.ReadAllText(encryptedService.SaveFilePath);
            StringAssert.StartsWith("ENC1:", rawOnDisk);

            var loadedEncrypted = await encryptedService.LoadResultAsync();
            Assert.IsTrue(loadedEncrypted.IsSuccess);
            Assert.AreEqual(14, loadedEncrypted.Value.Progression.HighestUnlockedLevel);

            // Corrupt primary save file -> service should automatically recover from save.backup1.json (level 9)
            File.WriteAllText(encryptedService.SaveFilePath, "ENC1:CORRUPTED_BASE64_PAYLOAD!!!");
            var recovered = await encryptedService.LoadResultAsync();
            Assert.IsTrue(recovered.IsSuccess);
            Assert.AreEqual(9, recovered.Value.Progression.HighestUnlockedLevel);
        }
    }
}
