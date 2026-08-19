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
        public void Solve_LargerMaze_FindsPath()
        {
            var grid = CreateAndGenerate(10, 10, new RecursiveBacktrackerAlgorithm());
            var path = _solver.Solve(grid);
            Assert.IsTrue(path.IsSome);
        }
    }
}
