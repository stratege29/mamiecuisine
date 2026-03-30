#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Runtime performance monitor for budget phone profiling.
    /// Tracks FPS, memory usage, frame drops, and GC collections.
    /// Toggle with F4. Attach to a persistent GameObject in the debug scene.
    /// </summary>
    public class PerformanceMonitor : MonoBehaviour
    {
        // ── Singleton-style static report data ──────────────────────────────
        // Read by PerformanceReportEditor after a session ends.
        public static float LastSessionAvgFps;
        public static float LastSessionMinFps;
        public static float LastSessionPeakMemoryMB;
        public static long  LastSessionMemoryDeltaMB;
        public static int   LastSessionFrameDropCount;
        public static int   LastSessionGcCollections;
        public static float LastSessionDurationSeconds;
        public static bool  HasLastSessionData;

        // ── Frame rate ────────────────────────────────────────────────────────
        private float _fps;
        private float _minFps        = float.MaxValue;
        private float _avgFps;
        private int   _frameCount;
        private float _fpsAccumulator;
        private float _fpsTimer;
        private const float FPS_UPDATE_INTERVAL = 0.5f;

        // Consecutive low-FPS tracking for auto-warning
        private int _consecutiveLowFpsFrames;
        private const int LOW_FPS_WARNING_THRESHOLD = 3;

        // ── Memory ────────────────────────────────────────────────────────────
        private long _totalMemoryMB;
        private long _gcMemoryMB;
        private long _sessionStartMemory;
        private long _memoryDelta;
        private long _peakMemoryMB;

        // ── Performance warnings ──────────────────────────────────────────────
        private int _frameDropCount;
        private int _gcCollectCount;
        private int _gcBaselineCount;

        // ── Session timing ────────────────────────────────────────────────────
        private float _sessionStartTime;

        // ── Thresholds ────────────────────────────────────────────────────────
        private const float TARGET_FPS    = 30f;
        private const float WARNING_FPS   = 25f;
        private const long  TARGET_RAM_MB = 300L;
        private const long  WARNING_RAM_MB = 250L;

        // ── UI state ──────────────────────────────────────────────────────────
        [SerializeField] private bool _showOverlay = true;

        private GUIStyle _bgStyle;
        private GUIStyle _labelStyle;
        private bool     _stylesInitialized;

        // StringBuilder for allocation-free display lines
        private readonly StringBuilder _sb = new StringBuilder(128);

        // Cached display strings, updated every FPS_UPDATE_INTERVAL
        private string _lineFps    = string.Empty;
        private string _lineRam    = string.Empty;
        private string _lineGc     = string.Empty;
        private string _lineDrops  = string.Empty;

        // Cached colors for each line (updated alongside strings)
        private Color _colorFps   = Color.white;
        private Color _colorRam   = Color.white;

        // ── Memory auto-warning state ─────────────────────────────────────────
        private bool _memoryWarningFired;

        // ─────────────────────────────────────────────────────────────────────
        #region Unity Lifecycle

        private void Awake()
        {
            ResetSession();
        }

        private void Update()
        {
            HandleToggleInput();
            AccumulateFps();
            TrackGcCollections();
        }

        private void OnDestroy()
        {
            PublishSessionData();
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────────
        #region Public API

        /// <summary>
        /// Resets all per-session counters (min FPS, avg FPS, memory baseline,
        /// drop count, GC count). Call this at the start of each level.
        /// </summary>
        public void ResetSession()
        {
            _minFps           = float.MaxValue;
            _avgFps           = 0f;
            _frameCount       = 0;
            _fpsAccumulator   = 0f;
            _fpsTimer         = 0f;
            _fps              = 0f;

            _sessionStartMemory   = GetTotalAllocatedMB();
            _peakMemoryMB         = _sessionStartMemory;
            _memoryDelta          = 0L;
            _memoryWarningFired   = false;

            _frameDropCount       = 0;
            _gcBaselineCount      = System.GC.CollectionCount(0);
            _gcCollectCount       = 0;
            _consecutiveLowFpsFrames = 0;

            _sessionStartTime     = Time.realtimeSinceStartup;

            // Clear cached strings so stale data is not shown after reset
            _lineFps   = "FPS: --";
            _lineRam   = "RAM: -- MB";
            _lineGc    = "GC: 0 collections";
            _lineDrops = "Drops: 0 frames < 25 FPS";
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────────
        #region Private Helpers

        private void HandleToggleInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f4Key.wasPressedThisFrame)
                _showOverlay = !_showOverlay;
        }

        private void AccumulateFps()
        {
            float unscaledDt = Time.unscaledDeltaTime;

            // Guard against division-by-zero on first frame
            if (unscaledDt <= 0f) return;

            float frameFps = 1f / unscaledDt;

            // Rolling average using Welford-style accumulator
            _frameCount++;
            _fpsAccumulator += frameFps;
            _fpsTimer       += unscaledDt;

            // Track minimum FPS (worst frame overall)
            if (frameFps < _minFps)
                _minFps = frameFps;

            // Frame drop detection
            if (frameFps < WARNING_FPS)
            {
                _frameDropCount++;
                _consecutiveLowFpsFrames++;

                if (_consecutiveLowFpsFrames >= LOW_FPS_WARNING_THRESHOLD)
                {
                    Debug.LogWarning(
                        $"[PerformanceMonitor] FPS dropped below {WARNING_FPS} for " +
                        $"{_consecutiveLowFpsFrames} consecutive frames (current: {frameFps:0.0})");
                    // Reset so warning fires again after the next run of low frames
                    _consecutiveLowFpsFrames = 0;
                }
            }
            else
            {
                _consecutiveLowFpsFrames = 0;
            }

            // Refresh display strings at the configured interval
            if (_fpsTimer >= FPS_UPDATE_INTERVAL)
            {
                _fps    = _fpsAccumulator / (_frameCount > 0 ? _frameCount : 1);
                _avgFps = _fps; // same rolling window used for display

                RefreshMemoryMetrics();
                RebuildDisplayStrings();

                _fpsAccumulator = 0f;
                _fpsTimer       = 0f;
                _frameCount     = 0;
            }
        }

        private void TrackGcCollections()
        {
            int currentTotal = System.GC.CollectionCount(0);
            _gcCollectCount  = currentTotal - _gcBaselineCount;
        }

        private void RefreshMemoryMetrics()
        {
            _totalMemoryMB = GetTotalAllocatedMB();
            _gcMemoryMB    = System.GC.GetTotalMemory(false) / (1024L * 1024L);
            _memoryDelta   = _totalMemoryMB - _sessionStartMemory;

            if (_totalMemoryMB > _peakMemoryMB)
                _peakMemoryMB = _totalMemoryMB;

            // Auto-warn once per session when crossing the 250 MB threshold
            if (!_memoryWarningFired && _totalMemoryMB > WARNING_RAM_MB)
            {
                Debug.LogWarning(
                    $"[PerformanceMonitor] Memory usage exceeded {WARNING_RAM_MB} MB " +
                    $"(current: {_totalMemoryMB} MB). Target ceiling is {TARGET_RAM_MB} MB.");
                _memoryWarningFired = true;
            }
        }

        /// <summary>Rebuilds all cached display strings. Called every 0.5 s.</summary>
        private void RebuildDisplayStrings()
        {
            // FPS line
            _colorFps = _fps >= TARGET_FPS
                ? Color.green
                : (_fps >= WARNING_FPS ? Color.yellow : Color.red);

            float displayMin = _minFps == float.MaxValue ? 0f : _minFps;
            _sb.Clear();
            _sb.Append("FPS: ").Append(_fps.ToString("0"))
               .Append(" (min: ").Append(displayMin.ToString("0"))
               .Append(", avg: ").Append(_avgFps.ToString("0")).Append(')');
            _lineFps = _sb.ToString();

            // RAM line
            string ramStatus = _totalMemoryMB < WARNING_RAM_MB
                ? "OK"
                : (_totalMemoryMB <= TARGET_RAM_MB ? "WARN" : "OVER");
            _colorRam = _totalMemoryMB < WARNING_RAM_MB
                ? Color.green
                : (_totalMemoryMB <= TARGET_RAM_MB ? Color.yellow : Color.red);

            string deltaSign = _memoryDelta >= 0 ? "+" : string.Empty;
            _sb.Clear();
            _sb.Append("RAM: ").Append(_totalMemoryMB)
               .Append(" MB (").Append(deltaSign).Append(_memoryDelta)
               .Append(" MB) [").Append(ramStatus).Append(']');
            _lineRam = _sb.ToString();

            // GC line
            _sb.Clear();
            _sb.Append("GC: ").Append(_gcCollectCount).Append(" collections");
            _lineGc = _sb.ToString();

            // Frame drops line
            _sb.Clear();
            _sb.Append("Drops: ").Append(_frameDropCount)
               .Append(" frames < ").Append((int)WARNING_FPS).Append(" FPS");
            _lineDrops = _sb.ToString();
        }

        private static long GetTotalAllocatedMB()
        {
            return Profiler.GetTotalAllocatedMemoryLong() / (1024L * 1024L);
        }

        /// <summary>
        /// Writes the final session summary into static fields so the editor
        /// report tool can read them without a live reference.
        /// </summary>
        private void PublishSessionData()
        {
            LastSessionAvgFps         = _avgFps;
            LastSessionMinFps         = _minFps == float.MaxValue ? 0f : _minFps;
            LastSessionPeakMemoryMB   = _peakMemoryMB;
            LastSessionMemoryDeltaMB  = _memoryDelta;
            LastSessionFrameDropCount = _frameDropCount;
            LastSessionGcCollections  = _gcCollectCount;
            LastSessionDurationSeconds = Time.realtimeSinceStartup - _sessionStartTime;
            HasLastSessionData        = true;
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────────
        #region OnGUI

        private void InitStyles()
        {
            if (_stylesInitialized) return;

            _bgStyle = new GUIStyle(GUI.skin.box);
            var bgTex = new Texture2D(1, 1);
            bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.75f));
            bgTex.Apply();
            _bgStyle.normal.background = bgTex;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize  = 14,
                fontStyle = FontStyle.Bold
            };
            _labelStyle.normal.textColor = Color.white;

            _stylesInitialized = true;
        }

        private void OnGUI()
        {
            if (!_showOverlay) return;
            InitStyles();

            const float w       = 280f;
            const float lineH   = 22f;
            const float padding = 6f;
            const int   lines   = 4;

            float boxH = padding * 2f + lines * lineH;
            float x    = Screen.width - w - 10f;
            float y    = 10f;

            GUI.Box(new Rect(x, y, w, boxH), GUIContent.none, _bgStyle);

            float cy = y + padding;

            // FPS line (color-coded)
            _labelStyle.normal.textColor = _colorFps;
            GUI.Label(new Rect(x + padding, cy, w - padding, lineH), _lineFps, _labelStyle);
            cy += lineH;

            // RAM line (color-coded)
            _labelStyle.normal.textColor = _colorRam;
            GUI.Label(new Rect(x + padding, cy, w - padding, lineH), _lineRam, _labelStyle);
            cy += lineH;

            // GC and drops lines (always white)
            _labelStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(x + padding, cy, w - padding, lineH), _lineGc,    _labelStyle);
            cy += lineH;
            GUI.Label(new Rect(x + padding, cy, w - padding, lineH), _lineDrops, _labelStyle);
        }

        #endregion
    }
}
#endif
