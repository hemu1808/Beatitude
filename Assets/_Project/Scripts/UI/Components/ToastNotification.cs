using System;
using System.Collections.Generic;
using Beatitude.Infrastructure.Events;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace Beatitude.UI.Components
{
    /// <summary>
    /// Non-intrusive diegetic banner that displays biome unlocks, achievements, and audio subtitle cues.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ToastNotification : MonoBehaviour
    {
        private readonly Queue<string> _messageQueue = new Queue<string>();
        private ISubscriber<BiomeUnlockedEvent> _biomeUnlockedSubscriber;
        private ISubscriber<AchievementUnlockedEvent> _achievementSubscriber;
        private IDisposable _subscriptions;

        public string CurrentMessage { get; private set; } = string.Empty;
        public int QueuedCount => _messageQueue.Count;

        [Inject]
        public void Construct(
            ISubscriber<BiomeUnlockedEvent> biomeUnlockedSubscriber = null,
            ISubscriber<AchievementUnlockedEvent> achievementSubscriber = null)
        {
            _biomeUnlockedSubscriber = biomeUnlockedSubscriber;
            _achievementSubscriber = achievementSubscriber;

            _subscriptions?.Dispose();
            var bag = DisposableBag.CreateBuilder();
            _biomeUnlockedSubscriber?.Subscribe(evt => Enqueue($"BIOME UNLOCKED — {evt.BiomeName}")).AddTo(bag);
            _achievementSubscriber?.Subscribe(evt => Enqueue(evt.DisplayName)).AddTo(bag);
            _subscriptions = bag.Build();
        }

        public void Enqueue(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            _messageQueue.Enqueue(message);
            if (string.IsNullOrEmpty(CurrentMessage))
            {
                AdvanceQueue();
            }
        }

        public void AdvanceQueue()
        {
            CurrentMessage = _messageQueue.Count > 0 ? _messageQueue.Dequeue() : string.Empty;
        }

        private void OnDestroy()
        {
            _subscriptions?.Dispose();
        }
    }
}
