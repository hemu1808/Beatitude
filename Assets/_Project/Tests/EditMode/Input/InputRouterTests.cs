using System.Threading.Tasks;
using Beatitude.Gameplay.Input;
using Beatitude.Infrastructure.Events;
using Beatitude.Infrastructure.Stubs;
using MessagePipe;
using Beatitude.Systems.Settings;
using NUnit.Framework;
using UnityEngine;

namespace Beatitude.Tests.EditMode.Input
{
    /// <summary>
    /// Unit tests for InputRouter provider prioritization, fallback, and settings integration.
    /// </summary>
    [TestFixture]
    public sealed class InputRouterTests
    {
        [TestCase(SteeringProfile.Classic, .5f)]
        [TestCase(SteeringProfile.Precision, .25f)]
        [TestCase(SteeringProfile.ShortReach, .74018f)]
        public void TouchResponsePreservesHeadingAndReachesTheSameLimit(SteeringProfile profile, float half)
        {
            var settings = new SensorSettings { TouchProfile = profile, TiltProfile = SteeringProfile.Precision };
            var touch = new TouchJoystickInputProvider(settings);
            touch.Enable();
            Assert.IsTrue(touch.BeginDrag(1, Vector2.zero, 160));
            var heading = new Vector2(.6f, .8f);
            touch.MoveDrag(1, heading * 40);
            Assert.AreEqual(half, touch.GetTiltVector().magnitude, .001f);
            Assert.AreEqual(heading.x, touch.GetTiltVector().normalized.x, .0001f);
            Assert.AreEqual(heading.y, touch.GetTiltVector().normalized.y, .0001f);
            touch.MoveDrag(1, heading * 48);
            if (profile == SteeringProfile.ShortReach) Assert.AreEqual(1f, touch.GetTiltVector().magnitude, .0001f);
            else Assert.Less(touch.GetTiltVector().magnitude, .99f);
            touch.MoveDrag(1, heading * 80);
            Assert.AreEqual(1f, touch.GetTiltVector().magnitude, .0001f);
            touch.MoveDrag(1, Vector2.zero);
            Assert.AreEqual(Vector2.zero, touch.GetTiltVector());
        }

        [Test]
        public void BoardDrag_RejectsOtherPointersAndClearsSteeringOnInterruption()
        {
            var touch = new TouchJoystickInputProvider(new SensorSettings { Sensitivity = 2 });
            Assert.IsFalse(touch.BeginDrag(1, Vector2.zero, 0));
            touch.Enable();
            touch.MoveDrag(1, Vector2.right * 100);
            Assert.AreEqual(Vector2.zero, touch.GetTiltVector());

            Assert.IsTrue(touch.BeginDrag(2, Vector2.zero, 160));
            Assert.IsFalse(touch.BeginDrag(3, Vector2.left, 160));
            touch.MoveDrag(3, Vector2.right * 100);
            Assert.AreEqual(Vector2.zero, touch.GetTiltVector());
            touch.MoveDrag(2, new Vector2(60, 80));
            Assert.AreEqual(.6f, touch.GetTiltVector().x, .0001f);
            Assert.AreEqual(.8f, touch.GetTiltVector().y, .0001f);

            touch.CancelDrag();
            touch.MoveDrag(2, Vector2.one);
            Assert.AreEqual(Vector2.zero, touch.GetTiltVector());
            Assert.IsTrue(touch.BeginDrag(4, Vector2.zero, 160));
            touch.MoveDrag(4, Vector2.up * 40);
            touch.Disable();
            Assert.IsFalse(touch.IsDragging);
            Assert.AreEqual(Vector2.zero, touch.GetTiltVector());
        }

        private sealed class FakeMotionInputProvider : IMotionInputProvider
        {
            public FakeMotionInputProvider(string displayName, int priority, bool isAvailable, Vector2 tilt)
            {
                DisplayName = displayName;
                Priority = priority;
                IsAvailable = isAvailable;
                _tilt = tilt;
            }

            private readonly Vector2 _tilt;
            public bool IsAvailable { get; set; }
            public string DisplayName { get; }
            public int Priority { get; }
            public bool IsEnabled { get; private set; }

            public Vector2 GetTiltVector() => IsEnabled ? _tilt : Vector2.zero;
            public void Enable() => IsEnabled = true;
            public void Disable() => IsEnabled = false;
        }

        private sealed class FakeSettingsService : ISettingsService
        {
            public float MasterVolume { get; set; } = 1f;
            public float MusicVolume { get; set; } = 1f;
            public float SfxVolume { get; set; } = 1f;
            public bool HapticsEnabled { get; set; } = true;
            public bool ReducedMotion { get; set; }
            public string InputMode { get; set; } = string.Empty;
            public float GyroSensitivity { get; set; } = 1f;
            public Task LoadAsync() => Task.CompletedTask;
            public Task SaveAsync() => Task.CompletedTask;
        }

        [Test]
        public void Initialize_SelectsHighestPriorityAvailableProvider()
        {
            var gyro = new FakeMotionInputProvider("Gyroscope", 100, isAvailable: false, new Vector2(1f, 0f));
            var accel = new FakeMotionInputProvider("Accelerometer", 75, isAvailable: true, new Vector2(0.5f, 0.5f));
            var touch = new FakeMotionInputProvider("Touch Joystick", 50, isAvailable: true, new Vector2(0f, 1f));

            using var router = new InputRouter(new IMotionInputProvider[] { touch, gyro, accel });
            router.Initialize();

            Assert.AreEqual("Accelerometer", router.ActiveProviderName);
            Assert.IsTrue(accel.IsEnabled);
            Assert.IsFalse(touch.IsEnabled);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), router.GetTiltVector());
        }

        [Test]
        public void Sensitivity_AppliesAtInitializationAndOnLiveSettingsChanges()
        {
            var services = new BuiltinContainerBuilder().AddMessagePipe().AddMessageBroker<SettingsChangedEvent>().BuildServiceProvider();
            var publisher = (IPublisher<SettingsChangedEvent>)services.GetService(typeof(IPublisher<SettingsChangedEvent>));
            var subscriber = (ISubscriber<SettingsChangedEvent>)services.GetService(typeof(ISubscriber<SettingsChangedEvent>));
            var settings = new SettingsService(new StubSaveService(), publisher);
            settings.GyroSensitivity = 1.6f;
            var sensor = new SensorSettings();
            using var router = new InputRouter(new IMotionInputProvider[0], settings, subscriber, sensor);

            router.Initialize();
            Assert.AreEqual(1.6f, sensor.Sensitivity, 0.001f);
            settings.GyroSensitivity = 0.1f;
            Assert.AreEqual(0.3f, sensor.Sensitivity, 0.001f);
            router.Dispose();
            settings.GyroSensitivity = 1f;
            Assert.AreEqual(0.3f, sensor.Sensitivity, 0.001f);
        }

        [Test]
        public void Initialize_RespectsPreferredProviderFromSettings()
        {
            var gyro = new FakeMotionInputProvider("Gyroscope", 100, isAvailable: true, new Vector2(1f, 0f));
            var touch = new FakeMotionInputProvider("Touch Joystick", 50, isAvailable: true, new Vector2(0f, 1f));
            var settings = new FakeSettingsService { InputMode = "Touch Joystick" };

            using var router = new InputRouter(new IMotionInputProvider[] { gyro, touch }, settings);
            router.Initialize();

            Assert.AreEqual("Touch Joystick", router.ActiveProviderName);
            Assert.IsTrue(touch.IsEnabled);
            Assert.IsFalse(gyro.IsEnabled);
        }

        [Test]
        public void SwitchTo_DisablesPreviousAndEnablesNewProvider()
        {
            var gyro = new FakeMotionInputProvider("Gyroscope", 100, isAvailable: true, new Vector2(1f, 0f));
            var touch = new FakeMotionInputProvider("Touch Joystick", 50, isAvailable: true, new Vector2(0f, 1f));

            using var router = new InputRouter(new IMotionInputProvider[] { gyro, touch });
            router.Initialize();
            Assert.IsTrue(gyro.IsEnabled);

            bool switched = router.SwitchTo("Touch Joystick");

            Assert.IsTrue(switched);
            Assert.IsFalse(gyro.IsEnabled);
            Assert.IsTrue(touch.IsEnabled);
            Assert.AreEqual("Touch Joystick", router.ActiveProviderName);
        }

        [Test]
        public void SwitchToFallback_SelectsNextHighestAvailableProvider()
        {
            var gyro = new FakeMotionInputProvider("Gyroscope", 100, isAvailable: true, Vector2.right);
            var touch = new FakeMotionInputProvider("Touch Joystick", 50, isAvailable: true, Vector2.up);

            using var router = new InputRouter(new IMotionInputProvider[] { gyro, touch });
            router.Initialize();

            router.SwitchToFallback();

            Assert.AreEqual("Touch Joystick", router.ActiveProviderName);
            Assert.IsFalse(gyro.IsEnabled);
            Assert.IsTrue(touch.IsEnabled);
        }

        [Test]
        public void Dispose_DisablesActiveProvider()
        {
            var gyro = new FakeMotionInputProvider("Gyroscope", 100, isAvailable: true, Vector2.right);
            var router = new InputRouter(new IMotionInputProvider[] { gyro });
            router.Initialize();
            Assert.IsTrue(gyro.IsEnabled);

            router.Dispose();

            Assert.IsFalse(gyro.IsEnabled);
            Assert.IsNull(router.ActiveProvider);
        }
    }
}
