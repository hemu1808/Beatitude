using System.Collections.Generic;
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
        [TestCase("B1-0000-7T80-5K", "1,13")]
        [TestCase("B1-0002-5P19-EJ", "43,33,12")]
        [TestCase("B1-000D-RWJD-M4", "36,59,42")]
        [TestCase("B1-1GH1-Y9BD-3Z", "27,52,24")]
        [TestCase("B1-0006-1DMH-R0", "45,38,5")]
        [TestCase("B1-0002-CC91-RY", "14,9,22")] // Cell 14 becomes accessible through the plate at 13.
        public void ChallengePreviewUsesTheB1PlacementRules(string code, string expected)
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
            var crystals = loader.PlaceCrystals(grid, level, registry);
            Assert.AreEqual(expected, string.Join(",", crystals.Select(c => c.Cell.Y * grid.Width + c.Cell.X)));
            Assert.AreEqual(initial, grid.ConnectionCount);
            Assert.AreEqual(challenge.Crystals, registry.TotalCount);
        }

        [TestCase("B1-0000-00G0-0K", 0, 6)]
        [TestCase("B1-0000-0110-24", 0, 14)]
        [TestCase("B1-0000-02A0-WR", 1, 16)]
        [TestCase("B1-0000-03K0-6Z", 1, 4)]
        [TestCase("B1-0000-00M0-CV", 0, 6)]
        public void OnlyUnreachableCrystalSlotsMove(string code, int slot, int cell)
        {
            Assert.IsTrue(MazeChallenge.TryParse(code, out var challenge));
            var loader = new LevelLoader();
            var level = LevelData.FromChallenge(challenge);
            var grid = loader.BuildMaze(level);
            var registry = new CollectibleRegistry();
            var items = loader.PlaceCrystals(grid, level, registry);
            Assert.AreEqual(new MazeCell(cell % 5, cell / 5), items[slot].Cell);
            Assert.AreEqual($"orb_{slot + 1}", items[slot].Data.Id);
            Assert.AreEqual(2, registry.TotalCount);
            var start = grid.StartCell.GetOrElse(default);
            var goal = grid.EndCell.GetOrElse(default);
            foreach (var item in items)
            {
                var path = new MazeSolver().SolveFrom(grid, start, item.Cell).GetOrElse(null);
                CollectionAssert.DoesNotContain(path, goal);
            }
            var replay = loader.PlaceCrystals(grid, level, registry);
            CollectionAssert.AreEqual(items.Select(c => c.Cell), replay.Select(c => c.Cell));
        }

        [Test]
        public void CrystalsRemainReachableBeforeFinishingAtEveryBoardSize()
        {
            var loader = new LevelLoader();
            var registry = new CollectibleRegistry();
            for (int biome = 0; biome < 5; ++biome)
            for (int size = 5; size <= 12; ++size)
            for (int seed = -8; seed <= 8; ++seed)
            {
                var challenge = new MazeChallenge(seed, biome, size, 2 + (seed & 3));
                var level = LevelData.FromChallenge(challenge);
                var grid = loader.BuildMaze(level);
                var gate = new MazeFeatures(grid, level.Biome).Gate;
                var original = grid.ConnectionCount;
                var items = loader.PlaceCrystals(grid, level, registry);
                Assert.AreEqual(original, grid.ConnectionCount);
                if (gate.HasValue) grid.Connect(gate.Value.plate, gate.Value.wall);

                // Entering the arch ends play. The one-shot portal allows the return trip.
                var start = grid.StartCell.GetOrElse(default);
                var goal = grid.EndCell.GetOrElse(default);
                var seen = new HashSet<MazeCell> { start };
                var stack = new Stack<MazeCell>();
                stack.Push(start);
                while (stack.Count > 0)
                    foreach (var edge in grid.GetConnectedNeighbors(stack.Pop()))
                        if (edge.neighbor != goal && seen.Add(edge.neighbor)) stack.Push(edge.neighbor);
                seen.Remove(start);
                Assert.AreEqual(challenge.Crystals, registry.TotalCount, challenge.Code);
                foreach (var item in items) Assert.IsTrue(seen.Remove(item.Cell), challenge.Code);
            }
        }

        [Test]
        public void APlateBehindTheArchCannotOpenItsGateFromTheWrongSide()
        {
            var grid = new MazeGrid(3, 2);
            grid.SetStart(0, 0);
            grid.SetEnd(2, 0);
            var wall = new MazeCell(1, 0);
            var plate = new MazeCell(1, 1);
            grid.Connect(new MazeCell(0, 0), wall);
            grid.Connect(wall, new MazeCell(2, 0));
            grid.Connect(new MazeCell(2, 0), new MazeCell(2, 1));
            grid.Connect(new MazeCell(2, 1), plate);
            var items = new CollectibleSpawner().Spawn(grid, new CollectibleRegistry(),
                new SeededRandom(11), 5, (plate, wall));
            Assert.AreEqual(1, items.Count);
            Assert.AreEqual(wall, items[0].Cell);
            Assert.IsFalse(grid.IsConnected(plate, wall));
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
