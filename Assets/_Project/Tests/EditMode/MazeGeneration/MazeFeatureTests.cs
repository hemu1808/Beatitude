using System.Linq;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using Beatitude.Gameplay.Level;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    [TestFixture]
    public sealed class MazeFeatureTests
    {
        [TestCase("B1-0000-7T80-5K")]
        [TestCase("B1-0002-5P19-EJ")]
        [TestCase("B1-000D-RWJD-M4")]
        [TestCase("B1-1GH1-Y9BD-3Z")]
        [TestCase("B1-0006-1DMH-R0")]
        public void ChallengePreviewUsesTheB1PlacementRules(string code)
        {
            Assert.IsTrue(MazeChallenge.TryParse(code, out var challenge));
            var loader = new LevelLoader();
            var level = LevelData.FromChallenge(challenge);
            var grid = loader.BuildMaze(level);
            var route = new MazeSolver().Solve(grid).GetOrElse(null);
            var middle = route.Count / 2;
            var initial = grid.ConnectionCount;
            var features = new MazeFeatures(grid, level.Biome);

            Assert.AreEqual(level.Biome == BiomeType.Garden, features.Gate.HasValue);
            Assert.AreEqual(level.Biome == BiomeType.Crystal, features.Ice.HasValue);
            Assert.AreEqual(level.Biome == BiomeType.Void, features.Portal.HasValue);
            Assert.AreEqual(level.Biome == BiomeType.Cloud, features.Wind.HasValue);
            Assert.AreEqual(level.Biome == BiomeType.Cloud, features.Sand.HasValue);
            if (features.Gate.HasValue)
            {
                var (plate, wall) = features.Gate.Value;
                CollectionAssert.Contains(route, plate);
                Assert.IsFalse(grid.IsConnected(plate, wall));
            }
            if (features.Ice.HasValue) Assert.AreEqual(route[middle], features.Ice.Value);
            if (features.Portal.HasValue)
                Assert.AreEqual((route[middle], route[middle + 2]), features.Portal.Value);
            if (features.Wind.HasValue)
            {
                var (pivot, direction) = features.Wind.Value;
                Assert.AreEqual(route[middle], pivot);
                var delta = direction.ToVector();
                Assert.AreEqual(route[middle + 1], new MazeCell(pivot.X + delta.X, pivot.Y + delta.Y));
                Assert.AreEqual(route[middle + 2], features.Sand.Value);
            }

            var registry = new CollectibleRegistry();
            var old = new CollectibleSpawner().Spawn(grid, registry, new SeededRandom(level.Seed ^ 0x5A5A), challenge.Crystals);
            var crystals = loader.PlaceCrystals(grid, level, registry);
            CollectionAssert.AreEqual(old.Select(c => c.Cell), crystals.Select(c => c.Cell));
            Assert.AreEqual(initial, grid.ConnectionCount);
            Assert.AreEqual(challenge.Crystals, registry.TotalCount);
        }

        [Test]
        public void ShortOrDisconnectedBoardsHaveNoMechanisms()
        {
            var grid = new MazeGrid(2, 2);
            grid.SetStart(0, 0);
            grid.SetEnd(1, 1);
            Assert.IsNull(new MazeFeatures(grid, BiomeType.Void).Portal);
            grid.Connect(new MazeCell(0, 0), Direction.East);
            grid.Connect(new MazeCell(1, 0), Direction.North);
            Assert.IsNull(new MazeFeatures(grid, BiomeType.Cloud).Wind);
        }
    }
}
