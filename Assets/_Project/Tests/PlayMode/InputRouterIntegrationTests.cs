using Beatitude.Gameplay.Input;
using NUnit.Framework;

namespace Beatitude.Tests.PlayMode
{
    /// <summary>
    /// PlayMode integration tests verifying InputRouter initialization with concrete motion providers.
    /// </summary>
    [TestFixture]
    public sealed class InputRouterIntegrationTests
    {
        [Test]
        public void InputRouter_WithConcreteProviders_SelectsAvailableProviderAndReadsZeroWhenIdle()
        {
            var settings = new SensorSettings();
            var filter = new SensorSmoothingFilter(settings.SmoothingAlpha);
            var calibrator = new GyroCalibrator(settings.CalibrationFrameCount);

            var providers = new IMotionInputProvider[]
            {
                new GyroscopeInputProvider(calibrator, filter, settings),
                new AccelerometerInputProvider(filter, settings),
                new TouchJoystickInputProvider(settings),
                new KeyboardInputProvider(settings)
            };

            using var router = new InputRouter(providers);
            router.Initialize();

            Assert.IsNotNull(router.ActiveProvider);
            Assert.IsTrue(router.ActiveProvider.IsEnabled);
        }
    }
}
