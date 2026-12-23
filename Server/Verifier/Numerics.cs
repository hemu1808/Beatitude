using System;

// Headless adapter for the numeric operations used by the shared body and wind sources.
// Keep single-precision operation order, banker's rounding and the normalization threshold.
namespace UnityEngine
{
    public readonly record struct Vector3(float x, float y, float z);
    public readonly record struct Vector2(float x, float y)
    {
        public static Vector2 zero => default;
        public static Vector2 right => new(1, 0);
        public static Vector2 up => new(0, 1);
        public float sqrMagnitude => Dot(this, this);
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector2 normalized => magnitude > 1e-5f ? this / magnitude : default;
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new(a.x * b, a.y * b);
        public static Vector2 operator *(float a, Vector2 b) => b * a;
        public static Vector2 operator /(Vector2 a, float b) => new(a.x / b, a.y / b);
    }

    public static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Clamp(float a, float min, float max) => Math.Clamp(a, min, max);
        public static float Clamp01(float a) => Math.Clamp(a, 0, 1);
        public static float Abs(float a) => MathF.Abs(a);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float MoveTowards(float a, float b, float step) =>
            MathF.Abs(b - a) <= step ? b : a + Math.Sign(b - a) * step;
    }
}
