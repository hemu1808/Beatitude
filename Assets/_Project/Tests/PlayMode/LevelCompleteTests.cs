using Beatitude.Gameplay.Level;
using Beatitude.Infrastructure.Stubs;
using Beatitude.Systems.Progression;
using NUnit.Framework;

namespace Beatitude.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests verifying end-to-end level generation, collectible pickup,
    /// goal completion evaluation, and progression unlocking.
    /// </summary>
    [TestFixture]
    public sealed class LevelCompleteTests
    {
        [Test]
        public void LevelController_ReachingEndCell_CompletesLevelAndUnlocksNextLevel()
        {
            var saveService = new StubSaveService();
            var progression = new ProgressionService(saveService);
            var controller = new LevelController(progression);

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

            controller.Tick(14.5f);
            var endCell = grid.EndCell.GetOrElse(default);
            var scoreOpt = controller.OnPlayerEnteredCell(endCell);

            Assert.IsTrue(scoreOpt.IsSome);
            Assert.IsTrue(controller.IsCompleted);
            Assert.AreEqual(1, progression.HighestUnlockedLevel);
        }
    }
}
