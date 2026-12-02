using System;
using System.Globalization;
using System.Threading.Tasks;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Save;
using MessagePipe;
using UnityEngine;

namespace Beatitude.Systems.Settings
{
    /// <summary>
    /// Production implementation of <see cref="ISettingsService"/> backed by <see cref="ISaveService"/>.
    /// Clamps setting ranges and publishes <see cref="SettingsChangedEvent"/> and <see cref="AudioVolumeChangedEvent"/> via MessagePipe.
    /// </summary>
    public sealed class SettingsService : ISettingsService
    {
        private readonly ISaveService _saveService;
        private readonly IPublisher<SettingsChangedEvent> _settingsPublisher;
        private readonly IPublisher<AudioVolumeChangedEvent> _volumePublisher;
        private readonly GameSettings _settings = new GameSettings();

        /// <summary>
        /// Initializes a new instance of the <see cref="SettingsService"/> class.
        /// </summary>
        public SettingsService(
            ISaveService saveService,
            IPublisher<SettingsChangedEvent> settingsPublisher = null,
            IPublisher<AudioVolumeChangedEvent> volumePublisher = null)
        {
            _saveService = saveService ?? throw new ArgumentNullException(nameof(saveService));
            _settingsPublisher = settingsPublisher;
            _volumePublisher = volumePublisher;
        }

        /// <inheritdoc />
        public float MasterVolume
        {
            get => _settings.MasterVolume;
            set
            {
                float clamped = Mathf.Clamp01(value);
                _settings.MasterVolume = clamped;
                _saveService.CurrentData.Settings.MasterVolume = clamped;
                _volumePublisher?.Publish(new AudioVolumeChangedEvent { Channel = "Master", Volume = clamped });
                PublishSettingChanged("MasterVolume", clamped.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <inheritdoc />
        public float MusicVolume
        {
            get => _settings.MusicVolume;
            set
            {
                float clamped = Mathf.Clamp01(value);
                _settings.MusicVolume = clamped;
                _saveService.CurrentData.Settings.MusicVolume = clamped;
                _volumePublisher?.Publish(new AudioVolumeChangedEvent { Channel = "Music", Volume = clamped });
                PublishSettingChanged("MusicVolume", clamped.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <inheritdoc />
        public float SfxVolume
        {
            get => _settings.SfxVolume;
            set
            {
                float clamped = Mathf.Clamp01(value);
                _settings.SfxVolume = clamped;
                _saveService.CurrentData.Settings.SfxVolume = clamped;
                _volumePublisher?.Publish(new AudioVolumeChangedEvent { Channel = "SFX", Volume = clamped });
                PublishSettingChanged("SfxVolume", clamped.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <inheritdoc />
        public bool HapticsEnabled
        {
            get => _settings.HapticsEnabled;
            set
            {
                _settings.HapticsEnabled = value;
                _saveService.CurrentData.Settings.HapticsEnabled = value;
                PublishSettingChanged("HapticsEnabled", value.ToString());
            }
        }

        /// <inheritdoc />
        public bool ReducedMotion
        {
            get => _settings.ReducedMotion;
            set
            {
                _settings.ReducedMotion = value;
                _saveService.CurrentData.Settings.ReducedMotion = value;
                PublishSettingChanged(nameof(ReducedMotion), value.ToString());
            }
        }

        /// <inheritdoc />
        public string InputMode
        {
            get => _settings.InputMode;
            set
            {
                string mode = string.IsNullOrWhiteSpace(value) ? "Gyroscope" : value;
                _settings.InputMode = mode;
                _saveService.CurrentData.Settings.InputMode = mode;
                PublishSettingChanged("InputMode", mode);
            }
        }

        /// <inheritdoc />
        public float GyroSensitivity
        {
            get => _settings.GyroSensitivity;
            set
            {
                float clamped = Mathf.Clamp(value, 0.3f, 2.0f);
                _settings.GyroSensitivity = clamped;
                _saveService.CurrentData.Settings.GyroSensitivity = clamped;
                PublishSettingChanged("GyroSensitivity", clamped.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <inheritdoc />
        public async Task LoadAsync()
        {
            await _saveService.LoadAsync();
            ApplyLoadedData();
        }

        public void ApplyLoadedData()
        {
            var dto = _saveService.CurrentData.Settings;
            _settings.MasterVolume = Mathf.Clamp01(dto.MasterVolume);
            _settings.MusicVolume = Mathf.Clamp01(dto.MusicVolume);
            _settings.SfxVolume = Mathf.Clamp01(dto.SfxVolume);
            _settings.HapticsEnabled = dto.HapticsEnabled;
            _settings.ReducedMotion = dto.ReducedMotion;
            _settings.InputMode = string.IsNullOrWhiteSpace(dto.InputMode) ? "Gyroscope" : dto.InputMode;
            _settings.GyroSensitivity = Mathf.Clamp(dto.GyroSensitivity, 0.3f, 2.0f);
            _settings.GyroSmoothing = Mathf.Clamp(dto.GyroSmoothing, 0.1f, 0.9f);
            _settings.Locale = string.IsNullOrWhiteSpace(dto.Locale) ? "en" : dto.Locale;
        }

        /// <inheritdoc />
        public async Task SaveAsync()
        {
            await _saveService.SaveAsync();
        }

        private void PublishSettingChanged(string key, string value)
        {
            _settingsPublisher?.Publish(new SettingsChangedEvent
            {
                SettingKey = key,
                NewValue = value
            });
        }
    }
}
