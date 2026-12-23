using NUnit.Framework;
using Beatitude.Gameplay.Input;
using Beatitude.Systems.Settings;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Input
{
    /// <summary>
    /// Tests for the SensorSmoothingFilter EMA implementation.
    /// </summary>
    [TestFixture]
    public sealed class SensorSmoothingFilterTests
    {
        [Test]
        public void ResumeRequiresFreshMotionAndStaleSamplesExpire()
        {
            var freshness = new MotionFreshness();
            freshness.Reset(5);
            Assert.IsFalse(freshness.Accept(5, 5.01));
            Assert.IsTrue(freshness.Accept(5.02, 5.03));
            Assert.IsFalse(freshness.Accept(5.02, 5.23));
            Assert.IsFalse(freshness.Accept(double.NaN, 5.23));
            freshness.Reset(5.23);
            Assert.IsFalse(freshness.Accept(5.23, 5.24));
        }

        // sin(10°), cos(10°) encode a 20° rotation without depending on a physical sensor.
        private const float Sin = .17364818f, Cos = .98480775f;

        [TestCase(1, 0, 0, 0, 1)]
        [TestCase(-1, 0, 0, 0, -1)]
        [TestCase(0, 1, 0, 1, 0)]
        [TestCase(0, -1, 0, -1, 0)]
        [TestCase(0, 0, 1, 0, 0)]
        [TestCase(0, 0, -1, 0, 0)]
        public void CalibratedTilt_UsesTheTwoScreenAxes(int x, int y, int z, int right, int up)
        {
            var calibrator = new GyroCalibrator();
            var neutral = new Quaternion(Sin, 0, 0, Cos);
            calibrator.CalibrateImmediate(neutral);
            var settings = new SensorSettings { MaxTiltAngleDegrees = 40, DeadZone = 0, ResponseCurveExponent = 1 };
            using var gyro = new GyroscopeInputProvider(calibrator, new SensorSmoothingFilter(), settings);
            var tilt = gyro.ProcessAttitudeSample(neutral * new Quaternion(x * Sin, y * Sin, z * Sin, Cos));
            Assert.AreEqual(right * .5f, tilt.x, .0001f);
            Assert.AreEqual(up * .5f, tilt.y, .0001f);
        }

        [TestCase(SteeringProfile.Classic, .39229f, .5f)]
        [TestCase(SteeringProfile.Precision, .25f, .25f)]
        [TestCase(SteeringProfile.ShortReach, .74018f, .74018f)]
        public void TiltResponseKeepsClassicMappingsAndMatchesBothSensorsForNewProfiles(
            SteeringProfile profile, float gyroHalf, float gravityHalf)
        {
            var settings = new SensorSettings
            {
                MaxTiltAngleDegrees = 40, DeadZone = 0,
                TiltProfile = profile, TouchProfile = SteeringProfile.ShortReach
            };
            var calibrator = new GyroCalibrator();
            calibrator.CalibrateImmediate(Quaternion.identity);
            using var gyro = new GyroscopeInputProvider(calibrator, new SensorSmoothingFilter(), settings);
            var tilt = gyro.ProcessAttitudeSample(new Quaternion(0, Sin, 0, Cos));
            Assert.AreEqual(gyroHalf, tilt.x, .001f);
            Assert.AreEqual(0f, tilt.y, .001f);

            var acceleration = new AccelerometerInputProvider(new SensorSmoothingFilter(), settings);
            float x = Mathf.Sin(40 * Mathf.Deg2Rad) * .5f;
            var sample = new Vector3(x, 0, -Mathf.Sqrt(1 - x * x));
            Assert.AreEqual(gravityHalf, acceleration.ProcessGravitySample(sample).x, .001f);
            Assert.AreEqual(Vector2.zero, acceleration.ProcessGravitySample(new Vector3(float.NaN, 0, 0)));
            settings.DeadZone = .1f;
            Assert.AreEqual(Vector2.zero, acceleration.ProcessGravitySample(new Vector3(.03f, 0, -1)));
        }

        [Test]
        public void RecenterAndInvalidSamples_ClearPreviousSteering()
        {
            var calibrator = new GyroCalibrator(2);
            var settings = new SensorSettings { Sensitivity = 2f };
            using var gyro = new GyroscopeInputProvider(calibrator, new SensorSmoothingFilter(.1f), settings);
            var angled = new Quaternion(Sin, 0, 0, Cos) * new Quaternion(0, Sin, 0, Cos);
            var diagonal = gyro.ProcessAttitudeSample(angled);
            Assert.AreEqual(1f, diagonal.magnitude, .0001f);
            Assert.Greater(diagonal.x, 0);
            Assert.Greater(diagonal.y, 0);

            calibrator.StartCalibration();
            calibrator.AddCalibrationSample(angled);
            calibrator.AddCalibrationSample(angled);
            calibrator.FinishCalibration();
            Assert.AreEqual(Vector2.zero, gyro.ProcessAttitudeSample(angled));
            Assert.Greater(gyro.ProcessAttitudeSample(Quaternion.identity).magnitude, 0);
            Assert.AreEqual(Vector2.zero, gyro.ProcessAttitudeSample(default));
            Assert.AreEqual(Vector2.zero, gyro.ProcessAttitudeSample(angled));
            Assert.AreEqual(Vector2.zero, gyro.ProcessAttitudeSample(new Quaternion(float.NaN, 0, 0, 1)));
            calibrator.Reset();
            Assert.AreEqual(Vector2.zero, gyro.ProcessAttitudeSample(Quaternion.identity));
        }

        [Test]
        public void Filter_FirstCall_ReturnsRawInput()
        {
            var filter = new SensorSmoothingFilter(0.5f);
            var result = filter.Filter(new Vector2(0.7f, 0.3f));
            Assert.AreEqual(0.7f, result.x, 0.001f);
            Assert.AreEqual(0.3f, result.y, 0.001f);
        }

        [Test]
        public void Filter_SecondCall_AppliesSmoothing()
        {
            var filter = new SensorSmoothingFilter(0.5f);
            filter.Filter(new Vector2(1f, 0f));  // first: initializes
            var result = filter.Filter(new Vector2(0f, 0f));  // second: smoothed
            // EMA: 0.5 * 0 + 0.5 * 1 = 0.5
            Assert.AreEqual(0.5f, result.x, 0.001f);
            Assert.AreEqual(0f, result.y, 0.001f);
        }

        [Test]
        public void Filter_HighAlpha_MoreResponsive()
        {
            var filter = new SensorSmoothingFilter(0.9f);
            filter.Filter(new Vector2(1f, 0f));
            var result = filter.Filter(new Vector2(0f, 0f));
            // EMA: 0.9 * 0 + 0.1 * 1 = 0.1
            Assert.AreEqual(0.1f, result.x, 0.001f);
        }

        [Test]
        public void Filter_LowAlpha_MoreSmooth()
        {
            var filter = new SensorSmoothingFilter(0.1f);
            filter.Filter(new Vector2(1f, 0f));
            var result = filter.Filter(new Vector2(0f, 0f));
            // EMA: 0.1 * 0 + 0.9 * 1 = 0.9
            Assert.AreEqual(0.9f, result.x, 0.001f);
        }

        [Test]
        public void Filter_ConstantInput_ConvergesToInput()
        {
            var filter = new SensorSmoothingFilter(0.3f);
            var target = new Vector2(0.5f, -0.5f);
            Vector2 result = Vector2.zero;
            for (int i = 0; i < 100; i++)
            {
                result = filter.Filter(target);
            }
            Assert.AreEqual(target.x, result.x, 0.01f);
            Assert.AreEqual(target.y, result.y, 0.01f);
        }

        [Test]
        public void Reset_ClearsState()
        {
            var filter = new SensorSmoothingFilter(0.5f);
            filter.Filter(new Vector2(1f, 1f));
            filter.Filter(new Vector2(0.5f, 0.5f));
            filter.Reset();

            // After reset, next call should return raw input again
            var result = filter.Filter(new Vector2(0.2f, 0.3f));
            Assert.AreEqual(0.2f, result.x, 0.001f);
            Assert.AreEqual(0.3f, result.y, 0.001f);
        }

        [Test]
        public void SetAlpha_ClampsToZeroOne()
        {
            var filter = new SensorSmoothingFilter();
            filter.SetAlpha(1.5f);
            Assert.AreEqual(1f, filter.Alpha, 0.001f);
            filter.SetAlpha(-0.5f);
            Assert.AreEqual(0f, filter.Alpha, 0.001f);
        }

        [Test]
        public void Constructor_DefaultAlpha_Is035()
        {
            var filter = new SensorSmoothingFilter();
            Assert.AreEqual(0.35f, filter.Alpha, 0.001f);
        }
    }
}
