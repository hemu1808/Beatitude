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

        [Test]
        public async Task VoidViewAndCrystalHints_AreOptionalAndPersistAcrossRelaunch()
        {
            File.WriteAllText(_saveService.SaveFilePath, "{'version':2,'progression':{'currentLevel':15}}");
            var old = (await _saveService.LoadResultAsync()).Value;
            Assert.IsFalse(old.Settings.ShowFullVoid);
            Assert.IsFalse(old.Settings.HintViaCrystals);
            old.Settings.ShowFullVoid = true;
            old.Settings.HintViaCrystals = true;
            Assert.IsTrue((await _saveService.SaveResultAsync(old)).IsSuccess);
            var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            var settings = (await reopened.LoadResultAsync()).Value.Settings;
            Assert.IsTrue(settings.ShowFullVoid);
            Assert.IsTrue(settings.HintViaCrystals);
        }

        [Test]
        public async Task MasteryRoundTripsWithReplaysAndEquippedRewards()
        {
            var mastery = _saveService.CurrentData.Mastery;
            for (int i = 0; i < 5; i++)
                mastery.Award(new Beatitude.Core.MazeGeneration.MazeChallenge(i, i, 7, 3), i * 5, true, true, true, true);
            mastery.NextPearl();
            mastery.NextTrail();
            mastery.SetMelody(3, "12540301");
            mastery.SetMelody(4, "00120005");
            await _saveService.SaveAsync();
            var read = (await _saveService.LoadResultAsync()).Value.Mastery;
            Assert.AreEqual(6, read.Count);
            Assert.AreEqual(1, read.Pearl);
            Assert.AreEqual(1, read.Trail);
            Assert.AreEqual(5, read.Atlas.Count);
            Assert.AreEqual("12540301", read.Melody(3));
            Assert.AreEqual("00120005", read.Melody(4));
            Assert.IsNull(read.Melody(0));
            read.SetMelody(3, "00000000");
            Assert.IsNull(read.Melody(3));
            Assert.AreEqual(4, read.PearlCount);
            Assert.AreEqual(4, read.TrailCount);
        }

        [Test]
        public void BrokenMasteryCannotBlockExistingProgress()
        {
            var result = _migrationService.MigrateAndDeserialize(
                @"{""version"":2,""progression"":{""currentLevel"":9},""mastery"":{""pearl"":88,""trail"":1,""badges"":-1,""melodies"":{""0"":""99999999"",""1"":null},""atlas"":{""0"":[]}}}");
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(9, result.Value.Progression.CurrentLevel);
            Assert.AreEqual(0, result.Value.Mastery.Count);
            Assert.IsNull(result.Value.Mastery.Melody(0));
            Assert.IsNull(result.Value.Mastery.Melody(1));
            Assert.AreEqual(0, result.Value.Mastery.Trail);
            Assert.AreEqual(0, result.Value.Mastery.Pearl);
        }

        [Test]
        public void ClientRejectsUnsafeOrAmbiguousAddresses()
        {
            Assert.Throws<ArgumentException>(() => new JourneyClient("http://example.com", null));
            Assert.Throws<ArgumentException>(() => new JourneyClient("https://name@example.com", null));
            Assert.Throws<ArgumentException>(() => new JourneyClient("https://example.com/other", null));
            Assert.IsTrue(JourneyClient.ValidKey(JourneyClient.NewKey()));
            Assert.IsFalse(JourneyClient.ValidKey("short"));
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

        [TestCase(false)]
        [TestCase(true)]
        public async Task NewerSave_BlocksLoadAndWriteAndPreservesEveryGeneration(bool newerInBackup)
        {
            const string future = "{\"version\":999,\"newFeature\":{\"chapter\":24}}";
            const string compatible = "{\"version\":2,\"progression\":{\"currentLevel\":4}}";
            string primary = newerInBackup ? "{broken" : future;
            string backup = newerInBackup ? future : compatible;
            File.WriteAllText(_saveService.SaveFilePath, primary);
            File.WriteAllText(_saveService.GetBackupPath(1), backup);
            File.WriteAllText(_saveService.GetBackupPath(2), compatible);

            Assert.AreEqual(SaveError.NewerVersion, (await _saveService.SaveResultAsync(new SaveData())).Error);
            Assert.AreEqual(SaveError.NewerVersion, (await _saveService.LoadResultAsync()).Error);
            var error = Assert.ThrowsAsync<IOException>(() => _saveService.LoadAsync());
            StringAssert.Contains("newer version", error.Message);
            Assert.AreEqual(primary, File.ReadAllText(_saveService.SaveFilePath));
            Assert.AreEqual(backup, File.ReadAllText(_saveService.GetBackupPath(1)));
            Assert.AreEqual(compatible, File.ReadAllText(_saveService.GetBackupPath(2)));
            Assert.AreEqual(3, Directory.GetFiles(_tempDirectory).Length);
        }

        [TestCase("{'version':2}")]
        [TestCase("{'version':2,'progression':{}}")]
        [TestCase("{'version':2,'progression':{'currentLevel':-5}}")]
        [TestCase("{'version':2,'progression':{'currentLevel':1.5}}")]
        [TestCase("{'version':2,'progression':{'currentLevel':999999999999}}")]
        [TestCase("{'version':2,'progression':{'currentLevel':2},'settings':{'masterVolume':5}}")]
        [TestCase("{'version':2,'progression':{'currentLevel':1},'settings':null}")]
        public async Task InvalidSections_RecoverAndPreserveLastReadableBackup(string invalid)
        {
            const string backup = "{\"version\":2,\"progression\":{\"currentLevel\":7,\"unlockedBiomes\":[0,1]}}";
            File.WriteAllText(_saveService.SaveFilePath, invalid);
            File.WriteAllText(_saveService.GetBackupPath(3), backup);
            await _saveService.LoadAsync();
            Assert.AreEqual(7, _saveService.CurrentData.Progression.CurrentLevel);
            CollectionAssert.AreEqual(new[] { 0, 1 }, _saveService.CurrentData.Progression.UnlockedBiomes);
            _saveService.CurrentData.Progression.CurrentLevel++;
            await _saveService.SaveAsync();
            Assert.AreEqual(backup, File.ReadAllText(_saveService.GetBackupPath(3)));
            Assert.AreEqual(8, (await _saveService.LoadResultAsync()).Value.Progression.CurrentLevel);
        }

        [Test]
        public async Task Difficulty_RoundTripPreservesNextBoard()
        {
            var engine = new Beatitude.Core.Difficulty.AdaptiveDifficultyEngine();
            engine.RecordLevelResult(new Beatitude.Core.Difficulty.LevelResult(10f, 45f, 0, 2, 2));
            _saveService.CurrentData.Progression.Difficulty = engine.CurrentDifficultyScore;
            await _saveService.SaveAsync();
            using var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            await reopened.LoadAsync();
            var restored = new Beatitude.Core.Difficulty.AdaptiveDifficultyEngine(
                initialDifficulty: reopened.CurrentData.Progression.Difficulty);
            Assert.AreEqual(engine.GetNextMazeSettings(), restored.GetNextMazeSettings());
        }

        [Test]
        public async Task PersonalBests_RoundTripAndSurviveInvalidGhost()
        {
            var race = new Beatitude.Gameplay.Level.MazeRace(_saveService);
            race.Begin(new Beatitude.Gameplay.Level.LevelData { Width = 5, Height = 5, Seed = 1001, CollectibleCount = 2 });
            race.Sample(0.5f, 0.5f, 0.5f);
            race.Finish(1.2f, 10, 1f, 1f);
            _saveService.CurrentData.Progression.CurrentLevel = 12;
            await _saveService.SaveAsync();
            using var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            await reopened.LoadAsync();
            var record = reopened.CurrentData.PersonalBests[0];
            Assert.AreEqual("B1-0000-7T80-5K", record.Code);
            Assert.IsNotEmpty(record.Ghost);
            Assert.AreEqual(1.2f, record.Seconds);
            File.WriteAllText(reopened.SaveFilePath, File.ReadAllText(reopened.SaveFilePath).Replace(record.Ghost, "bad"));
            await reopened.LoadAsync();
            Assert.AreEqual(12, reopened.CurrentData.Progression.CurrentLevel);
            Assert.IsNull(reopened.CurrentData.PersonalBests[0].Ghost);
            Assert.AreEqual(1.2f, reopened.CurrentData.PersonalBests[0].Seconds);
        }

        [Test]
        public async Task UnreadableBackupAlone_IsNotTreatedAsFirstLaunch()
        {
            File.WriteAllText(_saveService.GetBackupPath(2), "invalid");
            Assert.ThrowsAsync<IOException>(() => _saveService.LoadAsync());
            Assert.IsTrue((await _saveService.SaveResultAsync(new SaveData())).IsFailure);
            Assert.IsFalse(File.Exists(_saveService.SaveFilePath));
            Assert.AreEqual("invalid", File.ReadAllText(_saveService.GetBackupPath(2)));
        }

        [Test]
        public async Task InvalidInMemorySave_CannotReplaceAReadableJourney()
        {
            await _saveService.SaveAsync();
            var original = File.ReadAllBytes(_saveService.SaveFilePath);
            var invalid = new SaveData { Settings = null };
            Assert.AreEqual(SaveError.InvalidData, (await _saveService.SaveResultAsync(invalid)).Error);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(_saveService.SaveFilePath));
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
