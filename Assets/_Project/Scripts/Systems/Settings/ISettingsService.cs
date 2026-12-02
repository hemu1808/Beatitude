using System.Threading.Tasks;

namespace Beatitude.Systems.Settings
{
    /// <summary>
    /// Provides access to game settings.
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>
        /// Gets or sets the master volume.
        /// </summary>
        float MasterVolume { get; set; }

        /// <summary>
        /// Gets or sets the music volume.
        /// </summary>
        float MusicVolume { get; set; }

        /// <summary>
        /// Gets or sets the sound effects volume.
        /// </summary>
        float SfxVolume { get; set; }

        /// <summary>
        /// Gets or sets whether haptics are enabled.
        /// </summary>
        bool HapticsEnabled { get; set; }

        /// <summary>Suppress camera shake from impacts.</summary>
        bool ReducedMotion { get; set; }

        /// <summary>
        /// Gets or sets the input mode.
        /// </summary>
        string InputMode { get; set; }

        /// <summary>
        /// Gets or sets the gyro sensitivity.
        /// </summary>
        float GyroSensitivity { get; set; }

        /// <summary>
        /// Loads settings asynchronously.
        /// </summary>
        Task LoadAsync();

        /// <summary>
        /// Saves settings asynchronously.
        /// </summary>
        Task SaveAsync();
    }
}
