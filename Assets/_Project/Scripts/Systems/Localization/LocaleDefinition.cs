using System;
using System.Collections.Generic;

namespace Beatitude.Systems.Localization
{
    /// <summary>
    /// Represents a localized string table for a specific language code (e.g., "en", "ja", "fr", "es").
    /// </summary>
    [Serializable]
    public sealed class LocaleDefinition
    {
        public string LocaleCode { get; }
        public string DisplayName { get; }
        public IReadOnlyDictionary<string, string> Entries { get; }

        public LocaleDefinition(string localeCode, string displayName, IDictionary<string, string> entries)
        {
            LocaleCode = localeCode ?? throw new ArgumentNullException(nameof(localeCode));
            DisplayName = displayName ?? localeCode;
            Entries = new Dictionary<string, string>(entries, StringComparer.Ordinal);
        }

        /// <summary>
        /// Creates the built-in default locales (English, Japanese, French, Spanish).
        /// </summary>
        public static IReadOnlyList<LocaleDefinition> CreateBuiltInLocales()
        {
            return new[]
            {
                JourneyStrings.BuiltIn("en", "English", new Dictionary<string, string>
                {
                    ["ui.title"] = "BEATITUDE",
                    ["ui.play"] = "BEGIN JOURNEY",
                    ["ui.daily"] = "DAILY SANCTUARY",
                    ["ui.settings"] = "SETTINGS",
                    ["ui.calibrate.hold"] = "Hold your device steady and tap",
                    ["ui.calibrate.done"] = "Calibrated",
                    ["ui.level.complete"] = "HARMONY RESTORED — LEVEL {0}"
                }),
                new LocaleDefinition("ja", "日本語", new Dictionary<string, string>
                {
                    ["ui.title"] = "ベアティチュード",
                    ["ui.play"] = "旅を始める",
                    ["ui.daily"] = "今日の聖域",
                    ["ui.settings"] = "設定",
                    ["ui.calibrate.hold"] = "端末を安定させてタップしてください",
                    ["ui.calibrate.done"] = "調整完了",
                    ["ui.level.complete"] = "調和の回復 — レベル {0}"
                }),
                JourneyStrings.BuiltIn("fr", "Français", new Dictionary<string, string>
                {
                    ["ui.title"] = "BÉATITUDE",
                    ["ui.play"] = "COMMENCER",
                    ["ui.daily"] = "SANCTUAIRE DU JOUR",
                    ["ui.settings"] = "PARAMÈTRES",
                    ["ui.calibrate.hold"] = "Tenez votre appareil immobile et touchez",
                    ["ui.calibrate.done"] = "Calibré",
                    ["ui.level.complete"] = "HARMONIE RESTAURÉE — NIVEAU {0}"
                }),
                JourneyStrings.BuiltIn("es", "Español", new Dictionary<string, string>
                {
                    ["ui.title"] = "BEATITUDE",
                    ["ui.play"] = "COMENZAR VIAJE",
                    ["ui.daily"] = "SANTUARIO DIARIO",
                    ["ui.settings"] = "AJUSTES",
                    ["ui.calibrate.hold"] = "Mantén el dispositivo firme y toca",
                    ["ui.calibrate.done"] = "Calibrado",
                    ["ui.level.complete"] = "ARMONÍA RESTAURADA — NIVEL {0}"
                })
            };
        }
    }
}
