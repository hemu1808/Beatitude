using System.Threading.Tasks;
using Beatitude.Systems.Settings;
using UnityEngine;

namespace Beatitude.Infrastructure.Stubs
{
    /// <summary>
    /// Stub implementation of <see cref="ISettingsService"/> for development and testing.
    /// Returns sensible defaults; all persistence operations are no-ops.
    /// </summary>
    public sealed class StubSettingsService : ISettingsService
    {
        /// <inheritdoc />
        public float MasterVolume { get; set; } = 1.0f;

        /// <inheritdoc />
        public float MusicVolume { get; set; } = 0.8f;

        /// <inheritdoc />
        public float SfxVolume { get; set; } = 1.0f;

        /// <inheritdoc />
        public bool HapticsEnabled { get; set; } = true;

        /// <inheritdoc />
        public bool ReducedMotion { get; set; }

        /// <inheritdoc />
        public string InputMode { get; set; } = "Gyroscope";

        /// <inheritdoc />
        public float GyroSensitivity { get; set; } = 1.0f;

        /// <inheritdoc />
        public Task LoadAsync()
        {
            Debug.LogWarning("[StubSettingsService] LoadAsync called on stub.");
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task SaveAsync()
        {
            Debug.LogWarning("[StubSettingsService] SaveAsync called on stub.");
            return Task.CompletedTask;
        }
    }
}
