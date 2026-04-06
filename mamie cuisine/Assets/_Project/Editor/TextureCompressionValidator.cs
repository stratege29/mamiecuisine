using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Sprint 19 - Validates texture import settings against Mamie Cuisine mobile targets.
    ///
    /// Rules enforced:
    ///   Android  - ASTC 6x6 for gameplay sprites, ASTC 8x8 for backgrounds
    ///   iOS      - ASTC 6x6 for sprites, ASTC 4x4 for sprite atlases (quality-sensitive)
    ///   Max size - 1024 for gameplay sprites, 2048 for backgrounds only
    ///   Atlas    - ASTC 4x4 on both platforms for higher visual quality
    ///   Mipmaps  - must be disabled on 2D sprites
    ///   Readable - must be disabled unless required (doubles GPU memory)
    ///
    /// Menu: Mamie Cuisine > Performance > Validate Textures
    /// </summary>
    public class TextureCompressionValidator : EditorWindow
    {
        // ─── Rule constants ────────────────────────────────────────────────────────────
        private const int    MAX_SPRITE_SIZE_PX    = 1024;
        private const int    MAX_BG_SIZE_PX         = 2048;
        private const string BG_NAME_HINT           = "background";
        private const string BG_PATH_HINT           = "/bg/";

        // Expected format IDs used in per-platform overrides
        private const TextureImporterFormat ANDROID_SPRITE_FORMAT  = TextureImporterFormat.ASTC_6x6;
        private const TextureImporterFormat ANDROID_BG_FORMAT      = TextureImporterFormat.ASTC_8x8;
        private const TextureImporterFormat ANDROID_ATLAS_FORMAT   = TextureImporterFormat.ASTC_4x4;
        private const TextureImporterFormat IOS_SPRITE_FORMAT      = TextureImporterFormat.ASTC_6x6;
        private const TextureImporterFormat IOS_BG_FORMAT          = TextureImporterFormat.ASTC_6x6;
        private const TextureImporterFormat IOS_ATLAS_FORMAT       = TextureImporterFormat.ASTC_4x4;

        // ─── Violation model ──────────────────────────────────────────────────────────

        private enum ViolationType
        {
            WrongAndroidFormat,
            WrongIOSFormat,
            OversizedTexture,
            MipmapEnabled,
            ReadWriteEnabled
        }

        private class Violation
        {
            public string          AssetPath;
            public string          AssetName;
            public ViolationType   Type;
            public string          Description;
            public string          AutoFixLabel;   // non-null means auto-fixable
            public bool            IsBackground;
            public bool            IsAtlas;
        }

        // ─── UI state ─────────────────────────────────────────────────────────────────
        private List<Violation> _violations      = new List<Violation>();
        private List<Violation> _selected        = new List<Violation>();
        private Vector2         _scroll;
        private bool            _hasRun          = false;
        private bool            _filterAutoFix   = false;
        private string          _filterText      = "";
        private long            _totalSavingBytes = 0L;

        // ─── Menu entry ───────────────────────────────────────────────────────────────
        [MenuItem("Mamie Cuisine/Performance/Validate Textures")]
        public static void ShowWindow()
        {
            TextureCompressionValidator window =
                GetWindow<TextureCompressionValidator>("Texture Compression Validator");
            window.minSize = new Vector2(900, 540);
            window.RunValidation();
        }

        /// <summary>
        /// Runs the full texture validation scan without opening the window.
        /// Results are logged to the Unity Console.
        /// </summary>
        [MenuItem("Mamie Cuisine/Performance/Validate Textures (Console Only)")]
        public static void ValidateConsole()
        {
            TextureCompressionValidator validator = CreateInstance<TextureCompressionValidator>();
            validator.RunValidation();

            int high   = validator._violations.Count(v => v.Type == ViolationType.WrongAndroidFormat || v.Type == ViolationType.OversizedTexture);
            int medium = validator._violations.Count(v => v.Type == ViolationType.WrongIOSFormat || v.Type == ViolationType.ReadWriteEnabled);
            int low    = validator._violations.Count(v => v.Type == ViolationType.MipmapEnabled);

            if (validator._violations.Count == 0)
            {
                Debug.Log("[TextureValidator] All textures pass compression rules. No violations found.");
            }
            else
            {
                Debug.LogWarning(
                    $"[TextureValidator] {validator._violations.Count} violation(s) found " +
                    $"(High: {high}, Medium: {medium}, Low: {low}). " +
                    $"Open Mamie Cuisine > Performance > Validate Textures for details and auto-fix."
                );
            }
        }

        // ─── GUI ──────────────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawHeader();
            EditorGUILayout.Space(6);
            DrawControls();
            EditorGUILayout.Space(4);

            if (!_hasRun)
            {
                EditorGUILayout.HelpBox(
                    "Click 'Scan Textures' to validate all texture import settings in Assets/_Project.\n" +
                    "Rules: ASTC 6x6 sprites / ASTC 8x8 backgrounds on Android. " +
                    "ASTC 4x4 for atlas textures. Max 1024px sprites / 2048px backgrounds.",
                    MessageType.Info
                );
                return;
            }

            if (_violations.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "All textures pass. No compression violations found.",
                    MessageType.Info
                );
                return;
            }

            DrawSummaryBar();
            EditorGUILayout.Space(4);
            DrawFilters();
            EditorGUILayout.Space(4);
            DrawViolationTable();
            EditorGUILayout.Space(4);
            DrawActionButtons();
        }

        // ─── Header & controls ────────────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            GUIStyle title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("Texture Compression Validator", title);
            EditorGUILayout.LabelField(
                "Validates Android/iOS compression, max sizes, mipmap, and read/write settings.",
                EditorStyles.miniLabel
            );
        }

        private void DrawControls()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Scan Textures", GUILayout.Height(28), GUILayout.Width(140)))
                RunValidation();

            if (_hasRun && _violations.Count > 0)
            {
                if (GUILayout.Button("Export Report", GUILayout.Height(28), GUILayout.Width(130)))
                    ExportReport();

                if (GUILayout.Button("Select All in Project Window", GUILayout.Height(28), GUILayout.Width(210)))
                    SelectAllInProjectWindow();
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSummaryBar()
        {
            int wrongFmt   = _violations.Count(v => v.Type == ViolationType.WrongAndroidFormat || v.Type == ViolationType.WrongIOSFormat);
            int oversized  = _violations.Count(v => v.Type == ViolationType.OversizedTexture);
            int mip        = _violations.Count(v => v.Type == ViolationType.MipmapEnabled);
            int rw         = _violations.Count(v => v.Type == ViolationType.ReadWriteEnabled);
            int autoFixable = _violations.Count(v => v.AutoFixLabel != null);

            EditorGUILayout.BeginHorizontal();

            DrawBadge($"Wrong format: {wrongFmt}",   new Color(0.7f, 0.15f, 0.15f, 0.7f));
            GUILayout.Space(4);
            DrawBadge($"Oversized: {oversized}",     new Color(0.6f, 0.35f, 0.0f, 0.7f));
            GUILayout.Space(4);
            DrawBadge($"Mipmaps: {mip}",             new Color(0.3f, 0.3f, 0.5f, 0.7f));
            GUILayout.Space(4);
            DrawBadge($"Read/Write: {rw}",           new Color(0.4f, 0.2f, 0.5f, 0.7f));
            GUILayout.Space(12);

            if (_totalSavingBytes > 0)
            {
                DrawBadge($"Est. savings: {FormatBytes(_totalSavingBytes)}", new Color(0.1f, 0.5f, 0.2f, 0.7f));
                GUILayout.Space(4);
            }

            DrawBadge($"Auto-fixable: {autoFixable}", new Color(0.15f, 0.45f, 0.7f, 0.7f));

            EditorGUILayout.EndHorizontal();
        }

        private void DrawFilters()
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Filter:", GUILayout.Width(42));
            _filterText    = EditorGUILayout.TextField(_filterText, GUILayout.Width(200));
            _filterAutoFix = EditorGUILayout.ToggleLeft("Auto-fixable only", _filterAutoFix, GUILayout.Width(150));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawViolationTable()
        {
            IEnumerable<Violation> filtered = _violations;
            if (!string.IsNullOrEmpty(_filterText))
                filtered = filtered.Where(v => v.AssetName.ToLower().Contains(_filterText.ToLower()));
            if (_filterAutoFix)
                filtered = filtered.Where(v => v.AutoFixLabel != null);

            List<Violation> visible = filtered.ToList();

            EditorGUILayout.LabelField($"Violations ({visible.Count} shown / {_violations.Count} total)", EditorStyles.boldLabel);

            // Header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            EditorGUILayout.LabelField("Asset",       EditorStyles.toolbarButton, GUILayout.Width(220));
            EditorGUILayout.LabelField("Type",        EditorStyles.toolbarButton, GUILayout.Width(80));
            EditorGUILayout.LabelField("Description", EditorStyles.toolbarButton, GUILayout.Width(280));
            EditorGUILayout.LabelField("Auto-Fix",    EditorStyles.toolbarButton, GUILayout.Width(170));
            EditorGUILayout.LabelField("Ping",        EditorStyles.toolbarButton, GUILayout.Width(45));
            EditorGUILayout.EndHorizontal();

            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));

            foreach (Violation v in visible)
            {
                Color bg = v.Type == ViolationType.WrongAndroidFormat || v.Type == ViolationType.OversizedTexture
                    ? new Color(0.55f, 0.18f, 0.18f, 0.22f)
                    : v.Type == ViolationType.WrongIOSFormat || v.Type == ViolationType.ReadWriteEnabled
                        ? new Color(0.55f, 0.45f, 0.0f, 0.18f)
                        : Color.clear;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (bg != Color.clear) EditorGUI.DrawRect(row, bg);

                EditorGUILayout.LabelField(v.AssetName,    GUILayout.Width(220));
                EditorGUILayout.LabelField(ViolationLabel(v.Type), GUILayout.Width(80));
                EditorGUILayout.LabelField(v.Description,  GUILayout.Width(280));

                if (v.AutoFixLabel != null)
                {
                    if (GUILayout.Button(v.AutoFixLabel, GUILayout.Width(170)))
                        AutoFixSingle(v);
                }
                else
                {
                    EditorGUILayout.LabelField("Manual fix required", GUILayout.Width(170));
                }

                if (GUILayout.Button("Ping", GUILayout.Width(45)))
                    PingAsset(v.AssetPath);

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawActionButtons()
        {
            EditorGUILayout.BeginHorizontal();

            int autoFixCount = _violations.Count(v => v.AutoFixLabel != null);

            if (autoFixCount > 0 && GUILayout.Button(
                $"Auto-Fix All ({autoFixCount} fixable)", GUILayout.Height(28), GUILayout.Width(220)))
            {
                if (EditorUtility.DisplayDialog(
                    "Auto-Fix All Textures",
                    $"This will apply compression and settings changes to {autoFixCount} texture(s).\n" +
                    "Unity will reimport them. Proceed?",
                    "Fix All", "Cancel"))
                {
                    AutoFixAll();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        // ─── Validation logic ─────────────────────────────────────────────────────────

        private void RunValidation()
        {
            _violations.Clear();
            _totalSavingBytes = 0L;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" });
            int total = guids.Length;

            for (int i = 0; i < total; i++)
            {
                string path     = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                Texture2D tex   = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

                EditorUtility.DisplayProgressBar("Texture Compression Validator",
                    $"Checking {Path.GetFileName(path)}...", (float)i / total);

                if (imp == null || tex == null) continue;

                string nameLower = path.ToLower();
                bool isBackground = nameLower.Contains(BG_NAME_HINT) || nameLower.Contains(BG_PATH_HINT);
                bool isAtlas      = imp.textureType == TextureImporterType.Sprite &&
                                    imp.spriteImportMode == SpriteImportMode.Multiple;
                string assetName  = Path.GetFileNameWithoutExtension(path);

                CheckAndroidFormat(path, assetName, imp, isBackground, isAtlas);
                CheckIOSFormat(path, assetName, imp, isBackground, isAtlas);
                CheckMaxSize(path, assetName, tex, isBackground);
                CheckMipmaps(path, assetName, imp);
                CheckReadWrite(path, assetName, imp);
            }

            EditorUtility.ClearProgressBar();
            _hasRun = true;
            Repaint();
        }

        private void CheckAndroidFormat(string path, string name, TextureImporter imp,
            bool isBackground, bool isAtlas)
        {
            TextureImporterPlatformSettings settings =
                imp.GetPlatformTextureSettings("Android");

            // Only validate if override is active; if not, flag as missing override
            if (!settings.overridden)
            {
                TextureImporterFormat expected = isAtlas    ? ANDROID_ATLAS_FORMAT
                                               : isBackground ? ANDROID_BG_FORMAT
                                               : ANDROID_SPRITE_FORMAT;

                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.WrongAndroidFormat,
                    Description  = "No Android platform override. Default format applied.",
                    IsBackground = isBackground,
                    IsAtlas      = isAtlas,
                    AutoFixLabel = $"Set Android → {FormatName(expected)}"
                });
                return;
            }

            TextureImporterFormat actual   = settings.format;
            TextureImporterFormat expected2 = isAtlas      ? ANDROID_ATLAS_FORMAT
                                            : isBackground ? ANDROID_BG_FORMAT
                                            : ANDROID_SPRITE_FORMAT;

            if (actual != expected2)
            {
                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.WrongAndroidFormat,
                    Description  = $"Android: {FormatName(actual)} → expected {FormatName(expected2)}",
                    IsBackground = isBackground,
                    IsAtlas      = isAtlas,
                    AutoFixLabel = $"Fix → {FormatName(expected2)}"
                });
            }
        }

        private void CheckIOSFormat(string path, string name, TextureImporter imp,
            bool isBackground, bool isAtlas)
        {
            TextureImporterPlatformSettings settings =
                imp.GetPlatformTextureSettings("iPhone");

            TextureImporterFormat expected = isAtlas      ? IOS_ATLAS_FORMAT
                                           : isBackground ? IOS_BG_FORMAT
                                           : IOS_SPRITE_FORMAT;

            if (!settings.overridden)
            {
                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.WrongIOSFormat,
                    Description  = "No iOS platform override. Default format applied.",
                    IsBackground = isBackground,
                    IsAtlas      = isAtlas,
                    AutoFixLabel = $"Set iOS → {FormatName(expected)}"
                });
                return;
            }

            if (settings.format != expected)
            {
                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.WrongIOSFormat,
                    Description  = $"iOS: {FormatName(settings.format)} → expected {FormatName(expected)}",
                    IsBackground = isBackground,
                    IsAtlas      = isAtlas,
                    AutoFixLabel = $"Fix iOS → {FormatName(expected)}"
                });
            }
        }

        private void CheckMaxSize(string path, string name, Texture2D tex, bool isBackground)
        {
            int maxAllowed = isBackground ? MAX_BG_SIZE_PX : MAX_SPRITE_SIZE_PX;

            if (tex.width > maxAllowed || tex.height > maxAllowed)
            {
                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.OversizedTexture,
                    Description  = $"{tex.width}x{tex.height} exceeds {maxAllowed}px limit",
                    IsBackground = isBackground,
                    AutoFixLabel = null  // source art must be resized; no auto-fix
                });
            }
        }

        private void CheckMipmaps(string path, string name, TextureImporter imp)
        {
            if (imp.mipmapEnabled && imp.textureType == TextureImporterType.Sprite)
            {
                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.MipmapEnabled,
                    Description  = "Generate Mipmaps enabled on a 2D sprite (+33% memory)",
                    AutoFixLabel = "Disable Mipmaps"
                });
            }
        }

        private void CheckReadWrite(string path, string name, TextureImporter imp)
        {
            if (imp.isReadable)
            {
                _violations.Add(new Violation
                {
                    AssetPath    = path,
                    AssetName    = name,
                    Type         = ViolationType.ReadWriteEnabled,
                    Description  = "Read/Write enabled (doubles runtime GPU memory)",
                    AutoFixLabel = "Disable Read/Write"
                });
            }
        }

        // ─── Auto-fix logic ───────────────────────────────────────────────────────────

        private void AutoFixSingle(Violation v)
        {
            TextureImporter imp = AssetImporter.GetAtPath(v.AssetPath) as TextureImporter;
            if (imp == null) return;

            ApplyFix(imp, v);
            imp.SaveAndReimport();
            RunValidation();
        }

        private void AutoFixAll()
        {
            List<Violation> fixable = _violations.Where(v => v.AutoFixLabel != null).ToList();

            // Group by asset path to avoid reimporting the same asset multiple times
            Dictionary<string, TextureImporter> importers = new Dictionary<string, TextureImporter>();
            Dictionary<string, List<Violation>> byPath    = new Dictionary<string, List<Violation>>();

            foreach (Violation v in fixable)
            {
                if (!importers.ContainsKey(v.AssetPath))
                {
                    TextureImporter imp = AssetImporter.GetAtPath(v.AssetPath) as TextureImporter;
                    if (imp != null)
                    {
                        importers[v.AssetPath] = imp;
                        byPath[v.AssetPath]    = new List<Violation>();
                    }
                }

                if (byPath.ContainsKey(v.AssetPath))
                    byPath[v.AssetPath].Add(v);
            }

            int processed = 0;
            foreach (KeyValuePair<string, List<Violation>> kv in byPath)
            {
                TextureImporter imp = importers[kv.Key];
                foreach (Violation v in kv.Value)
                    ApplyFix(imp, v);

                EditorUtility.DisplayProgressBar("Auto-Fix Textures",
                    $"Reimporting {Path.GetFileName(kv.Key)}...", (float)++processed / byPath.Count);

                imp.SaveAndReimport();
            }

            EditorUtility.ClearProgressBar();
            RunValidation();

            EditorUtility.DisplayDialog(
                "Auto-Fix Complete",
                $"Applied fixes to {byPath.Count} texture(s). Remaining violations require manual action.",
                "OK"
            );
        }

        private void ApplyFix(TextureImporter imp, Violation v)
        {
            switch (v.Type)
            {
                case ViolationType.WrongAndroidFormat:
                {
                    TextureImporterFormat fmt = v.IsAtlas      ? ANDROID_ATLAS_FORMAT
                                              : v.IsBackground ? ANDROID_BG_FORMAT
                                              : ANDROID_SPRITE_FORMAT;

                    TextureImporterPlatformSettings s = imp.GetPlatformTextureSettings("Android");
                    s.overridden      = true;
                    s.format          = fmt;
                    s.compressionQuality = (int)TextureCompressionQuality.Normal;
                    imp.SetPlatformTextureSettings(s);
                    break;
                }
                case ViolationType.WrongIOSFormat:
                {
                    TextureImporterFormat fmt = v.IsAtlas      ? IOS_ATLAS_FORMAT
                                              : v.IsBackground ? IOS_BG_FORMAT
                                              : IOS_SPRITE_FORMAT;

                    TextureImporterPlatformSettings s = imp.GetPlatformTextureSettings("iPhone");
                    s.overridden      = true;
                    s.format          = fmt;
                    s.compressionQuality = (int)TextureCompressionQuality.Normal;
                    imp.SetPlatformTextureSettings(s);
                    break;
                }
                case ViolationType.MipmapEnabled:
                    imp.mipmapEnabled = false;
                    break;

                case ViolationType.ReadWriteEnabled:
                    imp.isReadable = false;
                    break;
            }
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportReport()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Texture Report",
                "",
                $"texture_compression_report_{System.DateTime.Now:yyyyMMdd_HHmm}.md",
                "md"
            );
            if (string.IsNullOrEmpty(path)) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Mamie Cuisine — Texture Compression Report");
            sb.AppendLine($"Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("## Rules");
            sb.AppendLine("| Platform | Sprites | Backgrounds | Atlas |");
            sb.AppendLine("|---|---|---|---|");
            sb.AppendLine($"| Android | {FormatName(ANDROID_SPRITE_FORMAT)} | {FormatName(ANDROID_BG_FORMAT)} | {FormatName(ANDROID_ATLAS_FORMAT)} |");
            sb.AppendLine($"| iOS     | {FormatName(IOS_SPRITE_FORMAT)} | {FormatName(IOS_BG_FORMAT)} | {FormatName(IOS_ATLAS_FORMAT)} |");
            sb.AppendLine($"| Max size | Sprites: {MAX_SPRITE_SIZE_PX}px | Backgrounds: {MAX_BG_SIZE_PX}px | — |");
            sb.AppendLine();
            sb.AppendLine($"## Violations ({_violations.Count} total)");
            sb.AppendLine("| Asset | Violation | Description | Auto-Fix |");
            sb.AppendLine("|---|---|---|---|");

            foreach (Violation v in _violations.OrderBy(x => x.Type))
            {
                sb.AppendLine(
                    $"| {v.AssetName} | {ViolationLabel(v.Type)} | {v.Description} | " +
                    $"{(v.AutoFixLabel ?? "Manual")} |"
                );
            }

            File.WriteAllText(path, sb.ToString());

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Texture compression report written to:\n{path}",
                "OK"
            );
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────────

        private void PingAsset(string assetPath)
        {
            Object asset = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
            if (asset != null) EditorGUIUtility.PingObject(asset);
        }

        private void SelectAllInProjectWindow()
        {
            Object[] assets = _violations
                .Select(v => AssetDatabase.LoadAssetAtPath<Object>(v.AssetPath))
                .Where(a => a != null)
                .Distinct()
                .ToArray();

            Selection.objects = assets;
        }

        private static string ViolationLabel(ViolationType type)
        {
            return type switch
            {
                ViolationType.WrongAndroidFormat => "Android Fmt",
                ViolationType.WrongIOSFormat     => "iOS Format",
                ViolationType.OversizedTexture   => "Oversized",
                ViolationType.MipmapEnabled      => "Mipmaps",
                ViolationType.ReadWriteEnabled   => "Read/Write",
                _ => "Unknown"
            };
        }

        private static string FormatName(TextureImporterFormat fmt)
        {
            return fmt switch
            {
                TextureImporterFormat.ASTC_4x4  => "ASTC 4x4",
                TextureImporterFormat.ASTC_6x6  => "ASTC 6x6",
                TextureImporterFormat.ASTC_8x8  => "ASTC 8x8",
                TextureImporterFormat.ASTC_10x10 => "ASTC 10x10",
                TextureImporterFormat.ASTC_12x12 => "ASTC 12x12",
                TextureImporterFormat.ETC2_RGB4  => "ETC2 RGB4",
                TextureImporterFormat.ETC2_RGBA8 => "ETC2 RGBA8",
                TextureImporterFormat.PVRTC_RGB4 => "PVRTC 4bit",
                _ => fmt.ToString()
            };
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1024L * 1024L) return $"{bytes / (1024f * 1024f):F1} MB";
            if (bytes >= 1024L)         return $"{bytes / 1024f:F0} KB";
            return $"{bytes} B";
        }

        private static void DrawBadge(string label, Color color)
        {
            GUIStyle style = new GUIStyle(EditorStyles.miniLabel)
            {
                normal   = { textColor = Color.white },
                padding  = new RectOffset(5, 5, 2, 2),
                fontStyle = FontStyle.Bold
            };

            Rect rect = GUILayoutUtility.GetRect(new GUIContent(label), style, GUILayout.ExpandWidth(false));
            rect.y -= 1f;
            EditorGUI.DrawRect(rect, color);
            GUI.Label(rect, label, style);
        }
    }
}
