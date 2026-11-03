using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Beatitude.Systems.Localization
{
    /// <summary>
    /// Production localization service supporting multi-language tables, parameter interpolation,
    /// and automatic fallback to English ("en") when a key or locale is missing.
    /// </summary>
    public sealed class LocalizationService : ILocalizationService
    {
        private const string FallbackLocaleCode = "en";

        private readonly Dictionary<string, LocaleDefinition> _locales =
            new Dictionary<string, LocaleDefinition>(StringComparer.OrdinalIgnoreCase);

        private readonly List<string> _availableLocaleCodes = new List<string>();
        private string _currentLocale = FallbackLocaleCode;

        /// <inheritdoc />
        public string CurrentLocale => _currentLocale;

        /// <summary>
        /// Initializes a new instance of the <see cref="LocalizationService"/> class.
        /// </summary>
        public LocalizationService(IEnumerable<LocaleDefinition> customLocales = null)
        {
            var definitions = customLocales ?? LocaleDefinition.CreateBuiltInLocales();
            foreach (var def in definitions)
            {
                _locales[def.LocaleCode] = def;
                _availableLocaleCodes.Add(def.LocaleCode);
            }
        }

        /// <inheritdoc />
        public string GetLocalizedString(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            if (_locales.TryGetValue(_currentLocale, out var activeLocale) &&
                activeLocale.Entries.TryGetValue(key, out string localized))
            {
                return localized;
            }

            if (_locales.TryGetValue(FallbackLocaleCode, out var fallbackLocale) &&
                fallbackLocale.Entries.TryGetValue(key, out string fallbackValue))
            {
                return fallbackValue;
            }

            return key;
        }

        /// <inheritdoc />
        public string GetLocalizedString(string key, params object[] args)
        {
            string template = GetLocalizedString(key);
            if (args == null || args.Length == 0)
            {
                return template;
            }

            return string.Format(template, args);
        }

        /// <inheritdoc />
        public void SetLocale(string locale)
        {
            if (string.IsNullOrWhiteSpace(locale))
            {
                return;
            }

            if (_locales.ContainsKey(locale))
            {
                _currentLocale = _locales.Keys.First(k => string.Equals(k, locale, StringComparison.OrdinalIgnoreCase));
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetAvailableLocales() => _availableLocaleCodes;

        /// <inheritdoc />
        public Task LoadAsync()
        {
            return Task.CompletedTask;
        }
    }
}
