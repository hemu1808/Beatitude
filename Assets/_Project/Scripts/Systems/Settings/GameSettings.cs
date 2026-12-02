namespace Beatitude.Systems.Settings
{
    /// <summary>
    /// Pure C# POCO holding runtime game settings.
    /// </summary>
    public sealed class GameSettings
    {
        public float MasterVolume { get; set; } = 1.0f;
        public float MusicVolume { get; set; } = 0.8f;
        public float SfxVolume { get; set; } = 1.0f;
        public bool HapticsEnabled { get; set; } = true;
        public bool ReducedMotion { get; set; }
        public string InputMode { get; set; } = "Gyroscope";
        public float GyroSensitivity { get; set; } = 1.0f;
        public float GyroSmoothing { get; set; } = 0.35f;
        public string Locale { get; set; } = "en";
    }
}
