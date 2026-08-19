using System;

namespace Beatitude.Infrastructure.Events
{
    /// <summary>
    /// Event fired when a music parameter changes.
    /// </summary>
    public readonly struct MusicParameterChangedEvent
    {
        /// <summary>
        /// Gets the name of the music parameter that changed.
        /// </summary>
        public string ParameterName { get; init; }

        /// <summary>
        /// Gets the new value of the music parameter.
        /// </summary>
        public float Value { get; init; }
    }

    /// <summary>
    /// Event fired when the active biome changes, which may affect audio.
    /// </summary>
    public readonly struct BiomeChangedEvent
    {
        /// <summary>
        /// Gets the index of the new biome.
        /// </summary>
        public int BiomeIndex { get; init; }

        /// <summary>
        /// Gets the name of the new biome.
        /// </summary>
        public string BiomeName { get; init; }
    }

    /// <summary>
    /// Event fired when the audio volume for a specific channel changes.
    /// </summary>
    public readonly struct AudioVolumeChangedEvent
    {
        /// <summary>
        /// Gets the name of the audio channel (e.g., Master, Music, SFX).
        /// </summary>
        public string Channel { get; init; }

        /// <summary>
        /// Gets the new volume level.
        /// </summary>
        public float Volume { get; init; }
    }
}
