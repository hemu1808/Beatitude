using UnityEngine;

namespace Beatitude.Infrastructure.Extensions
{
    /// <summary>
    /// Extension methods for Unity Objects.
    /// </summary>
    public static class UnityObjectExtensions
    {
        /// <summary>
        /// Returns the object if it is alive (not destroyed), otherwise returns null.
        /// </summary>
        /// <typeparam name="T">The type of the Unity Object.</typeparam>
        /// <param name="obj">The object to check.</param>
        /// <returns>The object or null.</returns>
        public static T OrNull<T>(this T obj) where T : UnityEngine.Object
        {
            return obj == null ? null : obj;
        }

        /// <summary>
        /// Checks if a Unity Object is currently alive and not destroyed.
        /// </summary>
        /// <typeparam name="T">The type of the Unity Object.</typeparam>
        /// <param name="obj">The object to check.</param>
        /// <returns>True if the object is alive, false otherwise.</returns>
        public static bool IsAlive<T>(this T obj) where T : UnityEngine.Object
        {
            return obj != null;
        }

        /// <summary>
        /// Destroys a Unity Object safely, using DestroyImmediate in the editor and Destroy at runtime.
        /// </summary>
        /// <param name="obj">The object to destroy.</param>
        public static void DestroyImmediateInEditor(this UnityEngine.Object obj)
        {
            if (obj == null) return;
            
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
#else
            UnityEngine.Object.Destroy(obj);
#endif
        }
    }
}
