using System.Collections.Generic;
using System.Threading.Tasks;

namespace Beatitude.Systems.Localization
{
    /// <summary>
    /// Provides localization string fetching and locale management.
    /// </summary>
    public interface ILocalizationService
    {
        /// <summary>
        /// Gets the currently active locale code.
        /// </summary>
        string CurrentLocale { get; }

        /// <summary>
        /// Gets a localized string by key.
        /// </summary>
        string GetLocalizedString(string key);

        /// <summary>
        /// Gets a localized string formatted with arguments.
        /// </summary>
        string GetLocalizedString(string key, params object[] args);

        /// <summary>
        /// Sets the active locale.
        /// </summary>
        void SetLocale(string locale);

        /// <summary>
        /// Returns a list of available locales.
        /// </summary>
        IReadOnlyList<string> GetAvailableLocales();

        /// <summary>
        /// Loads the localization data asynchronously.
        /// </summary>
        Task LoadAsync();
    }
}
