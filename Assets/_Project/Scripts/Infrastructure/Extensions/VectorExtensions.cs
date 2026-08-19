using UnityEngine;

namespace Beatitude.Infrastructure.Extensions
{
    /// <summary>
    /// Extension methods for Vector structures.
    /// </summary>
    public static class VectorExtensions
    {
        /// <summary>
        /// Returns a copy of the Vector2 with a modified X value.
        /// </summary>
        public static Vector2 WithX(this Vector2 vector, float x) => new Vector2(x, vector.y);

        /// <summary>
        /// Returns a copy of the Vector2 with a modified Y value.
        /// </summary>
        public static Vector2 WithY(this Vector2 vector, float y) => new Vector2(vector.x, y);

        /// <summary>
        /// Returns a copy of the Vector3 with a modified X value.
        /// </summary>
        public static Vector3 WithX(this Vector3 vector, float x) => new Vector3(x, vector.y, vector.z);

        /// <summary>
        /// Returns a copy of the Vector3 with a modified Y value.
        /// </summary>
        public static Vector3 WithY(this Vector3 vector, float y) => new Vector3(vector.x, y, vector.z);

        /// <summary>
        /// Returns a copy of the Vector3 with a modified Z value.
        /// </summary>
        public static Vector3 WithZ(this Vector3 vector, float z) => new Vector3(vector.x, vector.y, z);

        /// <summary>
        /// Flattens a Vector3 into a Vector2 using the X and Z components.
        /// </summary>
        public static Vector2 Flat(this Vector3 vector) => new Vector2(vector.x, vector.z);

        /// <summary>
        /// Converts a Vector2 to a Vector3 in the XZ plane with Y=0.
        /// </summary>
        public static Vector3 ToVector3XZ(this Vector2 vector) => new Vector3(vector.x, 0f, vector.y);
    }
}
