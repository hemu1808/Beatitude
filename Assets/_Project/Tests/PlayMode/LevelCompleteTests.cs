using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using Beatitude.Gameplay.Mechanisms;
using Beatitude.Infrastructure.Stubs;
using Beatitude.Systems.Progression;
using NUnit.Framework;

namespace Beatitude.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests verifying end-to-end level generation, collectible pickup,
    /// goal completion evaluation, mechanisms, and progression unlocking.
    /// </summary>
    [TestFixture]
    public sealed class LevelCompleteTests
    {
        [Test]
        public void LevelController_ReachingEndCell_CompletesLevelAndUnlocksNextLevel()
        {
            var saveService = new StubSaveService();
            var progression = new ProgressionService(saveService);
            using var controller = new LevelController(progression);

            var grid = controller.StartLevel(new LevelData
            {
                LevelIndex = 0,
                Width = 6,
                Height = 6,
                Seed = 2026,
                Biome = BiomeType.Stone,
                TargetTimeSeconds = 40f,
                CollectibleCount = 2
            });

            for (int i = 0; i < 725; i++) controller.Tick();
            var endCell = grid.EndCell.GetOrElse(default);
            var scoreOpt = controller.OnPlayerEnteredCell(endCell);

            Assert.IsTrue(scoreOpt.IsSome);
            Assert.IsTrue(controller.IsCompleted);
            Assert.AreEqual(1, progression.HighestUnlockedLevel);
        }

        [Test]
        public void LevelController_SteppingOnPressurePlate_ActivatesLinkedMechanism()
        {
            using var controller = new LevelController();
            var grid = controller.StartLevel(new LevelData { Width = 4, Height = 4, Seed = 42 });

            var wall = new MovingWallMechanism("wall_1", grid, new MazeCell(1, 1), new MazeCell(1, 2));
            var plate = new PressurePlateMechanism("plate_1", new MazeCell(1, 0), new IMechanism[] { wall });
            controller.RegisterMechanism(plate);

            Assert.IsFalse(wall.IsActive);
            controller.OnPlayerEnteredCell(new MazeCell(1, 0));
            for (int i = 0; i < 25; i++) controller.Tick();

            Assert.IsTrue(plate.IsActive);
            Assert.IsTrue(wall.IsActive);
            Assert.AreEqual(1.0f, wall.OpenProgress, 0.01f);
        }
    }
}
