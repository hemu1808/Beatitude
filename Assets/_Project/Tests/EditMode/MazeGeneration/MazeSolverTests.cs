using NUnit.Framework;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;
using System.Linq;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    /// <summary>
    /// Tests for the MazeSolver class.
    /// </summary>
    [TestFixture]
    public sealed class MazeSolverTests
    {
        private readonly MazeSolver _solver = new MazeSolver();

        private static MazeGrid CreateAndGenerate(int width, int height, IMazeAlgorithm algo, int seed = 42)
        {
            var grid = new MazeGrid(width, height);
            grid.SetStart(0, 0);
            grid.SetEnd(width - 1, height - 1);
            algo.Generate(grid, new SeededRandom(seed));
            return grid;
        }

        [Test]
        public void Solve_GeneratedMaze_ReturnsSomePath()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var path = _solver.Solve(grid);
            Assert.IsTrue(path.IsSome);
        }

        [Test]
        public void Solve_PathStartsAtStart_EndsAtEnd()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var pathOpt = _solver.Solve(grid);

            Assert.IsTrue(pathOpt.IsSome);
            var path = pathOpt.GetOrElse(default).ToList();

            Assert.AreEqual(grid.StartCell.GetOrElse(default), path.First());
            Assert.AreEqual(grid.EndCell.GetOrElse(default), path.Last());
        }

        [Test]
        public void Solve_PathIsContiguous()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var pathOpt = _solver.Solve(grid);
            var path = pathOpt.GetOrElse(default).ToList();

            for (int i = 0; i < path.Count - 1; i++)
            {
                Assert.IsTrue(grid.IsConnected(path[i], path[i + 1]),
                    $"Cells {path[i]} and {path[i + 1]} are not connected");
            }
        }

        [Test]
        public void Solve_MinimalMaze_ReturnsCorrectPath()
        {
            var grid = new MazeGrid(2, 1);
            grid.SetStart(0, 0);
            grid.SetEnd(1, 0);
            var cell1 = grid.GetCell(0, 0).GetOrElse(default);
            var cell2 = grid.GetCell(1, 0).GetOrElse(default);
            grid.Connect(cell1, cell2);

            var pathOpt = _solver.Solve(grid);

            Assert.IsTrue(pathOpt.IsSome);
            var path = pathOpt.GetOrElse(default).ToList();
            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(cell1, path[0]);
            Assert.AreEqual(cell2, path[1]);
        }

        [Test]
        public void GetOptimalLength_MatchesSolvePath()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());

            var length = _solver.GetOptimalLength(grid);
            var path = _solver.Solve(grid).GetOrElse(default).ToList();

            Assert.AreEqual(path.Count, length);
        }

        [Test]
        public void Solve_NoStartSet_ReturnsNone()
        {
            var grid = new MazeGrid(5, 5);
            var path = _solver.Solve(grid);
            Assert.IsTrue(path.IsNone);
        }

        [Test]
        public void Solve_NoEndSet_ReturnsNone()
        {
            var grid = new MazeGrid(5, 5);
            grid.SetStart(0, 0);
            var path = _solver.Solve(grid);
            Assert.IsTrue(path.IsNone);
        }

        [Test]
        public void SolveFrom_ArbitraryCells_FindsPath()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());

            var start = grid.GetCell(1, 1).GetOrElse(default);
            var end = grid.GetCell(3, 3).GetOrElse(default);

            var pathOpt = _solver.SolveFrom(grid, start, end);
            Assert.IsTrue(pathOpt.IsSome);

            var path = pathOpt.GetOrElse(default).ToList();
            Assert.AreEqual(start, path.First());
            Assert.AreEqual(end, path.Last());
        }

        [Test]
        public void SolveFrom_HandlesMissingPathsAndOutOfBoundsCells()
        {
            var grid = new MazeGrid(3, 2);
            var start = new MazeCell(0, 0);
            var end = new MazeCell(2, 1);
            Assert.AreEqual(1, _solver.GetPathLength(grid, end, end));
            Assert.AreEqual(0, _solver.GetPathLength(grid, start, end));
            Assert.IsTrue(_solver.SolveFrom(grid, start, end).IsNone);
            // Both invalid coordinates would alias a valid linear index.
            Assert.AreEqual(0, _solver.GetPathLength(grid, new MazeCell(-1, 1), end));
            Assert.IsTrue(_solver.SolveFrom(grid, start, new MazeCell(3, 0)).IsNone);
        }

        [Test]
        public void SolveFrom_PreservesTieOrderAndPreviouslyReturnedPaths()
        {
            var grid = new MazeGrid(2, 2);
            var start = new MazeCell(0, 0);
            var north = new MazeCell(0, 1);
            var east = new MazeCell(1, 0);
            var end = new MazeCell(1, 1);
            grid.Connect(start, east);
            grid.Connect(east, end);
            var first = _solver.SolveFrom(grid, start, end).GetOrElse(null);
            grid.Connect(start, north);
            grid.Connect(north, end);
            var second = _solver.SolveFrom(grid, start, end).GetOrElse(null);
            CollectionAssert.AreEqual(new[] { start, north, end }, second);
            CollectionAssert.AreEqual(new[] { start, east, end }, first);
        }

        [TestCase(12, 5)]
        [TestCase(20, 20)]
        [TestCase(21, 20)]
        [TestCase(1, 1024)]
        public void Solve_TraversesLongAndRectangularBoards(int width, int height)
        {
            var grid = new MazeGrid(width, height);
            var cells = Enumerable.Range(0, width * height)
                .Select(i => new MazeCell(i / width % 2 == 0 ? i % width : width - 1 - i % width, i / width))
                .ToArray();
            for (int i = 1; i < cells.Length; i++) grid.Connect(cells[i], cells[i - 1]);
            grid.SetStart(cells.First());
            grid.SetEnd(cells.Last());
            Assert.AreEqual(cells.Length, _solver.GetOptimalLength(grid));
            CollectionAssert.AreEqual(cells, _solver.Solve(grid).GetOrElse(null));
        }

#if NET8_0_OR_GREATER
        [Test]
        public void QueryingPar_DoesNotAllocateAfterWarmup()
        {
            var grid = CreateAndGenerate(12, 12, new RecursiveBacktrackerAlgorithm());
            int par = _solver.GetOptimalLength(grid);
            int total = 0;
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) total += _solver.GetOptimalLength(grid);
            long allocated = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(par * 100, total);
            Assert.AreEqual(0, allocated);
        }
#endif

        [Test]
        public void Solve_LargerMaze_FindsPath()
        {
            var grid = CreateAndGenerate(10, 10, new RecursiveBacktrackerAlgorithm());
            var path = _solver.Solve(grid);
            Assert.IsTrue(path.IsSome);
        }
    }
}
