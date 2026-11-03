using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.Utilities;
using Newtonsoft.Json.Linq;

namespace Beatitude.Systems.Save
{
    /// <summary>
    /// Contract for a single forward schema migration step (e.g., v1 → v2).
    /// </summary>
    public interface ISaveMigration
    {
        /// <summary>Gets the source schema version this migration upgrades from.</summary>
        int FromVersion { get; }

        /// <summary>Gets the target schema version this migration produces.</summary>
        int ToVersion { get; }

        /// <summary>
        /// Mutates or transforms the raw JSON object from <see cref="FromVersion"/> to <see cref="ToVersion"/>.
        /// </summary>
        Result<JObject, SaveError> Migrate(JObject rawJson);
    }

    /// <summary>
    /// Chains schema migrations sequentially to upgrade legacy save files to <see cref="SaveDataVersion.Current"/>.
    /// </summary>
    public sealed class MigrationService
    {
        private readonly IReadOnlyDictionary<int, ISaveMigration> _migrationsByFromVersion;

        /// <summary>
        /// Initializes a new instance of the <see cref="MigrationService"/> class.
        /// </summary>
        public MigrationService(IEnumerable<ISaveMigration> migrations = null)
        {
            var list = migrations?.ToList() ?? new List<ISaveMigration>
            {
                new SaveMigrations.Migration_v1_to_v2()
            };

            var dict = new Dictionary<int, ISaveMigration>();
            foreach (var migration in list)
            {
                dict[migration.FromVersion] = migration;
            }

            _migrationsByFromVersion = dict;
        }

        /// <summary>
        /// Upgrades a raw JSON string from its embedded version to <see cref="SaveDataVersion.Current"/>
        /// and deserializes the resulting <see cref="SaveData"/>.
        /// </summary>
        public Result<SaveData, SaveError> MigrateAndDeserialize(string rawJsonText)
        {
            if (string.IsNullOrWhiteSpace(rawJsonText))
            {
                return Result<SaveData, SaveError>.Fail(SaveError.DeserializationFailed);
            }

            try
            {
                var jObject = JObject.Parse(rawJsonText);
                int version = jObject["version"]?.Value<int>() ?? SaveDataVersion.V1;

                while (version < SaveDataVersion.Current)
                {
                    if (!_migrationsByFromVersion.TryGetValue(version, out ISaveMigration step))
                    {
                        return Result<SaveData, SaveError>.Fail(SaveError.MigrationFailed);
                    }

                    var stepResult = step.Migrate(jObject);
                    if (stepResult.IsFailure)
                    {
                        return Result<SaveData, SaveError>.Fail(stepResult.Error);
                    }

                    jObject = stepResult.Value;
                    version = jObject["version"]?.Value<int>() ?? step.ToVersion;
                }

                var saveData = jObject.ToObject<SaveData>();
                if (saveData == null)
                {
                    return Result<SaveData, SaveError>.Fail(SaveError.DeserializationFailed);
                }

                saveData.Version = SaveDataVersion.Current;
                return Result<SaveData, SaveError>.Ok(saveData);
            }
            catch (Exception)
            {
                return Result<SaveData, SaveError>.Fail(SaveError.DeserializationFailed);
            }
        }
    }
}
