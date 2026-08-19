using System;

namespace Beatitude.Core.Utilities
{
    /// <summary>
    /// Provides pure math helper methods.
    /// </summary>
    public static class MathExtensions
    {
        /// <summary>
        /// Remaps a value from one range to another.
        /// </summary>
        public static float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            if (ApproximatelyEqual(fromMin, fromMax)) return toMin;
            float t = (value - fromMin) / (fromMax - fromMin);
            return toMin + t * (toMax - toMin);
        }

        /// <summary>
        /// Clamps a value between 0 and 1.
        /// </summary>
        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        /// <summary>
        /// Clamps a value between a minimum and maximum value.
        /// </summary>
        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>
        /// Checks if two floating-point values are approximately equal.
        /// </summary>
        public static bool ApproximatelyEqual(float a, float b, float epsilon = 1e-6f)
        {
            return Math.Abs(a - b) < epsilon;
        }

        /// <summary>
        /// Linearly interpolates between two values.
        /// </summary>
        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        /// <summary>
        /// Calculates the interpolation parameter t for a value within a range.
        /// </summary>
        public static float InverseLerp(float a, float b, float value)
        {
            if (ApproximatelyEqual(a, b)) return 0f;
            return Clamp01((value - a) / (b - a));
        }

        /// <summary>
        /// Performs smooth Hermite interpolation between 0 and 1.
        /// </summary>
        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3.0f - 2.0f * t);
        }

        /// <summary>
        /// Wraps an angle in degrees to the [-180, 180] range.
        /// </summary>
        public static float WrapAngle(float angle)
        {
            angle %= 360f;
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            return angle;
        }
    }
}
