using System;
using UnityEngine;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Settings;
using MessagePipe;
using VContainer.Unity;

namespace Beatitude.Audio
{
    /// <summary>
    /// Intensity categories for mobile tactile feedback.
    /// </summary>
    public enum HapticIntensity
    {
        /// <summary>Subtle tick for collectible orbs and soft UI taps.</summary>
        Light,

        /// <summary>Crisp pulse for standard wall collisions and mechanism switches.</summary>
        Medium,

        /// <summary>Strong thud for high-velocity impacts.</summary>
        Heavy,

        /// <summary>Harmonic double-tap pattern when completing a maze.</summary>
        Success
    }

    /// <summary>
    /// Contract for triggering tactile haptic feedback on mobile devices.
    /// </summary>
    public interface IHapticFeedbackService
    {
        /// <summary>Triggers a haptic pulse of the specified intensity if haptics are enabled in settings.</summary>
        void Trigger(HapticIntensity intensity);
    }

    /// <summary>
    /// Tactile haptic feedback service that translates gameplay events (wall impacts, collectible pickups,
    /// level completion) into calibrated mobile haptics while respecting <see cref="ISettingsService.HapticsEnabled"/>.
    /// </summary>
    public sealed class HapticFeedbackService : IHapticFeedbackService, IInitializable, IDisposable
    {
        private readonly ISettingsService _settingsService;
        private readonly ISubscriber<WallCollisionEvent> _collisionSubscriber;
        private readonly ISubscriber<CollectiblePickedUpEvent> _collectibleSubscriber;
        private readonly ISubscriber<LevelCompletedEvent> _levelCompletedSubscriber;

        private IDisposable _subscriptions;
        private int _triggerCount;
        private HapticIntensity _lastTriggeredIntensity;
        private bool _disposed;

        /// <summary>Gets the total number of haptic pulses triggered (for diagnostics and testing).</summary>
        public int TriggerCount => _triggerCount;

        /// <summary>Gets the most recently triggered haptic intensity.</summary>
        public HapticIntensity LastTriggeredIntensity => _lastTriggeredIntensity;

        /// <summary>
        /// Initializes a new instance of the <see cref="HapticFeedbackService"/> class.
        /// </summary>
        public HapticFeedbackService(
            ISettingsService settingsService,
            ISubscriber<WallCollisionEvent> collisionSubscriber = null,
            ISubscriber<CollectiblePickedUpEvent> collectibleSubscriber = null,
            ISubscriber<LevelCompletedEvent> levelCompletedSubscriber = null)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _collisionSubscriber = collisionSubscriber;
            _collectibleSubscriber = collectibleSubscriber;
            _levelCompletedSubscriber = levelCompletedSubscriber;
        }

        /// <inheritdoc />
        public void Initialize()
        {
            var bag = DisposableBag.CreateBuilder();
            _collisionSubscriber?.Subscribe(OnWallCollision).AddTo(bag);
            _collectibleSubscriber?.Subscribe(OnCollectiblePickedUp).AddTo(bag);
            _levelCompletedSubscriber?.Subscribe(OnLevelCompleted).AddTo(bag);
            _subscriptions = bag.Build();
        }

        /// <inheritdoc />
        public void Trigger(HapticIntensity intensity)
        {
            if (_disposed || !_settingsService.HapticsEnabled)
            {
                return;
            }

            _triggerCount++;
            _lastTriggeredIntensity = intensity;

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private float _lastImpact = -1f;

        private void OnWallCollision(WallCollisionEvent evt)
        {
            if (evt.ImpactForce < 0.75f || Time.unscaledTime - _lastImpact < 0.25f) return;
            _lastImpact = Time.unscaledTime;
            if (evt.ImpactForce >= 4.0f)
            {
                Trigger(HapticIntensity.Heavy);
            }
            else if (evt.ImpactForce >= 1.5f)
            {
                Trigger(HapticIntensity.Medium);
            }
            else
            {
                Trigger(HapticIntensity.Light);
            }
        }

        private void OnCollectiblePickedUp(CollectiblePickedUpEvent evt)
        {
            Trigger(HapticIntensity.Light);
        }

        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            Trigger(HapticIntensity.Success);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _subscriptions?.Dispose();
        }
    }
}
