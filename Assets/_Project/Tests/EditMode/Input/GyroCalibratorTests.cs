using NUnit.Framework;
using Beatitude.Gameplay.Input;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Input
{
    /// <summary>
    /// Tests for the GyroCalibrator class.
    /// </summary>
    [TestFixture]
    public sealed class GyroCalibratorTests
    {
        [Test]
        public void NewCalibrator_IsNotCalibrated()
        {
            var calibrator = new GyroCalibrator();
            Assert.IsFalse(calibrator.IsCalibrated);
        }

        [Test]
        public void CalibrateImmediate_SetsIsCalibrated()
        {
            var calibrator = new GyroCalibrator();
            calibrator.CalibrateImmediate(Quaternion.Euler(10f, 0f, 5f));
            Assert.IsTrue(calibrator.IsCalibrated);
        }

        [Test]
        public void ApplyCalibration_UncalibratedReturnsRaw()
        {
            var calibrator = new GyroCalibrator();
            var raw = Quaternion.Euler(30f, 0f, 15f);
            var result = calibrator.ApplyCalibration(raw);
            // When not calibrated, should return raw
            Assert.AreEqual(raw.x, result.x, 0.001f);
            Assert.AreEqual(raw.y, result.y, 0.001f);
            Assert.AreEqual(raw.z, result.z, 0.001f);
            Assert.AreEqual(raw.w, result.w, 0.001f);
        }

        [Test]
        public void ApplyCalibration_IdentityReference_ReturnsInput()
        {
            var calibrator = new GyroCalibrator();
            calibrator.CalibrateImmediate(Quaternion.identity);
            var input = Quaternion.Euler(20f, 10f, 5f);
            var result = calibrator.ApplyCalibration(input);
            // Inverse(identity) * input == input
            Assert.AreEqual(input.x, result.x, 0.001f);
            Assert.AreEqual(input.y, result.y, 0.001f);
            Assert.AreEqual(input.z, result.z, 0.001f);
            Assert.AreEqual(input.w, result.w, 0.001f);
        }

        [Test]
        public void ApplyCalibration_SameAsReference_ReturnsIdentity()
        {
            var calibrator = new GyroCalibrator();
            var reference = Quaternion.Euler(15f, 30f, 0f);
            calibrator.CalibrateImmediate(reference);
            var result = calibrator.ApplyCalibration(reference);
            // Should be near identity
            Assert.AreEqual(0f, result.x, 0.01f);
            Assert.AreEqual(0f, result.y, 0.01f);
            Assert.AreEqual(0f, result.z, 0.01f);
            Assert.AreEqual(1f, Mathf.Abs(result.w), 0.01f);
        }

        [Test]
        public void Reset_ClearsCalibration()
        {
            var calibrator = new GyroCalibrator();
            calibrator.CalibrateImmediate(Quaternion.Euler(10f, 20f, 30f));
            Assert.IsTrue(calibrator.IsCalibrated);
            calibrator.Reset();
            Assert.IsFalse(calibrator.IsCalibrated);
        }

        [Test]
        public void StartCalibration_SetsIsCollecting()
        {
            var calibrator = new GyroCalibrator(5);
            calibrator.StartCalibration();
            Assert.IsTrue(calibrator.IsCollecting);
            Assert.IsFalse(calibrator.IsCalibrated);
        }

        [Test]
        public void AddCalibrationSample_ReturnsTrue_WhenEnoughSamples()
        {
            var calibrator = new GyroCalibrator(3);
            calibrator.StartCalibration();
            Assert.IsFalse(calibrator.AddCalibrationSample(Quaternion.identity));
            Assert.IsFalse(calibrator.AddCalibrationSample(Quaternion.identity));
            Assert.IsTrue(calibrator.AddCalibrationSample(Quaternion.identity));
        }

        [Test]
        public void FinishCalibration_AfterSamples_SetsIsCalibrated()
        {
            var calibrator = new GyroCalibrator(3);
            calibrator.StartCalibration();
            calibrator.AddCalibrationSample(Quaternion.identity);
            calibrator.AddCalibrationSample(Quaternion.identity);
            calibrator.AddCalibrationSample(Quaternion.identity);
            calibrator.FinishCalibration();
            Assert.IsTrue(calibrator.IsCalibrated);
            Assert.IsFalse(calibrator.IsCollecting);
        }

        [Test]
        public void CancelledRecalibrationRetainsTheLastReferenceAndRejectsEmptyReadings()
        {
            var calibrator = new GyroCalibrator(2);
            var original = new Quaternion(0, 1, 0, 0);
            calibrator.CalibrateImmediate(original);
            calibrator.StartCalibration();
            Assert.IsFalse(calibrator.AddCalibrationSample(default));
            Assert.AreEqual(0f, calibrator.Progress);
            calibrator.AddCalibrationSample(Quaternion.identity);
            calibrator.CancelSampling();
            Assert.IsFalse(calibrator.IsCollecting);
            Assert.IsTrue(calibrator.IsCalibrated);
            Assert.AreEqual(original, calibrator.ReferenceAttitude);
        }

        [Test]
        public void Progress_ReflectsCollectionState()
        {
            var calibrator = new GyroCalibrator(4);
            Assert.AreEqual(0f, calibrator.Progress, 0.001f);
            calibrator.StartCalibration();
            calibrator.AddCalibrationSample(Quaternion.identity);
            Assert.AreEqual(0.25f, calibrator.Progress, 0.001f);
            calibrator.AddCalibrationSample(Quaternion.identity);
            Assert.AreEqual(0.5f, calibrator.Progress, 0.001f);
        }
    }
}
