using NUnit.Framework;
using Beatitude.Core.Utilities;

namespace Beatitude.Tests.EditMode.Utilities
{
    [TestFixture]
    public class DirectionTests
    {
        [Test]
        public void Opposite_NorthReturnsSouth()
        {
            Assert.AreEqual(Direction.South, Direction.North.Opposite());
            Assert.AreEqual(Direction.West, Direction.East.Opposite());
        }

        [Test]
        public void Opposite_IsInvolution()
        {
            foreach (var d in DirectionExtensions.All())
            {
                Assert.AreEqual(d, d.Opposite().Opposite());
            }
        }

        [Test]
        public void ToVector_AllDirections()
        {
            Assert.AreEqual(Int2.Up, Direction.North.ToVector());
            Assert.AreEqual(Int2.Down, Direction.South.ToVector());
            Assert.AreEqual(Int2.Right, Direction.East.ToVector());
            Assert.AreEqual(Int2.Left, Direction.West.ToVector());
        }

        [Test]
        public void All_ReturnsFourDirections()
        {
            var all = DirectionExtensions.All();
            Assert.AreEqual(4, all.Length);
            CollectionAssert.Contains(all, Direction.North);
            CollectionAssert.Contains(all, Direction.South);
            CollectionAssert.Contains(all, Direction.East);
            CollectionAssert.Contains(all, Direction.West);
        }

        [Test]
        public void TurnLeft_NorthReturnsWest()
        {
            Assert.AreEqual(Direction.West, Direction.North.TurnLeft());
            Assert.AreEqual(Direction.South, Direction.West.TurnLeft());
        }

        [Test]
        public void TurnRight_NorthReturnsEast()
        {
            Assert.AreEqual(Direction.East, Direction.North.TurnRight());
            Assert.AreEqual(Direction.South, Direction.East.TurnRight());
        }

        [Test]
        public void Int2_AdditionAndSubtraction()
        {
            var a = new Int2(1, 2);
            var b = new Int2(3, 4);
            Assert.AreEqual(new Int2(4, 6), a + b);
            Assert.AreEqual(new Int2(-2, -2), a - b);
        }

        [Test]
        public void Int2_Equality()
        {
            var a = new Int2(1, 2);
            var b = new Int2(1, 2);
            var c = new Int2(2, 1);
            Assert.AreEqual(a, b);
            Assert.AreNotEqual(a, c);
            Assert.IsTrue(a == b);
            Assert.IsTrue(a != c);
        }
    }
}
