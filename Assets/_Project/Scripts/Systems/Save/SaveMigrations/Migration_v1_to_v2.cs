using Beatitude.Core.Utilities;
using Newtonsoft.Json.Linq;

namespace Beatitude.Systems.Save.SaveMigrations
{
    /// <summary>
    /// Upgrades v1 save files to v2 by introducing the daily challenge block,
    /// player analytics block, and gyro smoothing / locale fields in settings.
    /// </summary>
    public sealed class Migration_v1_to_v2 : ISaveMigration
    {
        /// <inheritdoc />
        public int FromVersion => 1;

        /// <inheritdoc />
        public int ToVersion => 2;

        /// <inheritdoc />
        public Result<JObject, SaveError> Migrate(JObject rawJson)
        {
            if (rawJson == null)
            {
                return Result<JObject, SaveError>.Fail(SaveError.MigrationFailed);
            }

            // Ensure daily challenge section exists
            if (rawJson["daily"] == null || rawJson["daily"].Type != JTokenType.Object)
            {
                rawJson["daily"] = new JObject
                {
                    ["lastCompletedSeed"] = 0,
                    ["currentStreak"] = 0,
                    ["bestStreak"] = 0
                };
            }

            // Ensure analytics section exists
            if (rawJson["analytics"] == null || rawJson["analytics"].Type != JTokenType.Object)
            {
                rawJson["analytics"] = new JObject
                {
                    ["totalPlayTimeSeconds"] = 0.0f,
                    ["totalMazesCompleted"] = 0,
                    ["totalCollectiblesFound"] = 0
                };
            }

            // Upgrade settings with gyroSmoothing and locale defaults if missing
            if (rawJson["settings"] is JObject settingsObj)
            {
                if (settingsObj["gyroSmoothing"] == null)
                {
                    settingsObj["gyroSmoothing"] = 0.35f;
                }

                if (settingsObj["locale"] == null)
                {
                    settingsObj["locale"] = "en";
                }
            }

            rawJson["version"] = ToVersion;
            return Result<JObject, SaveError>.Ok(rawJson);
        }
    }
}
