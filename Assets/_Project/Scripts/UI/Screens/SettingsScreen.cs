using Beatitude.Systems.Localization;
using Beatitude.Systems.Settings;
using Cysharp.Threading.Tasks;

namespace Beatitude.UI.Screens
{
    /// <summary>
    /// Settings screen binding audio volumes, gyro sensitivity, input mode, haptics, and language selection
    /// to <see cref="ISettingsService"/> and <see cref="ILocalizationService"/>.
    /// </summary>
    public sealed class SettingsScreen : IScreen
    {
        private readonly ISettingsService _settingsService;
        private readonly ILocalizationService _localizationService;

        /// <inheritdoc />
        public string ScreenName => "SettingsScreen";

        /// <inheritdoc />
        public bool IsVisible { get; private set; }

        public SettingsScreen(ISettingsService settingsService, ILocalizationService localizationService = null)
        {
            _settingsService = settingsService;
            _localizationService = localizationService;
        }

        /// <inheritdoc />
        public UniTask OnEnterAsync(object parameter = null)
        {
            IsVisible = true;
            return UniTask.CompletedTask;
        }

        /// <inheritdoc />
        public async UniTask OnExitAsync()
        {
            IsVisible = false;
            if (_settingsService != null)
            {
                await _settingsService.SaveAsync();
            }
        }

        /// <inheritdoc />
        public void OnPause() => IsVisible = false;

        /// <inheritdoc />
        public void OnResume() => IsVisible = true;

        public void SetMasterVolume(float volume)
        {
            if (_settingsService != null) _settingsService.MasterVolume = volume;
        }

        public void SetGyroSensitivity(float sensitivity)
        {
            if (_settingsService != null) _settingsService.GyroSensitivity = sensitivity;
        }

        public void SetInputMode(string mode)
        {
            if (_settingsService != null) _settingsService.InputMode = mode;
        }

        public void SetLocale(string localeCode)
        {
            _localizationService?.SetLocale(localeCode);
        }
    }
}
