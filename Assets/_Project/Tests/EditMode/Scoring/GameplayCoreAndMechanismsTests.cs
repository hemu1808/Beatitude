using Beatitude.Core.Collectibles;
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
