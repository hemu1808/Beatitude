using System;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Beatitude.Audio
{
    /// <summary>Native feedback is optional. Leave silent devices and system preferences alone.</summary>
    public static class MobileHaptics
    {
        // android.view.HapticFeedbackConstants. CONFIRM was added in Android 11 (API 30).
        public static int AndroidEffect(HapticIntensity intensity, int sdk) => intensity switch
        {
            HapticIntensity.Light => 4,   // CLOCK_TICK
            HapticIntensity.Medium => 1,  // VIRTUAL_KEY
            HapticIntensity.Heavy => 0,   // LONG_PRESS
            HapticIntensity.Success => sdk >= 30 ? 16 : 6, // CONFIRM or CONTEXT_CLICK
            _ => -1
        };

#if UNITY_ANDROID && !UNITY_EDITOR
        private static int _sdk;

        private static void PerformOnView(HapticIntensity intensity)
        {
            try
            {
                // Unity owns currentActivity. Do not retain it across Activity recreation.
                var activity = AndroidApplication.currentActivity;
                if (activity == null || !activity.Call<bool>("hasWindowFocus")) return;
                if (_sdk == 0)
                {
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    _sdk = version.GetStatic<int>("SDK_INT");
                }
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                using var view = window?.Call<AndroidJavaObject>("getDecorView");
                view?.Call<bool>("performHapticFeedback", AndroidEffect(intensity, _sdk));
            }
            catch (AndroidJavaException)
            {
                // A queued impact can outlive the Android window during suspend.
            }
        }
#elif UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void BeatitudePlayHaptic(int intensity);
#endif

        internal static void Play(HapticIntensity intensity)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidApplication.InvokeOnUIThread(() => PerformOnView(intensity));
#elif UNITY_IOS && !UNITY_EDITOR
            BeatitudePlayHaptic((int)intensity);
#endif
        }
    }
}
