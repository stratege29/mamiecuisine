using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Sprint 19 - Bug triage and tracking window for Mamie Cuisine QA.
    ///
    /// Features:
    ///   Add / edit / remove bugs (ID, Title, Priority P0-P2, Status, Device, Description)
    ///   Filter by priority and status
    ///   Summary statistics (total, open P0, open P1)
    ///   Export to Markdown report
    ///   Persist bugs to JSON file in Assets/_Project/QA/
    ///
    /// Menu: Mamie Cuisine > QA > Bug Triage
    /// </summary>
    public class BugTriageWindow : EditorWindow
    {
        // ─── Data model ───────────────────────────────────────────────────────────────

        [Serializable]
        private class Bug
        {
            public string Id          = "";
            public string Title       = "";
            public string Priority    = "P1";    // P0 / P1 / P2
            public string Status      = "Open";  // Open / InProgress / Fixed / Verified
            public string Device      = "";
            public string Description = "";
            public string CreatedDate = "";
        }

        [Serializable]
        private class BugDatabase
        {
            public List<Bug> Bugs = new List<Bug>();
        }

        // ─── Storage ─────────────────────────────────────────────────────────────────
        private const string STORAGE_DIR  = "Assets/_Project/QA";
        private const string STORAGE_FILE = "Assets/_Project/QA/bug_database.json";

        private BugDatabase _db = new BugDatabase();

        // ─── UI state ────────────────────────────────────────────────────────────────
        private Vector2 _listScroll;
        private Vector2 _detailScroll;

        // Filters
        private string _filterPriority = "All";
        private string _filterStatus   = "All";
        private string _filterText     = "";

        // Edit / add state
        private Bug    _editingBug      = null;   // null = list mode
        private bool   _isAdding        = false;
        private Bug    _draftBug        = null;

        // Selection
        private string _selectedId      = null;

        // Dropdown options
        private static readonly string[] PriorityOptions = { "All", "P0", "P1", "P2" };
        private static readonly string[] StatusOptions   = { "All", "Open", "InProgress", "Fixed", "Verified" };
        private static readonly string[] PriorityEdit    = { "P0", "P1", "P2" };
        private static readonly string[] StatusEdit      = { "Open", "InProgress", "Fixed", "Verified" };

        // ─── Menu entry ───────────────────────────────────────────────────────────────
        [MenuItem("Mamie Cuisine/QA/Bug Triage")]
        public static void ShowWindow()
        {
            BugTriageWindow window = GetWindow<BugTriageWindow>("Bug Triage");
            window.minSize = new Vector2(920, 580);
        }

        // ─── Lifecycle ────────────────────────────────────────────────────────────────

        private void OnEnable() => LoadDatabase();
        private void OnDisable() => SaveDatabase();

        // ─── GUI ──────────────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawHeader();
            EditorGUILayout.Space(4);
            DrawSummaryBar();
            EditorGUILayout.Space(4);
            DrawToolbar();
            EditorGUILayout.Space(4);

            if (_editingBug != null || _isAdding)
                DrawEditPanel();
            else
                DrawListPanel();
        }

        // ─── Header ───────────────────────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            GUIStyle title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("Bug Triage — Mamie Cuisine QA", title);
            EditorGUILayout.LabelField(
                $"Tracking {_db.Bugs.Count} bug(s). Data: {STORAGE_FILE}",
                EditorStyles.miniLabel
            );
        }

        // ─── Summary bar ──────────────────────────────────────────────────────────────

        private void DrawSummaryBar()
        {
            int total    = _db.Bugs.Count;
            int openP0   = _db.Bugs.Count(b => b.Priority == "P0" && b.Status == "Open");
            int openP1   = _db.Bugs.Count(b => b.Priority == "P1" && b.Status == "Open");
            int open     = _db.Bugs.Count(b => b.Status == "Open" || b.Status == "InProgress");
            int fixed_   = _db.Bugs.Count(b => b.Status == "Fixed" || b.Status == "Verified");

            EditorGUILayout.BeginHorizontal();

            DrawBadge($"Total: {total}",      new Color(0.3f, 0.3f, 0.5f, 0.75f));
            GUILayout.Space(4);
            DrawBadge($"Open P0: {openP0}",  openP0 > 0
                ? new Color(0.75f, 0.1f, 0.1f, 0.85f) : new Color(0.2f, 0.5f, 0.2f, 0.7f));
            GUILayout.Space(4);
            DrawBadge($"Open P1: {openP1}",  openP1 > 0
                ? new Color(0.65f, 0.35f, 0.0f, 0.8f) : new Color(0.2f, 0.5f, 0.2f, 0.7f));
            GUILayout.Space(4);
            DrawBadge($"Active: {open}",      new Color(0.4f, 0.4f, 0.2f, 0.65f));
            GUILayout.Space(4);
            DrawBadge($"Resolved: {fixed_}",  new Color(0.1f, 0.45f, 0.2f, 0.7f));

            EditorGUILayout.EndHorizontal();
        }

        // ─── Toolbar ──────────────────────────────────────────────────────────────────

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            // Add button
            if (GUILayout.Button("+ Add Bug", EditorStyles.toolbarButton, GUILayout.Width(90)))
                StartAddBug();

            GUILayout.Space(8);

            // Filters
            EditorGUILayout.LabelField("Priority:", GUILayout.Width(54));
            int pIdx = Array.IndexOf(PriorityOptions, _filterPriority);
            int newPIdx = EditorGUILayout.Popup(pIdx < 0 ? 0 : pIdx, PriorityOptions,
                EditorStyles.toolbarPopup, GUILayout.Width(65));
            _filterPriority = PriorityOptions[newPIdx];

            GUILayout.Space(6);

            EditorGUILayout.LabelField("Status:", GUILayout.Width(48));
            int sIdx = Array.IndexOf(StatusOptions, _filterStatus);
            int newSIdx = EditorGUILayout.Popup(sIdx < 0 ? 0 : sIdx, StatusOptions,
                EditorStyles.toolbarPopup, GUILayout.Width(90));
            _filterStatus = StatusOptions[newSIdx];

            GUILayout.Space(6);

            EditorGUILayout.LabelField("Search:", GUILayout.Width(50));
            _filterText = EditorGUILayout.TextField(_filterText, EditorStyles.toolbarTextField,
                GUILayout.Width(160));

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Export MD", EditorStyles.toolbarButton, GUILayout.Width(80)))
                ExportMarkdown();

            if (GUILayout.Button("Save", EditorStyles.toolbarButton, GUILayout.Width(55)))
            {
                SaveDatabase();
                Debug.Log("[BugTriage] Database saved.");
            }

            EditorGUILayout.EndHorizontal();
        }

        // ─── List panel ───────────────────────────────────────────────────────────────

        private void DrawListPanel()
        {
            IEnumerable<Bug> filtered = _db.Bugs;

            if (_filterPriority != "All")
                filtered = filtered.Where(b => b.Priority == _filterPriority);
            if (_filterStatus != "All")
                filtered = filtered.Where(b => b.Status == _filterStatus);
            if (!string.IsNullOrEmpty(_filterText))
            {
                string search = _filterText.ToLower();
                filtered = filtered.Where(b =>
                    b.Id.ToLower().Contains(search)    ||
                    b.Title.ToLower().Contains(search) ||
                    b.Description.ToLower().Contains(search));
            }

            List<Bug> visible = filtered
                .OrderBy(b => b.Priority == "P0" ? 0 : b.Priority == "P1" ? 1 : 2)
                .ThenBy(b => b.Status == "Open" ? 0 : b.Status == "InProgress" ? 1 : 2)
                .ToList();

            // Table header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUILayout.LabelField("ID",          EditorStyles.toolbarButton, GUILayout.Width(60));
            EditorGUILayout.LabelField("Priority",    EditorStyles.toolbarButton, GUILayout.Width(65));
            EditorGUILayout.LabelField("Status",      EditorStyles.toolbarButton, GUILayout.Width(90));
            EditorGUILayout.LabelField("Title",       EditorStyles.toolbarButton, GUILayout.Width(280));
            EditorGUILayout.LabelField("Device",      EditorStyles.toolbarButton, GUILayout.Width(140));
            EditorGUILayout.LabelField("Date",        EditorStyles.toolbarButton, GUILayout.Width(90));
            EditorGUILayout.LabelField("Actions",     EditorStyles.toolbarButton, GUILayout.Width(120));
            EditorGUILayout.EndHorizontal();

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, GUILayout.ExpandHeight(true));

            foreach (Bug bug in visible)
            {
                DrawBugRow(bug);
            }

            if (visible.Count == 0)
            {
                EditorGUILayout.HelpBox("No bugs match the current filter.", MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawBugRow(Bug bug)
        {
            Color bg = bug.Priority == "P0"
                ? new Color(0.65f, 0.1f, 0.1f, 0.25f)
                : bug.Priority == "P1"
                    ? new Color(0.55f, 0.40f, 0.0f, 0.20f)
                    : Color.clear;

            if (bug.Status == "Fixed" || bug.Status == "Verified")
                bg = new Color(0.1f, 0.45f, 0.2f, 0.10f);

            bool selected = _selectedId == bug.Id;
            if (selected) bg = new Color(0.2f, 0.4f, 0.8f, 0.25f);

            Rect row = EditorGUILayout.BeginHorizontal();
            if (bg != Color.clear) EditorGUI.DrawRect(row, bg);

            // Click anywhere on row to select
            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
                _selectedId = selected ? null : bug.Id;

            EditorGUILayout.LabelField(bug.Id,                  GUILayout.Width(60));
            DrawPriorityLabel(bug.Priority,                      65);
            DrawStatusLabel(bug.Status,                          90);
            EditorGUILayout.LabelField(bug.Title,               GUILayout.Width(280));
            EditorGUILayout.LabelField(bug.Device,              GUILayout.Width(140));
            EditorGUILayout.LabelField(bug.CreatedDate,         GUILayout.Width(90));

            if (GUILayout.Button("Edit",   GUILayout.Width(55)))
                StartEditBug(bug);

            if (GUILayout.Button("Delete", GUILayout.Width(55)))
            {
                if (EditorUtility.DisplayDialog("Delete Bug",
                    $"Delete '{bug.Id}: {bug.Title}'?", "Delete", "Cancel"))
                {
                    _db.Bugs.Remove(bug);
                    SaveDatabase();
                }
            }

            EditorGUILayout.EndHorizontal();

            // Inline description shown for selected bug
            if (selected && !string.IsNullOrEmpty(bug.Description))
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(60);
                GUIStyle desc = new GUIStyle(EditorStyles.wordWrappedMiniLabel);
                desc.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
                EditorGUILayout.LabelField(bug.Description, desc, GUILayout.ExpandWidth(true));
                EditorGUILayout.EndHorizontal();
            }
        }

        // ─── Edit / add panel ─────────────────────────────────────────────────────────

        private void DrawEditPanel()
        {
            Bug bug = _isAdding ? _draftBug : _editingBug;

            string panelTitle = _isAdding ? "Add New Bug" : $"Edit Bug: {bug.Id}";

            GUIStyle panelStyle = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(10, 10, 8, 8) };
            EditorGUILayout.BeginVertical(panelStyle);

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            EditorGUILayout.LabelField(panelTitle, titleStyle);
            EditorGUILayout.Space(4);

            _detailScroll = EditorGUILayout.BeginScrollView(_detailScroll, GUILayout.ExpandHeight(true));

            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 110f;

            bug.Id    = EditorGUILayout.TextField("Bug ID:",     bug.Id);
            bug.Title = EditorGUILayout.TextField("Title:",      bug.Title);

            // Priority popup
            int pIdx = Array.IndexOf(PriorityEdit, bug.Priority);
            int newP = EditorGUILayout.Popup("Priority:", pIdx < 0 ? 1 : pIdx, PriorityEdit);
            bug.Priority = PriorityEdit[newP];

            // Status popup
            int sIdx = Array.IndexOf(StatusEdit, bug.Status);
            int newS = EditorGUILayout.Popup("Status:", sIdx < 0 ? 0 : sIdx, StatusEdit);
            bug.Status = StatusEdit[newS];

            bug.Device = EditorGUILayout.TextField("Device:", bug.Device);

            EditorGUILayout.LabelField("Description:");
            bug.Description = EditorGUILayout.TextArea(bug.Description,
                GUILayout.Height(80), GUILayout.ExpandWidth(true));

            EditorGUIUtility.labelWidth = labelWidth;

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();

            string saveLabel = _isAdding ? "Add Bug" : "Save Changes";
            if (GUILayout.Button(saveLabel, GUILayout.Height(28), GUILayout.Width(130)))
            {
                if (string.IsNullOrEmpty(bug.Id) || string.IsNullOrEmpty(bug.Title))
                {
                    EditorUtility.DisplayDialog("Validation", "Bug ID and Title are required.", "OK");
                }
                else if (_isAdding && _db.Bugs.Any(b => b.Id == bug.Id))
                {
                    EditorUtility.DisplayDialog("Duplicate ID",
                        $"A bug with ID '{bug.Id}' already exists. Choose a unique ID.", "OK");
                }
                else
                {
                    if (_isAdding)
                    {
                        bug.CreatedDate = DateTime.Now.ToString("yyyy-MM-dd");
                        _db.Bugs.Add(bug);
                    }

                    SaveDatabase();
                    _editingBug = null;
                    _isAdding   = false;
                    _draftBug   = null;
                }
            }

            if (GUILayout.Button("Cancel", GUILayout.Height(28), GUILayout.Width(100)))
            {
                _editingBug = null;
                _isAdding   = false;
                _draftBug   = null;
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        // ─── Edit / add helpers ───────────────────────────────────────────────────────

        private void StartAddBug()
        {
            _isAdding   = true;
            _editingBug = null;
            _draftBug   = new Bug
            {
                Id       = GenerateNextId(),
                Priority = "P1",
                Status   = "Open"
            };
        }

        private void StartEditBug(Bug bug)
        {
            _editingBug = bug;
            _isAdding   = false;
        }

        private string GenerateNextId()
        {
            int maxNum = 0;
            foreach (Bug b in _db.Bugs)
            {
                if (b.Id.StartsWith("MC-") &&
                    int.TryParse(b.Id.Substring(3), out int num))
                {
                    if (num > maxNum) maxNum = num;
                }
            }

            return $"MC-{maxNum + 1:D3}";
        }

        // ─── Persistence ──────────────────────────────────────────────────────────────

        private void SaveDatabase()
        {
            if (!Directory.Exists(STORAGE_DIR))
                Directory.CreateDirectory(STORAGE_DIR);

            string json = JsonUtility.ToJson(_db, true);
            File.WriteAllText(STORAGE_FILE, json);
            AssetDatabase.ImportAsset(STORAGE_FILE);
        }

        private void LoadDatabase()
        {
            if (!File.Exists(STORAGE_FILE))
            {
                _db = new BugDatabase();
                SeedKnownBugs();
                return;
            }

            string json = File.ReadAllText(STORAGE_FILE);
            _db = JsonUtility.FromJson<BugDatabase>(json) ?? new BugDatabase();
        }

        /// <summary>
        /// Seeds the database with the known codebase bugs identified during Sprint 19 audit.
        /// Only runs when no database file exists yet.
        /// </summary>
        private void SeedKnownBugs()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");

            _db.Bugs.Add(new Bug
            {
                Id          = "MC-001",
                Title       = "CheckMusicUpgrade fires events every frame",
                Priority    = "P0",
                Status      = "Open",
                Device      = "All devices",
                Description = "MusicController.CheckMusicUpgrade() fires upgrade events on every Update() frame " +
                              "instead of only when the value changes. Causes audio thrashing and UI spam. " +
                              "FIX: Cache the previous upgrade level and only fire the event when the level changes. " +
                              "Owner: unity-audio-engineer",
                CreatedDate = today
            });

            _db.Bugs.Add(new Bug
            {
                Id          = "MC-002",
                Title       = "ComboSystem milestone uses == instead of >=",
                Priority    = "P1",
                Status      = "Open",
                Device      = "All devices",
                Description = "ComboSystem milestone check uses == equality instead of >= comparison. " +
                              "If the combo increments by more than 1 in a cascade, milestones at exact thresholds " +
                              "are silently skipped and the milestone reward is never triggered. " +
                              "FIX: Change == to >= in the milestone comparison. " +
                              "Owner: unity-gameplay-dev",
                CreatedDate = today
            });

            _db.Bugs.Add(new Bug
            {
                Id          = "MC-003",
                Title       = "WorldNodeUI has [Serializable] on MonoBehaviour",
                Priority    = "P1",
                Status      = "Open",
                Device      = "All devices",
                Description = "[Serializable] attribute on a MonoBehaviour subclass (WorldNodeUI in WorldMapUI.cs) " +
                              "is meaningless and potentially confusing. MonoBehaviours are serialized differently " +
                              "by Unity. Remove the attribute to avoid confusion and potential serialization issues. " +
                              "Owner: unity-ui-expert",
                CreatedDate = today
            });

            _db.Bugs.Add(new Bug
            {
                Id          = "MC-004",
                Title       = "GameOverUI.OnWatchAdClicked is a TODO stub",
                Priority    = "P2",
                Status      = "Open",
                Device      = "All devices",
                Description = "GameOverUI.OnWatchAdClicked() is a stub with no implementation. " +
                              "The ad-watch flow for a second chance after game over is not functional. " +
                              "FIX: Implement the Unity Ads or Applovin integration in this callback. " +
                              "Owner: unity-data-economy",
                CreatedDate = today
            });

            SaveDatabase();
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportMarkdown()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Bug Report",
                "",
                $"bug_report_{DateTime.Now:yyyyMMdd_HHmm}.md",
                "md"
            );
            if (string.IsNullOrEmpty(path)) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Mamie Cuisine — Bug Triage Report");
            sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            // Stats
            int openP0 = _db.Bugs.Count(b => b.Priority == "P0" && b.Status == "Open");
            int openP1 = _db.Bugs.Count(b => b.Priority == "P1" && b.Status == "Open");
            int fixed_ = _db.Bugs.Count(b => b.Status == "Fixed" || b.Status == "Verified");

            sb.AppendLine("## Summary");
            sb.AppendLine($"| Metric | Count |");
            sb.AppendLine("|---|---|");
            sb.AppendLine($"| Total bugs     | {_db.Bugs.Count} |");
            sb.AppendLine($"| Open P0 (critical) | {openP0} |");
            sb.AppendLine($"| Open P1 (high)     | {openP1} |");
            sb.AppendLine($"| Resolved           | {fixed_} |");
            sb.AppendLine();

            // Group by status
            foreach (string status in StatusEdit)
            {
                List<Bug> group = _db.Bugs
                    .Where(b => b.Status == status)
                    .OrderBy(b => b.Priority)
                    .ThenBy(b => b.Id)
                    .ToList();

                if (group.Count == 0) continue;

                sb.AppendLine($"## {status} ({group.Count})");
                sb.AppendLine("| ID | Priority | Title | Device |");
                sb.AppendLine("|---|---|---|---|");

                foreach (Bug bug in group)
                    sb.AppendLine($"| {bug.Id} | {bug.Priority} | {bug.Title} | {bug.Device} |");

                sb.AppendLine();
            }

            // Full descriptions
            sb.AppendLine("## Bug Details");
            sb.AppendLine();

            foreach (Bug bug in _db.Bugs.OrderBy(b => b.Priority).ThenBy(b => b.Id))
            {
                sb.AppendLine($"### [{bug.Priority}] {bug.Id}: {bug.Title}");
                sb.AppendLine($"- **Status:** {bug.Status}");
                sb.AppendLine($"- **Device:** {(!string.IsNullOrEmpty(bug.Device) ? bug.Device : "Not specified")}");
                sb.AppendLine($"- **Reported:** {bug.CreatedDate}");
                if (!string.IsNullOrEmpty(bug.Description))
                {
                    sb.AppendLine();
                    sb.AppendLine(bug.Description);
                }

                sb.AppendLine();
            }

            File.WriteAllText(path, sb.ToString());

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Bug report written to:\n{path}",
                "OK"
            );
        }

        // ─── GUI helpers ──────────────────────────────────────────────────────────────

        private void DrawPriorityLabel(string priority, int width)
        {
            GUIStyle style = new GUIStyle(EditorStyles.label) { fontStyle = FontStyle.Bold };
            style.normal.textColor = priority == "P0"
                ? Color.red
                : priority == "P1"
                    ? new Color(1f, 0.65f, 0f)
                    : Color.gray;

            EditorGUILayout.LabelField(priority, style, GUILayout.Width(width));
        }

        private void DrawStatusLabel(string status, int width)
        {
            GUIStyle style = new GUIStyle(EditorStyles.label);
            style.normal.textColor = status switch
            {
                "Open"       => new Color(0.9f, 0.5f, 0.2f),
                "InProgress" => new Color(0.4f, 0.7f, 1.0f),
                "Fixed"      => new Color(0.4f, 0.9f, 0.4f),
                "Verified"   => Color.green,
                _ => Color.gray
            };

            EditorGUILayout.LabelField(status, style, GUILayout.Width(width));
        }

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
