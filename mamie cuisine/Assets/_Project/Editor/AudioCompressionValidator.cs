using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Validates and auto-fixes AudioClip import settings for every audio asset in the project.
    ///
    /// Rules enforced (all platforms use the "Android" platform override when present,
    /// falling back to the default importer settings):
    ///
    ///   Music/  folder  -> Streaming / Vorbis / quality 40 (~128 kbps)
    ///   Voice/  folder  -> CompressedInMemory / Vorbis / quality 25 (~64 kbps)
    ///   SFX/    folder  -> DecompressOnLoad   if disk size < SFX_DECOMPRESS_KB_THRESHOLD
    ///                      CompressedInMemory otherwise
    ///                      Vorbis / quality 50 for both
    ///
    /// The report is printed to the Unity Console and an optional EditorWindow summary
    /// is shown when violations are found.
    ///
    /// Menu: Mamie Cuisine > Audio > Validate Audio Compression
    /// </summary>
    public class AudioCompressionValidator : EditorWindow
    {
        // ─── Thresholds ───────────────────────────────────────────────────────────────

        /// Clips in the SFX folder whose compressed file is larger than this are
        /// compressed-in-memory rather than decompressed on load, to avoid spikes.
        private const long SFX_DECOMPRESS_KB_THRESHOLD = 200L;

        // ─── Target quality (0-100, mapped to Unity AudioImporter quality field 0-1) ─
        private const float MUSIC_QUALITY  = 0.40f;  // Vorbis ~128 kbps
        private const float VOICE_QUALITY  = 0.25f;  // Vorbis ~64 kbps
        private const float SFX_QUALITY    = 0.50f;  // Vorbis ~variable

        // ─── Folder keywords (path contains, case-insensitive) ───────────────────────
        private const string MUSIC_FOLDER = "/music/";
        private const string VOICE_FOLDER = "/voice/";
        private const string SFX_FOLDER   = "/sfx/";

        // ─── Internal data ────────────────────────────────────────────────────────────

        private class ClipReport
        {
            public string AssetPath;
            public string FileName;
            public string Category;        // "Music", "Voice", "SFX", "Unknown"
            public long   DiskKB;
            public bool   HasViolation;
            public string ViolationDetails;
            public AudioClipLoadType CurrentLoadType;
            public AudioClipLoadType ExpectedLoadType;
            public AudioCompressionFormat CurrentFormat;
            public float  CurrentQuality;  // 0-1
            public float  ExpectedQuality; // 0-1
        }

        private List<ClipReport> _reports      = new List<ClipReport>();
        private List<ClipReport> _violations   = new List<ClipReport>();
        private bool             _hasResults   = false;
        private bool             _isScanning   = false;
        private Vector2          _scrollAll;
        private Vector2          _scrollViolations;
        private bool             _showOnlyViolations = true;

        // ─── Menu items ───────────────────────────────────────────────────────────────

        [MenuItem("Mamie Cuisine/Audio/Validate Audio Compression")]
        public static void OpenWindow()
        {
            var window = GetWindow<AudioCompressionValidator>("Audio Compression Validator");
            window.minSize = new Vector2(900, 580);
            window.ScanAllClips();
        }

        [MenuItem("Mamie Cuisine/Audio/Auto-Fix Audio Compression")]
        public static void AutoFixAll()
        {
            if (!EditorUtility.DisplayDialog(
                    "Auto-Fix Audio Compression",
                    "This will reimport ALL audio clips in the project to match the Mamie Cuisine " +
                    "compression rules. This may take a few minutes.\n\nContinue?",
                    "Fix All", "Cancel"))
                return;

            var validator = CreateInstance<AudioCompressionValidator>();
            validator.ScanAllClips();
            validator.ApplyAutoFix(validator._violations);
        }

        // ─── EditorWindow GUI ─────────────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawHeader();
            EditorGUILayout.Space(6);
            DrawControls();
            EditorGUILayout.Space(6);

            if (_isScanning)
            {
                EditorGUILayout.HelpBox("Scanning audio clips...", MessageType.Info);
                return;
            }

            if (!_hasResults)
            {
                EditorGUILayout.HelpBox(
                    "Click 'Scan Project' to validate all AudioClip import settings.",
                    MessageType.Info);
                return;
            }

            DrawSummary();
            EditorGUILayout.Space(6);
            DrawTable();
            EditorGUILayout.Space(6);
            DrawActions();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(4);
            GUIStyle title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("Audio Compression Validator", title);
            EditorGUILayout.LabelField(
                "Validates AudioClip import settings against Mamie Cuisine mobile targets (APK < 80 MB).",
                EditorStyles.miniLabel);
        }

        private void DrawControls()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Scan Project", GUILayout.Height(28), GUILayout.Width(130)))
                ScanAllClips();

            if (_hasResults && _violations.Count > 0)
            {
                GUI.backgroundColor = new Color(1f, 0.65f, 0.1f);
                if (GUILayout.Button($"Auto-Fix {_violations.Count} Violation(s)", GUILayout.Height(28), GUILayout.Width(220)))
                    ApplyAutoFix(_violations);
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.Space(10);
            _showOnlyViolations = EditorGUILayout.ToggleLeft("Show violations only", _showOnlyViolations, GUILayout.Width(160));

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSummary()
        {
            var list = _showOnlyViolations ? _violations : _reports;

            // Memory estimate
            long totalDiskKB = _reports.Sum(r => r.DiskKB);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Summary", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Clips scanned:    {_reports.Count}",  GUILayout.Width(200));
            EditorGUILayout.LabelField($"Violations found: {_violations.Count}", GUILayout.Width(200));
            EditorGUILayout.LabelField($"Total audio on disk: ~{totalDiskKB / 1024L} MB", GUILayout.Width(250));
            EditorGUILayout.EndHorizontal();

            // Per-category breakdown
            foreach (string cat in new[] { "Music", "Voice", "SFX", "Unknown" })
            {
                var catClips      = _reports.Where(r => r.Category == cat).ToList();
                var catViolations = catClips.Count(r => r.HasViolation);
                long catKB        = catClips.Sum(r => r.DiskKB);
                if (catClips.Count == 0) continue;

                GUIStyle catStyle = new GUIStyle(EditorStyles.label);
                if (catViolations > 0) catStyle.normal.textColor = new Color(1f, 0.65f, 0.1f);

                EditorGUILayout.LabelField(
                    $"  {cat,-8}  {catClips.Count,3} clips   ~{catKB / 1024L,4} MB on disk   " +
                    $"{catViolations} violation(s)",
                    catStyle);
            }

            EditorGUILayout.EndVertical();

            // Budget gauge: target is 80 MB APK, audio typically < 30 MB
            const long AUDIO_BUDGET_MB = 30L;
            long totalMB = totalDiskKB / 1024L;
            float budgetFraction = Mathf.Clamp01((float)totalMB / AUDIO_BUDGET_MB);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Audio budget used ({AUDIO_BUDGET_MB} MB target):", GUILayout.Width(240));
            Rect barRect = GUILayoutUtility.GetRect(400, 16, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(barRect, new Color(0.2f, 0.2f, 0.2f));
            Color barColor = budgetFraction > 1f
                ? Color.red
                : budgetFraction > 0.75f
                    ? new Color(1f, 0.65f, 0.1f)
                    : new Color(0.2f, 0.8f, 0.3f);
            EditorGUI.DrawRect(
                new Rect(barRect.x, barRect.y, barRect.width * budgetFraction, barRect.height),
                barColor);
            EditorGUI.LabelField(barRect, $"{totalMB} MB / {AUDIO_BUDGET_MB} MB", EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTable()
        {
            var list = _showOnlyViolations ? _violations : _reports;
            EditorGUILayout.LabelField(
                _showOnlyViolations
                    ? $"Violations ({list.Count})"
                    : $"All clips ({list.Count})",
                EditorStyles.boldLabel);

            // Header row
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            DrawCol("File",           180);
            DrawCol("Category",        68);
            DrawCol("Disk KB",         62);
            DrawCol("Load Type",      130);
            DrawCol("Expected",       130);
            DrawCol("Format",          90);
            DrawCol("Quality",         60);
            DrawCol("Exp. Q",          55);
            DrawCol("Violation",      200);
            EditorGUILayout.EndHorizontal();

            _scrollAll = EditorGUILayout.BeginScrollView(_scrollAll, GUILayout.Height(260));
            foreach (ClipReport r in list)
            {
                Color bg = r.HasViolation ? new Color(0.55f, 0.2f, 0.05f, 0.35f) : Color.clear;
                Rect rowRect = EditorGUILayout.BeginHorizontal();
                if (bg != Color.clear) EditorGUI.DrawRect(rowRect, bg);

                GUIStyle nameStyle = new GUIStyle(EditorStyles.label);
                nameStyle.normal.textColor = r.HasViolation ? new Color(1f, 0.65f, 0.1f) : Color.white;

                EditorGUILayout.LabelField(r.FileName,               nameStyle,              GUILayout.Width(180));
                EditorGUILayout.LabelField(r.Category,                                       GUILayout.Width(68));
                EditorGUILayout.LabelField($"{r.DiskKB}",                                    GUILayout.Width(62));
                EditorGUILayout.LabelField(r.CurrentLoadType.ToString(),                     GUILayout.Width(130));
                EditorGUILayout.LabelField(r.ExpectedLoadType.ToString(),                    GUILayout.Width(130));
                EditorGUILayout.LabelField(r.CurrentFormat.ToString(),                       GUILayout.Width(90));
                EditorGUILayout.LabelField($"{r.CurrentQuality * 100f:F0}%",                 GUILayout.Width(60));
                EditorGUILayout.LabelField($"{r.ExpectedQuality * 100f:F0}%",                GUILayout.Width(55));
                EditorGUILayout.LabelField(r.HasViolation ? r.ViolationDetails : "OK",      GUILayout.Width(200));

                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawActions()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Export Report (TXT)", GUILayout.Height(26), GUILayout.Width(180)))
                ExportReport();
            EditorGUILayout.EndHorizontal();
        }

        // ─── Scanning ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Scans every AudioClip asset in the project and records its import settings.
        /// No reimport is triggered here — the fix is applied separately by ApplyAutoFix().
        /// </summary>
        public void ScanAllClips()
        {
            _reports.Clear();
            _violations.Clear();
            _hasResults  = false;
            _isScanning  = true;
            Repaint();

            string[] guids = AssetDatabase.FindAssets("t:AudioClip");

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path)) continue;

                EditorUtility.DisplayProgressBar(
                    "Audio Compression Validator",
                    $"Scanning {Path.GetFileName(path)}  ({i + 1}/{guids.Length})",
                    (float)i / guids.Length);

                ClipReport report = BuildReport(path);
                if (report != null)
                {
                    _reports.Add(report);
                    if (report.HasViolation) _violations.Add(report);
                }
            }

            EditorUtility.ClearProgressBar();
            _isScanning = false;
            _hasResults = true;

            // Console summary
            Debug.Log(
                $"[AudioCompressionValidator] Scan complete. " +
                $"{_reports.Count} clips, {_violations.Count} violation(s). " +
                $"Total on disk: ~{_reports.Sum(r => r.DiskKB) / 1024L} MB");

            if (_violations.Count > 0)
            {
                Debug.LogWarning(
                    $"[AudioCompressionValidator] {_violations.Count} audio compression violation(s) found. " +
                    $"Open Mamie Cuisine > Audio > Validate Audio Compression to review and auto-fix.");
            }

            Repaint();
        }

        private ClipReport BuildReport(string assetPath)
        {
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return null;

            string pathLower = assetPath.ToLowerInvariant().Replace('\\', '/');
            string category  = ClassifyPath(pathLower);

            // Disk size of the original source file (before import compression)
            long diskKB = 0;
            string fullPath = Path.Combine(
                Application.dataPath.Replace("/Assets", ""),
                assetPath);
            if (File.Exists(fullPath))
                diskKB = new FileInfo(fullPath).Length / 1024L;

            // Read current settings: prefer the Android override if present,
            // otherwise use the default sample settings.
            AudioImporterSampleSettings current = importer.defaultSampleSettings;
#if UNITY_ANDROID
            if (importer.ContainsSampleSettingsOverride("Android"))
                current = importer.GetOverrideSampleSettings("Android");
#endif

            (AudioClipLoadType expectedLoad, float expectedQuality) = GetExpectedSettings(category, diskKB);

            bool loadTypeMismatch  = current.loadType != expectedLoad;
            bool formatMismatch    = current.compressionFormat != AudioCompressionFormat.Vorbis;
            // Allow a ± 5-point quality tolerance to avoid spurious violations from rounding
            bool qualityMismatch   = Mathf.Abs(current.quality - expectedQuality) > 0.05f;

            bool hasViolation = loadTypeMismatch || formatMismatch || qualityMismatch;

            string violation = "";
            if (hasViolation)
            {
                var parts = new List<string>();
                if (loadTypeMismatch)
                    parts.Add($"LoadType {current.loadType}->{expectedLoad}");
                if (formatMismatch)
                    parts.Add($"Format {current.compressionFormat}->Vorbis");
                if (qualityMismatch)
                    parts.Add($"Quality {current.quality * 100f:F0}%->{expectedQuality * 100f:F0}%");
                violation = string.Join(", ", parts);
            }

            return new ClipReport
            {
                AssetPath          = assetPath,
                FileName           = Path.GetFileName(assetPath),
                Category           = category,
                DiskKB             = diskKB,
                HasViolation       = hasViolation,
                ViolationDetails   = violation,
                CurrentLoadType    = current.loadType,
                ExpectedLoadType   = expectedLoad,
                CurrentFormat      = current.compressionFormat,
                CurrentQuality     = current.quality,
                ExpectedQuality    = expectedQuality
            };
        }

        private static string ClassifyPath(string pathLower)
        {
            if (pathLower.Contains(MUSIC_FOLDER)) return "Music";
            if (pathLower.Contains(VOICE_FOLDER)) return "Voice";
            if (pathLower.Contains(SFX_FOLDER))   return "SFX";
            return "Unknown";
        }

        private static (AudioClipLoadType loadType, float quality) GetExpectedSettings(
            string category, long diskKB)
        {
            switch (category)
            {
                case "Music":
                    return (AudioClipLoadType.Streaming, MUSIC_QUALITY);

                case "Voice":
                    return (AudioClipLoadType.CompressedInMemory, VOICE_QUALITY);

                case "SFX":
                    // Short SFX: decompress on load for zero-latency playback
                    // Long/large SFX: keep compressed to avoid RAM spikes
                    AudioClipLoadType sfxLoad = diskKB < SFX_DECOMPRESS_KB_THRESHOLD
                        ? AudioClipLoadType.DecompressOnLoad
                        : AudioClipLoadType.CompressedInMemory;
                    return (sfxLoad, SFX_QUALITY);

                default:
                    // Unknown folder: no specific target, report as CompressedInMemory / Vorbis / 50
                    return (AudioClipLoadType.CompressedInMemory, SFX_QUALITY);
            }
        }

        // ─── Auto-fix ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Applies the correct import settings to the supplied clips and triggers
        /// a reimport.  Both the default settings and the Android platform override
        /// are updated so the APK and Editor play the same settings.
        /// </summary>
        private void ApplyAutoFix(List<ClipReport> clips)
        {
            if (clips.Count == 0)
            {
                EditorUtility.DisplayDialog("Auto-Fix", "No violations to fix.", "OK");
                return;
            }

            int fixed_count = 0;

            for (int i = 0; i < clips.Count; i++)
            {
                ClipReport report = clips[i];

                EditorUtility.DisplayProgressBar(
                    "Audio Compression Validator - Auto-Fix",
                    $"Fixing {report.FileName}  ({i + 1}/{clips.Count})",
                    (float)i / clips.Count);

                AudioImporter importer = AssetImporter.GetAtPath(report.AssetPath) as AudioImporter;
                if (importer == null) continue;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType           = report.ExpectedLoadType;
                settings.compressionFormat  = AudioCompressionFormat.Vorbis;
                settings.quality            = report.ExpectedQuality;

                // Apply to default (covers Editor and any non-overridden platforms)
                importer.defaultSampleSettings = settings;

                // Apply the same settings as an Android override so the APK matches
                importer.SetOverrideSampleSettings("Android", settings);

                AssetDatabase.ImportAsset(report.AssetPath, ImportAssetOptions.ForceUpdate);
                fixed_count++;
            }

            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();

            Debug.Log($"[AudioCompressionValidator] Auto-fix applied to {fixed_count} clip(s). Re-scanning...");
            ScanAllClips();

            EditorUtility.DisplayDialog(
                "Auto-Fix Complete",
                $"Fixed {fixed_count} audio clip(s).\n\n" +
                $"Remaining violations: {_violations.Count}\n\n" +
                "Check the Unity Console for details.",
                "OK");
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportReport()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Audio Report",
                "",
                "audio_compression_report.txt",
                "txt");
            if (string.IsNullOrEmpty(path)) return;

            var sb = new StringBuilder();
            sb.AppendLine("Mamie Cuisine - Audio Compression Validation Report");
            sb.AppendLine($"Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine(new string('=', 80));
            sb.AppendLine();

            sb.AppendLine("RULES:");
            sb.AppendLine($"  Music/  -> Streaming,           Vorbis, {MUSIC_QUALITY * 100f:F0}% quality (~128 kbps)");
            sb.AppendLine($"  Voice/  -> CompressedInMemory,  Vorbis, {VOICE_QUALITY * 100f:F0}% quality (~64 kbps)");
            sb.AppendLine($"  SFX/    -> DecompressOnLoad if < {SFX_DECOMPRESS_KB_THRESHOLD} KB, else CompressedInMemory, Vorbis, {SFX_QUALITY * 100f:F0}%");
            sb.AppendLine();
            sb.AppendLine("SUMMARY:");
            sb.AppendLine($"  Clips scanned:   {_reports.Count}");
            sb.AppendLine($"  Violations:      {_violations.Count}");
            sb.AppendLine($"  Total disk:      ~{_reports.Sum(r => r.DiskKB) / 1024L} MB");
            sb.AppendLine();

            if (_violations.Count > 0)
            {
                sb.AppendLine("VIOLATIONS:");
                sb.AppendLine($"  {"File",-40} {"Cat",-8} {"Disk KB",-10} {"Violation"}");
                sb.AppendLine(new string('-', 80));
                foreach (ClipReport r in _violations)
                    sb.AppendLine($"  {r.FileName,-40} {r.Category,-8} {r.DiskKB,-10} {r.ViolationDetails}");
                sb.AppendLine();
            }

            sb.AppendLine("ALL CLIPS:");
            sb.AppendLine($"  {"File",-40} {"Cat",-8} {"Disk KB",-10} {"LoadType",-22} {"Format",-20} {"Q%"}");
            sb.AppendLine(new string('-', 80));
            foreach (ClipReport r in _reports)
                sb.AppendLine(
                    $"  {r.FileName,-40} {r.Category,-8} {r.DiskKB,-10} " +
                    $"{r.CurrentLoadType,-22} {r.CurrentFormat,-20} {r.CurrentQuality * 100f:F0}%");

            File.WriteAllText(path, sb.ToString());
            EditorUtility.DisplayDialog("Export Complete", $"Report saved to:\n{path}", "OK");
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────────

        private static void DrawCol(string label, float width)
        {
            EditorGUILayout.LabelField(label, EditorStyles.toolbarButton, GUILayout.Width(width));
        }
    }
}
