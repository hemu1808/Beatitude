using System;
using System.IO;
using System.Threading.Tasks;
using Beatitude.Systems.Save;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Difficulty;
using Beatitude.Gameplay.Level;
using Beatitude.Systems.Progression;
using GameTests = Beatitude.Tests.EditMode.Scoring.GameplayCoreAndMechanismsTests;
using Beatitude.Systems.Settings;
using Beatitude.Systems.Localization;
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
        public async Task SteeringProfilesDefaultToClassicAndPersistIndependently()
        {
            File.WriteAllText(_saveService.SaveFilePath, "{'version':2,'progression':{'currentLevel':2}}");
            var data = (await _saveService.LoadResultAsync()).Value;
            Assert.AreEqual(SteeringProfile.Classic, data.Settings.TiltProfile);
            Assert.AreEqual(SteeringProfile.Classic, data.Settings.TouchProfile);
            data.Settings.TiltProfile = SteeringProfile.Precision;
            data.Settings.TouchProfile = SteeringProfile.ShortReach;
            Assert.IsTrue((await _saveService.SaveResultAsync(data)).IsSuccess);
            var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            var settings = (await reopened.LoadResultAsync()).Value.Settings;
            Assert.AreEqual(SteeringProfile.Precision, settings.TiltProfile);
            Assert.AreEqual(SteeringProfile.ShortReach, settings.TouchProfile);
        }

        [Test]
        public async Task VisualOptionsAndCrystalHints_AreOptionalAndPersistAcrossRelaunch()
        {
            File.WriteAllText(_saveService.SaveFilePath, "{'version':2,'progression':{'currentLevel':15}}");
            var old = (await _saveService.LoadResultAsync()).Value;
            Assert.IsFalse(old.Settings.ShowFullVoid);
            Assert.IsFalse(old.Settings.HintViaCrystals);
            Assert.IsFalse(old.Settings.LargerText);
            Assert.IsFalse(old.Settings.HighContrast);
            old.Settings.ShowFullVoid = true;
            old.Settings.HintViaCrystals = true;
            old.Settings.LargerText = true;
            old.Settings.HighContrast = true;
            Assert.IsTrue((await _saveService.SaveResultAsync(old)).IsSuccess);
            var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            var settings = (await reopened.LoadResultAsync()).Value.Settings;
            Assert.IsTrue(settings.ShowFullVoid);
            Assert.IsTrue(settings.HintViaCrystals);
            Assert.IsTrue(settings.LargerText);
            Assert.IsTrue(settings.HighContrast);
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
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(Beatitude.Core.Sound.SanctuaryScore.IslandTheme(i), read.UnlockedTheme(i));
            Assert.IsNull(new Mastery().UnlockedTheme(0));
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
            race.FinishAtTick(60, 10, 1f, 1f);
            _saveService.CurrentData.Progression.CurrentLevel = 12;
            await _saveService.SaveAsync();
            using var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            await reopened.LoadAsync();
            var record = reopened.CurrentData.PersonalBests[0];
            Assert.AreEqual("B1-0000-7T80-5K", record.Code);
            Assert.IsNotEmpty(record.Ghost);
            Assert.AreEqual(1.2f, record.Seconds);
            Assert.AreEqual(60, record.CompletionTicks);
            Assert.AreEqual(Beatitude.Core.MazeGeneration.RaceClock.Version, record.ClockVersion);
            File.WriteAllText(reopened.SaveFilePath, File.ReadAllText(reopened.SaveFilePath).Replace(record.Ghost, "bad"));
            await reopened.LoadAsync();
            Assert.AreEqual(12, reopened.CurrentData.Progression.CurrentLevel);
            Assert.IsNull(reopened.CurrentData.PersonalBests[0].Ghost);
            Assert.AreEqual(1.2f, reopened.CurrentData.PersonalBests[0].Seconds);
        }

        [TestCase("")]
        [TestCase(",'ticks':60,'clockVersion':1")]
        [TestCase(",'ticks':61,'clockVersion':99")]
        [TestCase(",'ticks':{},'clockVersion':1")]
        public void LegacyOrInconsistentTiming_PreservesOriginalSeconds(string metadata)
        {
            string json = "{'version':2,'progression':{'currentLevel':18},'personalBests':[" +
                "{'code':'B1-0000-7T80-5K','moves':10,'seconds':1.213" + metadata + "}]}";
            var record = _migrationService.MigrateAndDeserialize(json).Value.PersonalBests[0];
            Assert.AreEqual(1.213f, record.Seconds);
            Assert.AreEqual(0, record.CompletionTicks);
            Assert.AreEqual(0, record.ClockVersion);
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
        public async Task CampaignAttempt_PreservesBoardAndLearningHistoryAcrossModesAndReload()
        {
            var progress = _saveService.CurrentData.Progression;
            progress.CurrentLevel = 17;
            var plan = new Beatitude.Gameplay.Level.JourneyPlan(_saveService);
            var settings = new Beatitude.Core.Difficulty.AdaptiveDifficultyEngine(initialDifficulty: .55f).GetNextMazeSettings();
            await plan.PrepareCampaignAsync(settings);
            Assert.IsNotEmpty(progress.AttemptBoard);
            var selected = plan.Create(17, settings);
            plan.Race.Begin(selected);
            plan.RequestHint();
            plan.Restart();
            plan.Select(true, DateTime.UtcNow);
            Assert.IsTrue(plan.Create(17, settings).IsDaily);
            plan.Complete(123, 1f);
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            var reopened = new Beatitude.Gameplay.Level.JourneyPlan(_saveService);
            var changed = new Beatitude.Core.Difficulty.AdaptiveDifficultyEngine(initialDifficulty: .9f).GetNextMazeSettings();
            var attempt = reopened.Create(17, changed);
            reopened.Race.Begin(attempt);
            Assert.AreEqual(selected.Seed, attempt.Seed);
            Assert.AreEqual(selected.CollectibleCount, attempt.CollectibleCount);
            Assert.AreEqual(1, reopened.Retries);
            Assert.IsTrue(reopened.UsedAssistance);
            Assert.IsFalse(reopened.Race.Assisted, "A fresh unassisted run is still eligible for a ghost.");
            reopened.Complete(attempt.Seed, .45f);
            Assert.IsNull(_saveService.CurrentData.Progression.AttemptBoard);
            Assert.IsFalse(reopened.UsedAssistance);
            Assert.AreEqual(0, reopened.Retries);
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public async Task GardenChapterSurvivesReloadAndKeepsPreviousGeneratedAttempts(int index)
        {
            var progress = _saveService.CurrentData.Progression;
            progress.CurrentLevel = index;
            var settings = DifficultySettings.CreateDefault();
            var plan = new JourneyPlan(_saveService);
            await plan.PrepareCampaignAsync(settings);
            var puzzle = CampaignPuzzle.At(index);
            Assert.AreEqual(puzzle.Code, progress.AttemptBoard);
            var level = plan.Create(index, settings);
            plan.Race.Begin(level);
            plan.Restart();
            plan.RequestHint();
            plan.SelectPuzzle(CampaignPuzzle.Bells);
            Assert.IsFalse(plan.Create(index, settings).AdvancesJourney);
            plan.Complete(0, 1f);
            Assert.AreEqual(puzzle.Code, progress.AttemptBoard);
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();

            var reopened = new JourneyPlan(_saveService);
            var harder = new AdaptiveDifficultyEngine(initialDifficulty: .92f).GetNextMazeSettings();
            await reopened.PrepareCampaignAsync(harder);
            var retry = reopened.Create(index, harder);
            reopened.Race.Begin(retry);
            Assert.AreEqual(puzzle.Title, retry.Duet.Title);
            Assert.AreEqual(1, reopened.Retries);
            Assert.IsTrue(reopened.UsedAssistance);
            Assert.IsTrue(retry.AdvancesJourney);

            var older = new MazeChallenge(8900 + index, 1, 8, 3);
            _saveService.CurrentData.Progression.AttemptBoard = older.Code;
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            await reopened.PrepareCampaignAsync(harder);
            var carried = reopened.Create(index, harder);
            reopened.Race.Begin(carried);
            Assert.IsNull(reopened.Duet);
            Assert.AreEqual(older.Code, reopened.Race.Board.Code);
            Assert.AreEqual(older.Code, _saveService.CurrentData.Progression.AttemptBoard);
            Assert.AreEqual(1, reopened.Retries);
            Assert.IsTrue(reopened.UsedAssistance);
        }

        [Test]
        public async Task JourneyLocalesPreserveEveryFormatAndReloadWithControls()
        {
            var service = new LocalizationService();
            var english = LocaleDefinition.CreateBuiltInLocales()[0];
            int checkedKeys = 0;
            foreach (var locale in LocaleDefinition.CreateBuiltInLocales())
            {
                if (locale.LocaleCode != "es" && locale.LocaleCode != "fr") continue;
                service.SetLocale(locale.LocaleCode);
                foreach (var entry in english.Entries)
                {
                    if (!entry.Key.StartsWith("journey.", StringComparison.Ordinal)) continue;
                    Assert.IsTrue(locale.Entries.ContainsKey(entry.Key), entry.Key);
                    var text = service.GetLocalizedString(entry.Key, 9, 7, 5);
                    Assert.IsNotEmpty(text);
                    for (int i = 0; i < 3; ++i)
                        Assert.AreEqual(entry.Value.Contains("{" + i), locale.Entries[entry.Key].Contains("{" + i), entry.Key);
                    checkedKeys++;
                }
                foreach (var puzzle in CampaignPuzzle.Finales)
                    if (puzzle.Guide != null) Assert.IsTrue(locale.Entries.ContainsKey("journey." + puzzle.Code));
                _saveService.CurrentData.Settings.Locale = service.CurrentLocale;
                _saveService.CurrentData.Settings.LargerText = true;
                await _saveService.SaveAsync();
                await _saveService.LoadAsync();
                Assert.AreEqual(locale.LocaleCode, _saveService.CurrentData.Settings.Locale);
                Assert.IsTrue(_saveService.CurrentData.Settings.LargerText);
            }
            Assert.GreaterOrEqual(checkedKeys, 500);
        }

        [Test]
        public async Task AttemptAndLegacyChapterRewardsPersistWithoutAnotherClear()
        {
            var progress = _saveService.CurrentData.Progression;
            progress.CurrentLevel = 9;
            var board = new MazeChallenge(42, 1, 7, 3);
            progress.AttemptBoard = board.Code;
            var plan = new JourneyPlan(_saveService);
            plan.Race.Begin(plan.Create(9, DifficultySettings.CreateDefault()));
            plan.Restart();
            plan.RequestHint();
            Assert.IsTrue(await plan.AttemptWrite);
            using var reopened = new LocalSaveService(_migrationService, _tempDirectory);
            await reopened.LoadAsync();
            var data = reopened.CurrentData;
            Assert.AreEqual(1, data.Progression.AttemptRetries);
            Assert.IsTrue(data.Progression.AttemptHint);
            Assert.AreEqual(board.Code, data.Progression.AttemptBoard);
            Assert.NotNull(data.Mastery.UnlockedFinale(0));
            Assert.IsNull(data.Mastery.UnlockedFinale(1));
            data.Mastery.Award(board, 9, false, false, false, false);
            Assert.NotNull(data.Mastery.UnlockedFinale(1));
            Assert.AreEqual(board.Code, data.Mastery.Atlas[9]);
            var remote = new SaveData();
            data.DailyChallenge.CurrentStreak = 3;
            remote.DailyChallenge.CurrentStreak = 12;
            JourneyClient.PreserveDeviceData(remote, data);
            Assert.AreEqual(3, remote.DailyChallenge.CurrentStreak);
        }

        [Test]
        public async Task IndependentMasteryTracksAndEncoreSurviveSaving()
        {
            var music = _saveService.CurrentData.Mastery;
            for (int i = 0; i < 5; i++)
            {
                music.Award(new MazeChallenge(7, i, 7, 3), i * 5, true, true, true, true);
                music.AwardObjectives(i, false, true);
            }
            Assert.IsTrue(music.Earned(7));
            Assert.IsFalse(music.Earned(6));
            Assert.IsNull(music.Encore(1));
            music.AwardObjectives(1, true, false);
            for (int i = 0; i < 4; i++) { music.NextTrail(); music.NextPearl(); }
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            music = _saveService.CurrentData.Mastery;
            Assert.AreEqual(8, music.Count);
            Assert.AreEqual(4, music.Pearl);
            Assert.AreEqual(4, music.Trail);
            for (int i = 0; i < 5; i++)
                Assert.IsTrue(Beatitude.Core.Sound.SanctuaryScore.IsMelody(music.Encore(i)));
        }

        [Test]
        public void RecordsPreferFewerMovesOnlyOnExactTimeTies()
        {
            var race = new MazeRace(_saveService);
            foreach (int moves in new[] { 12, 10, 11 })
            {
                race.Begin(new LevelData());
                race.FinishAtTick(600, moves, 4, 4);
                Assert.AreEqual(moves != 11, race.Improved);
            }
            Assert.AreEqual(10, race.Recent[0].Moves);
            race.Begin(new LevelData());
            race.FinishAtTick(601, 8, 4, 4);
            Assert.IsFalse(race.Improved);
        }

        [Test]
        public async Task FinaleMusicUsesExistingAtlasAndPreservesPlayerCompositions()
        {
            var music = _saveService.CurrentData.Mastery;
            foreach (var puzzle in CampaignPuzzle.Finales)
            {
                music.SetMelody(puzzle.Biome, "55550000");
                music.Atlas[puzzle.Index] = CampaignPuzzle.Duet.Code;
                Assert.IsNull(music.UnlockedFinale(puzzle.Biome));
                music.Award(puzzle, false, false);
            }
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            music = _saveService.CurrentData.Mastery;
            foreach (var puzzle in CampaignPuzzle.Finales)
            {
                Assert.AreEqual(Beatitude.Core.Sound.SanctuaryScore.FinaleTheme(puzzle.Biome),
                    music.UnlockedFinale(puzzle.Biome));
                Assert.AreEqual("55550000", music.Melody(puzzle.Biome));
            }
            Assert.IsNull(music.UnlockedFinale(5));
        }

        [Test]
        public async Task AtlasKeepsOnlyKnownPuzzlesInTheirOwnSlotsAndRetainsLegacyReplays()
        {
            var data = _saveService.CurrentData;
            foreach (var puzzle in CampaignPuzzle.Gardens)
                data.Mastery.Award(puzzle, puzzle.Finale, false);
            data.Mastery.Atlas[1] = CampaignPuzzle.Bells.Code;
            data.Mastery.Atlas[6] = "G2-UNKNOWN";
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            var mastery = _saveService.CurrentData.Mastery;
            Assert.AreEqual(3, mastery.Atlas.Count);
            foreach (var puzzle in CampaignPuzzle.Gardens)
                Assert.AreSame(puzzle, CampaignPuzzle.Saved(puzzle.Index, mastery.Atlas[puzzle.Index]));
            Assert.IsTrue(mastery.Earned(1));
            Assert.IsNotNull(mastery.UnlockedTheme(1));
            var legacy = new MazeChallenge(99, 1, 7, 3);
            mastery.Atlas[8] = legacy.Code;
            mastery.Atlas[9] = CampaignPuzzle.Duet.Code;
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            var atlas = _saveService.CurrentData.Mastery.Atlas;
            Assert.AreEqual(legacy.Code, atlas[8]);
            Assert.IsFalse(atlas.ContainsKey(9));
            Assert.AreEqual(CampaignPuzzle.Duet.Code, atlas[7]);
        }

        [Test]
        public async Task FullJourneySteersThroughAllFiveChaptersAndReopensAtMaze26()
        {
            var settings = DifficultySettings.CreateDefault();
            var codes = new string[25];
            for (int chapter = 0; chapter < 5; chapter++)
            {
                var plan = new JourneyPlan(_saveService);
                var progress = new ProgressionService(_saveService);
                progress.ApplyLoadedData();
                var events = new GameTests.CompletionRecorder();
                using var level = new LevelController(progress, levelCompletedPublisher: events);
                var player = new GameTests.TestPearl();
                level.BindPlayer(player);
                await plan.PrepareCampaignAsync(settings);
                for (int slot = chapter * 5; slot < chapter * 5 + 5; slot++)
                {
                    Assert.AreEqual(slot, progress.CurrentLevel);
                    var data = plan.Create(slot, settings);
                    plan.Race.Begin(data);
                    Assert.AreEqual(chapter, (int)data.Biome);
                    Assert.AreSame(CampaignPuzzle.At(slot), plan.ChapterPuzzle);
                    Assert.IsTrue(data.AdvancesJourney && plan.Campaign);
                    codes[slot] = _saveService.CurrentData.Progression.AttemptBoard;
                    Assert.AreEqual(codes[slot], plan.ChapterPuzzle?.Code ?? plan.Race.Board.Code);
                    var grid = level.StartLevel(data);
                    level.ConfigureFeatures(GameTests.TestPearl.World);
                    player.Body.BindMazeGrid(grid);
                    var start = grid.StartCell.GetOrElse(default);
                    player.TeleportTo(GameTests.TestPearl.World(start), start);
                    plan.BindPractice(level, player.Body);
                    for (int i = 0; i < grid.CellCount * 3 && !level.IsCompleted; i++)
                    {
                        if (level.Duet?.Phase == GardenDuet.Stage.Turning)
                            for (int t = 0; t < GardenDuet.TurnTicks; t++) level.Tick();
                        var path = level.HintPath(true);
                        Assert.Greater(path.Count, 1, $"No route on maze {slot + 1} at move {i}.");
                        GameTests.SteerTo(level, player, path[1]);
                    }
                    Assert.IsTrue(level.IsCompleted, $"Maze {slot + 1}");
                    var result = events.Last;
                    Assert.AreEqual(slot, result.LevelIndex);
                    Assert.AreEqual(result.CollectiblesTotal, result.CollectiblesFound);
                    Assert.AreEqual(result.ScoringPar, result.MovesUsed);
                    var pos = player.Body.Position;
                    plan.Race.FinishAtTick(result.CompletionTicks, result.MovesUsed, pos.x, pos.y);
                    Assert.AreEqual(!data.Authored, plan.Race.Finished != null);
                    plan.AwardClear(result);
                    plan.Complete(data.Seed, settings.TargetDifficultyScore);
                    await plan.PrepareCampaignAsync(settings);
                    await _saveService.SaveAsync();
                }
                await _saveService.LoadAsync();
                var restored = _saveService.CurrentData;
                Assert.AreEqual((chapter + 1) * 5, restored.Progression.CurrentLevel);
                Assert.AreEqual(restored.Progression.CurrentLevel, restored.Mastery.Atlas.Count);
                for (int i = 0; i < restored.Progression.CurrentLevel; i++)
                    Assert.AreEqual(codes[i], restored.Mastery.Atlas[i]);
                TestContext.WriteLine($"Reloaded after maze {restored.Progression.CurrentLevel}, next {restored.Progression.AttemptBoard}");
            }
            var resumed = new JourneyPlan(_saveService);
            var next = resumed.Create(25, settings);
            Assert.IsFalse(next.Authored);
            Assert.AreEqual(BiomeType.Stone, next.Biome);
            Assert.AreEqual(5, _saveService.CurrentData.Progression.UnlockedBiomes.Count);
            Assert.IsTrue(resumed.Mastery.Earned(5));
            Assert.AreEqual(CampaignPuzzle.Vault.Code, resumed.Mastery.Atlas[4]);
        }

        [TestCase(14, "C1-PRISM")]
        [TestCase(19, "V1-ECLIPSE")]
        [TestCase(24, "A1-LOOM")]
        [TestCase(4, "S1-VAULT")]
        public async Task FinaleKeepsExistingB1AttemptsAndRestoresLayoutHistory(int index, string id)
        {
            var plan = new JourneyPlan(_saveService);
            var settings = DifficultySettings.CreateDefault();
            var progress = _saveService.CurrentData.Progression;
            progress.CurrentLevel = index;
            var previous = new MazeChallenge(index == 4 ? 56434 : 420, index / 5, 8, 3);
            progress.AttemptBoard = previous.Code;
            await plan.PrepareCampaignAsync(settings);
            var carried = plan.Create(index, settings);
            plan.Race.Begin(carried);
            Assert.AreEqual(previous.Code, plan.Race.Board.Code);
            progress.AttemptBoard = null;
            await plan.PrepareCampaignAsync(settings);
            var current = plan.Create(index, settings);
            Assert.AreEqual(id, progress.AttemptBoard);
            plan.Race.Begin(current);
            plan.RequestHint();
            plan.Restart();
            plan.Mastery.Award(plan.ChapterPuzzle, true, false);
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            var restored = new JourneyPlan(_saveService);
            await restored.PrepareCampaignAsync(settings);
            var data = restored.Create(index, settings);
            Assert.AreEqual(id, data.Finale.Puzzle.Code);
            Assert.AreEqual(id, restored.Mastery.Atlas[index]);
            Assert.AreEqual(1, restored.Retries);
            Assert.IsTrue(restored.UsedAssistance);
            Assert.IsNull(CampaignPuzzle.Saved(index + 1, id));
            Assert.IsNull(CampaignPuzzle.At(index + 25));
        }

        private static SaveData LargeJourney(int count)
        {
            var data = new SaveData();
            data.Progression.CurrentLevel = count;
            data.Progression.HighestUnlockedLevel = count;
            for (int i = 0; i < count; i++)
            {
                data.Progression.LevelBestScores.Add(i, 1000f + i);
                data.Progression.LevelBestTimes.Add(i, i + .25f);
            }
            return data;
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task LongCampaign_OnlyChangedPagesAreWrittenAndBackupsKeepTheirOwnHistory(bool encrypted)
        {
            var data = LargeJourney(1050);
            data.Progression.LevelBestScores.Remove(1);
            data.Progression.LevelBestTimes.Remove(2);
            _saveService.EnableEncryption = encrypted;
            Assert.IsTrue((await _saveService.SaveResultAsync(data)).IsSuccess);
            string folder = Path.Combine(_tempDirectory, "save.history");
            string[] originals = Directory.GetFiles(folder, "*.page");
            Assert.AreEqual(2, originals.Length);
            foreach (var path in originals)
                Assert.AreEqual(encrypted, File.ReadAllText(path).StartsWith("ENC1:", StringComparison.Ordinal));
            var primary = File.ReadAllText(_saveService.SaveFilePath);
            if (!encrypted)
            {
                Assert.Less(primary.Length, 5000);
                Assert.AreEqual(SaveError.NewerVersion, _migrationService.MigrateAndDeserialize(primary).Error);
            }
            data.Settings.MusicVolume = .7f;
            await _saveService.SaveAsync();
            CollectionAssert.AreEquivalent(originals, Directory.GetFiles(folder, "*.page"));
            data.Progression.LevelBestScores[51] = 9999;
            await _saveService.SaveAsync();
            Assert.AreEqual(3, Directory.GetFiles(folder, "*.page").Length);
            using var reopened = new LocalSaveService(_migrationService, _tempDirectory, encrypted);
            await reopened.LoadAsync();
            var progress = reopened.CurrentData.Progression;
            CollectionAssert.AreEquivalent(data.Progression.LevelBestScores, progress.LevelBestScores);
            CollectionAssert.AreEquivalent(data.Progression.LevelBestTimes, progress.LevelBestTimes);
            foreach (var path in Directory.GetFiles(folder, "*.page"))
                if (Array.IndexOf(originals, path) < 0)
                {
                    File.WriteAllText(path, "truncated");
                    File.Delete(path + ".spare");
                }
            await reopened.LoadAsync();
            Assert.AreEqual(1051f, reopened.CurrentData.Progression.LevelBestScores[51]);
            Assert.AreEqual(.7f, reopened.CurrentData.Settings.MusicVolume);
            await reopened.SaveAsync();
            Assert.AreEqual(2, Directory.GetFiles(folder, "*.page").Length);
            await reopened.DeleteSaveAsync();
            Assert.IsEmpty(Directory.GetFiles(folder));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task SharedPageSurvivesSingleReplicaLoss(bool encrypted)
        {
            var data = LargeJourney(516);
            _saveService.EnableEncryption = encrypted;
            for (int i = 0; i < 5; i++)
            {
                data.Progression.AttemptRetries = i;
                Assert.IsTrue((await _saveService.SaveResultAsync(data)).IsSuccess);
            }
            string folder = Path.Combine(_tempDirectory, "save.history");
            string page = Directory.GetFiles(folder, "*.page")[0];
            File.WriteAllText(page, "damaged");
            using var reopened = new LocalSaveService(_migrationService, _tempDirectory, encrypted);
            await reopened.LoadAsync();
            Assert.AreEqual(4, reopened.CurrentData.Progression.AttemptRetries);
            CollectionAssert.AreEquivalent(data.Progression.LevelBestTimes, reopened.CurrentData.Progression.LevelBestTimes);
            await reopened.SaveAsync();
            foreach (string file in Directory.GetFiles(folder, "*.spare")) File.Delete(file);
            await reopened.LoadAsync();
            Assert.AreEqual(4, reopened.CurrentData.Progression.AttemptRetries);
        }

        [Test]
        public async Task IncompleteManifestRejectsAValidSubsetOfPages()
        {
            Assert.IsTrue((await _saveService.SaveResultAsync(LargeJourney(1050))).IsSuccess);
            string file = _saveService.SaveFilePath;
            string json = File.ReadAllText(file);
            int entry = json.IndexOf("\"history\":{", StringComparison.Ordinal) + "\"history\":{".Length;
            int next = json.IndexOf(',', entry);
            StringAssert.Contains("\"0\":", json.Substring(entry, next - entry));
            File.WriteAllText(file, json.Remove(entry, next - entry + 1));
            Assert.AreEqual(SaveError.DeserializationFailed, (await _saveService.LoadResultAsync()).Error);
        }

        [Test]
        public async Task MissingHistoryDoesNotStartANewJourneyOrOverwriteTheManifest()
        {
            Assert.IsTrue((await _saveService.SaveResultAsync(LargeJourney(513))).IsSuccess);
            var original = File.ReadAllBytes(_saveService.SaveFilePath);
            var pages = Directory.GetFiles(Path.Combine(_tempDirectory, "save.history"), "*.page");
            File.Delete(pages[0]);
            File.Delete(pages[0] + ".spare");
            Assert.AreEqual(SaveError.DeserializationFailed, (await _saveService.LoadResultAsync()).Error);
            Assert.IsTrue((await _saveService.SaveResultAsync(new SaveData())).IsFailure);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(_saveService.SaveFilePath));
        }

        [Test]
        public async Task UnknownV3FileIsProtectedEvenWithAnOlderReadableBackup()
        {
            const string future = "{'version':3,'storage':'different','progression':{'currentLevel':99}}";
            File.WriteAllText(_saveService.SaveFilePath, future);
            File.WriteAllText(_saveService.GetBackupPath(1), "{'version':2,'progression':{'currentLevel':12}}");
            Assert.AreEqual(SaveError.NewerVersion, (await _saveService.LoadResultAsync()).Error);
            Assert.AreEqual(SaveError.NewerVersion, (await _saveService.SaveResultAsync(new SaveData())).Error);
            Assert.AreEqual(future, File.ReadAllText(_saveService.SaveFilePath));
        }

        [Test]
        public async Task QueuedWrites_CaptureNestedValuesAndLeaveNewerEditsAlone()
        {
            var live = _saveService.CurrentData;
            live.PersonalBests.Add(new MazeBest { Code = "B1-0000-7T80-5K", Seconds = 2f, Moves = 10 });
            live.Leaderboard.Add(new LeaderboardEntrySaveData());
            var writes = new Task[6];
            for (int i = 0; i <= writes.Length; i++)
            {
                live.Progression.CurrentLevel = i;
                live.Progression.LevelBestScores[0] = 400 + i;
                live.Progression.LevelBestTimes[0] = 10 + i;
                live.Settings.MusicVolume = i * .1f;
                live.DailyChallenge.CurrentStreak = i;
                live.Analytics.TotalMazesCompleted = i;
                live.PersonalBests[0].Moves = 10 + i;
                live.Leaderboard[0].Score = 800 + i;
                live.Mastery.SetMelody(0, (i % 5 + 1) + "0000000");
                if (i < writes.Length) writes[i] = _saveService.SaveAsync();
            }
            await Task.WhenAll(writes);
            Assert.AreSame(live, _saveService.CurrentData);
            Assert.AreEqual(6, live.Progression.CurrentLevel);
            for (int slot = 0; slot <= 3; slot++)
            {
                var path = slot == 0 ? _saveService.SaveFilePath : _saveService.GetBackupPath(slot);
                var saved = _migrationService.MigrateAndDeserialize(File.ReadAllText(path)).Value;
                int i = 5 - slot;
                Assert.AreEqual(i, saved.Progression.CurrentLevel);
                Assert.AreEqual(400 + i, saved.Progression.LevelBestScores[0]);
                Assert.AreEqual(10 + i, saved.Progression.LevelBestTimes[0]);
                Assert.AreEqual(i * .1f, saved.Settings.MusicVolume, .0001f);
                Assert.AreEqual(i, saved.DailyChallenge.CurrentStreak);
                Assert.AreEqual(i, saved.Analytics.TotalMazesCompleted);
                Assert.AreEqual(10 + i, saved.PersonalBests[0].Moves);
                Assert.AreEqual(800 + i, saved.Leaderboard[0].Score);
                Assert.AreEqual((i % 5 + 1) + "0000000", saved.Mastery.Melody(0));
            }
        }

        [Test]
        public async Task WriteFailureLeavesPrimaryIntactAndAllowsRetry()
        {
            _saveService.CurrentData.Progression.CurrentLevel = 9;
            await _saveService.SaveAsync();
            var prior = File.ReadAllBytes(_saveService.SaveFilePath);
            string block = Path.Combine(_tempDirectory, "save.tmp.json");
            Directory.CreateDirectory(block);
            _saveService.CurrentData.Progression.CurrentLevel++;
            Assert.AreEqual(SaveError.IoError, (await _saveService.SaveResultAsync(_saveService.CurrentData)).Error);
            CollectionAssert.AreEqual(prior, File.ReadAllBytes(_saveService.SaveFilePath));
            Directory.Delete(block);
            await _saveService.SaveAsync();
            await _saveService.LoadAsync();
            Assert.AreEqual(10, _saveService.CurrentData.Progression.CurrentLevel);
        }

        [Test]
        public async Task OrderedDeleteRunsAfterAcceptedWritesAndBeforeSubsequentReads()
        {
            var write = _saveService.SaveAsync();
            var delete = _saveService.DeleteSaveAsync();
            var exists = _saveService.HasSaveDataAsync();
            await Task.WhenAll(write, delete);
            Assert.IsFalse(await exists);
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
