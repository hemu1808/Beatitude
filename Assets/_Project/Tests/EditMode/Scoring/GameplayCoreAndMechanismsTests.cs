using Beatitude.Core.Collectibles;
using Beatitude.Audio;
using Beatitude.Core.Sound;
using Beatitude.Core.Difficulty;
using Beatitude.Systems.Save;
using Beatitude.Systems.Progression;
using Beatitude.Infrastructure.Stubs;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Pathfinding;
using Beatitude.Core.Scoring;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Mechanisms;
using Beatitude.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Scoring
{
    /// <summary>
    /// EditMode unit tests for AStarPathfinder, CollectibleSpawner, Mechanisms, PlayerPhysicsBody, and LevelController.
    /// </summary>
    [TestFixture]
    public sealed class GameplayCoreAndMechanismsTests
    {
        [Test]
        public void PickupPresentationRecognizesOnlyCellsWithFloorSymbols()
        {
            var loader = new LevelLoader();
            for (int world = 0; world < 5; world++)
            {
                var level = new LevelData { Seed = 1001, Width = 8, Height = 8, Biome = (BiomeType)world };
                var grid = loader.BuildMaze(level);
                var features = new MazeFeatures(grid, level.Biome);
                int marked = 0;
                for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                        if (features.HasFloorMarker(new MazeCell(x, y))) marked++;
                Assert.AreEqual(new[] { 0, 1, 1, 2, 2 }[world], marked);
                Assert.IsFalse(features.HasFloorMarker(grid.StartCell.GetOrElse(default)));
                Assert.IsFalse(features.HasFloorMarker(grid.EndCell.GetOrElse(default)));
            }
        }

        [Test]
        public void Review_UsesSameBoardAndRetainsBothAttemptsEvenAfterSettingANewBest()
        {
            var race = new MazeRace(new StubSaveService());
            var level = new LevelData();
            race.Begin(level);
            race.Finish(10, 20, 7, 7);
            string code = race.Board.Code;
            race.Begin(level);
            race.Finish(9, 21, 7, 7);
            var (main, prior) = race.Review(code);
            Assert.AreEqual(9, main.Seconds);
            Assert.AreEqual(10, prior.Seconds);
            Assert.IsNull(race.Review("other").main);
            race.Begin(new LevelData { Seed = 12345 });
            Assert.AreSame(main, race.Review(code).main);
            Assert.IsNull(race.Review(code).comparison);
        }

        [Test]
        public void ChallengesAlwaysShowTheSavedBestEvenAfterASlowerFinish()
        {
            var race = new MazeRace(new StubSaveService());
            var level = new LevelData();
            race.Begin(level);
            race.Finish(8, 20, 7, 7);
            var best = race.Finished;
            race.Begin(level);
            race.Finish(10, 22, 7, 7);
            var (latest, prior) = race.Review(race.Board.Code);
            Assert.AreSame(race.Finished, latest);
            Assert.AreSame(best, prior);
            var library = race.Review(race.Board.Code, bestOnly: true);
            Assert.AreSame(best, library.main);
            Assert.IsNull(library.comparison);
        }

        [Test]
        public void RivalAndHint_DoNotReplaceLocalPersonalBest()
        {
            var race = new MazeRace(new StubSaveService());
            var level = new LevelData();
            race.Begin(level);
            race.Finish(8, 10, 1, 0);
            var rival = new MazeBest { Code = race.Board.Code, Seconds = 8, Ghost = race.Finished.Ghost };
            race.Rival = rival;
            race.Begin(level);
            Assert.AreSame(rival, race.Target);
            Assert.AreNotSame(rival, race.Previous);
            race.Assisted = true;
            race.Finish(5, 7, 1, 0);
            Assert.IsNull(race.Finished);
            Assert.AreEqual(8, race.Recent[0].Seconds);
            race.Begin(new LevelData { Seed = level.Seed + 1 });
            Assert.IsNull(race.Rival);
            Assert.IsFalse(race.Assisted);
        }

        [Test]
        public void HintPreferenceAloneLeavesRankingIntactButARequestImmediatelyStopsRecording()
        {
            var save = new StubSaveService();
            var plan = new JourneyPlan(save);
            var level = plan.Create(0, DifficultySettings.CreateDefault());
            plan.Race.Begin(level);
            Assert.IsFalse(plan.HintViaCrystals);
            save.CurrentData.Settings.HintViaCrystals = true;
            Assert.IsFalse(plan.Race.Assisted);
            plan.RequestHint();
            plan.Race.Finish(5, 10, 4, 4);
            Assert.IsTrue(plan.Race.Assisted);
            Assert.IsNull(plan.Race.Finished);
            Assert.IsEmpty(plan.Race.Recent);
            plan.Race.Begin(plan.Create(0, DifficultySettings.CreateDefault()));
            Assert.IsTrue(plan.HintViaCrystals);
            Assert.IsFalse(plan.HintActive);
            Assert.IsFalse(plan.Race.Assisted);
        }

        [Test]
        public void HintUsesFiveSecondsOfPlayAndCanBeExtended()
        {
            var plan = new JourneyPlan(new StubSaveService());
            plan.Race.Begin(plan.Create(0, DifficultySettings.CreateDefault()));
            plan.Race.Sample(2, 0, 0);
            plan.RequestHint();
            plan.Race.Sample(6.99f, 0, 0);
            Assert.IsTrue(plan.HintActive);
            plan.RequestHint();
            plan.Race.Sample(7.01f, 0, 0);
            Assert.IsTrue(plan.HintActive);
            plan.Race.Sample(12, 0, 0);
            Assert.IsFalse(plan.HintActive);
            Assert.IsTrue(plan.Race.Assisted);
        }

        [Test]
        public void LevelAudio_TracksActiveSurfacePanAndRestart()
        {
            using var sound = new FMODAudioService();
            using var level = new LevelController(audioService: sound);
            var data = new LevelData();
            var grid = level.StartLevel(data);
            var ice = new MazeCell(1, 0);
            var sand = new MazeCell(0, 1);
            var wind = new MazeCell(2, 2);
            level.RegisterIceCell(ice);
            level.RegisterSandCell(sand);
            level.RegisterMechanism(RotatingPlatformMechanism.Wind(grid, wind, Direction.North));
            level.OnPlayerEnteredCell(ice);
            Assert.AreEqual((float)PearlSurface.Ice, sound.GetGlobalParameter(AudioEvents.Param_Surface));
            float firstPan = sound.GetGlobalParameter(AudioEvents.Param_Pan);
            level.OnPlayerEnteredCell(sand);
            Assert.AreEqual((float)PearlSurface.Sand, sound.GetGlobalParameter(AudioEvents.Param_Surface));
            Assert.Less(sound.GetGlobalParameter(AudioEvents.Param_Pan), firstPan);
            level.OnPlayerEnteredCell(wind);
            Assert.AreEqual((float)PearlSurface.Wind, sound.GetGlobalParameter(AudioEvents.Param_Surface));
            CollectionAssert.Contains(sound.PlayedEventsHistory, AudioEvents.World_ConveyorHum);
            level.StartLevel(data);
            Assert.AreEqual((float)PearlSurface.Stone, sound.GetGlobalParameter(AudioEvents.Param_Surface));
        }

        [Test]
        public void WallPressure_OnlyStrikesOnceUntilSeparation()
        {
            var body = new PlayerPhysicsBody();
            body.BindMazeGrid(new MazeGrid(2, 2));
            int impacts = 0;
            void Push(Vector2 direction, int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    body.Step(direction, LevelController.StepSeconds, out bool hit, out _, out float speed);
                    if (hit && speed > .25f) impacts++;
                }
            }

            Push(Vector2.left, 100);
            Assert.AreEqual(1, impacts);
            Assert.AreEqual(0, body.Speed, .0001);
            Push(Vector2.zero, 5);
            Push(Vector2.left, 10);
            Assert.AreEqual(1, impacts);
            Push(Vector2.right, 3);
            Push(Vector2.left, 40);
            Assert.AreEqual(2, impacts);
            Push(new Vector2(-.6f, .8f), 30);
            Assert.AreEqual(3, impacts, "The second face at the corner should register independently.");
            body.ResetAt(Vector2.zero);
            Push(Vector2.left, 30);
            Assert.AreEqual(4, impacts);
        }

        [Test]
        public void Presentation_InterpolatesBetweenStepsWithoutAdvancingTheRace()
        {
            Assert.AreEqual(0, RaceClock.Blend(1.98, 2));
            Assert.AreEqual(1, RaceClock.Blend(2.1, 2));
            float half = RaceClock.Blend(2.01, 2);
            Assert.AreEqual(.5f, half, .0001f);
            Assert.AreEqual(0, RaceClock.PresentationSeconds(0, half));
            Assert.AreEqual(6.39f, RaceClock.PresentationSeconds(320, half), .0001f);
            Assert.AreEqual(6.4f, RaceClock.Seconds(320));
        }

        [Test]
        public void SlidingAgainstOneWall_ReportsTangentialSpeedWithoutAdditionalImpacts()
        {
            var grid = new MazeGrid(2, 3);
            grid.Connect(new MazeCell(0, 0), Direction.North);
            grid.Connect(new MazeCell(0, 1), Direction.North);
            var body = new PlayerPhysicsBody();
            body.BindMazeGrid(grid);
            for (int i = 0; i < 20; i++) body.Step(Vector2.left, .02f);
            Assert.AreEqual(0, body.WallSlideSpeed);
            for (int i = 0; i < 15; i++)
            {
                body.Step(new Vector2(-.6f, .8f), .02f, out bool impact, out _, out _);
                Assert.IsFalse(impact);
                Assert.Greater(body.WallSlideSpeed, 0);
                Assert.AreEqual(body.Velocity.y, body.WallSlideSpeed, .0001f);
            }
            body.Step(Vector2.right, .02f);
            Assert.AreEqual(0, body.WallSlideSpeed);
        }

        [Test]
        public void Clock_CountsTheFinishingStepAndFreezesUntilRestart()
        {
            using var level = new LevelController();
            var grid = level.StartLevel(new LevelData());
            for (int i = 0; i < 9000; i++) level.Tick();
            level.OnPlayerEnteredCell(grid.EndCell.GetOrElse(default));
            level.Tick();
            Assert.AreEqual(9000, level.ElapsedTicks);
            Assert.AreEqual(180f, level.ElapsedTimeSeconds);
            level.StartLevel(new LevelData());
            Assert.AreEqual(0, level.ElapsedTicks);
        }

        [Test]
        public void Wind_SplitsTheHoldAndTurnWithoutLosingTime()
        {
            var grid = new MazeGrid(3, 3);
            var pivot = new MazeCell(1, 1);
            grid.Connect(pivot, Direction.North);
            grid.Connect(pivot, Direction.East);
            var wind = RotatingPlatformMechanism.Wind(grid, pivot, Direction.North);
            var player = new TestPearl();
            player.Body.ResetAt(new Vector2(1, 1));
            wind.Tick(1.86f, player);
            Assert.AreEqual(1.6f * 3.5f, player.Body.Velocity.y, .0001f);
            Assert.AreEqual(.01f * 3.5f, player.Body.Velocity.x, .0001f);
            var split = RotatingPlatformMechanism.Wind(grid, pivot, Direction.North);
            for (int i = 0; i < 6000; i++) split.Tick(LevelController.StepSeconds);
            wind.Tick(120f - 1.86f);
            Assert.AreEqual(wind.CurrentOrientation, split.CurrentOrientation);
            Assert.AreEqual(wind.CurrentAngleDegrees, split.CurrentAngleDegrees, .005f);
        }

        [Test]
        public void WindOnlyTurnsTowardsExistingPassages()
        {
            var grid = new MazeGrid(3, 3);
            var center = new MazeCell(1,1);
            grid.Connect(center, Direction.North);
            grid.Connect(center, Direction.West);
            var wind = RotatingPlatformMechanism.Wind(grid, center, Direction.North);
            wind.Tick(1.7f);
            wind.Tick(.9f);
            Assert.AreEqual(Direction.West, wind.CurrentOrientation);
            Assert.AreEqual(270, wind.CurrentAngleDegrees);
            Assert.IsFalse(grid.IsConnected(center, Direction.East));
            Assert.IsFalse(grid.IsConnected(center, Direction.South));
            wind.Tick(1.7f);
            wind.Tick(.5f);
            Assert.AreEqual(Direction.North, wind.CurrentOrientation);
        }

        [Test]
        public void RemakingAChallengeRestoresItsPortalAndClearsOldMechanisms()
        {
            using var level = new LevelController();
            var player = new TestPearl();
            level.BindPlayer(player);
            MazeChallenge.TryParse("B1-1GH1-Y9BD-3Z", out var challenge);
            var board = LevelData.FromChallenge(challenge);
            level.StartLevel(board);
            var pair = level.ConfigureFeatures(TestPearl.World).Portal.Value;
            level.OnPlayerEnteredCell(pair.entry);
            Assert.IsFalse(level.HasActivePortal);
            Assert.AreEqual(pair.landing, player.CurrentCell);
            Assert.AreEqual(pair.landing, level.HintPath()[0]);
            for (int i = 0; i < LevelController.StepsPerSecond; i++) level.Tick();
            level.OnPlayerEnteredCell(pair.entry);
            Assert.AreEqual(1, player.Jumps);
            Assert.AreEqual(pair.entry, level.HintPath()[0]);
            level.StartLevel(board);
            Assert.AreEqual(pair, level.ConfigureFeatures(TestPearl.World).Portal.Value);
            Assert.IsTrue(level.HasActivePortal);
            level.StartLevel(new LevelData());
            Assert.IsFalse(level.HasActivePortal);
            Assert.IsNull(level.Wind);
            Assert.IsNull(level.Gate);
        }

        [Test, Combinatorial]
        public void ChallengeCanBeSteeredToTheExitWithLiveMechanisms(
            [Values(0, 1, 2, 3, 4)] int chapter, [Values(false, true)] bool viaCrystals)
        {
            Assert.IsTrue(MazeChallenge.TryParse(MazeChallenge.Samples[chapter], out var challenge));
            using var level = new LevelController();
            var player = new TestPearl();
            level.BindPlayer(player);
            var grid = level.StartLevel(LevelData.FromChallenge(challenge));
            var features = level.ConfigureFeatures(TestPearl.World);
            Assert.AreSame(features, level.ConfigureFeatures(TestPearl.World));
            player.Body.BindMazeGrid(grid);
            ScoreRecord score = default;
            for (int step = 0; step < grid.CellCount * 3 && !level.IsCompleted; step++)
            {
                var route = level.HintPath(viaCrystals);
                Assert.AreEqual(player.CurrentCell, route[0]);
                score = SteerTo(level, player, route[1]);
            }
            Assert.IsTrue(level.IsCompleted);
            Assert.AreEqual(grid.EndCell.GetOrElse(default), player.CurrentCell);
            Assert.AreEqual(features.Portal.HasValue ? 1 : 0, player.Jumps);
            Assert.AreEqual(features.Ice.HasValue, player.Slid);
            Assert.AreEqual(features.Sand.HasValue, player.Slowed);
            if (features.Gate.HasValue) Assert.IsTrue(level.Gate.IsActive);
            if (viaCrystals)
            {
                Assert.AreEqual(challenge.Crystals, level.Collectibles.CollectedCount);
                Assert.AreEqual(ScoreCalculator.MaxEfficiencyBonus, score.EfficiencyBonus);
                Assert.AreEqual(3, score.Stars);
            }
        }

        [TestCase(0)]
        [TestCase(4)]
        public void Duet_BothPickupOrdersOpenBothBanksOnTheSameTick(int first)
        {
            var plan = new JourneyPlan(new StubSaveService());
            plan.SelectDuet();
            using var sound = new FMODAudioService();
            using var level = new LevelController(audioService: sound);
            var data = plan.Create(0, DifficultySettings.CreateDefault());
            var grid = level.StartLevel(data);
            Assert.IsFalse(data.AdvancesJourney);
            Assert.AreEqual(16, plan.Duet.Par);
            Assert.AreEqual(0, new MazeSolver().GetPathLength(grid, new MazeCell(2, 0), new MazeCell(2, 4)));
            void Walk(int x) => level.OnPlayerEnteredCell(new MazeCell(x, 1));
            Walk(2);
            level.OnPlayerEnteredCell(GardenDuet.Pivot);
            Assert.AreEqual(GardenDuet.Stage.Collect, level.Duet.Phase);
            int direction = first == 0 ? -1 : 1;
            Walk(2 + direction);
            Walk(first);
            Walk(2 + direction);
            Walk(2);
            Assert.AreEqual(1, level.Collectibles.CollectedCount);
            Assert.AreEqual(GardenDuet.Stage.Collect, level.Duet.Phase);
            Walk(2 - direction);
            Walk(4 - first);
            Assert.AreEqual(GardenDuet.Stage.Armed, level.Duet.Phase);
            Assert.AreEqual(GardenDuet.Plate, level.HintPath()[2]);
            Walk(2 - direction);
            Walk(2);
            Assert.AreEqual(GardenDuet.Stage.Turning, level.Duet.Phase);
            Assert.AreEqual(1, level.HintPath().Count);
            var body = new PlayerPhysicsBody();
            body.BindMazeGrid(grid);
            body.ResetAt(new Vector2(2, 1));
            for (int i = 1; i < GardenDuet.TurnTicks; i++)
            {
                level.Tick();
                body.Step(Vector2.up, LevelController.StepSeconds);
                Assert.Less(body.Position.y, 1.5f);
                Assert.IsFalse(grid.IsConnected(GardenDuet.Plate, GardenDuet.Pivot));
                Assert.IsFalse(grid.IsConnected(GardenDuet.Pivot, GardenDuet.Landing));
            }
            level.Tick();
            Assert.AreEqual(GardenDuet.Stage.Open, level.Duet.Phase);
            Assert.AreEqual(1f, level.Duet.Progress);
            Assert.IsTrue(grid.IsConnected(GardenDuet.Pivot, GardenDuet.Landing));
            Assert.AreEqual(GardenDuet.Pivot, level.HintPath(true)[1]);
            for (int i = 0; i < 40; i++)
            {
                level.Tick();
                body.Step(Vector2.up, LevelController.StepSeconds);
            }
            Assert.Greater(body.Position.y, 2.5f);
            CollectionAssert.AreEqual(new[] { AudioEvents.Collect_Key, AudioEvents.World_BridgeLock },
                sound.PlayedEventsHistory);
            var restarted = level.StartLevel(data);
            Assert.AreEqual(GardenDuet.Stage.Collect, level.Duet.Phase);
            Assert.AreEqual(0, level.Collectibles.CollectedCount);
            Assert.IsFalse(restarted.IsConnected(GardenDuet.Plate, GardenDuet.Pivot));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Duet_FollowingHintsWithPhysicsGivesAnUnrankedParClear(bool viaCrystals)
        {
            var save = new StubSaveService();
            var plan = new JourneyPlan(save);
            var settings = DifficultySettings.CreateDefault();
            plan.SelectDuet();
            var data = plan.Create(0, settings);
            plan.Race.Begin(data);
            Assert.IsNull(plan.Race.Board);
            var events = new CompletionRecorder();
            using var level = new LevelController(new ProgressionService(save), levelCompletedPublisher: events);
            var player = new TestPearl();
            level.BindPlayer(player);
            var grid = level.StartLevel(data);
            level.ConfigureFeatures(TestPearl.World);
            player.Body.BindMazeGrid(grid);
            player.Body.ResetAt(new Vector2(2, 0));
            ScoreRecord score = default;
            for (int i = 0; i < 18 && !level.IsCompleted; i++)
            {
                if (level.Duet.Phase == GardenDuet.Stage.Turning)
                    for (int t = 0; t < GardenDuet.TurnTicks; t++) level.Tick();
                var route = level.HintPath(viaCrystals);
                Assert.AreEqual(player.CurrentCell, route[0]);
                score = SteerTo(level, player, route[1]);
            }
            Assert.IsTrue(level.IsCompleted);
            Assert.AreEqual(16, events.Last.MovesUsed);
            Assert.AreEqual(16, events.Last.ScoringPar);
            Assert.AreEqual(ScoreCalculator.MaxEfficiencyBonus, score.EfficiencyBonus);
            plan.Race.FinishAtTick(level.ElapsedTicks, events.Last.MovesUsed, 2, 4);
            plan.Complete(data.Seed, 1f);
            Assert.IsNull(plan.Race.Finished);
            Assert.AreEqual(0, plan.Race.Recent.Count);
            Assert.AreEqual(0, save.CurrentData.Progression.CurrentLevel);
            Assert.AreEqual(0, plan.Streak);
            plan.Select(false, default);
            Assert.IsTrue(plan.Campaign);
            var normal = plan.Create(0, settings);
            plan.Race.Begin(normal);
            level.StartLevel(normal);
            Assert.IsNotNull(plan.Race.Board);
            Assert.IsNull(level.Duet);
        }

        internal sealed class CompletionRecorder : IPublisher<LevelCompletedEvent>
        {
            public LevelCompletedEvent Last;
            public void Publish(LevelCompletedEvent message) => Last = message;
        }

        [TestCase(false, 10)]
        [TestCase(true, 24)]
        public void Scoring_UsesActualPickupsAndKeepsDirectCompassPar(bool collectAll, int expectedPar)
        {
            var results = new CompletionRecorder();
            using var level = new LevelController(levelCompletedPublisher: results);
            Assert.IsTrue(MazeChallenge.TryParse(MazeChallenge.Samples[0], out var challenge));
            var grid = level.StartLevel(LevelData.FromChallenge(challenge));
            // Plan the opposite objective first. The preference and the hint cache must not select the score.
            level.HintPath(!collectAll);
            var first = level.HintPath(collectAll)[1];
            level.OnPlayerEnteredCell(first);
            level.OnPlayerEnteredCell(grid.StartCell.GetOrElse(default));
            ScoreRecord final = default;
            for (int step = 0; step < expectedPar && !level.IsCompleted; step++)
            {
                level.Tick();
                final = level.OnPlayerEnteredCell(level.HintPath(collectAll)[1]).GetOrElse(default);
            }
            Assert.IsTrue(level.IsCompleted);
            Assert.AreEqual(level.ElapsedTicks, results.Last.CompletionTicks);
            Assert.AreEqual(10, results.Last.OptimalLength);
            Assert.AreEqual(expectedPar, results.Last.ScoringPar);
            Assert.AreEqual(expectedPar + 2, results.Last.MovesUsed);
            Assert.AreEqual(ScoreCalculator.MaxEfficiencyBonus * (float)expectedPar / (expectedPar + 2),
                final.EfficiencyBonus, .001f);
        }

        // Each route visits every crystal in one run. The last board needs its plate to reach cell 14.
        [TestCase("B1-0000-00G0-0K", "5 10 15 16 11 12 17 18 13 8 7 2 1 6 1 2 3 4 9 14 19 24")]
        [TestCase("B1-0000-0110-24", "5 10 11 12 7 8 3 4 3 8 7 12 13 14 13 18 19 24")]
        [TestCase("B1-0000-02A0-WR", "1 6 7 6 1 0 5 10 11 16 11 10 15 20 21 22 17 18 23 24")]
        [TestCase("B1-0000-03K0-6Z", "5 10 5 6 1 2 3 4 3 2 1 6 11 12 23 24")]
        [TestCase("B1-0000-00M0-CV", "5 10 15 16 11 12 17 18 13 8 7 2 1 6 1 2 3 4 9 14 19 24")]
        [TestCase("B1-0002-CC91-RY", "5 10 11 12 17 22 17 12 7 8 9 8 7 12 13 14 19 24")]
        public void CrystalDetourCanEarnFullCollectionBonus(string code, string route)
        {
            Assert.IsTrue(MazeChallenge.TryParse(code, out var challenge));
            using var level = new LevelController();
            var player = new TestPearl();
            level.BindPlayer(player);
            var grid = level.StartLevel(LevelData.FromChallenge(challenge));
            level.ConfigureFeatures(TestPearl.World);
            player.Body.BindMazeGrid(grid);
            ScoreRecord score = default;
            foreach (string target in route.Split(' '))
            {
                Assert.IsFalse(level.IsCompleted);
                int cell = int.Parse(target);
                score = SteerTo(level, player, new MazeCell(cell % grid.Width, cell / grid.Width));
            }
            Assert.IsTrue(level.IsCompleted);
            Assert.AreEqual(challenge.Crystals, level.Collectibles.CollectedCount);
            Assert.AreEqual(challenge.Crystals * ScoreCalculator.PointsPerCollectible +
                ScoreCalculator.AllCollectiblesBonus, score.CollectibleBonus);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BellGardenFollowsLiveHintsAtParWithRealPhysics(bool allNotes)
        {
            var plan = new JourneyPlan(new StubSaveService());
            var original = GardenBoard.Bells();
            Assert.IsTrue(GardenBoard.TryRead(original.Export(), out var loaded, out var error), error);
            plan.SelectGarden(loaded, "Bell Garden");
            loaded.Notes.Clear(); // The active board must not alias the designer.
            var data = plan.Create(0, DifficultySettings.CreateDefault());
            plan.Race.Begin(data);
            var events = new CompletionRecorder();
            using var level = new LevelController(levelCompletedPublisher: events);
            var player = new TestPearl();
            level.BindPlayer(player);
            var grid = level.StartLevel(data);
            level.ConfigureFeatures(TestPearl.World);
            player.Body.BindMazeGrid(grid);
            player.TeleportTo(TestPearl.World(original.Cell(original.Start)), default);
            int par = allNotes ? plan.Duet.CollectionPar : plan.Duet.Par;
            TestContext.WriteLine($"Bell Garden par {plan.Duet.Par}, collection {plan.Duet.CollectionPar}");
            Assert.IsTrue(plan.Duet.Par < plan.Duet.CollectionPar);
            Assert.IsNull(plan.Race.Board);
            Assert.IsFalse(plan.Campaign);
            Assert.AreEqual(GardenDuet.Stage.Switch, plan.Duet.Phase);
            Assert.AreEqual(new MazeCell(4, 3), plan.Duet.BridgePivot);
            ScoreRecord result = default;
            for (int move = 0; move < par && !level.IsCompleted; move++)
            {
                if (plan.Duet.Phase == GardenDuet.Stage.Turning)
                {
                    for (int tick = 0; tick < GardenDuet.TurnTicks; tick++) level.Tick();
                }
                var route = level.HintPath(allNotes);
                Assert.AreEqual(player.CurrentCell, route[0]);
                Assert.Greater(route.Count, 1, $"No hint at move {move}");
                result = SteerTo(level, player, route[1]);
            }
            Assert.IsTrue(level.IsCompleted);
            Assert.AreEqual(GardenDuet.Stage.Open, plan.Duet.Phase);
            Assert.AreEqual(1f, level.Gate.OpenProgress);
            Assert.AreEqual(allNotes ? 3 : 2, level.Collectibles.CollectedCount);
            Assert.AreEqual(par, events.Last.MovesUsed);
            Assert.AreEqual(par, events.Last.ScoringPar);
            Assert.AreEqual(ScoreCalculator.MaxEfficiencyBonus, result.EfficiencyBonus);
            Assert.AreEqual(0, plan.Race.Recent.Count);

            grid = level.StartLevel(data);
            level.ConfigureFeatures(TestPearl.World);
            Assert.AreEqual(GardenDuet.Stage.Switch, plan.Duet.Phase);
            Assert.IsFalse(level.Gate.IsActive);
            Assert.IsFalse(grid.IsConnected(plan.Duet.BridgePlate, plan.Duet.BridgePivot));
        }

        internal static ScoreRecord SteerTo(LevelController level, TestPearl player, MazeCell target)
        {
            var previous = player.CurrentCell;
            Assert.IsTrue(level.CurrentGrid.IsConnected(previous, target), $"Blocked from {previous} to {target}");
            var goal = new Vector2(target.X, target.Y);
            for (int tick = 0; tick < 160; tick++)
            {
                level.Tick();
                var delta = goal - player.Body.Position;
                if (delta.magnitude < .05f) break;
                var input = Vector2.ClampMagnitude(delta * 4 - player.Body.Velocity * .75f, 1);
                player.Body.Step(input, .02f);
                var entered = player.CurrentCell;
                if (previous == entered) continue;
                Assert.IsTrue(level.CurrentGrid.IsConnected(previous, entered));
                var result = level.OnPlayerEnteredCell(entered);
                if (result.IsSome || entered != player.CurrentCell) return result.GetOrElse(default);
                previous = entered;
            }
            Assert.AreEqual(target, player.CurrentCell);
            return default;
        }

        internal sealed class TestPearl : IPlayerController
        {
            public readonly PlayerPhysicsBody Body = new PlayerPhysicsBody();
            public int Jumps { get; private set; }
            public bool Slid { get; private set; }
            public bool Slowed { get; private set; }
            public MazeCell CurrentCell => new MazeCell(Mathf.RoundToInt(Body.Position.x), Mathf.RoundToInt(Body.Position.y));
            public float Speed => Body.Speed;
            public static Vector3 World(MazeCell cell) => new Vector3(cell.X, 0, cell.Y);
            public Vector3 WorldPosition => new Vector3(Body.Position.x, 0, Body.Position.y);
            public void TeleportTo(Vector3 target, MazeCell cell)
            {
                Jumps++;
                Body.ResetAt(new Vector2(target.x, target.z));
            }
            public void ApplyExternalForce(Vector2 force) => Body.AddImpulse(force);
            public void SetSurfaceModifiers(float friction, float drag)
            {
                Slid |= drag < 1;
                Slowed |= drag > 1;
                Body.SetSurfaceModifiers(friction, drag);
            }
        }

        [Test]
        public void DirectCellEntryUpdatesTheHintOrigin()
        {
            using var level = new LevelController();
            level.StartLevel(new JourneyPlan(null).Create(0, DifficultySettings.CreateDefault()));
            var next = level.HintPath()[1];
            level.OnPlayerEnteredCell(next);
            Assert.AreEqual(next, level.HintPath()[0]);
        }

        // Seed 882 opens a passage back towards the start. Seed 6 opens a legal shortcut.
        [TestCase(5, 882, 10, 8)]
        [TestCase(6, 163, 12, 10)]
        [TestCase(6, 391, 14, 12)]
        [TestCase(5, 6, 8, 8)]
        public void GardenPar_RequiresThePlateBeforeUsingItsGate(int size, int seed, int legal, int open)
        {
            using var level = new LevelController();
            var grid = level.StartLevel(new LevelData
                { Width = size, Height = size, Seed = seed, Biome = BiomeType.Garden });
            var solver = new MazeSolver();
            var route = solver.Solve(grid).GetOrElse(null);
            var (plate, wall) = LevelLoader.GardenGate(grid, route).Value;
            var gate = new MovingWallMechanism("gate", grid, plate, wall);
            level.RegisterMechanism(new PressurePlateMechanism("plate", plate, new IMechanism[] { gate }));

            int moves = 0;
            while (route[moves] != plate) level.OnPlayerEnteredCell(route[++moves]);
            Assert.IsTrue(grid.IsConnected(plate, wall));
            Assert.AreEqual(open, solver.GetOptimalLength(grid) - 1);
            var rest = solver.SolveFrom(grid, plate, route[route.Count - 1]).GetOrElse(null);
            Assert.AreEqual(legal, moves + rest.Count - 1);
            // A detour after activation also catches an overly generous par.
            level.OnPlayerEnteredCell(route[moves - 1]);
            level.OnPlayerEnteredCell(plate);
            for (int i = 1; i < rest.Count - 1; i++) level.OnPlayerEnteredCell(rest[i]);
            var score = level.OnPlayerEnteredCell(rest[rest.Count - 1]).GetOrElse(default);
            Assert.AreEqual(ScoreCalculator.MaxEfficiencyBonus * legal / (legal + 2), score.EfficiencyBonus, .001f);
        }

        [Test]
        public void HintsRespectLiveWallsAndStopAtUnspentPortals()
        {
            using var level = new LevelController();
            var grid = level.StartLevel(new JourneyPlan(null).Create(0, DifficultySettings.CreateDefault()));
            var route = level.HintPath();
            for (int i = 1; i < route.Count; i++) Assert.IsTrue(grid.IsConnected(route[i-1], route[i]));
            level.RegisterPortal(new Beatitude.Gameplay.Tiles.SpecialTiles.PortalTile(route[2], route[6], Vector3.zero));
            Assert.AreEqual(3, level.HintPath().Count);
            level.OnPlayerEnteredCell(grid.EndCell.GetOrElse(default));
            Assert.IsEmpty(level.HintPath());
        }

        [TestCase(3, 0, -1, 1)]
        [TestCase(0, 1, 1, -1)]
        [TestCase(2, 1, -1, 1)]
        [TestCase(4, 3, -1, -1)]
        public void OpeningMaze_ClosedCornersBlockDiagonalMotion(int x, int y, int dx, int dy)
        {
            var grid = new MazeGrid(5, 5);
            new RecursiveBacktrackerAlgorithm().Generate(grid, new SeededRandom(1001));
            var body = new PlayerPhysicsBody();
            body.BindMazeGrid(grid);
            foreach (float dt in new[] { 0.01f, 0.02f, 0.05f })
            {
                body.ResetAt(new Vector2(x, y));
                var previous = new MazeCell(x, y);
                for (int i = 0; i < 60; i++)
                {
                    var p = body.Step(new Vector2(dx, dy).normalized, dt);
                    var cell = new MazeCell(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
                    if (cell != previous) Assert.That(grid.IsConnected(previous, cell));
                    Assert.AreNotEqual(new MazeCell(x + dx, y + dy), cell);
                    previous = cell;
                }
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async System.Threading.Tasks.Task HangingGardenProgressionUsesPhysicsAndOpensCrystalCavern(bool collectAll)
        {
            var save = new StubSaveService();
            var progress = save.CurrentData.Progression;
            progress.CurrentLevel = progress.HighestUnlockedLevel = 7;
            progress.UnlockedBiomes.Add(1);
            var progression = new ProgressionService(save);
            progression.ApplyLoadedData();
            var plan = new JourneyPlan(save);
            var settings = DifficultySettings.CreateDefault();
            var events = new CompletionRecorder();
            using var level = new LevelController(progression, levelCompletedPublisher: events);
            var player = new TestPearl();
            level.BindPlayer(player);
            await plan.PrepareCampaignAsync(settings);

            foreach (var puzzle in CampaignPuzzle.Gardens)
            {
                Assert.AreEqual(puzzle.Code, progress.AttemptBoard);
                var data = plan.Create(progression.CurrentLevel, settings);
                Assert.AreSame(puzzle, plan.ChapterPuzzle);
                Assert.IsTrue(plan.Campaign && data.AdvancesJourney);
                Assert.AreEqual(puzzle.Index, data.LevelIndex);
                plan.Race.Begin(data);
                Assert.IsNull(plan.Race.Board);
                var grid = level.StartLevel(data);
                level.ConfigureFeatures(TestPearl.World);
                player.Body.BindMazeGrid(grid);
                var start = grid.StartCell.GetOrElse(default);
                player.TeleportTo(TestPearl.World(start), start);
                plan.BindPractice(level, player.Body);
                int par = collectAll ? plan.Duet.CollectionPar : plan.Duet.Par;
                for (int i = 0; i < par && !level.IsCompleted; i++)
                {
                    if (plan.Duet.Phase == GardenDuet.Stage.Turning)
                        for (int t = 0; t < GardenDuet.TurnTicks; t++) level.Tick();
                    var route = level.HintPath(collectAll);
                    Assert.Greater(route.Count, 1, $"Stuck in {puzzle.Title} on move {i}");
                    SteerTo(level, player, route[1]);
                }
                Assert.IsTrue(level.IsCompleted);
                Assert.AreEqual(par, events.Last.MovesUsed);
                Assert.AreEqual(par, events.Last.ScoringPar);
                Assert.AreEqual(puzzle.Index, events.Last.LevelIndex);
                plan.AwardClear(events.Last);
                plan.Complete(data.Seed, .48f);
                Assert.IsNull(progress.AttemptBoard);
                Assert.AreEqual(.48f, progress.Difficulty);
                Assert.AreEqual(puzzle.Index + 1, progression.CurrentLevel);
                Assert.AreEqual(puzzle.Code, plan.Mastery.Atlas[puzzle.Index]);
                Assert.IsTrue(progress.LevelBestTimes.ContainsKey(puzzle.Index));
                Assert.AreEqual(puzzle.Finale, progress.UnlockedBiomes.Contains(2));
                await plan.PrepareCampaignAsync(settings);
                Assert.AreSame(puzzle, plan.ChapterPuzzle, "Results still belong to the completed maze.");
                TestContext.WriteLine($"{puzzle.Title} finished in {par} moves, next {progress.AttemptBoard}");
            }

            Assert.AreEqual(10, progression.HighestUnlockedLevel);
            Assert.AreEqual(3, plan.Mastery.Atlas.Count);
            Assert.AreEqual(0, plan.Race.Recent.Count);
            Assert.IsTrue(MazeChallenge.TryParse(progress.AttemptBoard, out var next));
            var cavern = plan.Create(progression.CurrentLevel, settings);
            Assert.AreEqual(BiomeType.Crystal, cavern.Biome);
            Assert.IsNull(cavern.Duet);
            Assert.IsNull(plan.ChapterPuzzle);
            plan.Race.Begin(cavern);
            Assert.AreEqual(next.Code, plan.Race.Board.Code);
            level.StartLevel(cavern);
            Assert.IsNull(level.Gate);
        }

        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void ReplayingAChapterClearCannotAdvanceTheNextMaze(int index)
        {
            var save = new StubSaveService();
            var progress = save.CurrentData.Progression;
            progress.CurrentLevel = index;
            var plan = new JourneyPlan(save);
            var settings = DifficultySettings.CreateDefault();
            var original = plan.Create(index, settings);
            plan.Race.Begin(original);
            var clear = new LevelCompletedEvent { LevelIndex = index, CollectiblesFound = 2,
                CollectiblesTotal = 3, OptimalLength = 20, MovesUsed = 25 };
            plan.AwardClear(clear);
            progress.CurrentLevel++;
            plan.Complete(original.Seed, .65f);
            progress.AttemptBoard = "next";
            Assert.IsTrue(plan.SelectReplay());
            var replay = plan.Create(progress.CurrentLevel, settings);
            plan.Race.Begin(replay);
            Assert.AreEqual(original.Duet.Title, replay.Duet.Title);
            Assert.IsTrue(plan.StandalonePuzzle && !replay.AdvancesJourney && !plan.Campaign);
            Assert.IsNull(plan.Race.Board);
            plan.Restart();
            plan.RequestHint();
            plan.AwardClear(new LevelCompletedEvent { CollectiblesFound = 3, CollectiblesTotal = 3 });
            plan.Complete(replay.Seed, 1f);
            Assert.AreEqual("next", progress.AttemptBoard);
            Assert.AreEqual(0, progress.AttemptRetries);
            Assert.IsFalse(progress.AttemptHint);
            Assert.AreEqual(.65f, progress.Difficulty);
            Assert.IsFalse(plan.Mastery.Earned(1));
            Assert.AreEqual(1, plan.Mastery.Atlas.Count);
        }

        [TestCase(14, 20, 44)]
        [TestCase(19, 27, 61)]
        [TestCase(24, 32, 76)]
        [TestCase(4, 30, 48)]
        public async System.Threading.Tasks.Task FinaleRoutesProgressAndReplaySafely(int index, int direct, int full)
        {
            var puzzle = CampaignPuzzle.At(index);
            var settings = DifficultySettings.CreateDefault();
            foreach (bool viaCrystals in new[] { false, true })
            {
                var save = new StubSaveService();
                var progress = save.CurrentData.Progression;
                progress.CurrentLevel = progress.HighestUnlockedLevel = index;
                var progression = new ProgressionService(save);
                progression.ApplyLoadedData();
                var plan = new JourneyPlan(save);
                var events = new CompletionRecorder();
                using var level = new LevelController(progression, levelCompletedPublisher: events);
                var player = new TestPearl();
                level.BindPlayer(player);
                await plan.PrepareCampaignAsync(settings);
                var data = plan.Create(index, settings);
                Assert.AreEqual(puzzle.Code, progress.AttemptBoard);
                Assert.AreSame(puzzle, data.Finale.Puzzle);
                Assert.IsTrue(plan.Campaign && data.AdvancesJourney);
                plan.Race.Begin(data);
                Assert.IsNull(plan.Race.Board);
                var grid = level.StartLevel(data);
                var features = level.ConfigureFeatures(TestPearl.World);
                Assert.AreEqual(12f + direct * LevelController.SecondsPerMove + data.CollectibleCount * 2f,
                    data.TargetTimeSeconds, .001f);
                var start = grid.StartCell.GetOrElse(default);
                player.Body.BindMazeGrid(grid);
                player.Body.ResetAt(new Vector2(start.X, start.Y));
                plan.BindPractice(level, player.Body);
                int par = viaCrystals ? full : direct;
                ScoreRecord score = default;
                for (int i = 0; i < par && !level.IsCompleted; i++)
                {
                    var path = level.HintPath(viaCrystals);
                    Assert.Greater(path.Count, 1, $"{puzzle.Title} stalled on move {i}");
                    Assert.AreEqual(player.CurrentCell, path[0]);
                    score = SteerTo(level, player, path[1]);
                }
                Assert.IsTrue(level.IsCompleted, puzzle.Title);
                Assert.AreEqual(par, events.Last.MovesUsed);
                Assert.AreEqual(par, events.Last.ScoringPar);
                Assert.AreEqual(direct, events.Last.OptimalLength);
                Assert.AreEqual(ScoreCalculator.MaxEfficiencyBonus, score.EfficiencyBonus);
                Assert.AreEqual(viaCrystals, events.Last.CollectiblesFound == events.Last.CollectiblesTotal);
                Assert.AreEqual(features.Ice.HasValue, player.Slid);
                Assert.AreEqual(features.Sand.HasValue, player.Slowed);
                Assert.AreEqual(features.Portal.HasValue ? 1 : 0, player.Jumps);
                plan.AwardClear(events.Last);
                plan.Complete(data.Seed, .48f);
                Assert.AreEqual(index + 1, progression.CurrentLevel);
                if (index < 24) CollectionAssert.Contains(progress.UnlockedBiomes, puzzle.Biome + 1);
                Assert.AreEqual(puzzle.Code, plan.Mastery.Atlas[index]);
                Assert.IsTrue(plan.Mastery.Earned(viaCrystals ? 1 : 2));
                await plan.PrepareCampaignAsync(settings);
                var next = progress.AttemptBoard;
                if (index == 19) Assert.AreEqual(CampaignPuzzle.Breeze.Code, next);
                else
                {
                    Assert.IsTrue(MazeChallenge.TryParse(next, out var board));
                    Assert.AreEqual((puzzle.Biome + 1) % 5, board.Biome);
                }
                Assert.IsTrue(plan.SelectReplay());
                var replay = plan.Create(index + 1, settings);
                Assert.AreSame(puzzle, replay.Finale.Puzzle);
                Assert.IsTrue(plan.StandalonePuzzle && !replay.AdvancesJourney);
                var copy = level.StartLevel(replay);
                Assert.AreNotSame(copy, grid);
                Assert.AreEqual(0, level.Collectibles.CollectedCount);
                plan.RequestHint();
                plan.Restart();
                plan.Complete(replay.Seed, 1f);
                Assert.AreEqual(next, progress.AttemptBoard);
                Assert.IsFalse(progress.AttemptHint);
                Assert.AreEqual(0, progress.AttemptRetries);
                Assert.AreEqual(0, plan.Race.Recent.Count);
                plan.Select(false, default);
                var continued = plan.Create(progression.CurrentLevel, settings);
                Assert.AreEqual(index == 19, continued.Authored);
                plan.Race.Begin(continued);
                Assert.AreEqual(next, plan.ActivePuzzle?.Code ?? plan.Race.Board.Code);
            }
        }

        [TestCase(0, 10)]
        [TestCase(1, 14)]
        [TestCase(2, 18)]
        [TestCase(3, 24)]
        [TestCase(4, 30)]
        public void Journey_OpeningRoutesAreTraversable(int index, int moves)
        {
            var data = new JourneyPlan(null).Create(index, DifficultySettings.CreateDefault());
            using var level = new LevelController();
            var grid = level.StartLevel(data);
            var route = new MazeSolver().Solve(grid).GetOrElse(null);
            Assert.AreEqual(moves + 1, route.Count);
            var body = new PlayerPhysicsBody();
            body.BindMazeGrid(grid);
            for (int i = 1; i < route.Count; i++)
            {
                var goal = new Vector2(route[i].X, route[i].Y);
                for (int tick = 0; tick < 150 && (goal - body.Position).magnitude > 0.03f; tick++)
                {
                    var input = Vector2.ClampMagnitude((goal - body.Position) * 4f - body.Velocity * 0.75f, 1f);
                    body.Step(input, 0.02f);
                }
                Assert.Less((goal - body.Position).magnitude, 0.04f);
                level.OnPlayerEnteredCell(route[i]);
            }
            Assert.IsTrue(level.IsCompleted);
        }

        [TestCase(0.1f)]
        [TestCase(0.35f)]
        [TestCase(1f)]
        public void AllChapters_HaveStableReachableExits(float difficulty)
        {
            var settings = new AdaptiveDifficultyEngine(initialDifficulty: difficulty).GetNextMazeSettings();
            var plan = new JourneyPlan(null);
            var loader = new LevelLoader();
            var solver = new MazeSolver();
            for (int index = 0; index < 50; index++)
            {
                var level = plan.Create(index, settings);
                Assert.AreEqual((BiomeType)(index / 5 % 5), level.Biome);
                Assert.That(level.Width, Is.InRange(5, 12));
                var first = loader.BuildMaze(level);
                var reopened = loader.BuildMaze(new JourneyPlan(null).Create(index, settings));
                if (level.Duet == null) Assert.Greater(solver.GetOptimalLength(first), 1);
                else
                {
                    Assert.AreSame(CampaignPuzzle.At(index), plan.ChapterPuzzle);
                    Assert.Greater(level.Duet.Par, 1);
                    Assert.IsFalse(first.IsConnected(level.Duet.BridgePlate, level.Duet.BridgePivot));
                }
                foreach (var cell in first.GetAllCells())
                    CollectionAssert.AreEqual(first.GetConnectedNeighbors(cell), reopened.GetConnectedNeighbors(cell));
            }
        }

        [TestCase(.55f, .70f)]
        [TestCase(.75f, 1f)]
        public void ChangedRatings_SelectDifferentRoutesWithinTheSameSizeCap(float low, float high)
        {
            var easy = new AdaptiveDifficultyEngine(initialDifficulty: low).GetNextMazeSettings();
            var hard = new AdaptiveDifficultyEngine(initialDifficulty: high).GetNextMazeSettings();
            int changes = 0, generated = 0;
            for (int index = 0; index < 25; index++)
            {
                var a = new JourneyPlan(null).Create(index, easy);
                var b = new JourneyPlan(null).Create(index, hard);
                Assert.AreEqual(a.Width, b.Width);
                Assert.AreEqual(a.CollectibleCount, b.CollectibleCount);
                if (index < 5) Assert.AreEqual(a.Seed, b.Seed);
                else if (CampaignPuzzle.At(index) == null)
                {
                    generated++;
                    if (a.Seed != b.Seed) changes++;
                }
            }
            Assert.AreEqual(11, generated);
            Assert.AreEqual(generated, changes);
        }

        [Test]
        public void Challenge_CanRecreateEachBiomeWithoutChangingJourneyOrStreak()
        {
            var save = new StubSaveService();
            save.CurrentData.Progression.CurrentLevel = 17;
            save.CurrentData.DailyChallenge.CurrentStreak = 4;
            var plan = new JourneyPlan(save);
            var progression = new ProgressionService(save);
            using var level = new LevelController(progression);
            for (int biome = 0; biome < 5; ++biome)
            {
                plan.Select(false, default);
                var settings = DifficultySettings.CreateDefault();
                var original = plan.Create(biome * 5 + 1, settings);
                plan.Race.Begin(original);
                var first = level.StartLevel(original);
                var crystals = new System.Collections.Generic.List<MazeCell>();
                foreach (var item in level.Collectibles.GetAll()) crystals.Add(item.Cell);
                Assert.IsTrue(MazeChallenge.TryParse(plan.Race.Board.Code, out var shared));
                plan.SelectChallenge(shared);
                var copy = plan.Create(99, new AdaptiveDifficultyEngine(initialDifficulty: 1f).GetNextMazeSettings());
                Assert.IsFalse(copy.AdvancesJourney);
                var second = level.StartLevel(copy);
                foreach (var cell in first.GetAllCells())
                    CollectionAssert.AreEqual(first.GetConnectedNeighbors(cell), second.GetConnectedNeighbors(cell));
                foreach (var item in level.Collectibles.GetAll()) Assert.IsTrue(crystals.Remove(item.Cell));
                Assert.IsEmpty(crystals);
                Assert.IsTrue(level.OnPlayerEnteredCell(second.EndCell.GetOrElse(default)).IsSome);
                plan.Complete(copy.Seed, 0.95f);
                Assert.AreEqual(17, save.CurrentData.Progression.CurrentLevel);
                Assert.AreEqual(4, save.CurrentData.DailyChallenge.CurrentStreak);
                Assert.AreEqual(0.35f, save.CurrentData.Progression.Difficulty);
            }
        }

        [Test]
        public void Race_KeepsOnlyFastestAndRespectsMotionPreferences()
        {
            var save = new StubSaveService();
            var race = new MazeRace(save);
            var level = new LevelData();
            race.Begin(level);
            race.Sample(0.5f, 0.5f, 0f);
            race.Finish(1f, 4, 1f, 0f);
            Assert.IsTrue(race.Improved);
            race.Begin(level);
            race.Sample(0.5f, 0f, 0f);
            Assert.IsTrue(race.ShowingGhost);
            Assert.AreEqual(0.5f, race.GhostPosition.x, 0.04f);
            save.CurrentData.Settings.ReducedMotion = true;
            Assert.IsFalse(race.ShowingGhost);
            save.CurrentData.Settings.ReducedMotion = false;
            save.CurrentData.Settings.ShowGhost = false;
            Assert.IsFalse(race.ShowingGhost);
            race.Finish(1.5f, 7, 1f, 0f);
            Assert.IsFalse(race.Improved);
            Assert.AreEqual(1, race.Recent.Count);
            Assert.AreEqual(4, race.Recent[0].Moves);
            race.Begin(level);
            race.Finish(0.85f, 5, 1f, 0f);
            race.Finish(0.55f, 3, 1f, 0f);
            Assert.AreEqual(0.85f, race.Recent[0].Seconds);
        }

        [Test]
        public void Race_AbandonedAttemptsDoNotEvictBestTimes()
        {
            var race = new MazeRace(new StubSaveService());
            for (int i = 0; i <= MazeBest.Capacity; i++)
            {
                race.Begin(new LevelData { Seed = i });
                race.Finish(240f, 6, 5f, 5f);
            }
            var mostRecent = race.Board.Code;
            race.Begin(new LevelData { Seed = 42 });
            Assert.AreEqual(MazeBest.Capacity, race.Recent.Count);
            Assert.AreEqual(mostRecent, race.Recent[0].Code);
            Assert.IsNull(race.Recent[0].Ghost);
        }

        [Test]
        public void Daily_ReplayDoesNotAdvanceJourneyOrDoubleCountStreak()
        {
            using var save = new LocalSaveService(customDirectory: System.IO.Path.GetTempPath());
            var plan = new JourneyPlan(save);
            save.CurrentData.Progression.CurrentLevel = 7;
            var date = new System.DateTime(2026, 12, 12);
            foreach (int day in new[] { 0, 0, 1 })
            {
                plan.Select(true, date.AddDays(day));
                var run = plan.Create(7, DifficultySettings.CreateDefault());
                Assert.IsTrue(run.IsDaily);
                plan.Complete(run.Seed, 1f);
            }
            Assert.AreEqual(2, plan.Streak);
            Assert.AreEqual(7, save.CurrentData.Progression.CurrentLevel);
            Assert.AreEqual(0.35f, save.CurrentData.Progression.Difficulty);
        }

        [Test]
        public void AStarPathfinder_FindsShortestConnectedPath()
        {
            var grid = new MazeGrid(6, 6);
            new RecursiveBacktrackerAlgorithm().Generate(grid, new SeededRandom(123));

            var pathfinder = new AStarPathfinder();
            var start = grid.StartCell.GetOrElse(default);
            var end = grid.EndCell.GetOrElse(default);

            var pathOpt = pathfinder.FindPath(grid, start, end);
            Assert.IsTrue(pathOpt.IsSome);

            var path = pathOpt.GetOrElse(default);
            Assert.AreEqual(start, path[0]);
            Assert.AreEqual(end, path[path.Count - 1]);

            var bfsSolver = new MazeSolver();
            Assert.AreEqual(bfsSolver.GetOptimalLength(grid), path.Count);
        }

        [Test]
        public void PressurePlateAndMovingWall_OpensPassageOnGridWhenSteppedOn()
        {
            var grid = new MazeGrid(3, 3);
            var cellA = new MazeCell(1, 1);
            var cellB = new MazeCell(1, 2);
            var triggerCell = new MazeCell(0, 0);

            Assert.IsFalse(grid.IsConnected(cellA, cellB));

            var wall = new MovingWallMechanism("wall_1", grid, cellA, cellB);
            var plate = new PressurePlateMechanism("plate_1", triggerCell, new IMechanism[] { wall });

            Assert.IsTrue(plate.EvaluatePlayerCell(triggerCell));
            Assert.IsTrue(wall.IsActive);
            Assert.IsTrue(grid.IsConnected(cellA, cellB));
            Assert.IsTrue(wall.Passable);
            Assert.AreEqual(0f, wall.OpenProgress);
            grid.Disconnect(cellA, cellB);
            var timed = new MovingWallMechanism("bell", grid, cellA, cellB, openingTicks: GardenDuet.GateTicks);
            timed.Activate();
            for (int i = 1; i < GardenDuet.GateTicks; i++) timed.Tick(LevelController.StepSeconds);
            Assert.IsFalse(timed.Passable);
            timed.Tick(LevelController.StepSeconds);
            Assert.IsTrue(timed.Passable);
        }

        [Test]
        public void PlayerPhysicsBody_IntegratesTiltAndClampsMaxSpeed()
        {
            var body = new PlayerPhysicsBody { ForceMultiplier = 20f, MaxSpeed = 5f };

            for (int i = 0; i < 60; i++)
            {
                body.Step(Vector2.right, 0.02f);
            }

            Assert.Greater(body.Position.x, 0f);
            Assert.LessOrEqual(body.Speed, 5.001f);
        }

        [Test]
        public void LevelController_SpawnsCollectiblesAndEvaluatesCompletionAtEndCell()
        {
            var controller = new LevelController();
            var grid = controller.StartLevel(new LevelData
            {
                LevelIndex = 2,
                Width = 5,
                Height = 5,
                Seed = 777,
                Biome = BiomeType.Garden,
                CollectibleCount = 2
            });

            Assert.AreEqual(2, controller.Collectibles.TotalCount);

            for (int i = 0; i < 10 * LevelController.StepsPerSecond; i++) controller.Tick();
            var endCell = grid.EndCell.GetOrElse(default);
            var result = controller.OnPlayerEnteredCell(endCell);

            Assert.IsTrue(result.IsSome);
            Assert.IsTrue(controller.IsCompleted);
            Assert.Greater(result.GetOrElse(default).TotalScore, 0f);
        }
    }
}
