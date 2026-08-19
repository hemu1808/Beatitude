using System;
using System.Collections.Generic;

namespace Beatitude.Systems.Analytics
{
    /// <summary>
    /// A null object implementation of IAnalyticsService used for testing or editor environments.
    /// </summary>
    public class NullAnalyticsService : IAnalyticsService
    {
        /// <summary>
        /// Does nothing.
        /// </summary>
        public void RecordEvent(string eventName, IDictionary<string, object> parameters = null)
        {
            // No-op
        }

        /// <summary>
        /// Does nothing.
        /// </summary>
        public void RecordError(Exception exception, string context = null)
        {
            // No-op
        }

        /// <summary>
        /// Does nothing.
        /// </summary>
        public void SetUserProperty(string key, string value)
        {
            // No-op
        }

        /// <summary>
        /// Does nothing.
        /// </summary>
        public void Flush()
        {
            // No-op
        }
    }
}
