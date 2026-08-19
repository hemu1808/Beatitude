using NUnit.Framework;
using Beatitude.Core.Utilities;
using System.Collections.Generic;

namespace Beatitude.Tests.EditMode.Utilities
{
    [TestFixture]
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_SameSequence()
        {
            var rng1 = new SeededRandom(12345);
            var rng2 = new SeededRandom(12345);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(rng1.NextInt(), rng2.NextInt());
            }
        }

        [Test]
        public void DifferentSeeds_DifferentSequence()
        {
            var rng1 = new SeededRandom(12345);
            var rng2 = new SeededRandom(54321);

            bool diffFound = false;
            for (int i = 0; i < 100; i++)
            {
                if (rng1.NextInt() != rng2.NextInt())
                {
                    diffFound = true;
                    break;
                }
            }
            Assert.IsTrue(diffFound);
        }

        [Test]
        public void NextInt_WithinRange()
        {
            var rng = new SeededRandom(42);
            for (int i = 0; i < 1000; i++)
            {
                int val = rng.NextInt(10, 20);
                Assert.IsTrue(val >= 10 && val < 20);
            }
        }

        [Test]
        public void NextFloat_ZeroToOne()
        {
            var rng = new SeededRandom(42);
            for (int i = 0; i < 1000; i++)
            {
                float val = rng.NextFloat();
                Assert.IsTrue(val >= 0f && val < 1f);
            }
        }

        [Test]
        public void Shuffle_PreservesElements()
        {
            var rng = new SeededRandom(42);
            var list = new List<int> { 1, 2, 3, 4, 5 };
            rng.Shuffle(list);

            Assert.AreEqual(5, list.Count);
            CollectionAssert.Contains(list, 1);
            CollectionAssert.Contains(list, 2);
            CollectionAssert.Contains(list, 3);
            CollectionAssert.Contains(list, 4);
            CollectionAssert.Contains(list, 5);
        }

        [Test]
        public void Fork_ProducesIndependentStream()
        {
            var rng = new SeededRandom(42);
            var forked = rng.Fork();
            
            // Just verifying that fork produces something that behaves like an RNG
            Assert.DoesNotThrow(() => forked.NextInt());
            Assert.AreNotEqual(rng.Seed, forked.Seed);
        }
    }
}
