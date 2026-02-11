using UnityEngine;

namespace MamieCuisine.Utils
{
    /// <summary>
    /// Simple haptic feedback manager using Unity's built-in Handheld.Vibrate.
    /// Works on Android and iOS without external plugins.
    /// </summary>
    public static class HapticsManager
    {
        private static bool _hapticsEnabled = true;

        public static bool HapticsEnabled
        {
            get => _hapticsEnabled;
            set => _hapticsEnabled = value;
        }

        /// <summary>
        /// Light tap (match detected, button press)
        /// </summary>
        public static void Light()
        {
            if (!_hapticsEnabled) return;
            
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>
        /// Medium impact (swap tiles, power-up activated)
        /// </summary>
        public static void Medium()
        {
            if (!_hapticsEnabled) return;
            
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>
        /// Strong impact (special tile, mega combo)
        /// </summary>
        public static void Heavy()
        {
            if (!_hapticsEnabled) return;
            
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>
        /// Success pattern (level complete, 3 stars)
        /// </summary>
        public static void Success()
        {
            if (!_hapticsEnabled) return;
            
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>
        /// Warning/Error pattern (invalid move, fire low)
        /// </summary>
        public static void Warning()
        {
            if (!_hapticsEnabled) return;
            
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}