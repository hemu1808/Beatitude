using System.Collections.Generic;
using Beatitude.Core.Collectibles;
using Beatitude.Core.MazeGeneration;
using Beatitude.Gameplay.Level;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    [TestFixture]
    public sealed class CrystalRouteTests
    {
        // Measured independently by enumerating legal forward moves from each starting cell.
        [TestCase("B1-0000-7T80-5K", 24)]
        [TestCase("B1-0002-5P19-EJ", 34)]
        [TestCase("B1-000D-RWJD-M4", 54)]
        [TestCase("B1-1GH1-Y9BD-3Z", 34)]
        [TestCase("B1-0006-1DMH-R0", 84)]
        [TestCase("B1-0002-CC91-RY", 18)]
        public void GuidedRouteCollectsEveryCrystalBeforeTheArch(string code, int optimal)
        {
            Assert.IsTrue(MazeChallenge.TryParse(code, out var challenge));
            var loader = new LevelLoader();
            var level = LevelData.FromChallenge(challenge);
            var grid = loader.BuildMaze(level);
            var features = new MazeFeatures(grid, level.Biome);
            var registry = new CollectibleRegistry();
            var crystals = loader.PlaceCrystals(grid, level, registry, features);
            var guide = new CrystalRoute(grid, crystals, features.Gate, features.Portal);
            Assert.AreEqual(optimal, guide.FullCollectionMoves);
            var path = new List<MazeCell>();
            var cell = grid.StartCell.GetOrElse(default);
            var exit = grid.EndCell.GetOrElse(default);
            bool used = false;
            int moves = 0;

            while (cell != exit)
            {
                Assert.Less(moves++, optimal);
                guide.Hint(cell, used, path);
                Assert.That(path.Count, Is.InRange(2, 5));
                Assert.AreEqual(cell, path[0]);
                for (int i = 1; i < path.Count; i++)
                {
                    Assert.IsTrue(grid.IsConnected(path[i - 1], path[i]));
                    if (!used && (path[i] == features.Portal?.entry || path[i] == features.Gate?.plate))
                        Assert.AreEqual(path.Count - 1, i);
                    foreach (var item in crystals)
                        if (!item.IsCollected && item.Cell == path[i]) Assert.AreEqual(path.Count - 1, i);
                }

                cell = path[1];
                registry.TryCollectAt(cell);
                if (!used && cell == features.Gate?.plate)
                {
                    used = true;
                    grid.Connect(cell, features.Gate.Value.wall);
                    // Requesting a first hint after the wall opened must produce the same route.
                    var late = new CrystalRoute(grid, crystals, features.Gate);
                    Assert.AreEqual(optimal, late.FullCollectionMoves);
                    var latePath = new List<MazeCell>();
                    guide.Hint(cell, true, path);
                    late.Hint(cell, true, latePath);
                    CollectionAssert.AreEqual(path, latePath);
                }
                if (!used && cell == features.Portal?.entry)
                {
                    used = true;
                    cell = features.Portal.Value.landing;
                    registry.TryCollectAt(cell);
                }
            }
            Assert.AreEqual(optimal, moves);
            Assert.AreEqual(challenge.Crystals, registry.CollectedCount);
        }

        [Test]
        public void EnteringAPortalCollectsAtBothEndsAndTheReturnTripIsOrdinary()
        {
            var grid = Corridor(7);
            var entry = new MazeCell(1, 0);
            var landing = new MazeCell(4, 0);
            var middle = new MazeCell(2, 0);
            var items = new[] { Crystal(entry), Crystal(landing), Crystal(middle) };
            var guide = new CrystalRoute(grid, items, portal: (entry, landing));
            Assert.AreEqual(7, guide.FullCollectionMoves);
            var path = new List<MazeCell>();
            guide.Hint(default, false, path);
            CollectionAssert.AreEqual(new[] { default(MazeCell), entry }, path);
            items[0].TryCollect();
            items[1].TryCollect();
            guide.Hint(landing, true, path);
            CollectionAssert.AreEqual(new[] { landing, new MazeCell(3, 0), middle }, path);
            items[2].TryCollect();
            guide.Hint(middle, true, path);
            Assert.AreEqual(grid.EndCell.GetOrElse(default), path[4]);
        }

        [Test]
        public void AnEarlyFinishOrInvalidStateCannotProduceAFalseRoute()
        {
            var grid = Corridor(4);
            grid.SetEnd(2, 0);
            var guide = new CrystalRoute(grid, new[] { Crystal(new MazeCell(3, 0)) });
            Assert.AreEqual(-1, guide.FullCollectionMoves);
            Assert.IsNull(guide.Next(default, 1, false));
            Assert.IsNull(guide.Next(new MazeCell(4, 0), 0, false));
            Assert.IsNull(guide.Next(default, 2, false));
            Assert.AreEqual(new MazeCell(1, 0), guide.Next(default, 0, false));
        }

#if NET8_0_OR_GREATER
        [Test]
        public void RepeatedHintsReuseTheRouteTableAndPathBuffer()
        {
            var grid = Corridor(10);
            var guide = new CrystalRoute(grid, new[] { Crystal(new MazeCell(7, 0)) });
            var path = new List<MazeCell>(5);
            guide.Hint(default, false, path);
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) guide.Hint(new MazeCell(i % 7, 0), false, path);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, bytes);
        }
#endif

        private static ICollectible Crystal(MazeCell cell) =>
            new CollectibleInstance(new CollectibleData(cell.ToString(), CollectibleType.LightOrb), cell);

        private static MazeGrid Corridor(int length)
        {
            var grid = new MazeGrid(length, 1);
            grid.SetStart(0, 0);
            grid.SetEnd(length - 1, 0);
            for (int x = 1; x < length; x++) grid.Connect(new MazeCell(x - 1, 0), new MazeCell(x, 0));
            return grid;
        }
    }
}
