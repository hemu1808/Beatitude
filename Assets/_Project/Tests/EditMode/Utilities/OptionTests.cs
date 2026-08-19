using NUnit.Framework;
using Beatitude.Core.Utilities;
using System;

namespace Beatitude.Tests.EditMode.Utilities
{
    [TestFixture]
    public class OptionTests
    {
        [Test]
        public void Some_HasValue()
        {
            var opt = Option<int>.Some(42);
            Assert.IsTrue(opt.IsSome);
            Assert.IsFalse(opt.IsNone);
        }

        [Test]
        public void None_HasNoValue()
        {
            var opt = Option<int>.None;
            Assert.IsFalse(opt.IsSome);
            Assert.IsTrue(opt.IsNone);
        }

        [Test]
        public void Map_TransformsValue()
        {
            var opt = Option<int>.Some(21).Map(x => x * 2);
            Assert.IsTrue(opt.IsSome);
            Assert.AreEqual(42, opt.GetOrElse(0));
        }

        [Test]
        public void Map_NoneRemainsNone()
        {
            var opt = Option<int>.None.Map(x => x * 2);
            Assert.IsTrue(opt.IsNone);
        }

        [Test]
        public void Bind_ChainsOnSome()
        {
            var opt = Option<int>.Some(21).Bind(x => Option<int>.Some(x * 2));
            Assert.IsTrue(opt.IsSome);
            Assert.AreEqual(42, opt.GetOrElse(0));
        }

        [Test]
        public void Bind_NoneRemainsNone()
        {
            var opt = Option<int>.None.Bind(x => Option<int>.Some(x * 2));
            Assert.IsTrue(opt.IsNone);
        }

        [Test]
        public void GetOrElse_ReturnsValue()
        {
            var opt = Option<int>.Some(42);
            Assert.AreEqual(42, opt.GetOrElse(0));
            Assert.AreEqual(42, opt.GetOrElse(() => 0));
        }

        [Test]
        public void GetOrElse_ReturnsDefault()
        {
            var opt = Option<int>.None;
            Assert.AreEqual(0, opt.GetOrElse(0));
            Assert.AreEqual(99, opt.GetOrElse(() => 99));
        }

        [Test]
        public void Match_CallsOnSome()
        {
            var opt = Option<int>.Some(42);
            var res = opt.Match(v => $"Val: {v}", () => "Empty");
            Assert.AreEqual("Val: 42", res);
        }

        [Test]
        public void Match_CallsOnNone()
        {
            var opt = Option<int>.None;
            var res = opt.Match(v => $"Val: {v}", () => "Empty");
            Assert.AreEqual("Empty", res);
        }

        [Test]
        public void Equality_SomeEqualsSome()
        {
            var opt1 = Option<int>.Some(42);
            var opt2 = Option<int>.Some(42);
            Assert.AreEqual(opt1, opt2);
            Assert.IsTrue(opt1 == opt2);
        }

        [Test]
        public void Equality_NoneEqualsNone()
        {
            var opt1 = Option<int>.None;
            var opt2 = Option<int>.None;
            Assert.AreEqual(opt1, opt2);
            Assert.IsTrue(opt1 == opt2);
        }
    }
}
