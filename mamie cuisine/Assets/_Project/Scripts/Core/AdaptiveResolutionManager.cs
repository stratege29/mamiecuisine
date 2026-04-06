using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MamieCuisine.Utils;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Manages runtime resolution scaling to maintain stable FPS on budget phones.
    /// Uses URP render scale for smooth, artifact-free resolution changes.
    ///
    /// Budget phones start at 0.67x render scale (720p equivalent on 1080p screens).
    /// If FPS drops below 25 sustained, resolution drops by 10% steps (minimum 50%).
    /// If FPS stays above 55 for 10 seconds, resolution increases by 10% steps.
    ///
    /// Initialization order: 4 (after AdaptiveQualityManager).
    /// </summary>
    public class AdaptiveResolutionManager : Singleton<AdaptiveResolutionManager>
    {
        #region Fields

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = false;

        [Header("Resolution Settings")]
        [SerializeField]
        [Tooltip("Minimum render scale (0.5 = 50% resolution). Never goes below this.")]
        private float _minRenderScale = 0.5f;

        [SerializeField]
        [Tooltip("Step size for resolution changes (0.1 = 10%).")]
        private float _scaleStep = 0.1f;

        [Header("FPS Thresholds")]
        [SerializeField]
        [Tooltip("FPS below this triggers resolution reduction.")]
        private float _lowFpsThreshold = 25f;

        [SerializeField]
        [Tooltip("Seconds of low FPS before reducing resolution.")]
        private float _lowFpsDuration = 3f;

        [SerializeField]
        [Tooltip("FPS above this triggers resolution increase.")]
        private float _highFpsThreshold = 55f;

        [SerializeField]
        [Tooltip("Seconds of high FPS before increasing resolution.")]
        private float _highFpsDuration = 10f;

        // State
        private float _targetRenderScale = 1.0f;
        private float _maxRenderScale = 1.0f;
        private bool _isLocked;

        // FPS monitoring (reads from AdaptiveQualityManager to avoid duplicate work)
        private float _lowFpsTimer;
        private float _highFpsTimer;
        private float _checkTimer;
        private const float CHECK_INTERVAL = 2f;

        // URP asset reference
        private UniversalRenderPipelineAsset _urpAsset;

        #endregion

        #region Properties

        /// <summary>
        /// Current render scale (0.5 to 1.0).
        /// </summary>
        public float CurrentRenderScale => _targetRenderScale;

        /// <summary>
        /// Whether resolution scaling is locked (user setting override).
        /// </summary>
        public bool IsLocked => _isLocked;

        /// <summary>
        /// Maximum render scale for this device tier. Budget = 0.67, Mid/High = 1.0.
        /// </summary>
        public float MaxRenderScale => _maxRenderScale;

        #endregion

        #region Unity Lifecycle

        protected override void OnSingletonInitialized()
        {
            _urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            if (_urpAsset == null)
            {
                Debug.LogWarning("[AdaptiveResolutionManager] No URP asset found. Resolution scaling disabled.");
                return;
            }

            DetermineInitialScale();
            ApplyRenderScale();

            LogDebug($"Initial render scale: {_targetRenderScale:F2} " +
                     $"(max: {_maxRenderScale:F2}, device RAM: {SystemInfo.systemMemorySize} MB)");
        }

        private void Update()
        {
            if (_urpAsset == null || _isLocked) return;

            _checkTimer += Time.unscaledDeltaTime;
            if (_checkTimer < CHECK_INTERVAL) return;
            _checkTimer = 0f;

            EvaluateFpsAndAdjust();
        }

        #endregion

        #region Initialization

        private void DetermineInitialScale()
        {
            int ramMB = SystemInfo.systemMemorySize;

            if (ramMB < GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB)
            {
                // Budget phone: start at 0.67x (720p on 1080p)
                _maxRenderScale = GameConstants.ADAPTIVE_RES_BUDGET_SCALE;
                _targetRenderScale = GameConstants.ADAPTIVE_RES_BUDGET_SCALE;
            }
            else
            {
                // Mid and High: native resolution
                _maxRenderScale = 1.0f;
                _targetRenderScale = 1.0f;
            }
        }

        #endregion

        #region FPS Evaluation

        private void EvaluateFpsAndAdjust()
        {
            // Read FPS from AdaptiveQualityManager if available, otherwise compute locally
            float currentFps = GetCurrentFps();

            if (currentFps < _lowFpsThreshold)
            {
                _lowFpsTimer += CHECK_INTERVAL;
                _highFpsTimer = 0f;

                if (_lowFpsTimer >= _lowFpsDuration)
                {
                    TryReduceResolution();
                    _lowFpsTimer = 0f;
                }
            }
            else if (currentFps > _highFpsThreshold)
            {
                _highFpsTimer += CHECK_INTERVAL;
                _lowFpsTimer = 0f;

                if (_highFpsTimer >= _highFpsDuration)
                {
                    TryIncreaseResolution();
                    _highFpsTimer = 0f;
                }
            }
            else
            {
                _lowFpsTimer = 0f;
                _highFpsTimer = 0f;
            }
        }

        private float GetCurrentFps()
        {
            if (AdaptiveQualityManager.HasInstance)
            {
                return AdaptiveQualityManager.Instance.RollingFps;
            }

            // Fallback: compute from last frame
            float dt = Time.unscaledDeltaTime;
            return dt > 0f ? 1f / dt : 60f;
        }

        #endregion

        #region Resolution Adjustment

        private void TryReduceResolution()
        {
            float newScale = _targetRenderScale - _scaleStep;
            newScale = Mathf.Max(newScale, _minRenderScale);

            if (Mathf.Approximately(newScale, _targetRenderScale)) return;

            LogDebug($"Reducing render scale: {_targetRenderScale:F2} -> {newScale:F2}");
            _targetRenderScale = newScale;
            ApplyRenderScale();
        }

        private void TryIncreaseResolution()
        {
            float newScale = _targetRenderScale + _scaleStep;
            newScale = Mathf.Min(newScale, _maxRenderScale);

            if (Mathf.Approximately(newScale, _targetRenderScale)) return;

            LogDebug($"Increasing render scale: {_targetRenderScale:F2} -> {newScale:F2}");
            _targetRenderScale = newScale;
            ApplyRenderScale();
        }

        private void ApplyRenderScale()
        {
            if (_urpAsset != null)
            {
                _urpAsset.renderScale = _targetRenderScale;
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Locks resolution to a specific render scale. Disables automatic adjustment.
        /// Pass -1 to unlock and resume automatic adjustment.
        /// </summary>
        /// <param name="renderScale">Render scale to lock to (0.5 to 1.0), or -1 to unlock.</param>
        public void LockResolution(float renderScale)
        {
            if (renderScale < 0f)
            {
                _isLocked = false;
                LogDebug("Resolution unlocked. Resuming automatic adjustment.");
                return;
            }

            _isLocked = true;
            _targetRenderScale = Mathf.Clamp(renderScale, _minRenderScale, 1.0f);
            ApplyRenderScale();
            LogDebug($"Resolution locked to {_targetRenderScale:F2}");
        }

        /// <summary>
        /// Forces a reset to the initial render scale for the current device tier.
        /// Useful when returning to the main menu or after scene transitions.
        /// </summary>
        public void ResetToDefault()
        {
            _targetRenderScale = _maxRenderScale;
            _lowFpsTimer = 0f;
            _highFpsTimer = 0f;
            ApplyRenderScale();
            LogDebug($"Render scale reset to default: {_targetRenderScale:F2}");
        }

        #endregion

        #region Debug

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[AdaptiveResolutionManager] {message}");
            }
        }

        #endregion
    }
}
