using Beatitude.Core.MazeGeneration;
using Beatitude.Core.MazeGeneration.Algorithms;
using Beatitude.Core.Utilities;
using NUnit.Framework;
using Light = Beatitude.Core.MazeGeneration.LanternField.Light;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    [TestFixture]
    public sealed class LanternFieldTests
    {
        [Test]
        public void RevealsAroundTheCornerButNotAcrossAClosedWall()
        {
            // The upper left cell is one cell away but five passages from the pearl.
            var maze = new MazeGrid(3, 2);
            var route = new[] { new MazeCell(0, 0), new MazeCell(1, 0), new MazeCell(2, 0),
                new MazeCell(2, 1), new MazeCell(1, 1), new MazeCell(0, 1) };
            for (int i = 1; i < route.Length; i++) maze.Connect(route[i - 1], route[i]);
            var field = new LanternField(maze);
            Assert.IsTrue(field.MoveTo(route[0]));
            Assert.IsFalse(field.MoveTo(route[0]));
            Assert.IsFalse(field.MoveTo(new MazeCell(-1, 0)));
            for (int i = 0; i <= 4; i++) Assert.AreEqual(Light.Lit, field[route[i]]);
            Assert.AreEqual(Light.Unknown, field[route[5]]);
            Assert.IsTrue(field.MoveTo(route[5]));
            Assert.AreEqual(Light.Remembered, field[route[0]]);
            Assert.AreEqual(Light.Lit, field[route[1]]);
            Assert.AreEqual(Light.Lit, field[route[5]]);
            Assert.AreEqual(Light.Unknown, new LanternField(maze)[route[5]]);
        }

        [Test]
        public void JumpRelightsTheLandingWithoutRevealingInterveningCells()
        {
            var maze = new MazeGrid(12, 1);
            for (int x = 0; x < 11; x++) maze.Connect(new MazeCell(x, 0), Direction.East);
            var field = new LanternField(maze);
            field.MoveTo(new MazeCell(0, 0));
            field.MoveTo(new MazeCell(11, 0));
            Assert.AreEqual(Light.Remembered, field[new MazeCell(4, 0)]);
            Assert.AreEqual(Light.Unknown, field[new MazeCell(5, 0)]);
            Assert.AreEqual(Light.Unknown, field[new MazeCell(6, 0)]);
            Assert.AreEqual(Light.Lit, field[new MazeCell(7, 0)]);
        }

        [TestCase(5, 0)]
        [TestCase(8, 203562789)]
        [TestCase(12, -7)]
        public void LightMatchesShortestPassagesAtEveryCell(int size, int seed)
        {
            var maze = new MazeGrid(size, size);
            new KruskalsAlgorithm().Generate(maze, new SeededRandom(seed));
            var field = new LanternField(maze);
            var solver = new MazeSolver();
            foreach (var origin in maze.GetAllCells())
            {
                field.MoveTo(origin);
                foreach (var target in maze.GetAllCells())
                {
                    var route = solver.SolveFrom(maze, origin, target).GetOrElse(null);
                    Assert.AreEqual(route.Count <= LanternField.Reach + 1, field[target] == Light.Lit);
                }
            }
        }

#if NET8_0_OR_GREATER
        [Test]
        public void ChangingCellsDoesNotAllocateAfterWarmup()
        {
            var maze = new MazeGrid(12, 12);
            new KruskalsAlgorithm().Generate(maze, new SeededRandom(37));
            var field = new LanternField(maze);
            field.MoveTo(new MazeCell(0, 0));
            field.MoveTo(new MazeCell(1, 1));
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) field.MoveTo(new MazeCell(i % 12, i / 12 % 12));
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(0, bytes);
        }
#endif
    }
}
