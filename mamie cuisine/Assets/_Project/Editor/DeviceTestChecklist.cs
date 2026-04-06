using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Sprint 19 - Device testing checklist for Mamie Cuisine target devices.
    ///
    /// Displays a table of all 7 target devices with their performance targets.
    /// Testers enter measured FPS, RAM, battery drain, and load time.
    /// Pass/Fail is computed automatically against the defined thresholds.
    /// Results persist via EditorPrefs and can be exported as a Markdown report.
    ///
    /// Menu: Mamie Cuisine > QA > Device Test Checklist
    /// </summary>
    public class DeviceTestChecklist : EditorWindow
    {
        // ─── Device model ─────────────────────────────────────────────────────────────

        [Serializable]
        private class DeviceEntry
        {
            public string Name;
            public string Category;
            public int    FpsTarget;
            public int    RamTargetMb;

            // Measured results (entered by tester)
            public string FpsResult      = "";
            public string RamResult      = "";
            public string BatteryResult  = "";  // % drain per 10 min session
            public string LoadTimeResult = "";  // seconds to reach gameplay

            // Computed from results
            public bool FpsPass    => TryParseFps(FpsResult,    out float f) && f >= FpsTarget;
            public bool RamPass    => TryParseRam(RamResult,    out int   r) && r <= RamTargetMb;
            public bool FpsHasData  => TryParseFps(FpsResult,   out _);
            public bool RamHasData  => TryParseRam(RamResult,   out _);

            public string OverallStatus
            {
                get
                {
                    if (!FpsHasData && !RamHasData) return "Untested";
                    if (FpsHasData && RamHasData)   return (FpsPass && RamPass) ? "PASS" : "FAIL";
                    return "Partial";
                }
            }

            // EditorPrefs key prefix
            public string PrefKey => $"MamieCuisine_DeviceTest_{Name.Replace(" ", "_")}";

            public void SaveToPrefs()
            {
                EditorPrefs.SetString(PrefKey + "_fps",      FpsResult);
                EditorPrefs.SetString(PrefKey + "_ram",      RamResult);
                EditorPrefs.SetString(PrefKey + "_battery",  BatteryResult);
                EditorPrefs.SetString(PrefKey + "_loadtime", LoadTimeResult);
            }

            public void LoadFromPrefs()
            {
                FpsResult      = EditorPrefs.GetString(PrefKey + "_fps",      "");
                RamResult      = EditorPrefs.GetString(PrefKey + "_ram",      "");
                BatteryResult  = EditorPrefs.GetString(PrefKey + "_battery",  "");
                LoadTimeResult = EditorPrefs.GetString(PrefKey + "_loadtime", "");
            }
        }

        private static bool TryParseFps(string s, out float result) =>
            float.TryParse(s, out result);

        private static bool TryParseRam(string s, out int result) =>
            int.TryParse(s, out result);

        // ─── Target device definitions ────────────────────────────────────────────────

        private static DeviceEntry[] CreateDefaultDevices() => new DeviceEntry[]
        {
            new DeviceEntry { Name = "Tecno Spark 10",       Category = "Budget Android",   FpsTarget = 30, RamTargetMb = 300 },
            new DeviceEntry { Name = "Infinix Hot 30",       Category = "Budget+ Android",  FpsTarget = 30, RamTargetMb = 300 },
            new DeviceEntry { Name = "Samsung Galaxy A14",   Category = "Mid Android",      FpsTarget = 30, RamTargetMb = 400 },
            new DeviceEntry { Name = "Redmi Note 12",        Category = "Mid+ Android",     FpsTarget = 60, RamTargetMb = 400 },
            new DeviceEntry { Name = "iPhone SE 3rd gen",    Category = "Budget iOS",       FpsTarget = 60, RamTargetMb = 350 },
            new DeviceEntry { Name = "iPhone 14",            Category = "Flagship iOS",     FpsTarget = 60, RamTargetMb = 500 },
            new DeviceEntry { Name = "Samsung Galaxy S23",   Category = "Flagship Android", FpsTarget = 60, RamTargetMb = 500 },
        };

        // ─── UI state ─────────────────────────────────────────────────────────────────
        private DeviceEntry[] _devices;
        private Vector2       _scroll;
        private string        _notesText = "";
        private bool          _loaded    = false;

        // Column widths
        private const int W_NAME     = 180;
        private const int W_CATEGORY = 130;
        private const int W_FPS_TGT  = 72;
        private const int W_RAM_TGT  = 72;
        private const int W_RESULT   = 72;
        private const int W_BATTERY  = 70;
        private const int W_LOADTIME = 72;
        private const int W_STATUS   = 75;

        // ─── Menu entry ───────────────────────────────────────────────────────────────
        [MenuItem("Mamie Cuisine/QA/Device Test Checklist")]
        public static void ShowWindow()
        {
            DeviceTestChecklist window = GetWindow<DeviceTestChecklist>("Device Test Checklist");
            window.minSize = new Vector2(920, 520);
        }

        // ─── Lifecycle ────────────────────────────────────────────────────────────────

        private void OnEnable()
        {
            _devices = CreateDefaultDevices();
            LoadAllFromPrefs();
            _loaded = true;
        }

        private void OnDisable()
        {
            SaveAllToPrefs();
        }

        // ─── GUI ──────────────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            if (!_loaded) return;

            DrawHeader();
            EditorGUILayout.Space(6);
            DrawSummaryBar();
            EditorGUILayout.Space(6);
            DrawTable();
            EditorGUILayout.Space(6);
            DrawNotesField();
            EditorGUILayout.Space(6);
            DrawActionButtons();
        }

        // ─── Header ───────────────────────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            GUIStyle title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("Device Test Checklist", title);
            EditorGUILayout.LabelField(
                "Enter measured FPS and RAM for each device. Pass/Fail is calculated automatically.",
                EditorStyles.miniLabel
            );
        }

        // ─── Summary bar ──────────────────────────────────────────────────────────────

        private void DrawSummaryBar()
        {
            int tested   = 0;
            int passing  = 0;
            int failing  = 0;
            int untested = 0;

            foreach (DeviceEntry d in _devices)
            {
                switch (d.OverallStatus)
                {
                    case "PASS":     tested++; passing++;  break;
                    case "FAIL":     tested++; failing++;  break;
                    case "Partial":  tested++;              break;
                    case "Untested": untested++;            break;
                }
            }

            EditorGUILayout.BeginHorizontal();
            DrawBadge($"Passing: {passing}/{_devices.Length}", new Color(0.1f, 0.55f, 0.2f, 0.75f));
            GUILayout.Space(4);
            DrawBadge($"Failing: {failing}",  new Color(0.7f, 0.15f, 0.15f, 0.75f));
            GUILayout.Space(4);
            DrawBadge($"Untested: {untested}", new Color(0.4f, 0.4f, 0.4f, 0.65f));
            EditorGUILayout.EndHorizontal();
        }

        // ─── Table ────────────────────────────────────────────────────────────────────

        private void DrawTable()
        {
            // Column header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUILayout.LabelField("Device",       EditorStyles.toolbarButton, GUILayout.Width(W_NAME));
            EditorGUILayout.LabelField("Category",     EditorStyles.toolbarButton, GUILayout.Width(W_CATEGORY));
            EditorGUILayout.LabelField("FPS Tgt",      EditorStyles.toolbarButton, GUILayout.Width(W_FPS_TGT));
            EditorGUILayout.LabelField("RAM Tgt (MB)", EditorStyles.toolbarButton, GUILayout.Width(W_RAM_TGT));
            EditorGUILayout.LabelField("FPS Result",   EditorStyles.toolbarButton, GUILayout.Width(W_RESULT));
            EditorGUILayout.LabelField("RAM (MB)",     EditorStyles.toolbarButton, GUILayout.Width(W_RESULT));
            EditorGUILayout.LabelField("Batt %/10m",   EditorStyles.toolbarButton, GUILayout.Width(W_BATTERY));
            EditorGUILayout.LabelField("Load (s)",     EditorStyles.toolbarButton, GUILayout.Width(W_LOADTIME));
            EditorGUILayout.LabelField("Status",       EditorStyles.toolbarButton, GUILayout.Width(W_STATUS));
            EditorGUILayout.EndHorizontal();

            _scroll = EditorGUILayout.BeginScrollView(_scroll,
                GUILayout.ExpandHeight(true), GUILayout.MaxHeight(300));

            foreach (DeviceEntry device in _devices)
            {
                DrawDeviceRow(device);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawDeviceRow(DeviceEntry d)
        {
            // Determine row background from status
            Color rowBg;
            switch (d.OverallStatus)
            {
                case "PASS": rowBg = new Color(0.1f, 0.55f, 0.2f, 0.15f);   break;
                case "FAIL": rowBg = new Color(0.55f, 0.18f, 0.18f, 0.2f);  break;
                default:     rowBg = Color.clear;                             break;
            }

            EditorGUI.BeginChangeCheck();

            Rect row = EditorGUILayout.BeginHorizontal();
            if (rowBg != Color.clear) EditorGUI.DrawRect(row, rowBg);

            // Device name & category (read-only)
            EditorGUILayout.LabelField(d.Name,     GUILayout.Width(W_NAME));
            EditorGUILayout.LabelField(d.Category, GUILayout.Width(W_CATEGORY));

            // Targets (read-only, coloured)
            GUIStyle targetStyle = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold };
            EditorGUILayout.LabelField($"{d.FpsTarget} FPS", targetStyle,   GUILayout.Width(W_FPS_TGT));
            EditorGUILayout.LabelField($"{d.RamTargetMb} MB", targetStyle,  GUILayout.Width(W_RAM_TGT));

            // Editable result fields
            d.FpsResult      = EditorGUILayout.TextField(d.FpsResult,      GUILayout.Width(W_RESULT));
            d.RamResult      = EditorGUILayout.TextField(d.RamResult,      GUILayout.Width(W_RESULT));
            d.BatteryResult  = EditorGUILayout.TextField(d.BatteryResult,  GUILayout.Width(W_BATTERY));
            d.LoadTimeResult = EditorGUILayout.TextField(d.LoadTimeResult, GUILayout.Width(W_LOADTIME));

            // Auto-calculated status
            DrawStatusLabel(d);

            EditorGUILayout.EndHorizontal();

            // Show per-metric pass/fail if we have data
            if (d.FpsHasData || d.RamHasData)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(W_NAME + W_CATEGORY + W_FPS_TGT + W_RAM_TGT + 4);

                DrawMetricPassFail(d.FpsResult, d.FpsTarget, d.FpsPass, d.FpsHasData, "FPS", W_RESULT);
                DrawMetricPassFail(d.RamResult, d.RamTargetMb, d.RamPass, d.RamHasData, "MB",  W_RESULT);

                EditorGUILayout.EndHorizontal();
            }

            if (EditorGUI.EndChangeCheck())
                d.SaveToPrefs();
        }

        private void DrawStatusLabel(DeviceEntry d)
        {
            GUIStyle style = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold };

            switch (d.OverallStatus)
            {
                case "PASS":
                    style.normal.textColor = Color.green;
                    EditorGUILayout.LabelField("PASS", style, GUILayout.Width(W_STATUS));
                    break;
                case "FAIL":
                    style.normal.textColor = Color.red;
                    EditorGUILayout.LabelField("FAIL", style, GUILayout.Width(W_STATUS));
                    break;
                case "Partial":
                    style.normal.textColor = new Color(1f, 0.75f, 0f);
                    EditorGUILayout.LabelField("Partial", style, GUILayout.Width(W_STATUS));
                    break;
                default:
                    style.normal.textColor = Color.gray;
                    EditorGUILayout.LabelField("—", style, GUILayout.Width(W_STATUS));
                    break;
            }
        }

        private void DrawMetricPassFail(string result, float target, bool pass, bool hasData, string unit, int width)
        {
            if (!hasData)
            {
                EditorGUILayout.LabelField("", GUILayout.Width(width));
                return;
            }

            GUIStyle s = new GUIStyle(EditorStyles.miniLabel);
            s.normal.textColor = pass ? Color.green : Color.red;
            string label = pass
                ? $"{result} {unit} OK"
                : $"{result} {unit} FAIL (>{target})";

            EditorGUILayout.LabelField(label, s, GUILayout.Width(width));
        }

        // ─── Notes field ──────────────────────────────────────────────────────────────

        private void DrawNotesField()
        {
            EditorGUILayout.LabelField("Test Notes / Issues Found:", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();
            _notesText = EditorGUILayout.TextArea(_notesText, GUILayout.Height(72));
            if (EditorGUI.EndChangeCheck())
                EditorPrefs.SetString("MamieCuisine_DeviceTest_Notes", _notesText);
        }

        // ─── Action buttons ───────────────────────────────────────────────────────────

        private void DrawActionButtons()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Export Markdown Report", GUILayout.Height(28), GUILayout.Width(195)))
                ExportReport();

            if (GUILayout.Button("Save Results", GUILayout.Height(28), GUILayout.Width(120)))
            {
                SaveAllToPrefs();
                EditorUtility.DisplayDialog("Saved", "Device test results saved to EditorPrefs.", "OK");
            }

            if (GUILayout.Button("Clear All Results", GUILayout.Height(28), GUILayout.Width(140)))
            {
                if (EditorUtility.DisplayDialog(
                    "Clear Results",
                    "This will clear all entered FPS, RAM, battery, and load time results. Notes are preserved.",
                    "Clear", "Cancel"))
                {
                    ClearAllResults();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        // ─── Persistence ──────────────────────────────────────────────────────────────

        private void SaveAllToPrefs()
        {
            foreach (DeviceEntry d in _devices)
                d.SaveToPrefs();

            EditorPrefs.SetString("MamieCuisine_DeviceTest_Notes", _notesText);
        }

        private void LoadAllFromPrefs()
        {
            foreach (DeviceEntry d in _devices)
                d.LoadFromPrefs();

            _notesText = EditorPrefs.GetString("MamieCuisine_DeviceTest_Notes", "");
        }

        private void ClearAllResults()
        {
            foreach (DeviceEntry d in _devices)
            {
                d.FpsResult      = "";
                d.RamResult      = "";
                d.BatteryResult  = "";
                d.LoadTimeResult = "";
                d.SaveToPrefs();
            }

            Repaint();
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportReport()
        {
            string savePath = EditorUtility.SaveFilePanel(
                "Export Device Test Checklist",
                "",
                $"device_test_report_{DateTime.Now:yyyyMMdd_HHmm}.md",
                "md"
            );
            if (string.IsNullOrEmpty(savePath)) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Mamie Cuisine — Device Test Report");
            sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("## Summary");

            int passing  = 0;
            int failing  = 0;
            int untested = 0;

            foreach (DeviceEntry d in _devices)
            {
                switch (d.OverallStatus)
                {
                    case "PASS":     passing++;  break;
                    case "FAIL":     failing++;  break;
                    case "Untested": untested++; break;
                }
            }

            sb.AppendLine($"- Devices tested: {_devices.Length - untested} / {_devices.Length}");
            sb.AppendLine($"- Passing: {passing}");
            sb.AppendLine($"- Failing: {failing}");
            sb.AppendLine($"- Untested: {untested}");
            sb.AppendLine();

            sb.AppendLine("## Results");
            sb.AppendLine("| Device | Category | FPS Target | RAM Target | FPS Result | RAM Result | Battery | Load Time | Status |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");

            foreach (DeviceEntry d in _devices)
            {
                string fps  = string.IsNullOrEmpty(d.FpsResult)      ? "—" : d.FpsResult;
                string ram  = string.IsNullOrEmpty(d.RamResult)      ? "—" : $"{d.RamResult} MB";
                string batt = string.IsNullOrEmpty(d.BatteryResult)  ? "—" : $"{d.BatteryResult}%";
                string load = string.IsNullOrEmpty(d.LoadTimeResult) ? "—" : $"{d.LoadTimeResult}s";

                sb.AppendLine(
                    $"| {d.Name} | {d.Category} | {d.FpsTarget} FPS | {d.RamTargetMb} MB " +
                    $"| {fps} | {ram} | {batt} | {load} | {d.OverallStatus} |"
                );
            }

            if (!string.IsNullOrEmpty(_notesText))
            {
                sb.AppendLine();
                sb.AppendLine("## Notes");
                sb.AppendLine(_notesText);
            }

            // Failure details
            bool hasFails = false;
            foreach (DeviceEntry d in _devices)
            {
                if (d.OverallStatus != "FAIL") continue;
                if (!hasFails)
                {
                    sb.AppendLine();
                    sb.AppendLine("## Failures");
                    hasFails = true;
                }

                sb.AppendLine($"### {d.Name} ({d.Category})");
                if (d.FpsHasData && !d.FpsPass)
                    sb.AppendLine($"- FPS: {d.FpsResult} (target {d.FpsTarget}) — FAIL");
                if (d.RamHasData && !d.RamPass)
                    sb.AppendLine($"- RAM: {d.RamResult} MB (target {d.RamTargetMb} MB) — FAIL");
            }

            File.WriteAllText(savePath, sb.ToString());

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Device test report written to:\n{savePath}",
                "OK"
            );
        }

        // ─── GUI helpers ──────────────────────────────────────────────────────────────

        private static void DrawBadge(string label, Color color)
        {
            GUIStyle style = new GUIStyle(EditorStyles.miniLabel)
            {
                normal    = { textColor = Color.white },
                padding   = new RectOffset(5, 5, 2, 2),
                fontStyle = FontStyle.Bold
            };

            Rect rect = GUILayoutUtility.GetRect(new GUIContent(label), style, GUILayout.ExpandWidth(false));
            rect.y -= 1f;
            EditorGUI.DrawRect(rect, color);
            GUI.Label(rect, label, style);
        }
    }
}
