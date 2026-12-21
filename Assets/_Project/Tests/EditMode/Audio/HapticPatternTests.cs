using System.Collections.Generic;
using Beatitude.Audio;
using Beatitude.Infrastructure.Events;
using Beatitude.Infrastructure.Stubs;
using MessagePipe;
using NUnit.Framework;

namespace Beatitude.Tests.EditMode.Audio
{
    [TestFixture]
    public sealed class HapticPatternTests
    {
        [TestCase(26, 6)]
        [TestCase(29, 6)]
        [TestCase(30, 16)]
        [TestCase(36, 16)]
        public void AndroidSelectsFourDistinctCuesForTheDeviceVersion(int sdk, int success)
        {
            Assert.AreEqual(4, MobileHaptics.AndroidEffect(HapticIntensity.Light, sdk));
            Assert.AreEqual(1, MobileHaptics.AndroidEffect(HapticIntensity.Medium, sdk));
            Assert.AreEqual(0, MobileHaptics.AndroidEffect(HapticIntensity.Heavy, sdk));
            Assert.AreEqual(success, MobileHaptics.AndroidEffect(HapticIntensity.Success, sdk));
            Assert.AreEqual(-1, MobileHaptics.AndroidEffect((HapticIntensity)99, sdk));
        }

        [Test]
        public void GameEventsRespectImpactThresholdCooldownMuteAndDisposal()
        {
            var bus = new BuiltinContainerBuilder().AddMessagePipe().AddMessageBroker<WallCollisionEvent>()
                .AddMessageBroker<CollectiblePickedUpEvent>().AddMessageBroker<LevelCompletedEvent>().BuildServiceProvider();
            T Get<T>() => (T)bus.GetService(typeof(T));
            var settings = new StubSettingsService { HapticsEnabled = true };
            float now = 0;
            var cues = new List<HapticIntensity>();
            using var service = new HapticFeedbackService(settings, Get<ISubscriber<WallCollisionEvent>>(),
                Get<ISubscriber<CollectiblePickedUpEvent>>(), Get<ISubscriber<LevelCompletedEvent>>(),
                cues.Add, () => now);
            service.Initialize();
            service.Initialize();
            void Hit(float force) => Get<IPublisher<WallCollisionEvent>>().Publish(new WallCollisionEvent { ImpactForce = force });

            Hit(float.NaN);
            Hit(.74f);
            Hit(.75f);
            now = .24f;
            Hit(5f);
            now = .25f;
            Hit(1.5f);
            now = .5f;
            settings.HapticsEnabled = false;
            Hit(4f);
            Get<IPublisher<LevelCompletedEvent>>().Publish(default);
            settings.HapticsEnabled = true;
            Hit(4f);
            Get<IPublisher<CollectiblePickedUpEvent>>().Publish(default);
            Get<IPublisher<LevelCompletedEvent>>().Publish(default);
            service.Trigger((HapticIntensity)(-1));
            service.Dispose();
            Get<IPublisher<LevelCompletedEvent>>().Publish(default);
            service.Trigger(HapticIntensity.Heavy);
            CollectionAssert.AreEqual(new[] { HapticIntensity.Light, HapticIntensity.Medium,
                HapticIntensity.Heavy, HapticIntensity.Light, HapticIntensity.Success }, cues);
            Assert.AreEqual(cues.Count, service.TriggerCount);
        }
    }
}
