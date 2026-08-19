using UnityEngine;

namespace Beatitude.Infrastructure.Extensions
{
    /// <summary>
    /// Extension methods for Color manipulation.
    /// </summary>
    public static class ColorExtensions
    {
        /// <summary>
        /// Returns a copy of the Color with a modified alpha value.
        /// </summary>
        public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        /// <summary>
        /// Converts a Color to a hex string (e.g., "#RRGGBBAA").
        /// </summary>
        public static string ToHex(this Color color) => "#" + ColorUtility.ToHtmlStringRGBA(color);

        /// <summary>
        /// Parses a hex string into a Color.
        /// </summary>
        public static Color FromHex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color color))
            {
                return color;
            }
            Debug.LogWarning($"Failed to parse color from hex: {hex}");
            return Color.white;
        }

        /// <summary>
        /// Linearly interpolates between two colors.
        /// </summary>
        public static Color Lerp(Color a, Color b, float t) => Color.Lerp(a, b, t);
    }
}
