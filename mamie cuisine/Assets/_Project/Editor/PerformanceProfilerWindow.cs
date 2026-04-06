using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Sprint 19 - Comprehensive profiling dashboard for Mamie Cuisine.
    ///
    /// Analyses the project across four dimensions:
    ///   CPU     - lists all MonoBehaviours with Update/FixedUpdate/LateUpdate methods
    ///             and estimates their relative runtime cost.
    ///   Memory  - breaks down texture, audio clip, and mesh memory usage.
    ///   Draw    - estimates draw-call count from sprites and materials in open scenes.
    ///   Assets  - flags uncompressed textures, oversized audio, and large textures.
    ///
    /// Menu: Mamie Cuisine > Performance > Profiler Dashboard
    ///
    /// All analysis is static (no Play Mode required).  Results are indicative;
    /// profile in a device build for authoritative data.
    /// </summary>
    public class PerformanceProfilerWindow : EditorWindow
    {
        // ─── Tabs ─────────────────────────────────────────────────────────────────────
        private enum Tab { CPU, Memory, DrawCalls, AssetAudit }

        private Tab _activeTab = Tab.CPU;

        // ─── Scroll positions ─────────────────────────────────────────────────────────
        private Vector2 _cpuScroll;
        private Vector2 _memoryScroll;
        private Vector2 _drawScroll;
        private Vector2 _auditScroll;

        // ─── CPU data ─────────────────────────────────────────────────────────────────
        private struct CpuEntry
        {
            public string ClassName;
            public string ScenePath;
            public bool HasUpdate;
            public bool HasFixedUpdate;
            public bool HasLateUpdate;
            public int UpdateCount;   // number of live instances in open scenes
            public int EstimatedCost; // 1=low, 2=medium, 3=high (heuristic)
        }

        // ─── Memory data ──────────────────────────────────────────────────────────────
        private struct MemoryEntry
        {
            public string AssetPath;
            public string AssetName;
            public string Category;     // Texture / Audio / Mesh
            public long   SizeBytes;
            public string SizeLabel;
            public string Notes;
        }

        // ─── Draw call data ───────────────────────────────────────────────────────────
        private struct DrawEntry
        {
            public string SceneName;
            public int    SpriteRendererCount;
            public int    MaterialVariants;
            public int    EstimatedBatches;
            public int    UICanvasCount;
        }

        // ─── Audit data ───────────────────────────────────────────────────────────────
        private struct AuditEntry
        {
            public string AssetPath;
            public string AssetName;
            public string Issue;
            public string Severity;    // High / Medium / Low
            public string Suggestion;
        }

        // ─── Thresholds ───────────────────────────────────────────────────────────────
        private const long   TEXTURE_LARGE_BYTES     = 512 * 1024;       // 512 KB
        private const long   AUDIO_LARGE_BYTES       = 200 * 1024;       // 200 KB uncompressed
        private const int    MAX_TEXTURE_SIZE_SPRITE  = 1024;
        private const int    MAX_TEXTURE_SIZE_BG      = 2048;
        private const string BACKGROUND_KEYWORD       = "Background";
        private const string BG_KEYWORD2              = "BG";

        // ─── Cached results ───────────────────────────────────────────────────────────
        private List<CpuEntry>    _cpuEntries    = new List<CpuEntry>();
        private List<MemoryEntry> _memoryEntries = new List<MemoryEntry>();
        private List<DrawEntry>   _drawEntries   = new List<DrawEntry>();
        private List<AuditEntry>  _auditEntries  = new List<AuditEntry>();

        private bool _hasResults = false;

        // ─── Summary stats ────────────────────────────────────────────────────────────
        private long _totalTextureMem;
        private long _totalAudioMem;
        private long _totalMeshMem;
        private int  _totalAuditIssues;

        // ─── Menu entry ───────────────────────────────────────────────────────────────
        [MenuItem("Mamie Cuisine/Performance/Profiler Dashboard")]
        public static void ShowWindow()
        {
            PerformanceProfilerWindow window = GetWindow<PerformanceProfilerWindow>("Profiler Dashboard");
            window.minSize = new Vector2(860, 560);
        }

        // ─── GUI ─────────────────────────────────────────────────────────────────────
        private void OnGUI()
        {
            DrawHeader();
            EditorGUILayout.Space(6);
            DrawTopBar();
            EditorGUILayout.Space(6);

            if (!_hasResults)
            {
                EditorGUILayout.HelpBox(
                    "Click 'Analyse Project' to scan the project. Open scenes will be read for CPU and Draw Call data.\n" +
                    "All textures, audio clips, and meshes in the project are scanned for memory and asset audit.\n\n" +
                    "Performance targets: 30 FPS stable / <300 MB RAM on Tecno Spark 10.",
                    MessageType.Info
                );
                return;
            }

            DrawTabBar();
            EditorGUILayout.Space(4);
            DrawActiveTab();
        }

        // ─── Header & controls ────────────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            GUIStyle title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("Mamie Cuisine — Performance Profiler Dashboard", title);
            EditorGUILayout.LabelField(
                "Static analysis of CPU cost, memory usage, draw call estimates, and asset quality.",
                EditorStyles.miniLabel
            );
        }

        private void DrawTopBar()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Analyse Project", GUILayout.Height(28), GUILayout.Width(160)))
                RunFullAnalysis();

            if (_hasResults)
            {
                if (GUILayout.Button("Export Report", GUILayout.Height(28), GUILayout.Width(130)))
                    ExportMarkdownReport();

                GUILayout.FlexibleSpace();

                // Summary badges
                DrawBadge($"Textures: {FormatBytes(_totalTextureMem)}", new Color(0.2f, 0.4f, 0.8f));
                GUILayout.Space(4);
                DrawBadge($"Audio: {FormatBytes(_totalAudioMem)}", new Color(0.2f, 0.6f, 0.3f));
                GUILayout.Space(4);
                DrawBadge($"Issues: {_totalAuditIssues}", _totalAuditIssues > 10
                    ? new Color(0.7f, 0.15f, 0.15f)
                    : new Color(0.5f, 0.35f, 0.0f));
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawBadge(string label, Color color)
        {
            GUIStyle style = new GUIStyle(EditorStyles.miniLabel)
            {
                normal   = { textColor = Color.white },
                padding  = new RectOffset(6, 6, 2, 2),
                fontStyle = FontStyle.Bold
            };

            Rect rect = GUILayoutUtility.GetRect(new GUIContent(label), style,
                GUILayout.ExpandWidth(false));
            rect.y -= 1f;
            EditorGUI.DrawRect(rect, color);
            GUI.Label(rect, label, style);
        }

        private void DrawTabBar()
        {
            EditorGUILayout.BeginHorizontal();

            DrawTabButton(Tab.CPU,       $"CPU ({_cpuEntries.Count})");
            DrawTabButton(Tab.Memory,    $"Memory ({_memoryEntries.Count})");
            DrawTabButton(Tab.DrawCalls, $"Draw Calls ({_drawEntries.Count} scenes)");
            DrawTabButton(Tab.AssetAudit,$"Asset Audit ({_auditEntries.Count})");

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTabButton(Tab tab, string label)
        {
            GUIStyle style = new GUIStyle(EditorStyles.toolbarButton)
            {
                fontStyle = _activeTab == tab ? FontStyle.Bold : FontStyle.Normal
            };

            if (_activeTab == tab)
            {
                Color prev = GUI.backgroundColor;
                GUI.backgroundColor = new Color(0.3f, 0.5f, 0.9f);
                if (GUILayout.Button(label, style)) _activeTab = tab;
                GUI.backgroundColor = prev;
            }
            else
            {
                if (GUILayout.Button(label, style)) _activeTab = tab;
            }
        }

        // ─── Tab content ──────────────────────────────────────────────────────────────

        private void DrawActiveTab()
        {
            switch (_activeTab)
            {
                case Tab.CPU:       DrawCpuTab();       break;
                case Tab.Memory:    DrawMemoryTab();    break;
                case Tab.DrawCalls: DrawDrawCallTab();  break;
                case Tab.AssetAudit:DrawAuditTab();     break;
            }
        }

        // ── CPU tab ──────────────────────────────────────────────────────────────────

        private void DrawCpuTab()
        {
            EditorGUILayout.LabelField("MonoBehaviours with Update loops (found in open scenes + all script files)", EditorStyles.boldLabel);
            EditorGUILayout.Space(2);

            DrawTableHeader(new[] { "Class", "Update", "FixedUpdate", "LateUpdate", "Instances", "Est. Cost" },
                            new[] { 240,      65,       85,            80,            72,           80 });

            _cpuScroll = EditorGUILayout.BeginScrollView(_cpuScroll, GUILayout.ExpandHeight(true));

            foreach (CpuEntry e in _cpuEntries.OrderByDescending(x => x.EstimatedCost).ThenBy(x => x.ClassName))
            {
                Color bg = e.EstimatedCost == 3
                    ? new Color(0.55f, 0.18f, 0.18f, 0.25f)
                    : e.EstimatedCost == 2
                        ? new Color(0.55f, 0.45f, 0.0f, 0.20f)
                        : Color.clear;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (bg != Color.clear) EditorGUI.DrawRect(row, bg);

                EditorGUILayout.LabelField(e.ClassName,                              GUILayout.Width(240));
                DrawBool(e.HasUpdate,       65);
                DrawBool(e.HasFixedUpdate,  85);
                DrawBool(e.HasLateUpdate,   80);
                EditorGUILayout.LabelField(e.UpdateCount > 0
                    ? e.UpdateCount.ToString() : "—",                                GUILayout.Width(72));
                DrawCostLabel(e.EstimatedCost,                                       80);

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(
                "Estimated cost is a heuristic: HIGH = Update + FixedUpdate or 5+ instances, " +
                "MEDIUM = Update with few instances, LOW = no Update. " +
                "Profile on device for authoritative data.",
                MessageType.None
            );
        }

        // ── Memory tab ───────────────────────────────────────────────────────────────

        private void DrawMemoryTab()
        {
            EditorGUILayout.BeginHorizontal();
            DrawSummaryBox("Textures",   FormatBytes(_totalTextureMem), new Color(0.2f, 0.4f, 0.8f, 0.25f));
            DrawSummaryBox("Audio",      FormatBytes(_totalAudioMem),   new Color(0.2f, 0.6f, 0.3f, 0.25f));
            DrawSummaryBox("Meshes",     FormatBytes(_totalMeshMem),    new Color(0.5f, 0.3f, 0.7f, 0.25f));
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Asset memory breakdown (estimated uncompressed size)", EditorStyles.boldLabel);

            DrawTableHeader(new[] { "Asset",         "Category", "Size",    "Notes" },
                            new[] { 280,              80,         80,         350 });

            _memoryScroll = EditorGUILayout.BeginScrollView(_memoryScroll, GUILayout.ExpandHeight(true));

            foreach (MemoryEntry e in _memoryEntries.OrderByDescending(x => x.SizeBytes))
            {
                bool isLarge = e.SizeBytes >= TEXTURE_LARGE_BYTES;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (isLarge) EditorGUI.DrawRect(row, new Color(0.55f, 0.18f, 0.18f, 0.18f));

                EditorGUILayout.LabelField(e.AssetName, GUILayout.Width(280));
                EditorGUILayout.LabelField(e.Category,  GUILayout.Width(80));
                EditorGUILayout.LabelField(e.SizeLabel, GUILayout.Width(80));
                EditorGUILayout.LabelField(e.Notes,     GUILayout.Width(350));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        // ── Draw calls tab ───────────────────────────────────────────────────────────

        private void DrawDrawCallTab()
        {
            EditorGUILayout.LabelField("Draw call estimates per open scene", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Estimate is based on SpriteRenderer count and material variants. " +
                "Sprites using the same material and atlas batch together. " +
                "Use Frame Debugger in Play Mode for precise batching data.",
                MessageType.Info
            );
            EditorGUILayout.Space(4);

            DrawTableHeader(new[] { "Scene", "SpriteRenderers", "Material Variants", "UI Canvases", "Est. Batches" },
                            new[] { 260,      100,               120,                  90,            100 });

            _drawScroll = EditorGUILayout.BeginScrollView(_drawScroll, GUILayout.ExpandHeight(true));

            foreach (DrawEntry e in _drawEntries)
            {
                bool isHigh = e.EstimatedBatches > 80;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (isHigh) EditorGUI.DrawRect(row, new Color(0.55f, 0.18f, 0.18f, 0.18f));

                EditorGUILayout.LabelField(e.SceneName,                GUILayout.Width(260));
                EditorGUILayout.LabelField($"{e.SpriteRendererCount}", GUILayout.Width(100));
                EditorGUILayout.LabelField($"{e.MaterialVariants}",    GUILayout.Width(120));
                EditorGUILayout.LabelField($"{e.UICanvasCount}",       GUILayout.Width(90));

                GUIStyle batchStyle = new GUIStyle(EditorStyles.label);
                batchStyle.normal.textColor = isHigh ? Color.red : Color.green;
                EditorGUILayout.LabelField($"~{e.EstimatedBatches}", batchStyle, GUILayout.Width(100));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        // ── Asset audit tab ──────────────────────────────────────────────────────────

        private void DrawAuditTab()
        {
            int high   = _auditEntries.Count(a => a.Severity == "High");
            int medium = _auditEntries.Count(a => a.Severity == "Medium");
            int low    = _auditEntries.Count(a => a.Severity == "Low");

            EditorGUILayout.LabelField(
                $"Asset Quality Issues — High: {high}  Medium: {medium}  Low: {low}",
                EditorStyles.boldLabel
            );

            DrawTableHeader(new[] { "Asset",       "Issue",        "Severity", "Suggestion" },
                            new[] { 220,            140,            70,          310 });

            _auditScroll = EditorGUILayout.BeginScrollView(_auditScroll, GUILayout.ExpandHeight(true));

            foreach (AuditEntry e in _auditEntries.OrderBy(a =>
                a.Severity == "High" ? 0 : a.Severity == "Medium" ? 1 : 2))
            {
                Color bg = e.Severity == "High"
                    ? new Color(0.55f, 0.18f, 0.18f, 0.28f)
                    : e.Severity == "Medium"
                        ? new Color(0.55f, 0.45f, 0.0f, 0.22f)
                        : Color.clear;

                Rect row = EditorGUILayout.BeginHorizontal();
                if (bg != Color.clear) EditorGUI.DrawRect(row, bg);

                GUIStyle sevStyle = new GUIStyle(EditorStyles.label);
                sevStyle.normal.textColor = e.Severity == "High"
                    ? Color.red
                    : e.Severity == "Medium"
                        ? new Color(1f, 0.75f, 0f)
                        : Color.gray;

                EditorGUILayout.LabelField(e.AssetName,   GUILayout.Width(220));
                EditorGUILayout.LabelField(e.Issue,       GUILayout.Width(140));
                EditorGUILayout.LabelField(e.Severity, sevStyle, GUILayout.Width(70));
                EditorGUILayout.LabelField(e.Suggestion,  GUILayout.Width(310));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        // ─── Analysis logic ───────────────────────────────────────────────────────────

        private void RunFullAnalysis()
        {
            EditorUtility.DisplayProgressBar("Profiler Dashboard", "Analysing CPU...", 0.1f);
            AnalyseCpu();

            EditorUtility.DisplayProgressBar("Profiler Dashboard", "Analysing memory...", 0.35f);
            AnalyseMemory();

            EditorUtility.DisplayProgressBar("Profiler Dashboard", "Estimating draw calls...", 0.65f);
            AnalyseDrawCalls();

            EditorUtility.DisplayProgressBar("Profiler Dashboard", "Running asset audit...", 0.80f);
            RunAssetAudit();

            EditorUtility.ClearProgressBar();

            _totalAuditIssues = _auditEntries.Count;
            _hasResults = true;
            Repaint();
        }

        // ── CPU analysis ─────────────────────────────────────────────────────────────

        private void AnalyseCpu()
        {
            _cpuEntries.Clear();

            // Build a map of MonoBehaviour name -> instance count from open scenes
            Dictionary<string, int> instanceCounts = BuildSceneInstanceCounts();

            // Scan all MonoBehaviour scripts in the project via reflection on loaded assemblies
            foreach (Assembly asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                // Skip system, Unity, and third-party assemblies
                string asmName = asm.GetName().Name;
                if (!asmName.StartsWith("MamieCuisine") && !asmName.StartsWith("Assembly-CSharp"))
                    continue;

                foreach (System.Type type in asm.GetTypes())
                {
                    if (!type.IsSubclassOf(typeof(MonoBehaviour))) continue;
                    if (type.IsAbstract) continue;

                    bool hasUpdate       = HasMethodDeclared(type, "Update");
                    bool hasFixedUpdate  = HasMethodDeclared(type, "FixedUpdate");
                    bool hasLateUpdate   = HasMethodDeclared(type, "LateUpdate");

                    // Only include types that have at least one loop method
                    if (!hasUpdate && !hasFixedUpdate && !hasLateUpdate) continue;

                    instanceCounts.TryGetValue(type.Name, out int count);

                    int cost = EstimateCpuCost(hasUpdate, hasFixedUpdate, hasLateUpdate, count);

                    _cpuEntries.Add(new CpuEntry
                    {
                        ClassName      = type.Name,
                        HasUpdate      = hasUpdate,
                        HasFixedUpdate = hasFixedUpdate,
                        HasLateUpdate  = hasLateUpdate,
                        UpdateCount    = count,
                        EstimatedCost  = cost
                    });
                }
            }
        }

        private Dictionary<string, int> BuildSceneInstanceCounts()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (mb == null) continue;
                        string name = mb.GetType().Name;
                        counts[name] = counts.TryGetValue(name, out int c) ? c + 1 : 1;
                    }
                }
            }

            return counts;
        }

        private bool HasMethodDeclared(System.Type type, string methodName)
        {
            return type.GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly
            ) != null;
        }

        private int EstimateCpuCost(bool update, bool fixedUpdate, bool lateUpdate, int instances)
        {
            int methodCount = (update ? 1 : 0) + (fixedUpdate ? 1 : 0) + (lateUpdate ? 1 : 0);
            bool manyInstances = instances >= 5;

            if (methodCount >= 2 || manyInstances) return 3; // High
            if (methodCount == 1 && instances >= 2) return 2; // Medium
            return 1; // Low
        }

        // ── Memory analysis ───────────────────────────────────────────────────────────

        private void AnalyseMemory()
        {
            _memoryEntries.Clear();
            _totalTextureMem = 0;
            _totalAudioMem   = 0;
            _totalMeshMem    = 0;

            // Textures
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) continue;

                long size = CalculateTextureMemory(tex);
                _totalTextureMem += size;

                string notes = BuildTextureNotes(tex, path);

                _memoryEntries.Add(new MemoryEntry
                {
                    AssetPath  = path,
                    AssetName  = tex.name,
                    Category   = "Texture",
                    SizeBytes  = size,
                    SizeLabel  = FormatBytes(size),
                    Notes      = notes
                });
            }

            // Audio clips
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;

                long size = CalculateAudioMemory(clip);
                _totalAudioMem += size;

                string notes = $"{clip.channels}ch / {clip.frequency}Hz / {clip.length:F1}s";

                _memoryEntries.Add(new MemoryEntry
                {
                    AssetPath  = path,
                    AssetName  = clip.name,
                    Category   = "Audio",
                    SizeBytes  = size,
                    SizeLabel  = FormatBytes(size),
                    Notes      = notes
                });
            }

            // Meshes
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;

                long size = CalculateMeshMemory(mesh);
                _totalMeshMem += size;

                _memoryEntries.Add(new MemoryEntry
                {
                    AssetPath  = path,
                    AssetName  = mesh.name,
                    Category   = "Mesh",
                    SizeBytes  = size,
                    SizeLabel  = FormatBytes(size),
                    Notes      = $"{mesh.vertexCount} verts / {mesh.triangles.Length / 3} tris"
                });
            }
        }

        private long CalculateTextureMemory(Texture2D tex)
        {
            // Estimate bytes per pixel based on format (simplified)
            float bpp = 4f; // default RGBA32

            switch (tex.format)
            {
                case TextureFormat.ASTC_4x4:   bpp = 1.0f;  break;
                case TextureFormat.ASTC_6x6:   bpp = 0.45f; break;
                case TextureFormat.ASTC_8x8:   bpp = 0.25f; break;
                case TextureFormat.ASTC_10x10: bpp = 0.16f; break;
                case TextureFormat.ASTC_12x12: bpp = 0.11f; break;
                case TextureFormat.DXT1:       bpp = 0.5f;  break;
                case TextureFormat.DXT5:       bpp = 1.0f;  break;
                case TextureFormat.ETC_RGB4:   bpp = 0.5f;  break;
                case TextureFormat.ETC2_RGB:   bpp = 0.5f;  break;
                case TextureFormat.ETC2_RGBA8: bpp = 1.0f;  break;
                case TextureFormat.RGB24:      bpp = 3.0f;  break;
                case TextureFormat.RGBA32:     bpp = 4.0f;  break;
                case TextureFormat.ARGB32:     bpp = 4.0f;  break;
                case TextureFormat.Alpha8:     bpp = 1.0f;  break;
                case TextureFormat.R16:        bpp = 2.0f;  break;
                case TextureFormat.RGBAFloat:  bpp = 16.0f; break;
            }

            // Mip chain adds ~33% overhead
            long pixels = tex.width * tex.height;
            return (long)(pixels * bpp * 1.33f);
        }

        private long CalculateAudioMemory(AudioClip clip)
        {
            // Uncompressed estimate: samples * channels * 2 bytes (16-bit)
            return (long)clip.samples * clip.channels * 2;
        }

        private long CalculateMeshMemory(Mesh mesh)
        {
            // Rough estimate: 32 bytes per vertex (pos + normal + uv + tangent) + 2 bytes per index
            return (long)mesh.vertexCount * 32 + (long)(mesh.triangles.Length * 2);
        }

        private string BuildTextureNotes(Texture2D tex, string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return $"{tex.width}x{tex.height} {tex.format}";

            return $"{tex.width}x{tex.height} | {tex.format} | {importer.textureType}";
        }

        // ── Draw call analysis ────────────────────────────────────────────────────────

        private void AnalyseDrawCalls()
        {
            _drawEntries.Clear();

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;

                int spriteCount     = 0;
                int canvasCount     = 0;
                HashSet<Material> materials = new HashSet<Material>();

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        spriteCount++;
                        if (sr.sharedMaterial != null)
                            materials.Add(sr.sharedMaterial);
                    }

                    foreach (Canvas c in root.GetComponentsInChildren<Canvas>(true))
                        canvasCount++;
                }

                // Heuristic: 1 batch per unique material + 1 per canvas + base overhead
                int estimated = materials.Count + canvasCount + Mathf.CeilToInt(spriteCount * 0.25f);

                _drawEntries.Add(new DrawEntry
                {
                    SceneName          = scene.name,
                    SpriteRendererCount = spriteCount,
                    MaterialVariants   = materials.Count,
                    UICanvasCount      = canvasCount,
                    EstimatedBatches   = estimated
                });
            }

            if (_drawEntries.Count == 0)
            {
                _drawEntries.Add(new DrawEntry
                {
                    SceneName          = "(no scenes loaded)",
                    SpriteRendererCount = 0,
                    MaterialVariants   = 0,
                    UICanvasCount      = 0,
                    EstimatedBatches   = 0
                });
            }
        }

        // ── Asset audit ───────────────────────────────────────────────────────────────

        private void RunAssetAudit()
        {
            _auditEntries.Clear();

            AuditTextures();
            AuditAudio();
        }

        private void AuditTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (importer == null || tex == null) continue;

                string name = Path.GetFileNameWithoutExtension(path);
                bool isBackground = name.Contains(BACKGROUND_KEYWORD) || name.Contains(BG_KEYWORD2) ||
                                    path.ToLower().Contains("background") || path.ToLower().Contains("/bg/");
                int maxAllowed = isBackground ? MAX_TEXTURE_SIZE_BG : MAX_TEXTURE_SIZE_SPRITE;

                // Check if texture is uncompressed
                bool isUncompressed = importer.textureCompression == TextureImporterCompression.Uncompressed;
                if (isUncompressed)
                {
                    _auditEntries.Add(new AuditEntry
                    {
                        AssetPath  = path,
                        AssetName  = name,
                        Issue      = "Uncompressed texture",
                        Severity   = "High",
                        Suggestion = isBackground
                            ? "Apply ASTC 8x8 (Android) / ASTC 6x6 (iOS) for backgrounds."
                            : "Apply ASTC 6x6 (Android & iOS) for gameplay sprites."
                    });
                }

                // Check oversized textures
                if (tex.width > maxAllowed || tex.height > maxAllowed)
                {
                    _auditEntries.Add(new AuditEntry
                    {
                        AssetPath  = path,
                        AssetName  = name,
                        Issue      = $"Oversized {tex.width}x{tex.height}",
                        Severity   = "Medium",
                        Suggestion = $"Max for {(isBackground ? "backgrounds" : "sprites")} is {maxAllowed}px. Resize source art."
                    });
                }

                // Check Read/Write enabled (doubles runtime memory)
                if (importer.isReadable)
                {
                    _auditEntries.Add(new AuditEntry
                    {
                        AssetPath  = path,
                        AssetName  = name,
                        Issue      = "Read/Write enabled",
                        Severity   = "Medium",
                        Suggestion = "Disable Read/Write unless runtime pixel read is required. Doubles GPU memory usage."
                    });
                }

                // Check mip maps on 2D sprites (wasteful)
                if (importer.mipmapEnabled && importer.textureType == TextureImporterType.Sprite)
                {
                    _auditEntries.Add(new AuditEntry
                    {
                        AssetPath  = path,
                        AssetName  = name,
                        Issue      = "Mipmaps on 2D sprite",
                        Severity   = "Low",
                        Suggestion = "Disable Generate Mipmaps for 2D sprites. Saves ~33% texture memory."
                    });
                }
            }
        }

        private void AuditAudio()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (clip == null || importer == null) continue;

                string name = Path.GetFileNameWithoutExtension(path);
                long uncompressedSize = (long)clip.samples * clip.channels * 2;

                if (uncompressedSize > AUDIO_LARGE_BYTES)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    bool isCompressed = settings.compressionFormat != AudioCompressionFormat.PCM &&
                                        settings.compressionFormat != AudioCompressionFormat.ADPCM;

                    if (!isCompressed)
                    {
                        _auditEntries.Add(new AuditEntry
                        {
                            AssetPath  = path,
                            AssetName  = name,
                            Issue      = $"Large uncompressed audio ({FormatBytes(uncompressedSize)})",
                            Severity   = "High",
                            Suggestion = "Use Vorbis compression for music. Use ADPCM for SFX. " +
                                         "Set Load Type to Streaming for clips > 200 KB."
                        });
                    }
                }

                // Flag very long clips not set to streaming
                if (clip.length > 10f)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    if (settings.loadType != AudioClipLoadType.Streaming)
                    {
                        _auditEntries.Add(new AuditEntry
                        {
                            AssetPath  = path,
                            AssetName  = name,
                            Issue      = $"Long clip ({clip.length:F0}s) not streaming",
                            Severity   = "Medium",
                            Suggestion = "Set Load Type to 'Streaming' for music tracks. Reduces memory by loading on-demand."
                        });
                    }
                }
            }
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportMarkdownReport()
        {
            string savePath = EditorUtility.SaveFilePanel(
                "Export Performance Report",
                "",
                $"performance_report_{System.DateTime.Now:yyyyMMdd_HHmm}.md",
                "md"
            );
            if (string.IsNullOrEmpty(savePath)) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Mamie Cuisine — Performance Profiler Report");
            sb.AppendLine($"Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();
            sb.AppendLine("## Performance Targets");
            sb.AppendLine("- Platform: Android (Tecno Spark 10 / Infinix Hot 30)");
            sb.AppendLine("- FPS target: 30 FPS stable");
            sb.AppendLine("- RAM target: < 300 MB");
            sb.AppendLine();

            // Summary
            sb.AppendLine("## Summary");
            sb.AppendLine($"| Metric | Value |");
            sb.AppendLine("|---|---|");
            sb.AppendLine($"| Texture memory (est.) | {FormatBytes(_totalTextureMem)} |");
            sb.AppendLine($"| Audio memory (est.)   | {FormatBytes(_totalAudioMem)} |");
            sb.AppendLine($"| Mesh memory (est.)    | {FormatBytes(_totalMeshMem)} |");
            sb.AppendLine($"| MonoBehaviours with Update | {_cpuEntries.Count} |");
            sb.AppendLine($"| HIGH-cost scripts     | {_cpuEntries.Count(e => e.EstimatedCost == 3)} |");
            sb.AppendLine($"| Asset audit issues    | {_auditEntries.Count} (High: {_auditEntries.Count(a => a.Severity == "High")}) |");
            sb.AppendLine();

            // CPU section
            sb.AppendLine("## CPU — Update Loop Analysis");
            sb.AppendLine("| Class | Update | FixedUpdate | LateUpdate | Instances | Cost |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (CpuEntry e in _cpuEntries.OrderByDescending(x => x.EstimatedCost))
            {
                string cost = e.EstimatedCost == 3 ? "HIGH" : e.EstimatedCost == 2 ? "MEDIUM" : "LOW";
                sb.AppendLine($"| {e.ClassName} | {BoolMd(e.HasUpdate)} | {BoolMd(e.HasFixedUpdate)} | {BoolMd(e.HasLateUpdate)} | {e.UpdateCount} | {cost} |");
            }
            sb.AppendLine();

            // Asset audit section
            sb.AppendLine("## Asset Audit Issues");
            sb.AppendLine("| Asset | Issue | Severity | Suggestion |");
            sb.AppendLine("|---|---|---|---|");
            foreach (AuditEntry a in _auditEntries.OrderBy(x =>
                x.Severity == "High" ? 0 : x.Severity == "Medium" ? 1 : 2))
            {
                sb.AppendLine($"| {a.AssetName} | {a.Issue} | {a.Severity} | {a.Suggestion} |");
            }
            sb.AppendLine();

            // Memory section
            sb.AppendLine("## Top Memory Assets (sorted by size)");
            sb.AppendLine("| Asset | Category | Size | Notes |");
            sb.AppendLine("|---|---|---|---|");
            foreach (MemoryEntry m in _memoryEntries.OrderByDescending(x => x.SizeBytes).Take(50))
                sb.AppendLine($"| {m.AssetName} | {m.Category} | {m.SizeLabel} | {m.Notes} |");

            File.WriteAllText(savePath, sb.ToString());

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Performance report written to:\n{savePath}",
                "OK"
            );
        }

        // ─── GUI helpers ──────────────────────────────────────────────────────────────

        private void DrawTableHeader(string[] labels, int[] widths)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            for (int i = 0; i < labels.Length; i++)
                EditorGUILayout.LabelField(labels[i], EditorStyles.toolbarButton, GUILayout.Width(widths[i]));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawBool(bool value, int width)
        {
            GUIStyle style = new GUIStyle(EditorStyles.label);
            style.normal.textColor = value ? Color.green : Color.gray;
            EditorGUILayout.LabelField(value ? "YES" : "—", style, GUILayout.Width(width));
        }

        private void DrawCostLabel(int cost, int width)
        {
            GUIStyle style = new GUIStyle(EditorStyles.label);
            style.normal.textColor = cost == 3 ? Color.red : cost == 2 ? new Color(1f, 0.75f, 0f) : Color.green;
            string label = cost == 3 ? "HIGH" : cost == 2 ? "MEDIUM" : "LOW";
            EditorGUILayout.LabelField(label, style, GUILayout.Width(width));
        }

        private void DrawSummaryBox(string label, string value, Color bg)
        {
            Rect r = EditorGUILayout.BeginVertical(GUILayout.Width(180), GUILayout.Height(44));
            EditorGUI.DrawRect(r, bg);
            GUIStyle valStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            GUIStyle lblStyle = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter };
            EditorGUILayout.LabelField(value, valStyle);
            EditorGUILayout.LabelField(label, lblStyle);
            EditorGUILayout.EndVertical();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1024L * 1024L) return $"{bytes / (1024f * 1024f):F1} MB";
            if (bytes >= 1024L)         return $"{bytes / 1024f:F0} KB";
            return $"{bytes} B";
        }

        private static string BoolMd(bool v) => v ? "YES" : "—";
    }
}
