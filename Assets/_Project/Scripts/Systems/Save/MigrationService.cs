using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Core.Utilities;
using Beatitude.Core.MazeGeneration;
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
                var jObject = JObject.Parse(rawJsonText, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                int version = jObject.GetValue("version", StringComparison.OrdinalIgnoreCase)?.Value<int>() ?? SaveDataVersion.V1;
                if (version > SaveDataVersion.Current)
                {
                    return Result<SaveData, SaveError>.Fail(SaveError.NewerVersion);
                }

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
                    int next = jObject["version"]?.Value<int>() ?? step.ToVersion;
                    if (next <= version || next > SaveDataVersion.Current || next != step.ToVersion)
                        return Result<SaveData, SaveError>.Fail(SaveError.MigrationFailed);
                    version = next;
                }

                // Validate presence before DTO defaults can turn a truncated primary into a new game.
                var progression = jObject.GetValue("progression", StringComparison.OrdinalIgnoreCase) as JObject;
                if (progression?.GetValue("currentLevel", StringComparison.OrdinalIgnoreCase)?.Type != JTokenType.Integer)
                    return Result<SaveData, SaveError>.Fail(SaveError.InvalidData);

                // Optional replay data must never prevent recovery of the player's journey.
                var mastery = jObject.Property("mastery", StringComparison.OrdinalIgnoreCase);
                var awards = Mastery.Read(mastery?.Value as JObject);
                mastery?.Remove();
                var records = jObject.Property("personalBests", StringComparison.OrdinalIgnoreCase);
                var entries = records?.Value as JArray;
                records?.Remove();
                var saveData = jObject.ToObject<SaveData>();
                if (saveData == null || !saveData.HasRequiredSections())
                {
                    return Result<SaveData, SaveError>.Fail(SaveError.InvalidData);
                }

                awards.RestoreChapters(saveData.Progression?.CurrentLevel ?? 0);
                saveData.Mastery = awards;
                if (entries != null)
                {
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var entry in entries.OfType<JObject>().Take(MazeBest.Capacity))
                    {
                        if (!MazeChallenge.TryParse((entry["code"] as JValue)?.Value as string, out var maze)) continue;
                        if (!float.TryParse(entry["seconds"]?.ToString(Newtonsoft.Json.Formatting.None),
                                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds)
                            || !(seconds > 0f && seconds < float.PositiveInfinity)
                            || !int.TryParse(entry["moves"]?.ToString(), out int moves) || moves < 0 || !seen.Add(maze.Code)) continue;
                        string ghost = (entry["ghost"] as JValue)?.Value as string;
                        var best = new MazeBest { Code = maze.Code, Seconds = seconds, Moves = moves,
                            Ghost = GhostTrack.Decode(ghost, seconds, maze.Size) != null ? ghost : null };
                        // A damaged or unknown clock must not invalidate a usable legacy time or replay.
                        if (entry["clockVersion"]?.Type == JTokenType.Integer &&
                            int.TryParse(entry["clockVersion"].ToString(), out int clock) && clock == RaceClock.Version &&
                            entry["ticks"]?.Type == JTokenType.Integer &&
                            int.TryParse(entry["ticks"].ToString(), out int ticks) && ticks > 0 &&
                            RaceClock.Seconds(ticks) == seconds)
                        {
                            best.ClockVersion = clock;
                            best.CompletionTicks = ticks;
                        }
                        saveData.PersonalBests.Add(best);
                    }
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
