using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Scoring;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using Beatitude.Infrastructure.Stubs;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Scoring
{
    [TestFixture]
    public sealed class RaceRegressionTests
    {
        [TestCase(BiomeType.Stone)]
        [TestCase(BiomeType.Crystal)]
        [TestCase(BiomeType.Void)]
        [TestCase(BiomeType.Cloud)]
        public void WorkshopRoundTripValidatesMechanismsAndNeverRanks(BiomeType biome)
        {
            var board = new WorkshopBoard(7, biome);
            board.Tiles[1] = 'I';
            board.Tiles[2] = 'S';
            board.Tiles[3] = 'W';
            board.Tiles[4] = 'P';
            Assert.IsNotNull(board.Validate(out _, out _));
            board.Tiles[22] = 'L';
            Assert.IsTrue(WorkshopBoard.Parse(board.Export(), out var restored));
            Assert.IsNull(restored.Validate(out var layout, out int par));
            Assert.Greater(par, 0);
            var plan = new JourneyPlan(new StubSaveService());
            plan.SelectWorkshop(layout);
            var data = plan.Create(0, default);
            plan.Race.Begin(data);
            Assert.AreEqual(biome, data.Biome);
            Assert.IsFalse(data.AdvancesJourney);
            Assert.IsNull(plan.Race.Board);
            Assert.IsTrue(plan.StandalonePuzzle);
            Assert.IsTrue(plan.SelectReplay());
            Assert.AreSame(layout, plan.Create(1, default).Finale);
            board.Paths[0] = 0;
            Assert.IsNotNull(board.Validate(out _, out _));
            board.Paths[6] = 1;
            Assert.IsFalse(WorkshopBoard.Parse(board.Export(), out _));
        }

        [TestCase(3, 24, 38)]
        [TestCase(12, 20, 34)]
        [TestCase(17, 19, 37)]
        [TestCase(20, 18, 28)]
        public void LessonsHaveLegalDirectAndCollectionBudgets(int index, int direct, int full)
        {
            var plan = new JourneyPlan(new StubSaveService());
            foreach (bool collect in new[] { false, true })
            {
                var data = plan.Create(index, default);
                Assert.IsTrue(data.Authored && data.AdvancesJourney);
                Assert.AreSame(plan.ChapterPuzzle, CampaignPuzzle.At(index));
                var events = new GameplayCoreAndMechanismsTests.CompletionRecorder();
                using var level = new LevelController(levelCompletedPublisher: events);
                var pearl = new GameplayCoreAndMechanismsTests.TestPearl();
                level.BindPlayer(pearl);
                var grid = level.StartLevel(data);
                level.ConfigureFeatures(GameplayCoreAndMechanismsTests.TestPearl.World);
                for (int i = 0; i < 100 && !level.IsCompleted; i++)
                {
                    var step = level.HintPath(collect);
                    Assert.GreaterOrEqual(step.Count, 2);
                    Assert.IsTrue(grid.IsConnected(step[0], step[1]));
                    level.Tick();
                    level.OnPlayerEnteredCell(step[1]);
                }
                Assert.IsTrue(level.IsCompleted);
                var result = events.Last;
                Assert.AreEqual(direct, result.OptimalLength);
                Assert.AreEqual(collect ? full : direct, result.MovesUsed);
                Assert.AreEqual(result.MovesUsed, result.ScoringPar);
                Assert.AreEqual(12f + result.ScoringPar * LevelController.SecondsPerMove + data.CollectibleCount * 2,
                    data.TargetTimeSeconds, .001f);
            }
        }

        [Test]
        public void WeeklyInputEvidenceAcrossEveryBiome()
        {
            for (int week = 0; week < 5; week++)
            {
                var challenge = WeeklyMaze.For(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc).AddDays(7 * week));
                var data = LevelData.FromChallenge(challenge);
                var events = new GameplayCoreAndMechanismsTests.CompletionRecorder();
                using var level = new LevelController(levelCompletedPublisher: events);
                var player = new GameplayCoreAndMechanismsTests.TestPearl();
                level.BindPlayer(player);
                var grid = level.StartLevel(data);
                level.ConfigureFeatures(GameplayCoreAndMechanismsTests.TestPearl.World);
                var body = player.Body;
                body.BindMazeGrid(grid);
                var race = new MazeRace(new StubSaveService());
                race.Begin(data);
                MazeCell? aim = null;
                while (!level.IsCompleted && level.ElapsedTicks < 9000)
                {
                    var before = player.CurrentCell;
                    if (!aim.HasValue) aim = level.HintPath()[1];
                    var goal = new Vector2(aim.Value.X, aim.Value.Y);
                    level.Tick();
                    var input = Vector2.ClampMagnitude((goal - body.Position) * 4f - body.Velocity * .75f, 1f);
                    race.RecordInput(input.x, input.y);
                    body.Step(input, LevelController.StepSeconds);
                    var now = player.CurrentCell;
                    if (before != now) level.OnPlayerEnteredCell(now);
                    if (now != player.CurrentCell || (goal - body.Position).magnitude < .05f) aim = null;
                    var pos = body.Position;
                    if (level.IsCompleted)
                        race.FinishAtTick(level.ElapsedTicks, events.Last.MovesUsed, pos.x, pos.y);
                    else race.Sample(level.ElapsedTimeSeconds, pos.x, pos.y);
                }
                Assert.IsTrue(race.CanVerify, challenge.Code);
                var folder = Environment.GetEnvironmentVariable("BEATITUDE_REPLAY_FIXTURES");
                if (!string.IsNullOrEmpty(folder))
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(folder, "week-" + week + ".txt"),
                        new[] { challenge.Code, race.Inputs, race.Finished.Ghost, level.ElapsedTicks.ToString(),
                            events.Last.MovesUsed.ToString() });
            }
        }

        [Test]
        public void OpeningMazeFinishesAtTheSameTickWithTheSameRecordingAcrossFrameSchedules()
        {
            Assert.IsTrue(MazeChallenge.TryParse(MazeChallenge.Samples[0], out var challenge));
            string expected = null;
            foreach (int fps in new[] { 30, 60, 90, 120, 5 })
            {
                var data = LevelData.FromChallenge(challenge);
                var events = new GameplayCoreAndMechanismsTests.CompletionRecorder();
                using var level = new LevelController(levelCompletedPublisher: events);
                var grid = level.StartLevel(data);
                var path = new MazeSolver().Solve(grid).GetOrElse(null);
                Assert.IsNotNull(path);
                var player = new GameplayCoreAndMechanismsTests.TestPearl();
                var body = player.Body;
                body.BindMazeGrid(grid);
                var race = new MazeRace(new StubSaveService());
                race.Begin(data);
                int target = 1;
                var cell = path[0];

                // Integer comparisons schedule zero, one or several simulation ticks per frame.
                // Stop inside the frame that crosses the arch, even at 5 FPS.
                for (int frame = 1; frame <= 60 * fps && !level.IsCompleted; frame++)
                {
                    int due = frame * RaceClock.StepsPerSecond / fps;
                    for (int tick = level.ElapsedTicks; tick < due && !level.IsCompleted; tick++)
                    {
                        level.Tick();
                        var next = path[target];
                        var delta = new Vector2(next.X, next.Y) - body.Position;
                        var input = Vector2.ClampMagnitude(delta * 4f - body.Velocity * .75f, 1f);
                        race.RecordInput(input.x, input.y);
                        var position = body.Step(input, LevelController.StepSeconds);
                        if (player.CurrentCell != cell)
                        {
                            Assert.AreEqual(next, player.CurrentCell);
                            Assert.IsTrue(grid.IsConnected(cell, player.CurrentCell));
                            cell = player.CurrentCell;
                            level.OnPlayerEnteredCell(cell);
                        }
                        if (level.IsCompleted)
                            race.FinishAtTick(events.Last.CompletionTicks, events.Last.MovesUsed, position.x, position.y);
                        else
                        {
                            race.Sample(level.ElapsedTimeSeconds, position.x, position.y);
                            if (delta.magnitude < .05f) target++;
                        }
                    }
                }

                string label = $"{fps} FPS";
                Assert.IsTrue(level.IsCompleted, label);
                Assert.AreEqual(320, race.Finished.CompletionTicks, label);
                Assert.AreEqual(6.4f, race.Finished.Seconds, label);
                Assert.AreEqual(10, race.Finished.Moves, label);
                Assert.IsNotEmpty(race.Finished.Ghost, label);
                Assert.AreEqual(320 * 8, Convert.FromBase64String(race.Inputs).Length);
                expected ??= race.Finished.Ghost;
                Assert.AreEqual(expected, race.Finished.Ghost, label);
            }
        }

        [TestCase(BiomeType.Stone)]
        [TestCase(BiomeType.Garden)]
        [TestCase(BiomeType.Crystal)]
        [TestCase(BiomeType.Void)]
        [TestCase(BiomeType.Cloud)]
        public void DirectAndCollectionParMatchIndependentForwardSearch(BiomeType biome)
        {
            int seeds = Environment.GetEnvironmentVariable("BEATITUDE_FULL_SWEEP") == "1" ? 100 : 1;
            for (int size = 5; size <= 12; size++)
            for (int count = 2; count <= 5; count++)
            for (int seed = 1; seed <= seeds; seed++)
            {
                var data = new LevelData
                {
                    Biome = biome, Width = size, Height = size, Seed = seed,
                    CollectibleCount = count, RouteTiming = true, IsChallenge = true
                };
                CheckBoard(data);
            }
            TestContext.WriteLine($"{biome} checked {seeds * 32} boards.");
        }

        private static void CheckBoard(LevelData data)
        {
            string label = $"{data.Biome} size {data.Width}, seed {data.Seed}, crystals {data.CollectibleCount}";
            using var level = new LevelController();
            level.BindPlayer(new GameplayCoreAndMechanismsTests.TestPearl());
            var grid = level.StartLevel(data);
            if (grid.StartCell.IsNone || grid.EndCell.IsNone) Assert.Fail("Missing endpoint for " + label);
            var features = level.ConfigureFeatures(GameplayCoreAndMechanismsTests.TestPearl.World);
            var items = level.Collectibles.GetAll().ToArray();
            if (items.Length != data.CollectibleCount) Assert.Fail("Pickup count " + label);
            int mask = (1 << items.Length) - 1;
            var pickup = new int[grid.CellCount];
            int Index(MazeCell cell) => cell.Y * grid.Width + cell.X;
            for (int i = 0; i < items.Length; i++) pickup[Index(items[i].Cell)] |= 1 << i;
            var expected = ForwardSearch(grid, features, pickup, mask);
            var route = new CrystalRoute(grid, items, features.Gate, features.Portal);
            if (expected.direct < 0 || expected.all < 0 || expected.all != route.FullCollectionMoves)
                Assert.Fail($"No solution or incorrect collection par for {label}. Expected {expected.all}, got {route.FullCollectionMoves}.");

            // Walk the direct path first, before gameplay can open a passage on the shared grid.
            Walk(0, expected.direct, false);
            Walk(mask, expected.all, true);

            void Walk(int remaining, int steps, bool score)
            {
                var cell = grid.StartCell.GetOrElse(default);
                bool used = false;
                ScoreRecord result = default;
                for (int step = 0; step < steps; step++)
                {
                    var choice = route.Next(cell, remaining, used);
                    if (!choice.HasValue) Assert.Fail($"Route stopped at step {step} for {label}");
                    var next = choice.Value;
                    bool shortcut = used && features.Gate.HasValue &&
                        ((cell == features.Gate.Value.plate && next == features.Gate.Value.wall) ||
                         (next == features.Gate.Value.plate && cell == features.Gate.Value.wall));
                    if (!shortcut && !grid.IsConnected(cell, next)) Assert.Fail("Illegal route for " + label);
                    if (score)
                    {
                        // Use cell events to isolate route efficiency with the time goal already met.
                        level.Tick();
                        result = level.OnPlayerEnteredCell(next).GetOrElse(default);
                    }
                    cell = next;
                    if (cell == features.Gate?.plate) used = true;
                    if (!used && cell == features.Portal?.entry)
                    {
                        used = true;
                        cell = features.Portal.Value.landing;
                    }
                    remaining &= ~(pickup[Index(next)] | pickup[Index(cell)]);
                }
                if (cell != grid.EndCell.GetOrElse(default) || remaining != 0) Assert.Fail("Route length mismatch for " + label);
                if (score && (!level.IsCompleted || level.Collectibles.CollectedCount != items.Length ||
                    result.Stars != 3 || result.EfficiencyBonus != ScoreCalculator.MaxEfficiencyBonus))
                    Assert.Fail($"Perfect collection scored {result.Stars} stars for {label}");
            }
        }

        // Search forward through (cell, collected set, mechanism used), independent of CrystalRoute.
        // Arrival at the arch ends a run. A portal collects at both ends in one move.
        private static (int direct, int all) ForwardSearch(MazeGrid grid, MazeFeatures features, int[] pickup, int mask)
        {
            int direct = -1, all = -1;
            var visited = new bool[2 * grid.CellCount * (mask + 1)];
            var queue = new Queue<(MazeCell cell, int got, bool used, int distance)>();
            Visit(grid.StartCell.GetOrElse(default), 0, false, 0);
            while (queue.Count > 0 && all < 0)
            {
                var (cell, got, used, distance) = queue.Dequeue();
                foreach (var direction in DirectionExtensions.All())
                {
                    if (!grid.IsConnected(cell, direction)) continue;
                    var step = direction.ToVector();
                    Visit(new MazeCell(cell.X + step.X, cell.Y + step.Y), got, used, distance + 1);
                }
                if (used && features.Gate.HasValue)
                {
                    var gate = features.Gate.Value;
                    if (cell == gate.plate) Visit(gate.wall, got, true, distance + 1);
                    if (cell == gate.wall) Visit(gate.plate, got, true, distance + 1);
                }
            }
            return (direct, all);

            void Visit(MazeCell cell, int got, bool used, int distance)
            {
                int id = cell.Y * grid.Width + cell.X;
                got |= pickup[id];
                if (cell == features.Gate?.plate) used = true;
                if (!used && cell == features.Portal?.entry)
                {
                    used = true;
                    cell = features.Portal.Value.landing;
                    id = cell.Y * grid.Width + cell.X;
                    got |= pickup[id];
                }
                int state = id + grid.CellCount * (2 * got + (used ? 1 : 0));
                if (visited[state]) return;
                visited[state] = true;
                if (cell == grid.EndCell.GetOrElse(default))
                {
                    if (direct < 0) direct = distance;
                    if (got == mask) all = distance;
                    return;
                }
                queue.Enqueue((cell, got, used, distance));
            }
        }
    }
}
