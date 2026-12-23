using System;
using System.Collections.Generic;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Save;
using MessagePipe;
using VContainer.Unity;

namespace Beatitude.Systems.Analytics
{
    /// <summary>
    /// Immutable record of a single analytics telemetry event.
    /// </summary>
    public readonly struct RecordedAnalyticsEvent
    {
        public string EventName { get; init; }
        public IReadOnlyDictionary<string, object> Parameters { get; init; }
    }

    /// <summary>
    /// Production analytics service that records structured telemetry and automatically
    /// subscribes to core gameplay events via MessagePipe for per-maze drop-off and completion tracking.
    /// </summary>
    public sealed class UnityAnalyticsService : IAnalyticsService, IInitializable, IDisposable
    {
        private readonly List<RecordedAnalyticsEvent> _recordedEvents = new List<RecordedAnalyticsEvent>();
        private readonly List<(Exception Exception, string Context)> _recordedErrors = new List<(Exception, string)>();
        private readonly Dictionary<string, string> _userProperties = new Dictionary<string, string>(StringComparer.Ordinal);

        private readonly ISubscriber<MazeGeneratedEvent> _mazeGeneratedSubscriber;
        private readonly ISubscriber<LevelCompletedEvent> _levelCompletedSubscriber;
        private readonly ISubscriber<CollectiblePickedUpEvent> _collectibleSubscriber;
        private readonly ISaveService _saveService;

        private IDisposable _subscriptions;
        private bool _consentGranted = true;
        private bool _disposed;

        /// <summary>Gets or sets a value indicating whether analytics telemetry collection is permitted by user consent.</summary>
        public bool IsConsentGranted
        {
            get => _consentGranted && (_saveService?.CurrentData?.Analytics == null || _saveService.CurrentData.Analytics.AnalyticsConsentGranted);
            set
            {
                _consentGranted = value;
                if (_saveService?.CurrentData?.Analytics != null)
                {
                    _saveService.CurrentData.Analytics.AnalyticsConsentGranted = value;
                }
            }
        }

        /// <summary>Gets all recorded telemetry events in the current session.</summary>
        public IReadOnlyList<RecordedAnalyticsEvent> RecordedEvents => _recordedEvents;

        /// <summary>Gets all recorded exceptions in the current session.</summary>
        public IReadOnlyList<(Exception Exception, string Context)> RecordedErrors => _recordedErrors;

        /// <summary>Gets all user properties set in the current session.</summary>
        public IReadOnlyDictionary<string, string> UserProperties => _userProperties;

        /// <summary>
        /// Initializes a new instance of the <see cref="UnityAnalyticsService"/> class.
        /// </summary>
        public UnityAnalyticsService(
            ISubscriber<MazeGeneratedEvent> mazeGeneratedSubscriber = null,
            ISubscriber<LevelCompletedEvent> levelCompletedSubscriber = null,
            ISubscriber<CollectiblePickedUpEvent> collectibleSubscriber = null,
            ISaveService saveService = null)
        {
            _mazeGeneratedSubscriber = mazeGeneratedSubscriber;
            _levelCompletedSubscriber = levelCompletedSubscriber;
            _collectibleSubscriber = collectibleSubscriber;
            _saveService = saveService;
        }

        /// <inheritdoc />
        public void Initialize()
        {
#if UNITY_5_3_OR_NEWER
            UnityEngine.Application.logMessageReceived += OnLog;
#endif
            var bag = DisposableBag.CreateBuilder();
            _mazeGeneratedSubscriber?.Subscribe(OnMazeGenerated).AddTo(bag);
            _levelCompletedSubscriber?.Subscribe(OnLevelCompleted).AddTo(bag);
            _collectibleSubscriber?.Subscribe(OnCollectiblePickedUp).AddTo(bag);
            _subscriptions = bag.Build();
        }

        /// <inheritdoc />
        public void RecordEvent(string eventName, IDictionary<string, object> parameters = null)
        {
            if (_disposed || !IsConsentGranted || string.IsNullOrEmpty(eventName))
            {
                return;
            }

            var copy = parameters != null
                ? new Dictionary<string, object>(parameters)
                : new Dictionary<string, object>();

            if (_recordedEvents.Count == 256) _recordedEvents.RemoveAt(0);
            _recordedEvents.Add(new RecordedAnalyticsEvent
            {
                EventName = eventName,
                Parameters = copy
            });
        }

        /// <inheritdoc />
        public void RecordError(Exception exception, string context = null)
        {
            if (_disposed || !IsConsentGranted || exception == null)
            {
                return;
            }

            if (_recordedErrors.Count == 32) _recordedErrors.RemoveAt(0);
            _recordedErrors.Add((exception, context ?? string.Empty));
        }

        /// <inheritdoc />
        public void SetUserProperty(string key, string value)
        {
            if (_disposed || !IsConsentGranted || string.IsNullOrEmpty(key))
            {
                return;
            }

            _userProperties[key] = value ?? string.Empty;
        }

        /// <inheritdoc />
        public void Flush()
        {
            // Self-hosted batch flush hook
        }

        private void OnMazeGenerated(MazeGeneratedEvent evt)
        {
            RecordEvent(
                AnalyticsEvents.LevelStarted,
                AnalyticsEvents.LevelParams(evt.LevelIndex, evt.Algorithm, evt.Width, evt.Height, evt.DifficultyScore));
        }

        private void OnLevelCompleted(LevelCompletedEvent evt)
        {
            if (evt.Practice) return;
            RecordEvent(
                AnalyticsEvents.LevelCompleted,
                AnalyticsEvents.LevelCompletedParams(
                    evt.LevelIndex,
                    evt.CompletionTimeSeconds,
                    evt.MovesUsed,
                    evt.CollectiblesFound,
                    evt.OptimalLength,
                    evt.Score));
        }

        private void OnCollectiblePickedUp(CollectiblePickedUpEvent evt)
        {
            RecordEvent(
                AnalyticsEvents.CollectibleFound,
                AnalyticsEvents.CollectibleParams(evt.CollectibleId, evt.CellX, evt.CellY));
        }

        /// <inheritdoc />
#if UNITY_5_3_OR_NEWER
        // Only retain the category in the bounded, local session buffer. Raw exception
        // text and traces may include file paths, network addresses or private keys.
        private void OnLog(string message, string stack, UnityEngine.LogType type)
        {
            if (!IsConsentGranted || (type != UnityEngine.LogType.Exception && type != UnityEngine.LogType.Error)) return;
            RecordError(new Exception(type.ToString()), "maze " + (_saveService?.CurrentData.Progression.CurrentLevel + 1));
        }
#endif

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
#if UNITY_5_3_OR_NEWER
            UnityEngine.Application.logMessageReceived -= OnLog;
#endif
            _subscriptions?.Dispose();
        }
    }
}
