using Beatitude.Core.Collectibles;
using Beatitude.Core.Difficulty;
using Beatitude.Systems.Save;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Pathfinding;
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
                Assert.Greater(solver.GetOptimalLength(first), 1);
                foreach (var cell in first.GetAllCells())
                    CollectionAssert.AreEqual(first.GetConnectedNeighbors(cell), reopened.GetConnectedNeighbors(cell));
            }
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

            controller.Tick(10.0f);
            var endCell = grid.EndCell.GetOrElse(default);
            var result = controller.OnPlayerEnteredCell(endCell);

            Assert.IsTrue(result.IsSome);
            Assert.IsTrue(controller.IsCompleted);
            Assert.Greater(result.GetOrElse(default).TotalScore, 0f);
        }
    }
}
