using NUnit.Framework;
using Beatitude.Core.MazeGeneration;
using Beatitude.Core.Utilities;
using System;
using System.Linq;

namespace Beatitude.Tests.EditMode.MazeGeneration
{
    /// <summary>
    /// Tests for the MazeGrid class.
    /// </summary>
    [TestFixture]
    public sealed class MazeGridTests
    {
        [Test]
        public void NewGrid_HasCorrectDimensions()
        {
            var grid = new MazeGrid(5, 5);
            Assert.AreEqual(5, grid.Width);
            Assert.AreEqual(5, grid.Height);
        }

        [Test]
        public void NewGrid_HasNoConnections()
        {
            var grid = new MazeGrid(5, 5);
            Assert.AreEqual(0, grid.ConnectionCount);
        }

        [Test]
        public void NewGrid_HasCorrectCellCount()
        {
            var grid = new MazeGrid(5, 5);
            Assert.AreEqual(25, grid.CellCount);
        }

        [Test]
        public void GetCell_ValidCoords_ReturnsSome()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(2, 2);
            Assert.IsTrue(cell.IsSome);
        }

        [Test]
        public void GetCell_OutOfBounds_ReturnsNone()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(5, 5);
            Assert.IsTrue(cell.IsNone);
        }

        [Test]
        public void Connect_AdjacentCells_CreatesPassage()
        {
            var grid = new MazeGrid(5, 5);
            var cell1 = grid.GetCell(0, 0).GetOrElse(default);
            var cell2 = grid.GetCell(1, 0).GetOrElse(default);
            grid.Connect(cell1, cell2);
            Assert.IsTrue(grid.IsConnected(cell1, cell2));
            Assert.IsTrue(grid.IsConnected(cell2, cell1));
        }

        [Test]
        public void Connect_Direction_CreatesPassage()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(0, 0).GetOrElse(default);
            grid.Connect(cell, Direction.East);
            var cell2 = grid.GetCell(1, 0).GetOrElse(default);
            Assert.IsTrue(grid.IsConnected(cell, cell2));
            Assert.IsTrue(grid.IsConnected(cell2, cell));
        }

        [Test]
        public void Connect_NonAdjacentCells_ThrowsArgumentException()
        {
            var grid = new MazeGrid(5, 5);
            var cell1 = grid.GetCell(0, 0).GetOrElse(default);
            var cell2 = grid.GetCell(2, 2).GetOrElse(default);
            Assert.Throws<ArgumentException>(() => grid.Connect(cell1, cell2));
        }

        [Test]
        public void Connect_OutOfBoundsDirection_ThrowsArgumentOutOfRangeException()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(0, 0).GetOrElse(default);
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Connect(cell, Direction.West));
        }

        [Test]
        public void IsConnected_NoConnection_ReturnsFalse()
        {
            var grid = new MazeGrid(5, 5);
            var cell1 = grid.GetCell(0, 0).GetOrElse(default);
            var cell2 = grid.GetCell(1, 0).GetOrElse(default);
            Assert.IsFalse(grid.IsConnected(cell1, cell2));
        }

        [Test]
        public void GetConnectedNeighbors_ReturnsOnlyConnectedCells()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(0, 0).GetOrElse(default);
            grid.Connect(cell, Direction.East);
            var connected = grid.GetConnectedNeighbors(cell);
            Assert.AreEqual(1, connected.Count);
            Assert.AreEqual(new MazeCell(1, 0), connected[0].neighbor);
        }

        [Test]
        public void GetAllNeighbors_CornerCell_ReturnsTwoNeighbors()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(0, 0).GetOrElse(default);
            var neighbors = grid.GetAllNeighbors(cell);
            Assert.AreEqual(2, neighbors.Count);
        }

        [Test]
        public void GetAllNeighbors_EdgeCell_ReturnsThreeNeighbors()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(1, 0).GetOrElse(default);
            var neighbors = grid.GetAllNeighbors(cell);
            Assert.AreEqual(3, neighbors.Count);
        }

        [Test]
        public void GetAllNeighbors_CenterCell_ReturnsFourNeighbors()
        {
            var grid = new MazeGrid(5, 5);
            var cell = grid.GetCell(1, 1).GetOrElse(default);
            var neighbors = grid.GetAllNeighbors(cell);
            Assert.AreEqual(4, neighbors.Count);
        }

        [Test]
        public void SetStart_ValidCell_SetsStartCell()
        {
            var grid = new MazeGrid(5, 5);
            grid.SetStart(1, 1);
            Assert.IsTrue(grid.StartCell.IsSome);
            var start = grid.StartCell.GetOrElse(default);
            Assert.AreEqual(1, start.X);
            Assert.AreEqual(1, start.Y);
        }

        [Test]
        public void SetEnd_ValidCell_SetsEndCell()
        {
            var grid = new MazeGrid(5, 5);
            grid.SetEnd(2, 2);
            Assert.IsTrue(grid.EndCell.IsSome);
            var end = grid.EndCell.GetOrElse(default);
            Assert.AreEqual(2, end.X);
            Assert.AreEqual(2, end.Y);
        }

        [Test]
        public void GetAllCells_ReturnsAllCells()
        {
            var grid = new MazeGrid(5, 5);
            Assert.AreEqual(25, grid.GetAllCells().Count());
        }

        [Test]
        public void Constructor_ZeroOrNegativeWidth_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MazeGrid(0, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MazeGrid(-1, 5));
        }

        [Test]
        public void Constructor_ZeroOrNegativeHeight_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MazeGrid(5, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MazeGrid(5, -1));
        }
    }
}
