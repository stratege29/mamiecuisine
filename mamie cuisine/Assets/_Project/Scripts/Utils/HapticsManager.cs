using UnityEngine;
using System.Runtime.InteropServices;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Platform-specific haptic feedback manager with differentiated vibration intensities.
    /// Uses Android VibrationEffect API (API 26+) via JNI and iOS UIImpactFeedbackGenerator via native plugin.
    /// Falls back to Handheld.Vibrate() on older Android devices.
    /// </summary>
    public static class HapticsManager
    {
        private static bool _hapticsEnabled = true;
        private static bool _initialized;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void _TriggerImpactFeedback(int style);
#endif

        /// <summary>
        /// Whether haptic feedback is enabled. Persisted in PlayerPrefs under "Vibrations".
        /// </summary>
        public static bool HapticsEnabled
        {
            get => _hapticsEnabled;
            set
            {
                _hapticsEnabled = value;
                PlayerPrefs.SetInt("Vibrations", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// Loads the haptics preference from PlayerPrefs. Call once at app startup.
        /// </summary>
        public static void Initialize()
        {
            _hapticsEnabled = PlayerPrefs.GetInt("Vibrations", 1) == 1;
            _initialized = true;
        }

        /// <summary>
        /// Light tap (match detected, button press). 10 ms vibration.
        /// </summary>
        public static void Light()
        {
            if (!_hapticsEnabled) return;
            EnsureInitialized();

#if UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(GameConstants.HAPTIC_LIGHT_MS);
#elif UNITY_IOS && !UNITY_EDITOR
            TriggerIOSHaptic(0); // UIImpactFeedbackStyleLight
#endif
        }

        /// <summary>
        /// Medium impact (swap tiles, power-up activated). 30 ms vibration.
        /// </summary>
        public static void Medium()
        {
            if (!_hapticsEnabled) return;
            EnsureInitialized();

#if UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(GameConstants.HAPTIC_MEDIUM_MS);
#elif UNITY_IOS && !UNITY_EDITOR
            TriggerIOSHaptic(1); // UIImpactFeedbackStyleMedium
#endif
        }

        /// <summary>
        /// Strong impact (special tile, mega combo). 80 ms vibration.
        /// </summary>
        public static void Heavy()
        {
            if (!_hapticsEnabled) return;
            EnsureInitialized();

#if UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(GameConstants.HAPTIC_HEAVY_MS);
#elif UNITY_IOS && !UNITY_EDITOR
            TriggerIOSHaptic(2); // UIImpactFeedbackStyleHeavy
#endif
        }

        /// <summary>
        /// Custom vibration with specified duration in milliseconds.
        /// On iOS, maps to the closest feedback style based on duration.
        /// </summary>
        /// <param name="durationMs">Vibration duration in milliseconds.</param>
        public static void Custom(int durationMs)
        {
            if (!_hapticsEnabled) return;
            EnsureInitialized();

#if UNITY_ANDROID && !UNITY_EDITOR
            VibrateAndroid(durationMs);
#elif UNITY_IOS && !UNITY_EDITOR
            int style = durationMs <= 20 ? 0 : durationMs <= 50 ? 1 : 2;
            TriggerIOSHaptic(style);
#endif
        }

        /// <summary>
        /// Success pattern (level complete, 3 stars). Double-tap pattern.
        /// Pattern: [0, 20, 80, 20] — wait 0ms, vibrate 20ms, wait 80ms, vibrate 20ms.
        /// </summary>
        public static void Success()
        {
            if (!_hapticsEnabled) return;
            EnsureInitialized();

#if UNITY_ANDROID && !UNITY_EDITOR
            VibratePatternAndroid(new long[] { 0, 20, 80, 20 });
#elif UNITY_IOS && !UNITY_EDITOR
            TriggerIOSHaptic(1); // Medium for success
#endif
        }

        /// <summary>
        /// Warning/Error pattern (invalid move, fire low). Triple-tap pattern.
        /// Pattern: [0, 15, 60, 15, 60, 15] — three quick taps.
        /// </summary>
        public static void Warning()
        {
            if (!_hapticsEnabled) return;
            EnsureInitialized();

#if UNITY_ANDROID && !UNITY_EDITOR
            VibratePatternAndroid(new long[] { 0, 15, 60, 15, 60, 15 });
#elif UNITY_IOS && !UNITY_EDITOR
            TriggerIOSHaptic(2); // Heavy for warning
#endif
        }

        private static void EnsureInitialized()
        {
            if (!_initialized)
            {
                Initialize();
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>
        /// Vibrates on Android using VibrationEffect.createOneShot (API 26+),
        /// with fallback to the legacy Vibrator.vibrate(long) for older devices.
        /// </summary>
        private static void VibrateAndroid(int durationMs)
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;

                    int sdkInt = GetAndroidSDKLevel();
                    if (sdkInt >= 26)
                    {
                        // API 26+: Use VibrationEffect for precise duration control
                        using (var vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                        {
                            int amplitude = -1; // DEFAULT_AMPLITUDE
                            using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>(
                                "createOneShot", (long)durationMs, amplitude))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                    }
                    else
                    {
                        // Legacy fallback: no amplitude control
                        vibrator.Call("vibrate", (long)durationMs);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[HapticsManager] Android vibration failed: {e.Message}");
            }
        }

        /// <summary>
        /// Vibrates a pattern on Android using VibrationEffect.createWaveform (API 26+),
        /// with fallback to the legacy Vibrator.vibrate(long[], int) for older devices.
        /// </summary>
        private static void VibratePatternAndroid(long[] pattern)
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null) return;

                    int sdkInt = GetAndroidSDKLevel();
                    if (sdkInt >= 26)
                    {
                        using (var vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var effect = vibrationEffectClass.CallStatic<AndroidJavaObject>(
                            "createWaveform", pattern, -1))
                        {
                            vibrator.Call("vibrate", effect);
                        }
                    }
                    else
                    {
                        vibrator.Call("vibrate", pattern, -1);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[HapticsManager] Android vibration pattern failed: {e.Message}");
            }
        }

        private static int _cachedSDKLevel = -1;

        private static int GetAndroidSDKLevel()
        {
            if (_cachedSDKLevel >= 0) return _cachedSDKLevel;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    _cachedSDKLevel = version.GetStatic<int>("SDK_INT");
                }
            }
            catch
            {
                _cachedSDKLevel = 21; // Fallback to Lollipop minimum
            }
            return _cachedSDKLevel;
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        private static void TriggerIOSHaptic(int style)
        {
            try
            {
                _TriggerImpactFeedback(style);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[HapticsManager] iOS haptic failed: {e.Message}");
            }
        }
#endif
    }
}
