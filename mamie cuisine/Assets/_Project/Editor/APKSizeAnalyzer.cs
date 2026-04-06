using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Scans the project for the heaviest assets, groups them by type and folder,
    /// shows the top-20 contributors, and prints recommendations to reduce APK size.
    ///
    /// The tool operates on on-disk source files rather than build artifacts because
    /// Unity does not expose final compressed APK sizes through the scripting API at
    /// design time.  Disk size is therefore a proxy: the actual APK contribution can
    /// differ after engine compression and IL2CPP processing, but the relative ranking
    /// stays valid for optimisation work.
    ///
    /// Target: APK < 80 MB (Mamie Cuisine budget phone target spec).
    ///
    /// Menu: Mamie Cuisine > Build > Analyze APK Size
    /// </summary>
    public class APKSizeAnalyzer : EditorWindow
    {
        // ─── Targets ─────────────────────────────────────────────────────────────────

        /// Overall APK size budget in MB (Mamie Cuisine spec)
        private const long APK_BUDGET_MB = 80L;

        /// Hard warning threshold: any single asset above this size should be investigated
        private const long SINGLE_ASSET_WARNING_MB = 5L;

        /// Top-N heaviest assets to show in the main list
        private const int TOP_N = 20;

        // ─── Type budgets (MB) — rough guidelines, not hard limits ───────────────────
        // These inform the recommendations section.  Adjust as the game grows.
        private const long TEXTURE_BUDGET_MB = 30L;
        private const long AUDIO_BUDGET_MB   = 30L;
        private const long MESH_BUDGET_MB    = 5L;
        private const long VIDEO_BUDGET_MB   = 5L;

        // ─── Internal data ────────────────────────────────────────────────────────────

        private enum AssetCategory
        {
            Texture,
            Audio,
            Mesh,
            Animation,
            Video,
            Script,
            Shader,
            Prefab,
            ScriptableObject,
            Scene,
            Other
        }

        private class AssetEntry
        {
            public string        AssetPath;
            public string        FileName;
            public string        Folder;
            public AssetCategory Category;
            public long          DiskBytes;
            public long          DiskKB;
            public string        Extension;
            public string        Recommendation;
        }

        private class CategorySummary
        {
            public AssetCategory Category;
            public int           Count;
            public long          TotalKB;
            public long          BudgetMB;   // 0 = no specific budget set
        }

        private List<AssetEntry>      _allAssets    = new List<AssetEntry>();
        private List<AssetEntry>      _topAssets    = new List<AssetEntry>();
        private List<CategorySummary> _summaries    = new List<CategorySummary>();
        private bool                  _hasResults   = false;
        private bool                  _isScanning   = false;
        private Vector2               _scrollTop;
        private Vector2               _scrollFolder;
        private string                _filterFolder  = "";
        private AssetCategory?        _filterCategory = null;

        // ─── Menu items ───────────────────────────────────────────────────────────────

        [MenuItem("Mamie Cuisine/Build/Analyze APK Size")]
        public static void OpenWindow()
        {
            var window = GetWindow<APKSizeAnalyzer>("APK Size Analyzer");
            window.minSize = new Vector2(960, 640);
            window.RunAnalysis();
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
                EditorGUILayout.HelpBox("Scanning project assets...", MessageType.Info);
                return;
            }

            if (!_hasResults)
            {
                EditorGUILayout.HelpBox("Click 'Scan Project' to analyse asset sizes.", MessageType.Info);
                return;
            }

            DrawBudgetGauge();
            EditorGUILayout.Space(6);
            DrawCategorySummary();
            EditorGUILayout.Space(6);
            DrawTopAssets();
            EditorGUILayout.Space(6);
            DrawRecommendations();
            EditorGUILayout.Space(6);
            DrawActions();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(4);
            GUIStyle title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("APK Size Analyzer", title);
            EditorGUILayout.LabelField(
                $"Scans project source assets to estimate APK size contributions. Target: {APK_BUDGET_MB} MB APK.",
                EditorStyles.miniLabel);
        }

        private void DrawControls()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Scan Project", GUILayout.Height(28), GUILayout.Width(130)))
                RunAnalysis();

            EditorGUILayout.LabelField("Filter folder:", GUILayout.Width(82));
            _filterFolder = EditorGUILayout.TextField(_filterFolder, GUILayout.Width(180));

            EditorGUILayout.LabelField("Category:", GUILayout.Width(65));
            // Null means "All"
            int currentIndex = _filterCategory.HasValue ? (int)_filterCategory.Value + 1 : 0;
            string[] options = new[] { "All" }
                .Concat(System.Enum.GetNames(typeof(AssetCategory)))
                .ToArray();
            int newIndex = EditorGUILayout.Popup(currentIndex, options, GUILayout.Width(140));
            _filterCategory = newIndex == 0 ? (AssetCategory?)null : (AssetCategory)(newIndex - 1);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawBudgetGauge()
        {
            long totalKB = _allAssets.Sum(a => a.DiskKB);
            long totalMB = totalKB / 1024L;

            // Rough APK compression factor: Unity/Android compress assets ~30-40%.
            // We use 0.65 as a conservative estimate to give a lower-bound APK size.
            float apkEstimateMB = totalMB * 0.65f;
            float fraction = Mathf.Clamp01(apkEstimateMB / APK_BUDGET_MB);

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(
                $"Total source assets on disk: {totalMB} MB   |   " +
                $"Estimated APK contribution: ~{apkEstimateMB:F0} MB   |   " +
                $"Budget: {APK_BUDGET_MB} MB",
                EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();

            Rect barRect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none,
                GUILayout.Height(18), GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(barRect, new Color(0.2f, 0.2f, 0.2f));
            Color barColor = fraction > 1f
                ? Color.red
                : fraction > 0.80f
                    ? new Color(1f, 0.65f, 0.1f)
                    : new Color(0.2f, 0.8f, 0.3f);
            EditorGUI.DrawRect(
                new Rect(barRect.x, barRect.y, barRect.width * fraction, barRect.height),
                barColor);
            EditorGUI.LabelField(barRect,
                $"{apkEstimateMB:F0} MB / {APK_BUDGET_MB} MB  (estimated, 65% compression factor)",
                EditorStyles.centeredGreyMiniLabel);

            EditorGUILayout.EndVertical();
        }

        private void DrawCategorySummary()
        {
            EditorGUILayout.LabelField("By Type", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            DrawCol("Category",      120);
            DrawCol("Files",          55);
            DrawCol("Total MB",       80);
            DrawCol("Est. APK MB",    90);
            DrawCol("Budget MB",      80);
            DrawCol("Status",         70);
            EditorGUILayout.EndHorizontal();

            foreach (CategorySummary s in _summaries.OrderByDescending(s => s.TotalKB))
            {
                long totalMB      = s.TotalKB / 1024L;
                float estApkMB    = totalMB * 0.65f;
                bool overBudget   = s.BudgetMB > 0 && estApkMB > s.BudgetMB;

                Color rowBg = overBudget
                    ? new Color(0.55f, 0.18f, 0.18f, 0.35f)
                    : Color.clear;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (rowBg != Color.clear) EditorGUI.DrawRect(row, rowBg);

                EditorGUILayout.LabelField(s.Category.ToString(),     GUILayout.Width(120));
                EditorGUILayout.LabelField($"{s.Count}",               GUILayout.Width(55));
                EditorGUILayout.LabelField($"{totalMB}",               GUILayout.Width(80));
                EditorGUILayout.LabelField($"~{estApkMB:F0}",          GUILayout.Width(90));
                EditorGUILayout.LabelField(
                    s.BudgetMB > 0 ? $"{s.BudgetMB}" : "-",            GUILayout.Width(80));

                GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
                statusStyle.normal.textColor = overBudget ? Color.red : Color.green;
                EditorGUILayout.LabelField(
                    overBudget ? "OVER" : "OK",
                    statusStyle,                                        GUILayout.Width(70));

                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawTopAssets()
        {
            // Apply folder and category filters
            IEnumerable<AssetEntry> filtered = _allAssets;
            if (!string.IsNullOrEmpty(_filterFolder))
                filtered = filtered.Where(a => a.Folder.ToLowerInvariant()
                    .Contains(_filterFolder.ToLowerInvariant()));
            if (_filterCategory.HasValue)
                filtered = filtered.Where(a => a.Category == _filterCategory.Value);

            List<AssetEntry> top = filtered
                .OrderByDescending(a => a.DiskBytes)
                .Take(TOP_N)
                .ToList();

            EditorGUILayout.LabelField(
                $"Top {TOP_N} Heaviest Assets" +
                (!string.IsNullOrEmpty(_filterFolder) || _filterCategory.HasValue
                    ? " (filtered)"
                    : ""),
                EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            DrawCol("#",             28);
            DrawCol("File",         220);
            DrawCol("Category",      90);
            DrawCol("Folder",       200);
            DrawCol("Disk KB",       72);
            DrawCol("Est. APK KB",   82);
            DrawCol("Recommendation", 200);
            EditorGUILayout.EndHorizontal();

            _scrollTop = EditorGUILayout.BeginScrollView(_scrollTop, GUILayout.Height(220));

            for (int i = 0; i < top.Count; i++)
            {
                AssetEntry a = top[i];
                long estApkKB = (long)(a.DiskKB * 0.65f);
                bool isLarge  = a.DiskKB / 1024L >= SINGLE_ASSET_WARNING_MB;

                Color rowBg = isLarge
                    ? new Color(0.55f, 0.18f, 0.18f, 0.35f)
                    : i % 2 == 1
                        ? new Color(0.15f, 0.15f, 0.15f, 0.3f)
                        : Color.clear;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (rowBg != Color.clear) EditorGUI.DrawRect(row, rowBg);

                GUIStyle nameStyle = new GUIStyle(EditorStyles.label);
                if (isLarge) nameStyle.normal.textColor = new Color(1f, 0.65f, 0.1f);

                EditorGUILayout.LabelField($"{i + 1}",        GUILayout.Width(28));
                EditorGUILayout.LabelField(a.FileName, nameStyle, GUILayout.Width(220));
                EditorGUILayout.LabelField(a.Category.ToString(),  GUILayout.Width(90));

                // Truncate folder path to keep table readable
                string folderDisplay = a.Folder.Length > 38
                    ? "..." + a.Folder.Substring(a.Folder.Length - 35)
                    : a.Folder;
                EditorGUILayout.LabelField(folderDisplay,         GUILayout.Width(200));
                EditorGUILayout.LabelField($"{a.DiskKB}",          GUILayout.Width(72));
                EditorGUILayout.LabelField($"~{estApkKB}",          GUILayout.Width(82));
                EditorGUILayout.LabelField(a.Recommendation ?? "-", GUILayout.Width(200));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawRecommendations()
        {
            var recs = BuildRecommendations();
            if (recs.Count == 0) return;

            EditorGUILayout.LabelField("Recommendations", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            foreach (string rec in recs)
                EditorGUILayout.LabelField(rec, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();
        }

        private void DrawActions()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Export Report (TXT)", GUILayout.Height(26), GUILayout.Width(190)))
                ExportReport();
            if (GUILayout.Button("Export CSV", GUILayout.Height(26), GUILayout.Width(140)))
                ExportCSV();
            EditorGUILayout.EndHorizontal();
        }

        // ─── Analysis ─────────────────────────────────────────────────────────────────

        public void RunAnalysis()
        {
            _allAssets.Clear();
            _topAssets.Clear();
            _summaries.Clear();
            _hasResults = false;
            _isScanning = true;
            Repaint();

            // Build a list of all asset files under Assets/
            string projectRoot = Application.dataPath;     // .../Mamie cuisine/Assets
            string[] allFiles = Directory.GetFiles(projectRoot, "*.*", SearchOption.AllDirectories);

            for (int i = 0; i < allFiles.Length; i++)
            {
                string fullPath = allFiles[i];
                string ext = Path.GetExtension(fullPath).ToLowerInvariant();

                // Skip Unity meta files and hidden files
                if (ext == ".meta" || Path.GetFileName(fullPath).StartsWith("."))
                    continue;

                EditorUtility.DisplayProgressBar(
                    "APK Size Analyzer",
                    $"Scanning {Path.GetFileName(fullPath)}  ({i + 1}/{allFiles.Length})",
                    (float)i / allFiles.Length);

                AssetCategory category = ClassifyExtension(ext);

                // Skip file types that have no APK impact (source code, editor scripts)
                if (category == AssetCategory.Script || category == AssetCategory.Other)
                {
                    // Still track Other so we can report total project size
                    if (category == AssetCategory.Script) continue;
                }

                long bytes = new FileInfo(fullPath).Length;
                if (bytes == 0) continue;

                // Convert absolute path to project-relative (Assets/...)
                string assetPath = "Assets" + fullPath.Replace(projectRoot, "").Replace('\\', '/');
                string folder    = Path.GetDirectoryName(assetPath)?.Replace('\\', '/') ?? "";
                string fileName  = Path.GetFileName(assetPath);

                _allAssets.Add(new AssetEntry
                {
                    AssetPath      = assetPath,
                    FileName       = fileName,
                    Folder         = folder,
                    Category       = category,
                    DiskBytes      = bytes,
                    DiskKB         = bytes / 1024L,
                    Extension      = ext,
                    Recommendation = GetRecommendation(ext, category, bytes)
                });
            }

            EditorUtility.ClearProgressBar();

            // Build category summaries with budgets
            var budgets = new Dictionary<AssetCategory, long>
            {
                { AssetCategory.Texture,   TEXTURE_BUDGET_MB },
                { AssetCategory.Audio,     AUDIO_BUDGET_MB   },
                { AssetCategory.Mesh,      MESH_BUDGET_MB    },
                { AssetCategory.Video,     VIDEO_BUDGET_MB   }
            };

            foreach (AssetCategory cat in System.Enum.GetValues(typeof(AssetCategory)))
            {
                var group = _allAssets.Where(a => a.Category == cat).ToList();
                if (group.Count == 0) continue;

                budgets.TryGetValue(cat, out long budget);
                _summaries.Add(new CategorySummary
                {
                    Category  = cat,
                    Count     = group.Count,
                    TotalKB   = group.Sum(a => a.DiskKB),
                    BudgetMB  = budget
                });
            }

            _topAssets = _allAssets.OrderByDescending(a => a.DiskBytes).Take(TOP_N).ToList();
            _isScanning = false;
            _hasResults = true;

            long totalKB   = _allAssets.Sum(a => a.DiskKB);
            float estApkMB = totalKB / 1024f * 0.65f;

            Debug.Log(
                $"[APKSizeAnalyzer] Scan complete. " +
                $"{_allAssets.Count} assets, {totalKB / 1024L} MB on disk, " +
                $"estimated APK contribution ~{estApkMB:F0} MB (65% factor).");

            if (estApkMB > APK_BUDGET_MB)
                Debug.LogWarning(
                    $"[APKSizeAnalyzer] Estimated APK size ({estApkMB:F0} MB) EXCEEDS " +
                    $"the {APK_BUDGET_MB} MB budget. Run Mamie Cuisine > Build > Analyze APK Size.");

            Repaint();
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────────

        private static AssetCategory ClassifyExtension(string ext)
        {
            switch (ext)
            {
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".tga":
                case ".psd":
                case ".bmp":
                case ".exr":
                case ".hdr":
                    return AssetCategory.Texture;

                case ".ogg":
                case ".mp3":
                case ".wav":
                case ".aiff":
                case ".aif":
                case ".flac":
                case ".m4a":
                    return AssetCategory.Audio;

                case ".fbx":
                case ".obj":
                case ".dae":
                case ".3ds":
                case ".blend":
                    return AssetCategory.Mesh;

                case ".anim":
                case ".controller":
                case ".overrideController":
                    return AssetCategory.Animation;

                case ".mp4":
                case ".mov":
                case ".avi":
                case ".webm":
                    return AssetCategory.Video;

                case ".cs":
                case ".js":
                    return AssetCategory.Script;

                case ".shader":
                case ".hlsl":
                case ".glsl":
                case ".cginc":
                case ".shadergraph":
                    return AssetCategory.Shader;

                case ".prefab":
                    return AssetCategory.Prefab;

                case ".asset":
                    return AssetCategory.ScriptableObject;

                case ".unity":
                    return AssetCategory.Scene;

                default:
                    return AssetCategory.Other;
            }
        }

        private static string GetRecommendation(string ext, AssetCategory category, long bytes)
        {
            long kb = bytes / 1024L;

            switch (category)
            {
                case AssetCategory.Texture:
                    if (kb > 2048)
                        return "Large texture: use ASTC 6x6 on Android (Max size 1024 or 2048)";
                    if (ext == ".psd" || ext == ".exr")
                        return "Convert to PNG/JPG to reduce source size";
                    if (kb > 512)
                        return "Check Max Texture Size; enable ASTC compression";
                    break;

                case AssetCategory.Audio:
                    if (ext == ".wav" && kb > 500)
                        return "Long WAV: convert to .ogg Vorbis for APK";
                    if (ext == ".mp3")
                        return "MP3 not optimal on Android: use .ogg Vorbis instead";
                    if (ext == ".flac")
                        return "FLAC lossless: convert to .ogg Vorbis for mobile";
                    if (kb > 5000)
                        return "Very large audio: verify Streaming load type is set";
                    break;

                case AssetCategory.Mesh:
                    if (kb > 1024)
                        return "Large mesh: check polygon count and remove unused blend shapes";
                    break;

                case AssetCategory.Video:
                    return "Video in APK: consider streaming from CDN instead of bundling";

                case AssetCategory.Shader:
                    if (ext == ".shadergraph")
                        return "Shader Graph: ensure variants are stripped in Player Settings";
                    break;
            }

            return null;
        }

        private List<string> BuildRecommendations()
        {
            var recs = new List<string>();

            // Check per-category overruns
            foreach (CategorySummary s in _summaries)
            {
                if (s.BudgetMB > 0 && s.TotalKB / 1024f * 0.65f > s.BudgetMB)
                {
                    recs.Add(
                        $"[{s.Category}] Estimated APK contribution " +
                        $"~{s.TotalKB / 1024f * 0.65f:F0} MB exceeds " +
                        $"{s.BudgetMB} MB budget. " +
                        BuildCategoryAdvice(s.Category));
                }
            }

            // Warn on single oversized assets
            foreach (AssetEntry a in _allAssets.Where(a => a.DiskKB / 1024L >= SINGLE_ASSET_WARNING_MB))
            {
                recs.Add($"[Single asset] '{a.FileName}' is {a.DiskKB / 1024L} MB — " +
                         $"{a.Recommendation ?? "investigate compression options"}.");
            }

            // Check for uncompressed WAV > 200 KB
            var largeWavs = _allAssets
                .Where(a => a.Extension == ".wav" && a.DiskKB > 200)
                .ToList();
            if (largeWavs.Count > 0)
            {
                recs.Add(
                    $"[Audio] {largeWavs.Count} large WAV file(s) found. " +
                    $"Run Mamie Cuisine > Audio > Validate Audio Compression to convert to Vorbis.");
            }

            // PSD / EXR source textures
            var psdExr = _allAssets
                .Where(a => a.Extension == ".psd" || a.Extension == ".exr")
                .ToList();
            if (psdExr.Count > 0)
            {
                recs.Add(
                    $"[Texture] {psdExr.Count} PSD/EXR source file(s) found in Assets/. " +
                    $"Move master art files outside the Assets folder or " +
                    $"use PNG/JPG exports to reduce project size.");
            }

            // Bundled video
            var videos = _allAssets.Where(a => a.Category == AssetCategory.Video).ToList();
            if (videos.Count > 0)
            {
                long videoMB = videos.Sum(v => v.DiskKB) / 1024L;
                recs.Add(
                    $"[Video] {videos.Count} video file(s) found ({videoMB} MB). " +
                    $"Consider hosting on a CDN and using Unity Video Player with URL streaming " +
                    $"to keep APK size down.");
            }

            if (recs.Count == 0)
                recs.Add("No critical issues found. All categories within budget estimates.");

            return recs;
        }

        private static string BuildCategoryAdvice(AssetCategory cat)
        {
            switch (cat)
            {
                case AssetCategory.Texture:
                    return "Use ASTC 6x6 compression in Android texture overrides. Cap atlas size at 2048.";
                case AssetCategory.Audio:
                    return "Ensure music uses Streaming load type and Vorbis at 40% quality. " +
                           "Run Mamie Cuisine > Audio > Validate Audio Compression.";
                case AssetCategory.Mesh:
                    return "Reduce polygon counts, remove unused blend shapes, and strip read/write enabled flags.";
                case AssetCategory.Video:
                    return "Stream video from CDN instead of bundling in APK.";
                default:
                    return "Review asset pipeline settings.";
            }
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportReport()
        {
            string path = EditorUtility.SaveFilePanel("Export APK Size Report", "", "apk_size_report.txt", "txt");
            if (string.IsNullOrEmpty(path)) return;

            var sb = new StringBuilder();
            sb.AppendLine("Mamie Cuisine - APK Size Analysis Report");
            sb.AppendLine($"Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"APK Budget: {APK_BUDGET_MB} MB");
            sb.AppendLine(new string('=', 80));
            sb.AppendLine();

            long totalKB   = _allAssets.Sum(a => a.DiskKB);
            float estApkMB = totalKB / 1024f * 0.65f;
            sb.AppendLine($"Total source on disk:    {totalKB / 1024L} MB");
            sb.AppendLine($"Estimated APK (65% factor): ~{estApkMB:F0} MB");
            sb.AppendLine();

            sb.AppendLine("BY CATEGORY:");
            sb.AppendLine($"  {"Category",-20} {"Files",6} {"Total MB",10} {"Est APK MB",12} {"Budget MB",10} {"Status"}");
            sb.AppendLine(new string('-', 70));
            foreach (CategorySummary s in _summaries.OrderByDescending(s => s.TotalKB))
            {
                long sMB      = s.TotalKB / 1024L;
                float sEstMB  = s.TotalKB / 1024f * 0.65f;
                string status = s.BudgetMB > 0 && sEstMB > s.BudgetMB ? "OVER" : "OK";
                sb.AppendLine(
                    $"  {s.Category,-20} {s.Count,6} {sMB,10} {sEstMB,12:F0} " +
                    $"{(s.BudgetMB > 0 ? s.BudgetMB.ToString() : "-"),10} {status}");
            }
            sb.AppendLine();

            sb.AppendLine($"TOP {TOP_N} HEAVIEST ASSETS:");
            sb.AppendLine($"  {"#",3} {"File",-42} {"Cat",-16} {"KB",8} {"Est APK KB",12} {"Recommendation"}");
            sb.AppendLine(new string('-', 100));
            var top20 = _allAssets.OrderByDescending(a => a.DiskBytes).Take(TOP_N).ToList();
            for (int i = 0; i < top20.Count; i++)
            {
                AssetEntry a   = top20[i];
                long estKB     = (long)(a.DiskKB * 0.65f);
                sb.AppendLine(
                    $"  {i + 1,3} {a.FileName,-42} {a.Category,-16} {a.DiskKB,8} " +
                    $"{estKB,12} {a.Recommendation ?? "-"}");
            }
            sb.AppendLine();

            sb.AppendLine("RECOMMENDATIONS:");
            foreach (string rec in BuildRecommendations())
                sb.AppendLine($"  - {rec}");

            File.WriteAllText(path, sb.ToString());
            EditorUtility.DisplayDialog("Export Complete", $"Report written to:\n{path}", "OK");
        }

        private void ExportCSV()
        {
            string path = EditorUtility.SaveFilePanel("Export APK Size CSV", "", "apk_size_analysis.csv", "csv");
            if (string.IsNullOrEmpty(path)) return;

            using (var w = new StreamWriter(path))
            {
                w.WriteLine("File,Category,Folder,Disk KB,Est APK KB,Recommendation");
                foreach (AssetEntry a in _allAssets.OrderByDescending(x => x.DiskBytes))
                {
                    string rec = (a.Recommendation ?? "").Replace(",", ";");
                    w.WriteLine(
                        $"{a.FileName},{a.Category},{a.Folder}," +
                        $"{a.DiskKB},{(long)(a.DiskKB * 0.65f)},{rec}");
                }
            }
            EditorUtility.DisplayDialog("Export Complete", $"CSV written to:\n{path}", "OK");
        }

        // ─── Column helper ────────────────────────────────────────────────────────────

        private static void DrawCol(string label, float width)
        {
            EditorGUILayout.LabelField(label, EditorStyles.toolbarButton, GUILayout.Width(width));
        }
    }
}
