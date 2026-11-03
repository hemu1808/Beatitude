using System;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace Beatitude.VFX
{
    /// <summary>
    /// Plays the Monument Valley-inspired radial light expansion and ascending motes
    /// when a level is completed. Subscribes to <see cref="LevelCompletedEvent"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LevelCompleteVFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _celebrationParticles;
        [SerializeField] private int _burstCount = 48;

        private ISubscriber<LevelCompletedEvent> _subscriber;
        private IDisposable _subscription;

        /// <summary>Gets a value indicating whether the celebration effect was triggered.</summary>
        public bool WasTriggered { get; private set; }

        /// <summary>
        /// Injects the <see cref="LevelCompletedEvent"/> subscriber via VContainer.
        /// </summary>
        [Inject]
        public void Construct(ISubscriber<LevelCompletedEvent> subscriber)
        {
            _subscriber = subscriber;
            _subscription?.Dispose();
            _subscription = _subscriber?.Subscribe(OnLevelCompleted);
        }

        /// <summary>
        /// Triggers the level completion celebration visual effect.
        /// </summary>
        public void PlayCelebration()
        {
            WasTriggered = true;
            if (_celebrationParticles != null)
            {
                _celebrationParticles.Emit(_burstCount);
            }
        }

        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            PlayCelebration();
        }

        private void OnDestroy()
        {
            _subscription?.Dispose();
        }
    }
}
