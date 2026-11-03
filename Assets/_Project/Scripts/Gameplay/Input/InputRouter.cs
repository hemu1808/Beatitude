using System;
using System.Collections.Generic;
using System.Linq;
using Beatitude.Systems.Settings;
using UnityEngine;

namespace Beatitude.Gameplay.Input
{
    /// <summary>
    /// Selects and manages the active IMotionInputProvider.
    /// Priority: Gyroscope (100) > Accelerometer (75) > TouchJoystick (50) > Keyboard (25)
    /// Respects user's explicit preference in settings.
    /// </summary>
    /// <remarks>
    /// Architecture: Constructed with all available providers via VContainer.
    /// Call Initialize() after construction to auto-select the best provider.
    /// Call SwitchTo(name) to manually switch. Call GetTiltVector() each frame.
    /// </remarks>
    public sealed class InputRouter : IDisposable
    {
        private readonly IReadOnlyList<IMotionInputProvider> _providers;
        private readonly ISettingsService _settings;
        private IMotionInputProvider _active;
        private bool _disposed;

        /// <summary>The currently active input provider.</summary>
        public IMotionInputProvider ActiveProvider => _active;

        /// <summary>Human-readable name of the active provider.</summary>
        public string ActiveProviderName => _active?.DisplayName ?? "None";

        public InputRouter(IEnumerable<IMotionInputProvider> providers, ISettingsService settings = null)
        {
            if (providers == null) throw new ArgumentNullException(nameof(providers));

            _settings = settings;
            // Store sorted by priority descending
            _providers = providers
                .OrderByDescending(p => p.Priority)
                .ToList()
                .AsReadOnly();
        }

        /// <summary>
        /// Initializes the router by honoring user settings if available, or auto-selecting the highest-priority available provider.
        /// Call once after construction.
        /// </summary>
        public void Initialize()
        {
            if (_settings != null && !string.IsNullOrEmpty(_settings.InputMode))
            {
                Initialize(_settings.InputMode);
                return;
            }

            AutoSelectBest();
        }

        /// <summary>
        /// Initializes with a specific provider preference (from user settings).
        /// Falls back to auto-select if the preferred provider is unavailable.
        /// </summary>
        public void Initialize(string preferredProviderName)
        {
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

            if (_active != null)
            {
                _active.Disable();
                _active = null;
            }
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
