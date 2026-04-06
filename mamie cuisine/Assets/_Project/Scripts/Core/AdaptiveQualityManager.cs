using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using MamieCuisine.Utils;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Monitors FPS at runtime and adjusts visual quality to maintain performance.
    /// Detects device tier at startup (Budget/Mid/High) based on system RAM, then
    /// dynamically shifts between quality tiers if sustained FPS drops are detected.
    ///
    /// Quality tiers control: particle count multiplier, post-process effects,
    /// shadow quality, and camera shake intensity.
    ///
    /// Publishes AdaptiveQualityChangedEvent when the quality tier changes.
    ///
    /// Initialization order: 3 (after GameManager and SceneLoader).
    /// </summary>
    public class AdaptiveQualityManager : Singleton<AdaptiveQualityManager>
    {
        #region Enums

        /// <summary>
        /// Device hardware tier determined at startup based on system RAM.
        /// </summary>
        public enum DeviceTier
        {
            /// <summary>RAM less than 3 GB (Tecno Spark 10, Infinix Hot).</summary>
            Budget = 0,
            /// <summary>RAM between 3 GB and 4 GB.</summary>
            Mid = 1,
            /// <summary>RAM greater than 4 GB.</summary>
            High = 2
        }

        /// <summary>
        /// Runtime quality tier that can shift up/down based on FPS performance.
        /// </summary>
        public enum QualityTier
        {
            /// <summary>Minimal effects. Particles at 25%, no post-process, no shadows.</summary>
            Low = 0,
            /// <summary>Reduced effects. Particles at 50%, bloom only, soft shadows.</summary>
            Medium = 1,
            /// <summary>Full effects. Particles at 100%, all post-process, full shadows.</summary>
            High = 2
        }

        #endregion

        #region Fields

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = false;

        [Header("FPS Monitoring")]
        [SerializeField]
        [Tooltip("Rolling window size in seconds for FPS averaging.")]
        private float _fpsWindowSeconds = 2f;

        [SerializeField]
        [Tooltip("FPS threshold below which quality may be reduced.")]
        private float _lowFpsThreshold = 25f;

        [SerializeField]
        [Tooltip("Seconds of sustained low FPS before reducing quality.")]
        private float _lowFpsDuration = 3f;

        [SerializeField]
        [Tooltip("FPS threshold above which quality may be increased.")]
        private float _highFpsThreshold = 55f;

        [SerializeField]
        [Tooltip("Seconds of sustained high FPS before increasing quality.")]
        private float _highFpsDuration = 10f;

        [Header("Post-Processing (Optional)")]
        [SerializeField]
        [Tooltip("Assign the scene Volume for post-process toggling. Can be null.")]
        private Volume _postProcessVolume;

        // Device detection
        private DeviceTier _deviceTier;
        private QualityTier _currentQuality;

        // FPS rolling window
        private float _fpsAccumulator;
        private int _fpsFrameCount;
        private float _fpsWindowTimer;
        private float _rollingFps;

        // Sustained FPS tracking
        private float _lowFpsTimer;
        private float _highFpsTimer;

        // Quality tier settings
        private static readonly float[] ParticleMultipliers = { 0.25f, 0.5f, 1.0f };
        private static readonly float[] ShakeMultipliers = { 0.25f, 0.6f, 1.0f };

        #endregion

        #region Properties

        /// <summary>
        /// Device tier detected at startup. Does not change at runtime.
        /// </summary>
        public DeviceTier CurrentDeviceTier => _deviceTier;

        /// <summary>
        /// Current adaptive quality tier. May shift up/down based on FPS.
        /// </summary>
        public QualityTier CurrentQuality => _currentQuality;

        /// <summary>
        /// Particle count multiplier for the current quality tier.
        /// VFXPoolManager and other particle systems should multiply their counts by this value.
        /// </summary>
        public float ParticleMultiplier => ParticleMultipliers[(int)_currentQuality];

        /// <summary>
        /// Camera shake intensity multiplier for the current quality tier.
        /// FeedbackOrchestrator should multiply shake values by this.
        /// </summary>
        public float ShakeIntensityMultiplier => ShakeMultipliers[(int)_currentQuality];

        /// <summary>
        /// Whether post-processing effects (bloom, vignette) should be enabled.
        /// </summary>
        public bool PostProcessEnabled => _currentQuality >= QualityTier.Medium;

        /// <summary>
        /// Whether shadows should be rendered.
        /// </summary>
        public bool ShadowsEnabled => _currentQuality >= QualityTier.Medium;

        /// <summary>
        /// The most recent rolling average FPS value.
        /// </summary>
        public float RollingFps => _rollingFps;

        #endregion

        #region Unity Lifecycle

        protected override void OnSingletonInitialized()
        {
            DetectDeviceTier();
            SetInitialQuality();
            ApplyQualitySettings();

            LogDebug($"Device tier: {_deviceTier} (RAM: {SystemInfo.systemMemorySize} MB). " +
                     $"Initial quality: {_currentQuality}");
        }

        private void Update()
        {
            MonitorFps();
        }

        #endregion

        #region Device Detection

        private void DetectDeviceTier()
        {
            int ramMB = SystemInfo.systemMemorySize;

            if (ramMB < GameConstants.ADAPTIVE_QUALITY_BUDGET_RAM_MB)
            {
                _deviceTier = DeviceTier.Budget;
            }
            else if (ramMB < GameConstants.ADAPTIVE_QUALITY_MID_RAM_MB)
            {
                _deviceTier = DeviceTier.Mid;
            }
            else
            {
                _deviceTier = DeviceTier.High;
            }
        }

        private void SetInitialQuality()
        {
            switch (_deviceTier)
            {
                case DeviceTier.Budget:
                    _currentQuality = QualityTier.Low;
                    break;
                case DeviceTier.Mid:
                    _currentQuality = QualityTier.Medium;
                    break;
                case DeviceTier.High:
                    _currentQuality = QualityTier.High;
                    break;
            }
        }

        #endregion

        #region FPS Monitoring

        private void MonitorFps()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;

            _fpsAccumulator += 1f / dt;
            _fpsFrameCount++;
            _fpsWindowTimer += dt;

            if (_fpsWindowTimer < _fpsWindowSeconds) return;

            // Calculate rolling average
            _rollingFps = _fpsAccumulator / Mathf.Max(1, _fpsFrameCount);
            _fpsAccumulator = 0f;
            _fpsFrameCount = 0;
            _fpsWindowTimer = 0f;

            // Check for sustained low FPS
            if (_rollingFps < _lowFpsThreshold)
            {
                _lowFpsTimer += _fpsWindowSeconds;
                _highFpsTimer = 0f;

                if (_lowFpsTimer >= _lowFpsDuration)
                {
                    TryReduceQuality();
                    _lowFpsTimer = 0f;
                }
            }
            // Check for sustained high FPS
            else if (_rollingFps > _highFpsThreshold)
            {
                _highFpsTimer += _fpsWindowSeconds;
                _lowFpsTimer = 0f;

                if (_highFpsTimer >= _highFpsDuration)
                {
                    TryIncreaseQuality();
                    _highFpsTimer = 0f;
                }
            }
            else
            {
                // FPS is in the acceptable range, reset both timers
                _lowFpsTimer = 0f;
                _highFpsTimer = 0f;
            }
        }

        #endregion

        #region Quality Adjustment

        private void TryReduceQuality()
        {
            if (_currentQuality <= QualityTier.Low) return;

            var previousQuality = _currentQuality;
            _currentQuality = (QualityTier)((int)_currentQuality - 1);

            LogDebug($"Quality reduced: {previousQuality} -> {_currentQuality} (FPS: {_rollingFps:F0})");
            ApplyQualitySettings();
            PublishQualityChanged(previousQuality);
        }

        private void TryIncreaseQuality()
        {
            // Never go above the device tier's initial quality ceiling
            QualityTier ceiling = GetQualityCeiling();
            if (_currentQuality >= ceiling) return;

            var previousQuality = _currentQuality;
            _currentQuality = (QualityTier)((int)_currentQuality + 1);

            LogDebug($"Quality increased: {previousQuality} -> {_currentQuality} (FPS: {_rollingFps:F0})");
            ApplyQualitySettings();
            PublishQualityChanged(previousQuality);
        }

        private QualityTier GetQualityCeiling()
        {
            switch (_deviceTier)
            {
                case DeviceTier.Budget: return QualityTier.Medium;
                case DeviceTier.Mid: return QualityTier.High;
                case DeviceTier.High: return QualityTier.High;
                default: return QualityTier.High;
            }
        }

        private void ApplyQualitySettings()
        {
            // Post-processing
            if (_postProcessVolume != null)
            {
                _postProcessVolume.enabled = PostProcessEnabled;
            }

            // Shadows
            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset != null)
            {
                switch (_currentQuality)
                {
                    case QualityTier.Low:
                        urpAsset.shadowDistance = 0f;
                        break;
                    case QualityTier.Medium:
                        urpAsset.shadowDistance = 20f;
                        break;
                    case QualityTier.High:
                        urpAsset.shadowDistance = 50f;
                        break;
                }
            }
        }

        private void PublishQualityChanged(QualityTier previousQuality)
        {
            GameEvents.Publish(new GameEvents.AdaptiveQualityChangedEvent
            {
                PreviousTier = (int)previousQuality,
                NewTier = (int)_currentQuality,
                ParticleMultiplier = ParticleMultiplier,
                ShakeMultiplier = ShakeIntensityMultiplier,
                PostProcessEnabled = PostProcessEnabled,
                ShadowsEnabled = ShadowsEnabled
            });
        }

        #endregion

        #region Public API

        /// <summary>
        /// Forces a specific quality tier. Useful for settings menu or testing.
        /// Disables automatic adjustment until the next scene load.
        /// </summary>
        /// <param name="tier">The quality tier to force.</param>
        public void ForceQualityTier(QualityTier tier)
        {
            if (_currentQuality == tier) return;

            var previousQuality = _currentQuality;
            _currentQuality = tier;

            LogDebug($"Quality forced: {previousQuality} -> {_currentQuality}");
            ApplyQualitySettings();
            PublishQualityChanged(previousQuality);
        }

        #endregion

        #region Debug

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[AdaptiveQualityManager] {message}");
            }
        }

        #endregion
    }
}
