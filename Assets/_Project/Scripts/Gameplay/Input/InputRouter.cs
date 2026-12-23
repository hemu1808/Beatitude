using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Infrastructure.Events;
using Beatitude.Systems.Settings;
using MessagePipe;
using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Selects and manages the active <see cref="IMotionInputProvider"/>.
    /// Sensors take priority. In the Editor, keyboard takes precedence over the simulated touch joystick.
    /// Respects user's explicit preference in settings and implements <see cref="IMotionInputProvider"/>
    /// so consumers can inject the router transparently.
    /// </summary>
    public sealed class InputRouter : IMotionInputProvider, IDisposable
    {
        private readonly IReadOnlyList<IMotionInputProvider> _providers;
        private readonly ISettingsService _settings;
        private readonly SensorSettings _sensorSettings;
        private readonly IDisposable _settingsSubscription;
        private IMotionInputProvider _active;
        private bool _disposed;

        /// <summary>The currently active input provider.</summary>
        public IMotionInputProvider ActiveProvider => _active;

        /// <summary>Human-readable name of the active provider.</summary>
        public string ActiveProviderName => _active?.DisplayName ?? "None";

        /// <inheritdoc />
        public bool IsAvailable => _active?.IsAvailable ?? false;

        /// <inheritdoc />
        public string DisplayName => ActiveProviderName;

        /// <inheritdoc />
        public int Priority => _active?.Priority ?? 0;

        /// <inheritdoc />
        public bool IsEnabled => _active?.IsEnabled ?? false;

        public InputRouter(
            IEnumerable<IMotionInputProvider> providers,
            ISettingsService settings = null,
            ISubscriber<SettingsChangedEvent> settingsChangedSubscriber = null,
            SensorSettings sensorSettings = null)
        {
            if (providers == null) throw new ArgumentNullException(nameof(providers));

            _settings = settings;
            _sensorSettings = sensorSettings;
            // Store sorted by priority descending
            _providers = providers
                .Where(p => p != null && !(p is InputRouter))
                .OrderByDescending(p => p.Priority)
                .ToList()
                .AsReadOnly();

            if (settingsChangedSubscriber != null)
            {
                _settingsSubscription = settingsChangedSubscriber.Subscribe(OnSettingsChanged);
            }
        }

        /// <inheritdoc />
        public void OrientationChanged()
        {
            foreach (var provider in _providers)
                if (provider is AccelerometerInputProvider gravity) gravity.ResetCalibration();
            Enable();
        }

        public void Enable() => _active?.Enable();

        /// <inheritdoc />
        public void Disable() => _active?.Disable();

        /// <summary>
        /// Initializes the router by honoring user settings if available, or auto-selecting the highest-priority available provider.
        /// Call once after construction.
        /// </summary>
        public void Initialize()
        {
            Initialize(_settings?.InputMode);
        }

        /// <summary>
        /// Initializes with a specific provider preference (from user settings).
        /// Falls back to auto-select if the preferred provider is unavailable.
        /// </summary>
        public void Initialize(string preferredProviderName)
        {
            ApplySensitivity();
            if (!string.IsNullOrEmpty(preferredProviderName))
            {
                var preferred = _providers.FirstOrDefault(
                    p => string.Equals(p.DisplayName, preferredProviderName, StringComparison.OrdinalIgnoreCase));

                if (preferred != null && preferred.IsAvailable)
                {
                    SetActiveProvider(preferred);
                    return;
                }
            }
            AutoSelectBest();
        }

        /// <summary>
        /// Gets the tilt vector from the active provider.
        /// Returns Vector2.zero if no provider is active.
        /// </summary>
        public Vector2 GetTiltVector()
        {
            if (_active == null || !_active.IsEnabled)
                return Vector2.zero;

            return _active.GetTiltVector();
        }

        /// <summary>Switches to a named provider. No-op if name doesn't match any provider.</summary>
        public bool SwitchTo(string providerName)
        {
            var provider = _providers.FirstOrDefault(
                p => string.Equals(p.DisplayName, providerName, StringComparison.OrdinalIgnoreCase));

            if (provider == null || !provider.IsAvailable)
                return false;

            SetActiveProvider(provider);
            return true;
        }

        /// <summary>Switches to the next best available fallback provider.</summary>
        public void SwitchToFallback()
        {
            var fallback = _providers.FirstOrDefault(
                p => p.IsAvailable && p != _active);

            if (fallback != null)
            {
                SetActiveProvider(fallback);
            }
        }

        /// <summary>Returns display names of all available providers.</summary>
        public string[] GetAvailableProviders()
        {
            return _providers
                .Where(p => p.IsAvailable)
                .Select(p => p.DisplayName)
                .ToArray();
        }

        /// <summary>Returns display names of ALL registered providers (available or not).</summary>
        public string[] GetAllProviders()
        {
            return _providers
                .Select(p => $"{p.DisplayName} ({(p.IsAvailable ? "Available" : "Unavailable")})")
                .ToArray();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _settingsSubscription?.Dispose();

            if (_active != null)
            {
                _active.Disable();
                _active = null;
            }
        }

        private void OnSettingsChanged(SettingsChangedEvent evt)
        {
            if (_disposed) return;
            if (evt.SettingKey == nameof(ISettingsService.GyroSensitivity)) ApplySensitivity();
            if (string.Equals(evt.SettingKey, "InputMode", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrEmpty(evt.NewValue))
            {
                if (!SwitchTo(evt.NewValue))
                {
                    AutoSelectBest();
                }
            }
        }

        private void ApplySensitivity()
        {
            if (_settings != null && _sensorSettings != null) _sensorSettings.Sensitivity = _settings.GyroSensitivity;
        }

        private void AutoSelectBest()
        {
            var best = _providers.FirstOrDefault(p => p.IsAvailable);
            if (best != null)
            {
                SetActiveProvider(best);
            }
        }

        private void SetActiveProvider(IMotionInputProvider provider)
        {
            if (_active == provider) return;

            _active?.Disable();
            _active = provider;
            _active.Enable();
        }
    }
}
