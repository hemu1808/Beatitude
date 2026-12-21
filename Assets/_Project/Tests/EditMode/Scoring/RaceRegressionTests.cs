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
