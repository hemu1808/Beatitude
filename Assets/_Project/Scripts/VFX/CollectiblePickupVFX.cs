using System;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace Beatitude.VFX
{
    /// <summary>
    /// Triggers a warm gold (#FFD166) luminous burst when a collectible orb is picked up.
    /// Subscribes to <see cref="CollectiblePickedUpEvent"/> via MessagePipe.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CollectiblePickupVFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem _burstParticles;
        [SerializeField] private int _emissionCount = 16;

        private ISubscriber<CollectiblePickedUpEvent> _subscriber;
        private IDisposable _subscription;

        /// <summary>Gets the count of pickup bursts played in this session.</summary>
        public int PlayedBurstCount { get; private set; }

        /// <summary>
        /// Injects the <see cref="CollectiblePickedUpEvent"/> subscriber via VContainer.
        /// </summary>
        [Inject]
        public void Construct(ISubscriber<CollectiblePickedUpEvent> subscriber)
        {
            _subscriber = subscriber;
            _subscription?.Dispose();
            _subscription = _subscriber?.Subscribe(OnCollectiblePickedUp);
        }

        /// <summary>
        /// Plays the pickup burst effect at the specified grid coordinates.
        /// </summary>
        public void PlayAt(float worldX, float worldY)
        {
            PlayedBurstCount++;
            transform.position = new Vector3(worldX, worldY, 0f);

            if (_burstParticles != null)
            {
                _burstParticles.Emit(_emissionCount);
            }
        }

        private void OnCollectiblePickedUp(CollectiblePickedUpEvent evt)
        {
            PlayAt(evt.CellX, evt.CellY);
        }

        private void OnDestroy()
        {
            _subscription?.Dispose();
        }
    }
}
