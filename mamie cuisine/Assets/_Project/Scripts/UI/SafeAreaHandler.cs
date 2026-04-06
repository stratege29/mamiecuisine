using UnityEngine;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Adjusts a RectTransform to respect the device safe area (notches, rounded corners, nav bars).
    /// Automatically handles orientation changes and device rotation by polling for safe area changes.
    /// Attach this component to a Panel RectTransform that should fit within the safe area.
    ///
    /// Usage:
    ///   - Attach to a full-screen Canvas panel
    ///   - The panel will automatically resize to avoid notches and system UI
    ///   - Works on devices with notches (iPhone X+, modern Android with punch holes)
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaHandler : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Settings")]
        [Tooltip("Whether to apply safe area on all platforms or mobile-only")]
        [SerializeField] private bool _applyOnAllPlatforms = false;

        [Tooltip("Enable debug logging for safe area changes")]
        [SerializeField] private bool _enableDebugLogs = false;

        #endregion

        #region Private State

        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        // Only poll for orientation/safe area changes every N frames
        private const int k_PollInterval = 30;
        private int _pollCounter;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        private void Start()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            // Poll at reduced frequency - orientation/safe area changes never happen every frame
            _pollCounter++;
            if (_pollCounter < k_PollInterval) return;
            _pollCounter = 0;

            if (HasSafeAreaChanged())
            {
                ApplySafeArea();
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Checks if the safe area or screen size has changed since the last frame.
        /// </summary>
        private bool HasSafeAreaChanged()
        {
            Rect currentSafeArea = Screen.safeArea;
            Vector2Int currentScreenSize = new Vector2Int(Screen.width, Screen.height);

            if (currentSafeArea != _lastSafeArea || currentScreenSize != _lastScreenSize)
            {
                _lastSafeArea = currentSafeArea;
                _lastScreenSize = currentScreenSize;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Applies the safe area to the RectTransform by adjusting anchor offsets.
        /// Converts screen-space safe area rect to normalized anchors.
        /// </summary>
        private void ApplySafeArea()
        {
            if (_rectTransform == null)
            {
                Debug.LogError("[SafeAreaHandler] RectTransform is null! Cannot apply safe area.");
                return;
            }

            // Skip on non-mobile platforms if configured
            if (!_applyOnAllPlatforms)
            {
#if !UNITY_ANDROID && !UNITY_IOS
                return;
#endif
            }

            Rect safeArea = Screen.safeArea;
            Vector2 screenSize = new Vector2(Screen.width, Screen.height);

            // Convert safe area to normalized anchors (0-1 range)
            Vector2 anchorMin = safeArea.position / screenSize;
            Vector2 anchorMax = (safeArea.position + safeArea.size) / screenSize;

            // Apply anchors
            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;

            // Reset offsets (anchors define the rect fully)
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;

            if (_enableDebugLogs)
            {
                Debug.Log($"[SafeAreaHandler] Applied safe area: {safeArea} | Screen: {screenSize} | Anchors: {anchorMin} to {anchorMax}");
            }
        }

        #endregion
    }
}
