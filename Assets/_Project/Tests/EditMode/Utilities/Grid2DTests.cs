using NUnit.Framework;
using Beatitude.Core.Utilities;
using System;
using System.Collections.Generic;

namespace Beatitude.Tests.EditMode.Utilities
{
    [TestFixture]
    public class Grid2DTests
    {
        [Test]
        public void NewGrid_DefaultValues()
        {
            var grid = new Grid2D<int>(10, 10);
            Assert.AreEqual(10, grid.Width);
            Assert.AreEqual(10, grid.Height);
            Assert.AreEqual(0, grid[5, 5]);
        }

        [Test]
        public void SetAndGet_ReturnsValue()
        {
            var grid = new Grid2D<string>(5, 5);
            grid[2, 3] = "Hello";
            Assert.AreEqual("Hello", grid[2, 3]);
        }

        [Test]
        public void OutOfBounds_ThrowsException()
        {
            var grid = new Grid2D<int>(5, 5);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = grid[-1, 0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = grid[0, 5]);
            Assert.Throws<ArgumentOutOfRangeException>(() => grid[5, 0] = 1);
        }

        [Test]
        public void TryGet_InBoundsReturnsSome()
        {
            var grid = new Grid2D<int>(2, 2);
            grid[1, 1] = 42;
            var opt = grid.TryGet(1, 1);
            Assert.IsTrue(opt.IsSome);
            Assert.AreEqual(42, opt.GetOrElse(0));
        }

        [Test]
        public void TryGet_OutOfBoundsReturnsNone()
        {
            var grid = new Grid2D<int>(2, 2);
            var opt = grid.TryGet(2, 2);
            Assert.IsTrue(opt.IsNone);
        }

        [Test]
        public void ForEach_VisitsAllCells()
        {
            var grid = new Grid2D<int>(3, 3);
            grid.Fill(1);
            int sum = 0;
            grid.ForEach((x, y, val) => sum += val);
            Assert.AreEqual(9, sum);
        }
    }
}
