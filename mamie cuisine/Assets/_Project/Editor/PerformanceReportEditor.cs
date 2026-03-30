using UnityEditor;
using UnityEngine;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
using MamieCuisine.UI;
#endif

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Generates a formatted performance report in the Unity Console.
    /// Reads session data captured by PerformanceMonitor (runtime component).
    ///
    /// Menu: Mamie Cuisine > QA > Generate Performance Report
    ///
    /// The report is only meaningful after a play session that included a
    /// PerformanceMonitor instance. In the Editor, data persists in static
    /// fields for the lifetime of the domain (until scripts recompile).
    /// </summary>
    public static class PerformanceReportEditor
    {
        private const float TARGET_FPS    = 30f;
        private const float WARNING_FPS   = 25f;
        private const long  TARGET_RAM_MB = 300L;

        [MenuItem("Mamie Cuisine/QA/Generate Performance Report")]
        public static void GenerateReport()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!PerformanceMonitor.HasLastSessionData)
            {
                Debug.LogWarning(
                    "[PerformanceReport] No session data available.\n" +
                    "Enter Play Mode with a PerformanceMonitor in the scene, " +
                    "play for a few seconds, then exit Play Mode before generating the report.");
                return;
            }

            float avgFps        = PerformanceMonitor.LastSessionAvgFps;
            float minFps        = PerformanceMonitor.LastSessionMinFps;
            float peakRamMB     = PerformanceMonitor.LastSessionPeakMemoryMB;
            long  deltaRamMB    = PerformanceMonitor.LastSessionMemoryDeltaMB;
            int   frameDrops    = PerformanceMonitor.LastSessionFrameDropCount;
            int   gcCollections = PerformanceMonitor.LastSessionGcCollections;
            float durationSec   = PerformanceMonitor.LastSessionDurationSeconds;

            string fpsStatus = avgFps >= TARGET_FPS ? "PASS" : "FAIL";
            string ramStatus = peakRamMB <= TARGET_RAM_MB ? "PASS" : "FAIL";

            int durationMin = (int)(durationSec / 60f);
            int durationS   = (int)(durationSec % 60f);

            string deltaSign = deltaRamMB >= 0 ? "+" : string.Empty;

            string report =
                "\n=== MAMIE CUISINE PERFORMANCE REPORT ===\n" +
                $"Session Duration:        {durationMin}m {durationS:00}s\n" +
                $"Average FPS:             {avgFps:0.0}\n" +
                $"Minimum FPS:             {minFps:0.0}\n" +
                $"Frame Drops (< {WARNING_FPS:0} FPS): {frameDrops}\n" +
                $"Peak Memory:             {peakRamMB:0} MB\n" +
                $"Memory Delta:            {deltaSign}{deltaRamMB} MB\n" +
                $"GC Collections:          {gcCollections}\n" +
                $"Target:                  {TARGET_FPS:0} FPS / {TARGET_RAM_MB} MB RAM\n" +
                $"Status:                  {fpsStatus} (FPS) / {ramStatus} (RAM)\n" +
                "========================================";

            // Use Debug.Log for PASS, Debug.LogWarning for any FAIL so the
            // Unity Console colouring gives an immediate visual cue.
            if (fpsStatus == "PASS" && ramStatus == "PASS")
                Debug.Log(report);
            else
                Debug.LogWarning(report);
#else
            Debug.LogWarning("[PerformanceReport] Report generation requires DEVELOPMENT_BUILD or UNITY_EDITOR.");
#endif
        }

        [MenuItem("Mamie Cuisine/QA/Clear Performance Report Data")]
        public static void ClearReportData()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            PerformanceMonitor.HasLastSessionData        = false;
            PerformanceMonitor.LastSessionAvgFps         = 0f;
            PerformanceMonitor.LastSessionMinFps         = 0f;
            PerformanceMonitor.LastSessionPeakMemoryMB   = 0f;
            PerformanceMonitor.LastSessionMemoryDeltaMB  = 0L;
            PerformanceMonitor.LastSessionFrameDropCount = 0;
            PerformanceMonitor.LastSessionGcCollections  = 0;
            PerformanceMonitor.LastSessionDurationSeconds = 0f;
            Debug.Log("[PerformanceReport] Session data cleared.");
#endif
        }
    }
}
