using System;
using System.Collections.Generic;

namespace Beatitude.Systems.Analytics
{
    /// <summary>
    /// Service for recording game analytics.
    /// </summary>
    public interface IAnalyticsService
    {
        /// <summary>
        /// Records an analytics event with optional parameters.
        /// </summary>
        void RecordEvent(string eventName, IDictionary<string, object> parameters = null);

        /// <summary>
        /// Records an error or exception.
        /// </summary>
        void RecordError(Exception exception, string context = null);

        /// <summary>
        /// Sets a property associated with the user/player.
        /// </summary>
        void SetUserProperty(string key, string value);

        /// <summary>
        /// Flushes any pending events to the backend.
        /// </summary>
        void Flush();
    }
}
