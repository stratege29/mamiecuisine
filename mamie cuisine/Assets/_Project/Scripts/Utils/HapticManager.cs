using UnityEngine;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Static wrapper for device haptic feedback.
    /// Provides Light / Medium / Heavy vibration tiers with a global enable toggle.
    /// Platform-specific implementations are compiled in conditionally; the editor
    /// and unsupported platforms are silent no-ops.
    /// </summary>
    public static class HapticManager
    {
        /// <summary>
        /// Master enable toggle. Set to false to suppress all vibrations (e.g. user preference).
        /// </summary>
        public static bool IsEnabled = true;

        // -------------------------------------------------------------------------
        // Public API
        // -------------------------------------------------------------------------

        /// <summary>
        /// Short, subtle vibration (~15 ms). Use for minor feedback: tile tap, menu hover.
        /// </summary>
        public static void Light()
        {
            if (!IsEnabled) return;
            Vibrate(15);
        }

        /// <summary>
        /// Medium vibration (~40 ms). Use for notable feedback: match success, button confirm.
        /// </summary>
        public static void Medium()
        {
            if (!IsEnabled) return;
            Vibrate(40);
        }

        /// <summary>
        /// Long, strong vibration (~80 ms). Use for impactful feedback: level complete, error.
        /// </summary>
        public static void Heavy()
        {
            if (!IsEnabled) return;
            Vibrate(80);
        }

        // -------------------------------------------------------------------------
        // Internal helpers
        // -------------------------------------------------------------------------

        /// <summary>
        /// Dispatches the vibration request to the correct platform back-end.
        /// </summary>
        private static void Vibrate(long milliseconds)
        {
#if UNITY_IOS && !UNITY_EDITOR
            // iOS does not expose duration control through the public API.
            // All three tiers map to the single system vibration pulse.
            Handheld.Vibrate();

#elif UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(milliseconds);
#endif
            // Editor and other platforms: intentional no-op.
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>
        /// Calls the Android Vibrator service via JNI.
        /// Requires VIBRATE permission in the AndroidManifest.
        /// </summary>
        private static void VibrateAndroid(long milliseconds)
        {
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator != null)
                    {
                        vibrator.Call("vibrate", milliseconds);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[HapticManager] Android vibration failed: {e.Message}");
            }
        }
#endif
    }
}
