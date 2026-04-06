using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;
using MamieCuisine.Utils;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Manages memory cleanup between scenes and monitors memory usage at runtime.
    /// Performs Resources.UnloadUnusedAssets() and GC.Collect() during scene transitions
    /// (after loading screen appears, before new scene loads).
    ///
    /// Logs warnings when memory usage approaches the 250 MB threshold for budget phones.
    /// Integrates with SceneLoader to trigger cleanup automatically.
    ///
    /// Initialization order: 5 (after SceneLoader, AdaptiveQualityManager, AdaptiveResolutionManager).
    /// </summary>
    public class MemoryOptimizationManager : Singleton<MemoryOptimizationManager>
    {
        #region Fields

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = false;

        [Header("Memory Monitoring")]
        [SerializeField]
        [Tooltip("How often (seconds) to check memory usage.")]
        private float _memoryCheckInterval = 5f;

        // Memory state
        private long _currentMemoryMB;
        private long _peakMemoryMB;
        private bool _warningFired;
        private float _memoryCheckTimer;

        // Cleanup state
        private bool _isCleaningUp;

        #endregion

        #region Properties

        /// <summary>
        /// Current total allocated memory in MB.
        /// </summary>
        public long CurrentMemoryMB => _currentMemoryMB;

        /// <summary>
        /// Peak memory usage observed during this session in MB.
        /// </summary>
        public long PeakMemoryMB => _peakMemoryMB;

        /// <summary>
        /// Whether a memory cleanup is currently in progress.
        /// </summary>
        public bool IsCleaningUp => _isCleaningUp;

        #endregion

        #region Unity Lifecycle

        protected override void OnSingletonInitialized()
        {
            _currentMemoryMB = GetTotalAllocatedMB();
            _peakMemoryMB = _currentMemoryMB;

            LogDebug($"Initial memory: {_currentMemoryMB} MB");
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
        }

        private void Update()
        {
            _memoryCheckTimer += Time.unscaledDeltaTime;
            if (_memoryCheckTimer < _memoryCheckInterval) return;
            _memoryCheckTimer = 0f;

            CheckMemoryUsage();
        }

        #endregion

        #region Memory Monitoring

        private void CheckMemoryUsage()
        {
            _currentMemoryMB = GetTotalAllocatedMB();

            if (_currentMemoryMB > _peakMemoryMB)
            {
                _peakMemoryMB = _currentMemoryMB;
            }

            // Warn once per session when approaching the budget phone limit
            if (!_warningFired && _currentMemoryMB >= GameConstants.MEMORY_WARNING_THRESHOLD_MB)
            {
                Debug.LogWarning(
                    $"[MemoryOptimizationManager] Memory usage at {_currentMemoryMB} MB, " +
                    $"approaching budget phone ceiling of {GameConstants.MAX_RAM_BUDGET_MB} MB. " +
                    "Consider triggering a manual cleanup.");
                _warningFired = true;
            }
        }

        private static long GetTotalAllocatedMB()
        {
            return Profiler.GetTotalAllocatedMemoryLong() / (1024L * 1024L);
        }

        #endregion

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            // Trigger cleanup when entering Loading state (loading screen is visible)
            if (evt.NewState == GameState.Loading && !_isCleaningUp)
            {
                LogDebug("Entering Loading state. Starting memory cleanup.");
                StartCoroutine(PerformCleanupCoroutine());
            }

            // Also clean when returning to MainMenu
            if (evt.NewState == GameState.MainMenu && !_isCleaningUp)
            {
                LogDebug("Entering MainMenu. Starting memory cleanup.");
                StartCoroutine(PerformCleanupCoroutine());
            }
        }

        #endregion

        #region Cleanup

        /// <summary>
        /// Performs a full memory cleanup: unloads unused assets and triggers GC.
        /// Call during scene transitions when a loading screen is visible.
        /// This is a coroutine that yields until cleanup completes.
        /// </summary>
        public Coroutine RequestCleanup()
        {
            if (_isCleaningUp)
            {
                LogDebug("Cleanup already in progress. Ignoring request.");
                return null;
            }

            return StartCoroutine(PerformCleanupCoroutine());
        }

        private IEnumerator PerformCleanupCoroutine()
        {
            _isCleaningUp = true;

            long memBefore = GetTotalAllocatedMB();
            LogDebug($"Cleanup starting. Memory before: {memBefore} MB");

            // Step 1: Unload unused assets (async operation)
            var unloadOp = Resources.UnloadUnusedAssets();
            yield return unloadOp;

            // Step 2: Force garbage collection
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            System.GC.Collect();

            // Wait one frame for Unity to process the cleanup
            yield return null;

            long memAfter = GetTotalAllocatedMB();
            long freed = memBefore - memAfter;
            _currentMemoryMB = memAfter;

            // Reset warning flag if memory dropped below threshold
            if (_currentMemoryMB < GameConstants.MEMORY_WARNING_THRESHOLD_MB)
            {
                _warningFired = false;
            }

            LogDebug($"Cleanup complete. Memory after: {memAfter} MB (freed: {freed} MB)");

            _isCleaningUp = false;
        }

        #endregion

        #region Public API

        /// <summary>
        /// Returns a snapshot of current memory metrics for display or analytics.
        /// </summary>
        public MemorySnapshot GetMemorySnapshot()
        {
            return new MemorySnapshot
            {
                TotalAllocatedMB = GetTotalAllocatedMB(),
                GCMemoryMB = System.GC.GetTotalMemory(false) / (1024L * 1024L),
                PeakMemoryMB = _peakMemoryMB,
                IsAboveWarning = _currentMemoryMB >= GameConstants.MEMORY_WARNING_THRESHOLD_MB
            };
        }

        /// <summary>
        /// Resets peak memory tracking. Call at the start of each level for per-level tracking.
        /// </summary>
        public void ResetPeakTracking()
        {
            _peakMemoryMB = GetTotalAllocatedMB();
            _warningFired = false;
            LogDebug($"Peak memory tracking reset. Current: {_peakMemoryMB} MB");
        }

        #endregion

        #region Data Structures

        /// <summary>
        /// Snapshot of memory metrics at a point in time.
        /// </summary>
        public struct MemorySnapshot
        {
            /// <summary>Total allocated memory in MB (Unity + native).</summary>
            public long TotalAllocatedMB;
            /// <summary>Managed (GC) memory in MB.</summary>
            public long GCMemoryMB;
            /// <summary>Peak memory observed this session in MB.</summary>
            public long PeakMemoryMB;
            /// <summary>True if memory is above the 250 MB warning threshold.</summary>
            public bool IsAboveWarning;
        }

        #endregion

        #region Debug

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[MemoryOptimizationManager] {message}");
            }
        }

        #endregion
    }
}
