using System;

namespace Beatitude.Infrastructure.Events
{
    /// <summary>
    /// Event fired when a new UI screen is pushed onto the navigation stack.
    /// </summary>
    public readonly struct ScreenPushedEvent
    {
        /// <summary>
        /// Gets the name of the screen that was pushed.
        /// </summary>
        public string ScreenName { get; init; }
    }

    /// <summary>
    /// Event fired when a UI screen is popped from the navigation stack.
    /// </summary>
    public readonly struct ScreenPoppedEvent
    {
        /// <summary>
        /// Gets the name of the screen that was popped.
        /// </summary>
        public string ScreenName { get; init; }
    }

    /// <summary>
    /// Event fired when a game setting is changed.
    /// </summary>
    public readonly struct SettingsChangedEvent
    {
        /// <summary>
        /// Gets the key of the setting that was changed.
        /// </summary>
        public string SettingKey { get; init; }

        /// <summary>
        /// Gets the new value of the setting.
        /// </summary>
        public string NewValue { get; init; }
    }

    /// <summary>
    /// Event fired when the game pause is requested.
    /// </summary>
    public readonly struct PauseRequestedEvent
    {
    }

    /// <summary>
    /// Event fired when the game resume is requested.
    /// </summary>
    public readonly struct ResumeRequestedEvent
    {
    }
}
