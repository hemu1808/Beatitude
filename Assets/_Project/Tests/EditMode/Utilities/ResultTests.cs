using NUnit.Framework;
using Beatitude.Core.Utilities;
using System;

namespace Beatitude.Tests.EditMode.Utilities
{
    [TestFixture]
    public class ResultTests
    {
        [Test]
        public void Ok_HasValue()
        {
            var result = Result<int, string>.Ok(42);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsFalse(result.IsFailure);
            Assert.AreEqual(42, result.Value);
            Assert.Throws<InvalidOperationException>(() => _ = result.Error);
        }

        [Test]
        public void Fail_HasError()
        {
            var result = Result<int, string>.Fail("Error");
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.IsFailure);
            Assert.AreEqual("Error", result.Error);
            Assert.Throws<InvalidOperationException>(() => _ = result.Value);
        }

        [Test]
        public void Ok_MapTransformsValue()
        {
            var result = Result<int, string>.Ok(21);
            var mapped = result.Map(x => x * 2);
            Assert.IsTrue(mapped.IsSuccess);
            Assert.AreEqual(42, mapped.Value);
        }

        [Test]
        public void Fail_MapPreservesError()
        {
            var result = Result<int, string>.Fail("Error");
            var mapped = result.Map(x => x * 2);
            Assert.IsTrue(mapped.IsFailure);
            Assert.AreEqual("Error", mapped.Error);
        }

        [Test]
        public void Bind_ChainsOnSuccess()
        {
            var result = Result<int, string>.Ok(21);
            var bound = result.Bind(x => Result<int, string>.Ok(x * 2));
            Assert.IsTrue(bound.IsSuccess);
            Assert.AreEqual(42, bound.Value);
        }

        [Test]
        public void Bind_ShortCircuitsOnFailure()
        {
            var result = Result<int, string>.Fail("Error1");
            var bound = result.Bind(x => Result<int, string>.Ok(x * 2));
            Assert.IsTrue(bound.IsFailure);
            Assert.AreEqual("Error1", bound.Error);
        }

        [Test]
        public void Match_CallsOnSuccess()
        {
            var result = Result<int, string>.Ok(42);
            var matchResult = result.Match(
                v => $"Success: {v}",
                e => $"Failure: {e}");
            Assert.AreEqual("Success: 42", matchResult);
        }

        [Test]
        public void Match_CallsOnFailure()
        {
            var result = Result<int, string>.Fail("Oops");
            var matchResult = result.Match(
                v => $"Success: {v}",
                e => $"Failure: {e}");
            Assert.AreEqual("Failure: Oops", matchResult);
        }

        [Test]
        public void ImplicitConversion_FromValue()
        {
            Result<int, string> result = 42;
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(42, result.Value);
        }

        [Test]
        public void ImplicitConversion_FromError()
        {
            Result<int, string> result = "Error";
            Assert.IsTrue(result.IsFailure);
            Assert.AreEqual("Error", result.Error);
        }
    }
}
