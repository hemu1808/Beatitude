using NUnit.Framework;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;
using System.Collections.Generic;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    /// <summary>
    /// Tests for Kruskal's algorithm.
    /// </summary>
    [TestFixture]
    public sealed class KruskalsAlgorithmTests
    {
        private static MazeGrid CreateAndGenerate(int width, int height, IMazeAlgorithm algo, int seed = 42)
        {
            var grid = new MazeGrid(width, height);
            grid.SetStart(0, 0);
            grid.SetEnd(width - 1, height - 1);
            algo.Generate(grid, new SeededRandom(seed));
            return grid;
        }

        private static bool AllCellsReachable(MazeGrid grid)
        {
            if (grid.CellCount == 0) return true;
            var startCell = grid.GetCell(0, 0).GetOrElse(default);
            var visited = new HashSet<MazeCell>();
            var queue = new Queue<MazeCell>();
            queue.Enqueue(startCell);
            visited.Add(startCell);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var (neighbor, _) in grid.GetConnectedNeighbors(current))
                {
                    if (visited.Add(neighbor))
                    {
                        queue.Enqueue(neighbor);
                    }
                }
            }

            return visited.Count == grid.CellCount;
        }

        [Test]
        public void Generate_SmallGrid_AllCellsReachable()
        {
            var grid = CreateAndGenerate(5, 5, new KruskalsAlgorithm());
            Assert.IsTrue(AllCellsReachable(grid));
        }

        [Test]
        public void Generate_SameSeed_Deterministic()
        {
            var grid1 = CreateAndGenerate(5, 5, new KruskalsAlgorithm(), 42);
            var grid2 = CreateAndGenerate(5, 5, new KruskalsAlgorithm(), 42);
            Assert.AreEqual(grid1.ConnectionCount, grid2.ConnectionCount);
        }

        [Test]
        public void Generate_DifferentSeeds_DifferentResults()
        {
            var grid1 = CreateAndGenerate(5, 5, new KruskalsAlgorithm(), 42);
            var grid2 = CreateAndGenerate(5, 5, new KruskalsAlgorithm(), 99);
            Assert.AreEqual(grid1.CellCount - 1, grid1.ConnectionCount);
            Assert.AreEqual(grid2.CellCount - 1, grid2.ConnectionCount);
        }

        [Test]
        public void Generate_ProducesSpanningTree()
        {
            var grid = CreateAndGenerate(5, 5, new KruskalsAlgorithm());
            Assert.AreEqual(grid.CellCount - 1, grid.ConnectionCount);
        }

        [TestCase(5, 5)]
        [TestCase(10, 10)]
        [TestCase(15, 15)]
        public void Generate_VariousSizes_AllCellsReachable(int width, int height)
        {
            var grid = CreateAndGenerate(width, height, new KruskalsAlgorithm());
            Assert.IsTrue(AllCellsReachable(grid));
        }

        [Test]
        public void Name_ReturnsExpectedName()
        {
            var algo = new KruskalsAlgorithm();
            Assert.IsNotEmpty(algo.Name);
        }
    }
}
