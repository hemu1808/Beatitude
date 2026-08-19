using NUnit.Framework;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;
using System.Collections.Generic;
using System.Linq;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    /// <summary>
    /// Tests for the RecursiveBacktracker algorithm.
    /// </summary>
    [TestFixture]
    public sealed class RecursiveBacktrackerTests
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
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            Assert.IsTrue(AllCellsReachable(grid));
        }

        [Test]
        public void Generate_LargeGrid_AllCellsReachable()
        {
            var grid = CreateAndGenerate(20, 20, new RecursiveBacktrackerAlgorithm());
            Assert.IsTrue(AllCellsReachable(grid));
        }

        [Test]
        public void Generate_SameSeed_ProducesSameConnections()
        {
            var grid1 = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm(), 42);
            var grid2 = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm(), 42);

            Assert.AreEqual(grid1.ConnectionCount, grid2.ConnectionCount);
            var c1 = grid1.GetCell(0, 0).GetOrElse(default);
            var c2 = grid2.GetCell(0, 0).GetOrElse(default);
            Assert.AreEqual(
                grid1.GetConnectedNeighbors(c1).Count,
                grid2.GetConnectedNeighbors(c2).Count);
        }

        [Test]
        public void Generate_DifferentSeeds_ProduceDifferentGrids()
        {
            var grid1 = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm(), 42);
            var grid2 = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm(), 99);

            bool isDifferent = false;
            foreach (var cell in grid1.GetAllCells())
            {
                var cell2 = grid2.GetCell(cell.X, cell.Y).GetOrElse(default);
                if (grid1.GetConnectedNeighbors(cell).Count != grid2.GetConnectedNeighbors(cell2).Count)
                {
                    isDifferent = true;
                    break;
                }
            }
            Assert.IsTrue(isDifferent);
        }

        [TestCase(5, 5)]
        [TestCase(10, 10)]
        [TestCase(20, 20)]
        public void Generate_VariousSizes_AllCellsReachable(int width, int height)
        {
            var grid = CreateAndGenerate(width, height, new RecursiveBacktrackerAlgorithm());
            Assert.IsTrue(AllCellsReachable(grid));
        }

        [Test]
        public void Generate_1x1Grid_NoConnections()
        {
            var grid = CreateAndGenerate(1, 1, new RecursiveBacktrackerAlgorithm());
            Assert.AreEqual(0, grid.ConnectionCount);
        }

        [Test]
        public void Generate_1xN_Grid_LinearPath()
        {
            var grid = CreateAndGenerate(1, 5, new RecursiveBacktrackerAlgorithm());
            Assert.AreEqual(4, grid.ConnectionCount);
            Assert.IsTrue(AllCellsReachable(grid));
        }

        [Test]
        public void Name_ReturnsExpectedName()
        {
            var algo = new RecursiveBacktrackerAlgorithm();
            Assert.IsNotEmpty(algo.Name);
        }
    }
}
