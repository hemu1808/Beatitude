using NUnit.Framework;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;
using System.Linq;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    /// <summary>
    /// Tests for the MazeDifficultyAnalyzer class.
    /// </summary>
    [TestFixture]
    public sealed class MazeDifficultyAnalyzerTests
    {
        private readonly MazeSolver _solver = new MazeSolver();
        private MazeDifficultyAnalyzer _analyzer;

        [SetUp]
        public void SetUp()
        {
            _analyzer = new MazeDifficultyAnalyzer(_solver);
        }

        private static MazeGrid CreateAndGenerate(int width, int height, IMazeAlgorithm algo, int seed = 42)
        {
            var grid = new MazeGrid(width, height);
            grid.SetStart(0, 0);
            grid.SetEnd(width - 1, height - 1);
            algo.Generate(grid, new SeededRandom(seed));
            return grid;
        }

        [Test]
        public void Analyze_UsesNearestSolutionCellAndIgnoresUnreachableDepth()
        {
            var grid = new MazeGrid(5, 4);
            grid.SetStart(0, 0);
            grid.SetEnd(4, 0);
            for (int x = 0; x < 4; x++) grid.Connect(new MazeCell(x, 0), Direction.East);
            grid.Connect(new MazeCell(0, 0), Direction.North);
            grid.Connect(new MazeCell(1, 0), Direction.North);
            grid.Connect(new MazeCell(0, 1), Direction.East);
            grid.Connect(new MazeCell(1, 1), Direction.North);
            grid.Connect(new MazeCell(1, 2), Direction.East);
            // A disconnected corridor contributes two more leaves.
            grid.Connect(new MazeCell(3, 3), Direction.East);
            var metrics = _analyzer.Analyze(grid);
            Assert.AreEqual(5, metrics.OptimalPathLength);
            Assert.AreEqual(3, metrics.LongestDeadEndDepth);
            Assert.AreEqual(4, metrics.DeadEndCount);
            Assert.AreEqual(2, metrics.JunctionCount);
            Assert.AreEqual(1f, metrics.BranchingFactor);

            grid.SetEnd(4, 3);
            var unreachable = _analyzer.Analyze(grid);
            Assert.AreEqual(0, unreachable.OptimalPathLength);
            Assert.AreEqual(0, unreachable.LongestDeadEndDepth);
            Assert.AreEqual(metrics.DeadEndCount, unreachable.DeadEndCount);
        }

        [Test]
        public void Analyze_SmallMaze_ReturnsValidMetrics()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var metrics = _analyzer.Analyze(grid);

            Assert.GreaterOrEqual(metrics.NormalizedScore, 0f);
            Assert.LessOrEqual(metrics.NormalizedScore, 1f);
        }

        [Test]
        public void Analyze_DeadEndCount_MatchesManualCount()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var metrics = _analyzer.Analyze(grid);

            int manualDeadEnds = grid.GetAllCells()
                .Count(c => grid.GetConnectedNeighbors(c).Count == 1);

            Assert.AreEqual(manualDeadEnds, metrics.DeadEndCount);
        }

        [Test]
        public void Analyze_JunctionCount_MatchesManualCount()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var metrics = _analyzer.Analyze(grid);

            int manualJunctions = grid.GetAllCells()
                .Count(c => grid.GetConnectedNeighbors(c).Count >= 3);

            Assert.AreEqual(manualJunctions, metrics.JunctionCount);
        }

        [Test]
        public void Analyze_OptimalPathLength_MatchesSolver()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var metrics = _analyzer.Analyze(grid);

            var expectedLength = _solver.GetOptimalLength(grid);

            Assert.AreEqual(expectedLength, metrics.OptimalPathLength);
        }

        [Test]
        public void Analyze_LargerMaze_ScoreInRange()
        {
            var grid = CreateAndGenerate(10, 10, new RecursiveBacktrackerAlgorithm());
            var metrics = _analyzer.Analyze(grid);

            Assert.GreaterOrEqual(metrics.NormalizedScore, 0f);
            Assert.LessOrEqual(metrics.NormalizedScore, 1f);
        }

        [Test]
        public void Analyze_BranchingFactor_IsPositive()
        {
            var grid = CreateAndGenerate(5, 5, new RecursiveBacktrackerAlgorithm());
            var metrics = _analyzer.Analyze(grid);

            Assert.GreaterOrEqual(metrics.BranchingFactor, 0f);
        }

        [Test]
        public void Analyze_DifferentAlgorithms_ProduceDifferentMetrics()
        {
            var grid1 = CreateAndGenerate(10, 10, new RecursiveBacktrackerAlgorithm(), 42);
            var grid2 = CreateAndGenerate(10, 10, new PrimsAlgorithm(), 42);

            var metrics1 = _analyzer.Analyze(grid1);
            var metrics2 = _analyzer.Analyze(grid2);

            // Different algorithms produce structurally different mazes,
            // so at least the dead end counts or junction counts should differ.
            Assert.IsTrue(
                metrics1.DeadEndCount != metrics2.DeadEndCount ||
                metrics1.JunctionCount != metrics2.JunctionCount ||
                metrics1.OptimalPathLength != metrics2.OptimalPathLength,
                "Different algorithms should produce structurally different mazes");
        }
    }
}
