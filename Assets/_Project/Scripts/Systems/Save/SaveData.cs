using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Error codes produced by the save and schema migration pipeline.
    /// </summary>
    public enum SaveError
    {
        None = 0,
        FileNotFound = 1,
        DeserializationFailed = 2,
        MigrationFailed = 3,
        IoError = 4,
        InvalidData = 5,
        NewerVersion = 6
    }

    /// <summary>
    /// Schema version constants for <see cref="SaveData"/>.
    /// </summary>
    public static class SaveDataVersion
    {
        public const int V1 = 1;
        public const int Current = 2;
    }

    /// <summary>
    /// Root save data DTO. Versioned for forward schema migration.
    /// Uses Newtonsoft.Json for human-readable, deterministic serialization.
    /// Pure C# DTO — no Unity [Serializable] attributes.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class SaveData
    {
        internal bool HasRequiredSections() => Progression?.UnlockedBiomes != null && Progression.LevelBestScores != null &&
            Progression.LevelBestTimes != null && Settings != null && DailyChallenge != null && Analytics != null &&
            Progression.Difficulty >= 0.1f && Progression.Difficulty <= 1f &&
            ValidLevel(Progression.CurrentLevel) && ValidLevel(Progression.HighestUnlockedLevel) &&
            Progression.UnlockedBiomes.All(id => id >= 0 && id < 5) &&
            Progression.LevelBestScores.All(pair => ValidLevel(pair.Key) && ValidValue(pair.Value)) &&
            Progression.LevelBestTimes.All(pair => ValidLevel(pair.Key) && ValidValue(pair.Value)) &&
            Unit(Settings.MasterVolume) && Unit(Settings.MusicVolume) && Unit(Settings.SfxVolume) &&
            Settings.DeadZone >= 0f && Settings.DeadZone <= 0.3f && Unit(Settings.GyroSmoothing) &&
            Settings.GyroSensitivity >= 0.3f && Settings.GyroSensitivity <= 2f &&
            DailyChallenge.CurrentStreak >= 0 && DailyChallenge.BestStreak >= 0 &&
            Leaderboard != null && Leaderboard.All(entry => entry != null && ValidLevel(entry.LevelIndex) &&
                ValidValue(entry.Score) && ValidValue(entry.CompletionTimeSeconds));

        private static bool ValidLevel(int level) => level >= 0 && level <= 1000000;
        private static bool ValidValue(float value) => value >= 0f && !float.IsInfinity(value);
        private static bool Unit(float value) => value >= 0f && value <= 1f;

        [JsonProperty("version")]
        public int Version { get; set; } = SaveDataVersion.Current;

        [JsonProperty("progression")]
        public ProgressionSaveData Progression { get; set; } = new ProgressionSaveData();

        [JsonProperty("settings")]
        public SettingsSaveData Settings { get; set; } = new SettingsSaveData();

        [JsonProperty("daily")]
        public DailyChallengeSaveData DailyChallenge { get; set; } = new DailyChallengeSaveData();

        [JsonProperty("mastery")]
        public Mastery Mastery { get; set; } = new Mastery();

        [JsonProperty("personalBests")]
        public List<MazeBest> PersonalBests { get; set; } = new List<MazeBest>();

        [JsonProperty("leaderboard")]
        public List<LeaderboardEntrySaveData> Leaderboard { get; set; } = new List<LeaderboardEntrySaveData>();

        [JsonProperty("analytics")]
        public PlayerAnalyticsSaveData Analytics { get; set; } = new PlayerAnalyticsSaveData();
    }

    [JsonObject(MemberSerialization.OptIn)]
    public sealed class MazeBest
    {
        public const int Capacity = 10;

        [JsonProperty("code")] public string Code { get; set; }
        [JsonProperty("seconds")] public float Seconds { get; set; }
        [JsonProperty("moves")] public int Moves { get; set; }
        [JsonProperty("ghost")] public string Ghost { get; set; }
    }

    /// <summary>
    /// Player progression DTO stored within <see cref="SaveData"/>.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class ProgressionSaveData
    {
        [JsonProperty("difficulty")]
        public float Difficulty { get; set; } = 0.35f;

        [JsonProperty("currentLevel")]
        public int CurrentLevel { get; set; }

        [JsonProperty("highestUnlockedLevel")]
        public int HighestUnlockedLevel { get; set; }

        [JsonProperty("unlockedBiomes", ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<int> UnlockedBiomes { get; set; } = new List<int> { 0 };

        [JsonProperty("levelBestScores")]
        public Dictionary<int, float> LevelBestScores { get; set; } = new Dictionary<int, float>();

        [JsonProperty("levelBestTimes")]
        public Dictionary<int, float> LevelBestTimes { get; set; } = new Dictionary<int, float>();
    }

    /// <summary>
    /// User settings DTO stored within <see cref="SaveData"/>.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class SettingsSaveData
    {
        [JsonProperty("masterVolume")]
        public float MasterVolume { get; set; } = 1.0f;

        [JsonProperty("musicVolume")]
        public float MusicVolume { get; set; } = 0.8f;

        [JsonProperty("sfxVolume")]
        public float SfxVolume { get; set; } = 1.0f;

        [JsonProperty("hapticsEnabled")]
        public bool HapticsEnabled { get; set; } = true;

        [JsonProperty("showGhost")]
        public bool ShowGhost { get; set; } = true;

        [JsonProperty("showFullVoid")]
        public bool ShowFullVoid { get; set; }

        [JsonProperty("hintViaCrystals")]
        public bool HintViaCrystals { get; set; }

        [JsonProperty("reducedMotion")]
        public bool ReducedMotion { get; set; }

        [JsonProperty("inputMode")]
        public string InputMode { get; set; } = "Gyroscope";

        [JsonProperty("gyroSensitivity")]
        public float GyroSensitivity { get; set; } = 1.0f;

        [JsonProperty("deadZone")]
        public float DeadZone { get; set; } = 0.05f;

        [JsonProperty("gyroSmoothing")]
        public float GyroSmoothing { get; set; } = 0.35f;

        [JsonProperty("locale")]
        public string Locale { get; set; } = "en";
    }

    /// <summary>
    /// Daily challenge state DTO stored within <see cref="SaveData"/>.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class DailyChallengeSaveData
    {
        [JsonProperty("lastCompletedSeed")]
        public int LastCompletedSeed { get; set; }

        [JsonProperty("currentStreak")]
        public int CurrentStreak { get; set; }

        [JsonProperty("bestStreak")]
        public int BestStreak { get; set; }
    }

    /// <summary>
    /// Leaderboard entry DTO stored within <see cref="SaveData"/>.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class LeaderboardEntrySaveData
    {
        [JsonProperty("levelIndex")]
        public int LevelIndex { get; set; }

        [JsonProperty("score")]
        public float Score { get; set; }

        [JsonProperty("completionTimeSeconds")]
        public float CompletionTimeSeconds { get; set; }

        [JsonProperty("timestampUtc")]
        public string TimestampUtc { get; set; } = string.Empty;
    }

    /// <summary>
    /// Aggregated local telemetry DTO stored within <see cref="SaveData"/>.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class PlayerAnalyticsSaveData
    {
        [JsonProperty("totalPlayTimeSeconds")]
        public float TotalPlayTimeSeconds { get; set; }

        [JsonProperty("totalMazesCompleted")]
        public int TotalMazesCompleted { get; set; }

        [JsonProperty("totalCollectiblesFound")]
        public int TotalCollectiblesFound { get; set; }

        [JsonProperty("analyticsConsentGranted")]
        public bool AnalyticsConsentGranted { get; set; }
    }
}
