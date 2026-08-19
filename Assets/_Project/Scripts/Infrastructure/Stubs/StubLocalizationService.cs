using System.Collections.Generic;
using System.Threading.Tasks;
using Beatitude.Systems.Localization;
using UnityEngine;

namespace Beatitude.Infrastructure.Stubs
{
    /// <summary>
    /// Stub implementation of <see cref="ILocalizationService"/> for development and testing.
    /// Returns the key itself as the "localized" string.
    /// </summary>
    public sealed class StubLocalizationService : ILocalizationService
    {
        private static readonly IReadOnlyList<string> AvailableLocales = new[] { "en" };

        /// <inheritdoc />
        public string CurrentLocale { get; private set; } = "en";

        /// <inheritdoc />
        public string GetLocalizedString(string key) => key;

        /// <inheritdoc />
        public string GetLocalizedString(string key, params object[] args)
            => string.Format(key, args);

        /// <inheritdoc />
        public void SetLocale(string locale)
        {
            Debug.LogWarning($"[StubLocalizationService] SetLocale({locale}) called on stub.");
            CurrentLocale = locale;
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetAvailableLocales() => AvailableLocales;

        /// <inheritdoc />
        public Task LoadAsync()
        {
            Debug.LogWarning("[StubLocalizationService] LoadAsync called on stub.");
            return Task.CompletedTask;
        }
    }
}
