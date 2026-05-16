using System.Collections;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Scripting;
using MamieCuisine.Utils;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Manages memory cleanup between scenes and monitors memory usage at runtime.
    ///
    /// Cleanup strategy:
    ///   • Light  — Resources.UnloadUnusedAssets() only (async, no GC). Used for hot
    ///              transitions (Map↔Gameplay, Results→Map) where the player is
    ///              still in the same context.
    ///   • Full   — UnloadUnusedAssets + incremental GC budgeted across N frames
    ///              (no synchronous stop-the-world). Used periodically (every N
    ///              transitions or when memory pressure rises).
    ///   • None   — skipped (e.g. mid-level transitions, paused state).
    ///
    /// Replaces the previous design where every Loading transition triggered a
    /// synchronous GC.Collect + WaitForPendingFinalizers + GC.Collect chain
    /// (100–500 ms stall on budget phones).
    ///
    /// Initialization order: 5 (after SceneLoader, AdaptiveQualityManager).
    /// </summary>
    public class MemoryOptimizationManager : Singleton<MemoryOptimizationManager>
    {
        #region Enums

        public enum CleanupSeverity
        {
            None,
            Light,
            Full
        }

        #endregion

        #region Fields

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = false;

        [Header("Memory Monitoring")]
        [SerializeField]
        [Tooltip("How often (seconds) to check memory usage.")]
        private float _memoryCheckInterval = 5f;

        [Header("Cleanup Cadence")]
        [SerializeField]
        [Tooltip("How many Light cleanups occur before forcing a Full cleanup.")]
        private int _fullCleanupEveryN = 3;

        [SerializeField]
        [Tooltip("Minimum seconds between two Full cleanups to avoid back-to-back stalls.")]
        private float _minSecondsBetweenFullCleanups = 20f;

        [SerializeField]
        [Tooltip("If current memory (MB) exceeds this value, the next cleanup is escalated to Full.")]
        private int _autoFullCleanupMemoryMB = 220;

        [Header("Incremental GC Tuning")]
        [SerializeField]
        [Tooltip("Total budget (ms) for the incremental GC during a Full cleanup, spread across multiple frames.")]
        private float _gcTotalBudgetMs = 60f;

        [SerializeField]
        [Tooltip("Number of frames the GC budget is spread across. Higher = smoother but slower cleanup.")]
        private int _gcSpreadFrames = 6;

        // Memory state
        private long _currentMemoryMB;
        private long _peakMemoryMB;
        private bool _warningFired;
        private float _memoryCheckTimer;

        // Cleanup state
        private bool _isCleaningUp;
        private int _lightSinceLastFull;
        private float _lastFullCleanupTime = -999f;

        #endregion

        #region Properties

        /// <summary>Current total allocated memory in MB.</summary>
        public long CurrentMemoryMB => _currentMemoryMB;

        /// <summary>Peak memory usage observed during this session in MB.</summary>
        public long PeakMemoryMB => _peakMemoryMB;

        /// <summary>Whether a memory cleanup is currently in progress.</summary>
        public bool IsCleaningUp => _isCleaningUp;

        #endregion

        #region Unity Lifecycle

        protected override void OnSingletonInitialized()
        {
            _currentMemoryMB = GetTotalAllocatedMB();
            _peakMemoryMB = _currentMemoryMB;

            LogDebug($"Initial memory: {_currentMemoryMB} MB. Incremental GC: {GarbageCollector.isIncremental}");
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
                _peakMemoryMB = _currentMemoryMB;

            if (!_warningFired && _currentMemoryMB >= GameConstants.MEMORY_WARNING_THRESHOLD_MB)
            {
                Debug.LogWarning(
                    $"[MemoryOptimizationManager] Memory usage at {_currentMemoryMB} MB, " +
                    $"approaching budget phone ceiling of {GameConstants.MAX_RAM_BUDGET_MB} MB.");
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
            if (evt.NewState != GameState.Loading || _isCleaningUp)
                return;

            var severity = DetermineSeverity(evt.PreviousState);
            if (severity == CleanupSeverity.None)
            {
                LogDebug($"Cleanup skipped for transition {evt.PreviousState} → Loading");
                return;
            }

            severity = MaybeEscalateToFull(severity);
            StartCoroutine(PerformCleanupCoroutine(severity));
        }

        /// <summary>
        /// Picks a cleanup severity based on the state we're leaving. The
        /// destination is not yet known when Loading is entered, so we rely
        /// on the source state to gauge how much cleanup is worth doing.
        /// </summary>
        private CleanupSeverity DetermineSeverity(GameState from)
        {
            switch (from)
            {
                // Mid-level interruptions — never clean.
                case GameState.Paused:
                case GameState.Boot:
                    return CleanupSeverity.None;

                // Hot in-level loops (retry, market↔kitchen) — keep it light.
                case GameState.Market:
                case GameState.Kitchen:
                case GameState.Results:
                    return CleanupSeverity.Light;

                // Cross-zone transitions — light, escalated periodically.
                case GameState.MainMenu:
                case GameState.Map:
                default:
                    return CleanupSeverity.Light;
            }
        }

        /// <summary>
        /// Promotes a Light cleanup to Full when:
        ///   • we've already done N Light cleanups since the last Full, or
        ///   • current memory has crossed the auto-escalation threshold.
        /// Falls back to Light if we just ran a Full one (debounce).
        /// </summary>
        private CleanupSeverity MaybeEscalateToFull(CleanupSeverity severity)
        {
            if (severity != CleanupSeverity.Light) return severity;

            bool memoryHigh = _currentMemoryMB >= _autoFullCleanupMemoryMB;
            bool counterReached = _lightSinceLastFull >= _fullCleanupEveryN;
            bool debounceOk = Time.unscaledTime - _lastFullCleanupTime >= _minSecondsBetweenFullCleanups;

            if ((memoryHigh || counterReached) && debounceOk)
                return CleanupSeverity.Full;

            return CleanupSeverity.Light;
        }

        #endregion

        #region Cleanup

        /// <summary>
        /// Requests an explicit cleanup at the given severity. Useful when a
        /// system knows it has just freed many large assets.
        /// </summary>
        public Coroutine RequestCleanup(CleanupSeverity severity = CleanupSeverity.Light)
        {
            if (_isCleaningUp)
            {
                LogDebug("Cleanup already in progress. Ignoring request.");
                return null;
            }
            if (severity == CleanupSeverity.None) return null;

            return StartCoroutine(PerformCleanupCoroutine(severity));
        }

        private IEnumerator PerformCleanupCoroutine(CleanupSeverity severity)
        {
            _isCleaningUp = true;

            long memBefore = GetTotalAllocatedMB();
            LogDebug($"Cleanup({severity}) starting. Memory before: {memBefore} MB");

            // Always unload unused assets — this is async and runs alongside
            // the loading screen, no perceptible hitch.
            var unloadOp = Resources.UnloadUnusedAssets();
            yield return unloadOp;

            if (severity == CleanupSeverity.Full)
            {
                // Spread the GC work across multiple frames. CollectIncremental
                // respects Unity's incremental GC mode when enabled (Player
                // Settings → Configuration → Use incremental GC). Each call
                // does one step capped at the per-frame budget.
                int frames = Mathf.Max(1, _gcSpreadFrames);
                ulong totalNs = (ulong)(_gcTotalBudgetMs * 1_000_000f);
                ulong perFrameNs = totalNs / (ulong)frames;

                for (int i = 0; i < frames; i++)
                {
                    GarbageCollector.CollectIncremental(perFrameNs);
                    yield return null;
                }

                _lastFullCleanupTime = Time.unscaledTime;
                _lightSinceLastFull = 0;
            }
            else
            {
                _lightSinceLastFull++;
            }

            long memAfter = GetTotalAllocatedMB();
            long freed = memBefore - memAfter;
            _currentMemoryMB = memAfter;

            if (_currentMemoryMB < GameConstants.MEMORY_WARNING_THRESHOLD_MB)
                _warningFired = false;

            LogDebug($"Cleanup({severity}) done. After: {memAfter} MB (freed: {freed} MB). " +
                     $"LightSinceFull: {_lightSinceLastFull}");

            _isCleaningUp = false;
        }

        #endregion

        #region Public API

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

        public void ResetPeakTracking()
        {
            _peakMemoryMB = GetTotalAllocatedMB();
            _warningFired = false;
            LogDebug($"Peak memory tracking reset. Current: {_peakMemoryMB} MB");
        }

        #endregion

        #region Data Structures

        public struct MemorySnapshot
        {
            public long TotalAllocatedMB;
            public long GCMemoryMB;
            public long PeakMemoryMB;
            public bool IsAboveWarning;
        }

        #endregion

        #region Debug

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
                Debug.Log($"[MemoryOptimizationManager] {message}");
        }

        #endregion
    }
}
