using System;
using UnityEngine;

namespace Beatitude.Systems.Settings
{
    /// <summary>
    /// WCAG 2.1 color vision deficiency compensation modes.
    /// </summary>
    public enum ColorBlindMode
    {
        None = 0,
        Deuteranopia = 1,
        Protanopia = 2,
        Tritanopia = 3
    }

    /// <summary>Saved per input family. Keep the numeric IDs stable for old saves.</summary>
    public enum SteeringProfile
    {
        Classic = 0,
        Precision = 1,
        ShortReach = 2
    }

    /// <summary>
    /// Control scheme modes for motion accessibility.
    /// </summary>
    public enum AccessibilityInputMode
    {
        Gyro = 0,
        Touch = 1,
        GyroAndTouchHybrid = 2
    }

    /// <summary>
    /// Accessibility configuration container per the Phase 9 specification.
    /// Enforces safe parameter bounds and provides runtime colorblind palette transformations.
    /// </summary>
    [Serializable]
    public sealed class AccessibilitySettings
    {
        private float _gyroSensitivity = 1.0f;
        private float _gyroSmoothing = 0.35f;
        private float _textScale = 1.0f;

        /// <summary>Gets or sets the active colorblind compensation mode.</summary>
        public ColorBlindMode ColorBlindMode { get; set; } = ColorBlindMode.None;

        /// <summary>Gets or sets whether camera shake and intense transitions are disabled.</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>Gets or sets gyro sensitivity clamped to [0.3, 2.0].</summary>
        public float GyroSensitivity
        {
            get => _gyroSensitivity;
            set => _gyroSensitivity = Mathf.Clamp(value, 0.3f, 2.0f);
        }

        /// <summary>Gets or sets gyro EMA smoothing alpha clamped to [0.1, 0.9].</summary>
        public float GyroSmoothing
        {
            get => _gyroSmoothing;
            set => _gyroSmoothing = Mathf.Clamp(value, 0.1f, 0.9f);
        }

        /// <summary>Gets or sets whether tactile vibration feedback is enabled.</summary>
        public bool HapticsEnabled { get; set; } = true;

        /// <summary>Gets or sets whether visual subtitle glyphs are shown for key audio events.</summary>
        public bool AudioSubtitles { get; set; }

        /// <summary>Gets or sets the preferred motion control mode.</summary>
        public AccessibilityInputMode InputMode { get; set; } = AccessibilityInputMode.Gyro;

        /// <summary>Gets or sets UI typography scale clamped to [0.8, 1.5].</summary>
        public float TextScale
        {
            get => _textScale;
            set => _textScale = Mathf.Clamp(value, 0.8f, 1.5f);
        }

        /// <summary>
        /// Transforms a palette <paramref name="color"/> to maintain high perceptual contrast
        /// under the specified <paramref name="mode"/>.
        /// </summary>
        public static Color ApplyColorBlindTransform(Color color, ColorBlindMode mode)
        {
            switch (mode)
            {
                case ColorBlindMode.Deuteranopia:
                    // Shift greens toward warm amber/yellows and boost blue-yellow separation
                    return new Color(
                        Mathf.Clamp01(color.r * 0.625f + color.g * 0.375f),
                        Mathf.Clamp01(color.r * 0.70f + color.g * 0.30f),
                        color.b,
                        color.a);

                case ColorBlindMode.Protanopia:
                    return new Color(
                        Mathf.Clamp01(color.r * 0.567f + color.g * 0.433f),
                        Mathf.Clamp01(color.r * 0.558f + color.g * 0.442f),
                        color.b,
                        color.a);

                case ColorBlindMode.Tritanopia:
                    return new Color(
                        color.r,
                        Mathf.Clamp01(color.g * 0.95f + color.b * 0.05f),
                        Mathf.Clamp01(color.g * 0.433f + color.b * 0.567f),
                        color.a);

                case ColorBlindMode.None:
                default:
                    return color;
            }
        }
    }
}
