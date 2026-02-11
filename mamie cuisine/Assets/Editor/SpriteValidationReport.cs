using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// QA tool to validate sprite import pipeline for Mamie Cuisine.
    /// Checks: file structure, naming conventions, technical specs, atlas configuration.
    /// </summary>
    public class SpriteValidationReport : EditorWindow
    {
        private Vector2 _scrollPos;
        private StringBuilder _report;
        private bool _hasRun;

        // Validation results
        private List<string> _criticalIssues = new();
        private List<string> _highIssues = new();
        private List<string> _mediumIssues = new();
        private List<string> _lowIssues = new();
        private List<string> _successes = new();

        [MenuItem("MamieCuisine/QA/Sprite Validation Report")]
        public static void ShowWindow()
        {
            var window = GetWindow<SpriteValidationReport>("Sprite Validation");
            window.minSize = new Vector2(800, 600);
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Sprite Import Pipeline Validation", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            EditorGUILayout.HelpBox(
                "This tool validates the entire sprite pipeline per workflow artiste.md:\n" +
                "1. File structure under Assets/_Project/Sprites/\n" +
                "2. Naming conventions (Ingredient_Name_Variant.png)\n" +
                "3. Technical specs (256x256, PNG with alpha, ASTC 6x6)\n" +
                "4. Sprite Atlas configuration (2 atlases: Marche, Cuisine)\n" +
                "5. Performance estimates (texture memory < 100MB)",
                MessageType.Info
            );

            EditorGUILayout.Space();

            if (GUILayout.Button("Run Validation", GUILayout.Height(40)))
            {
                RunValidation();
            }

            EditorGUILayout.Space();

            if (_hasRun)
            {
                _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
                EditorGUILayout.TextArea(_report.ToString(), GUILayout.ExpandHeight(true));
                EditorGUILayout.EndScrollView();

                EditorGUILayout.Space();
                if (GUILayout.Button("Copy Report to Clipboard"))
                {
                    EditorGUIUtility.systemCopyBuffer = _report.ToString();
                    Debug.Log("Report copied to clipboard.");
                }
            }
        }

        private void RunValidation()
        {
            _report = new StringBuilder();
            _criticalIssues.Clear();
            _highIssues.Clear();
            _mediumIssues.Clear();
            _lowIssues.Clear();
            _successes.Clear();

            _report.AppendLine("=== MAMIE CUISINE SPRITE VALIDATION REPORT ===");
            _report.AppendLine($"Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine();

            // 1. File Structure Validation
            ValidateFileStructure();

            // 2. Sprite Asset Validation
            ValidateSpriteAssets();

            // 3. Sprite Atlas Validation
            ValidateSpriteAtlases();

            // 4. SO_TileSpriteConfig Validation
            ValidateTileSpriteConfig();

            // 5. Technical Specs Validation
            ValidateTechnicalSpecs();

            // 6. Performance Estimation
            EstimatePerformance();

            // Summary
            GenerateSummary();

            _hasRun = true;
            Debug.Log("Sprite validation complete. See window for full report.");
        }

        private void ValidateFileStructure()
        {
            _report.AppendLine("## 1. FILE STRUCTURE VALIDATION");
            _report.AppendLine();

            string spritesRoot = "Assets/_Project/Sprites";
            string[] requiredFolders = { "Tiles", "Backgrounds", "UI" };
            string[] tileSubfolders = { "Ingredients", "Fillers", "Specials" };

            // Check root folder
            if (!Directory.Exists(spritesRoot))
            {
                _criticalIssues.Add($"Sprites root folder missing: {spritesRoot}");
                _report.AppendLine($"[CRITICAL] Sprites root folder missing: {spritesRoot}");
                return;
            }
            else
            {
                _successes.Add("Sprites root folder exists");
                _report.AppendLine($"[OK] Sprites root folder exists: {spritesRoot}");
            }

            // Check required subfolders
            foreach (var folder in requiredFolders)
            {
                string path = Path.Combine(spritesRoot, folder);
                if (Directory.Exists(path))
                {
                    _successes.Add($"{folder}/ folder exists");
                    _report.AppendLine($"[OK] {folder}/ folder exists");

                    // Check if folder is empty
                    var files = Directory.GetFiles(path, "*.png", SearchOption.AllDirectories)
                        .Where(f => !f.EndsWith(".meta")).ToArray();
                    if (files.Length == 0)
                    {
                        _highIssues.Add($"{folder}/ folder is empty (no PNG sprites)");
                        _report.AppendLine($"[HIGH] {folder}/ folder is empty (no PNG sprites)");
                    }
                    else
                    {
                        _report.AppendLine($"       Found {files.Length} sprite(s) in {folder}/");
                    }
                }
                else
                {
                    _highIssues.Add($"Required folder missing: {folder}/");
                    _report.AppendLine($"[HIGH] Required folder missing: {folder}/");
                }
            }

            // Check Tiles subfolders
            string tilesPath = Path.Combine(spritesRoot, "Tiles");
            if (Directory.Exists(tilesPath))
            {
                _report.AppendLine();
                _report.AppendLine("Tiles/ subfolders:");
                foreach (var subfolder in tileSubfolders)
                {
                    string path = Path.Combine(tilesPath, subfolder);
                    if (Directory.Exists(path))
                    {
                        _successes.Add($"Tiles/{subfolder}/ exists");
                        _report.AppendLine($"[OK] Tiles/{subfolder}/ exists");
                    }
                    else
                    {
                        _mediumIssues.Add($"Recommended subfolder missing: Tiles/{subfolder}/");
                        _report.AppendLine($"[MEDIUM] Recommended subfolder missing: Tiles/{subfolder}/");
                    }
                }
            }

            _report.AppendLine();
        }

        private void ValidateSpriteAssets()
        {
            _report.AppendLine("## 2. SPRITE ASSET VALIDATION");
            _report.AppendLine();

            // Required sprites per workflow artiste.md
            var requiredSprites = new Dictionary<string, int>
            {
                { "Ingredients", 14 }, // 7 types × 2 variants (Raw + Cooked)
                { "Fillers", 5 },      // Charbon, Maggi, Piment, Eau, Ustensile
                { "Specials", 3 },     // Elan, Tornade, Explosion
                { "Backgrounds", 2 }   // Marche, Cuisine
            };

            int totalRequired = requiredSprites.Values.Sum();
            int totalFound = 0;

            string spritesRoot = "Assets/_Project/Sprites";
            var allSprites = AssetDatabase.FindAssets("t:Sprite", new[] { spritesRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png"))
                .ToList();

            totalFound = allSprites.Count;

            _report.AppendLine($"Required sprites: {totalRequired}");
            _report.AppendLine($"Found sprites: {totalFound}");
            _report.AppendLine();

            if (totalFound == 0)
            {
                _criticalIssues.Add("No sprites found in Assets/_Project/Sprites/");
                _report.AppendLine("[CRITICAL] No sprites found. Import pipeline not started.");
            }
            else if (totalFound < totalRequired)
            {
                _highIssues.Add($"Missing {totalRequired - totalFound} sprites");
                _report.AppendLine($"[HIGH] Missing {totalRequired - totalFound} sprites");
            }
            else
            {
                _successes.Add($"All {totalRequired}+ required sprites present");
                _report.AppendLine($"[OK] All {totalRequired}+ required sprites present");
            }

            // List found sprites
            if (allSprites.Count > 0)
            {
                _report.AppendLine();
                _report.AppendLine("Found sprites:");
                foreach (var spritePath in allSprites)
                {
                    _report.AppendLine($"  - {spritePath}");
                }
            }

            _report.AppendLine();
        }

        private void ValidateSpriteAtlases()
        {
            _report.AppendLine("## 3. SPRITE ATLAS VALIDATION");
            _report.AppendLine();

            var atlases = AssetDatabase.FindAssets("t:SpriteAtlas")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<UnityEngine.U2D.SpriteAtlas>)
                .Where(a => a != null)
                .ToList();

            string[] requiredAtlases = { "SpriteAtlas_Marche", "SpriteAtlas_Cuisine" };

            _report.AppendLine($"Required atlases: {requiredAtlases.Length}");
            _report.AppendLine($"Found atlases: {atlases.Count}");
            _report.AppendLine();

            if (atlases.Count == 0)
            {
                _highIssues.Add("No Sprite Atlas found. Create SpriteAtlas_Marche and SpriteAtlas_Cuisine");
                _report.AppendLine("[HIGH] No Sprite Atlas found.");
                _report.AppendLine("       Action: Create > 2D > Sprite Atlas");
                _report.AppendLine("       Name: SpriteAtlas_Marche (ingredients raw)");
                _report.AppendLine("       Name: SpriteAtlas_Cuisine (ingredients cooked + fillers + specials)");
            }
            else
            {
                foreach (var atlas in atlases)
                {
                    _report.AppendLine($"[INFO] Found atlas: {atlas.name}");

                    // Check Include in Build
                    var so = new SerializedObject(atlas);
                    var includeInBuild = so.FindProperty("m_IncludeInBuild").boolValue;

                    if (!includeInBuild)
                    {
                        _mediumIssues.Add($"Atlas '{atlas.name}' not included in build");
                        _report.AppendLine($"[MEDIUM] {atlas.name}: Include in Build is FALSE");
                    }
                    else
                    {
                        _successes.Add($"Atlas '{atlas.name}' included in build");
                        _report.AppendLine($"[OK] {atlas.name}: Include in Build is TRUE");
                    }
                }

                // Check if both required atlases exist
                foreach (var requiredName in requiredAtlases)
                {
                    if (!atlases.Any(a => a.name == requiredName))
                    {
                        _mediumIssues.Add($"Recommended atlas missing: {requiredName}");
                        _report.AppendLine($"[MEDIUM] Recommended atlas missing: {requiredName}");
                    }
                }
            }

            _report.AppendLine();
        }

        private void ValidateTileSpriteConfig()
        {
            _report.AppendLine("## 4. SO_TILESPRITECONFIG VALIDATION");
            _report.AppendLine();

            var configs = AssetDatabase.FindAssets("t:SO_TileSpriteConfig")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>)
                .Where(c => c != null)
                .ToList();

            if (configs.Count == 0)
            {
                _criticalIssues.Add("SO_TileSpriteConfig asset not found");
                _report.AppendLine("[CRITICAL] SO_TileSpriteConfig asset not found.");
                _report.AppendLine("           Action: Create > MamieCuisine > Tile Sprite Config");
                return;
            }

            var config = configs[0];
            _report.AppendLine($"[OK] Found SO_TileSpriteConfig: {AssetDatabase.GetAssetPath(config)}");
            _report.AppendLine();

            // Use reflection to check all tile configs
            var ingredientConfigs = typeof(SO_TileSpriteConfig)
                .GetField("_ingredientConfigs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(config) as MamieCuisine.Data.TileSpriteData[];

            var fillerConfigs = typeof(SO_TileSpriteConfig)
                .GetField("_fillerConfigs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(config) as MamieCuisine.Data.TileSpriteData[];

            var specialConfigs = typeof(SO_TileSpriteConfig)
                .GetField("_specialConfigs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(config) as MamieCuisine.Data.TileSpriteData[];

            int unassignedSprites = 0;

            if (ingredientConfigs != null)
            {
                _report.AppendLine("Ingredient configs:");
                foreach (var cfg in ingredientConfigs)
                {
                    if (cfg.sprite == null)
                    {
                        _report.AppendLine($"  [MISSING] {cfg.displayName}: No sprite assigned (using fallback color)");
                        unassignedSprites++;
                    }
                    else
                    {
                        _report.AppendLine($"  [OK] {cfg.displayName}: {cfg.sprite.name}");
                    }
                }
            }

            if (fillerConfigs != null)
            {
                _report.AppendLine();
                _report.AppendLine("Filler configs:");
                foreach (var cfg in fillerConfigs)
                {
                    if (cfg.sprite == null)
                    {
                        _report.AppendLine($"  [MISSING] {cfg.displayName}: No sprite assigned (using fallback color)");
                        unassignedSprites++;
                    }
                    else
                    {
                        _report.AppendLine($"  [OK] {cfg.displayName}: {cfg.sprite.name}");
                    }
                }
            }

            if (specialConfigs != null)
            {
                _report.AppendLine();
                _report.AppendLine("Special configs:");
                foreach (var cfg in specialConfigs)
                {
                    if (cfg.sprite == null)
                    {
                        _report.AppendLine($"  [MISSING] {cfg.displayName}: No sprite assigned (using fallback color)");
                        unassignedSprites++;
                    }
                    else
                    {
                        _report.AppendLine($"  [OK] {cfg.displayName}: {cfg.sprite.name}");
                    }
                }
            }

            if (unassignedSprites > 0)
            {
                _highIssues.Add($"{unassignedSprites} tile(s) have no sprite assigned in SO_TileSpriteConfig");
                _report.AppendLine();
                _report.AppendLine($"[HIGH] {unassignedSprites} tile(s) have no sprite assigned.");
                _report.AppendLine("       Action: Drag sprites from Assets/_Project/Sprites/Tiles/ to SO_TileSpriteConfig Inspector");
            }
            else
            {
                _successes.Add("All tiles have sprites assigned in SO_TileSpriteConfig");
            }

            _report.AppendLine();
        }

        private void ValidateTechnicalSpecs()
        {
            _report.AppendLine("## 5. TECHNICAL SPECS VALIDATION");
            _report.AppendLine();

            string spritesRoot = "Assets/_Project/Sprites";
            var allSpritePaths = AssetDatabase.FindAssets("t:Texture2D", new[] { spritesRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png"))
                .ToList();

            if (allSpritePaths.Count == 0)
            {
                _report.AppendLine("[INFO] No sprites to validate.");
                _report.AppendLine();
                return;
            }

            _report.AppendLine("Checking technical specs per workflow artiste.md:");
            _report.AppendLine("  - Tile sprites: 256x256, PNG with alpha, ASTC 6x6");
            _report.AppendLine("  - Backgrounds: 1920x1080, PNG with alpha, ASTC 6x6");
            _report.AppendLine();

            int nonCompliantSize = 0;
            int nonCompliantFormat = 0;
            int nonCompliantCompression = 0;

            foreach (var path in allSpritePaths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture == null) continue;

                string fileName = Path.GetFileName(path);
                bool isTile = path.Contains("/Tiles/");
                bool isBackground = path.Contains("/Backgrounds/");

                // Check size
                int expectedSize = isTile ? 256 : (isBackground ? 1920 : 512);
                if (isTile && (texture.width != 256 || texture.height != 256))
                {
                    _mediumIssues.Add($"{fileName}: Size is {texture.width}x{texture.height}, expected 256x256");
                    _report.AppendLine($"[MEDIUM] {fileName}: Size is {texture.width}x{texture.height}, expected 256x256");
                    nonCompliantSize++;
                }

                // Check format (PNG with alpha)
                if (!importer.alphaIsTransparency)
                {
                    _mediumIssues.Add($"{fileName}: Alpha is transparency is FALSE");
                    _report.AppendLine($"[MEDIUM] {fileName}: Alpha is transparency is FALSE");
                    nonCompliantFormat++;
                }

                // Check compression (Android ASTC 6x6)
                var androidSettings = importer.GetPlatformTextureSettings("Android");
                if (androidSettings.overridden && androidSettings.format != TextureImporterFormat.ASTC_6x6)
                {
                    _lowIssues.Add($"{fileName}: Android compression is {androidSettings.format}, expected ASTC_6x6");
                    _report.AppendLine($"[LOW] {fileName}: Android compression is {androidSettings.format}, expected ASTC_6x6");
                    nonCompliantCompression++;
                }
            }

            if (nonCompliantSize == 0 && nonCompliantFormat == 0 && nonCompliantCompression == 0)
            {
                _successes.Add("All sprites meet technical specifications");
                _report.AppendLine("[OK] All sprites meet technical specifications.");
            }

            _report.AppendLine();
        }

        private void EstimatePerformance()
        {
            _report.AppendLine("## 6. PERFORMANCE ESTIMATION");
            _report.AppendLine();

            string spritesRoot = "Assets/_Project/Sprites";
            var allTextures = AssetDatabase.FindAssets("t:Texture2D", new[] { spritesRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png"))
                .Select(AssetDatabase.LoadAssetAtPath<Texture2D>)
                .Where(t => t != null)
                .ToList();

            if (allTextures.Count == 0)
            {
                _report.AppendLine("[INFO] No textures to estimate.");
                _report.AppendLine();
                return;
            }

            long totalMemoryBytes = 0;
            foreach (var tex in allTextures)
            {
                // Estimate memory: ASTC 6x6 = 3.56 bits per pixel
                int pixels = tex.width * tex.height;
                long memoryBytes = (long)(pixels * 3.56f / 8f);
                totalMemoryBytes += memoryBytes;
            }

            float totalMemoryMB = totalMemoryBytes / (1024f * 1024f);
            float targetMemoryMB = 100f;

            _report.AppendLine($"Total textures: {allTextures.Count}");
            _report.AppendLine($"Estimated texture memory: {totalMemoryMB:F2} MB (ASTC 6x6 compression)");
            _report.AppendLine($"Target: < {targetMemoryMB} MB");
            _report.AppendLine();

            if (totalMemoryMB > targetMemoryMB)
            {
                _highIssues.Add($"Texture memory exceeds target: {totalMemoryMB:F2} MB > {targetMemoryMB} MB");
                _report.AppendLine($"[HIGH] Texture memory exceeds target by {totalMemoryMB - targetMemoryMB:F2} MB");
                _report.AppendLine("       Action: Reduce sprite count, use smaller textures, or increase compression");
            }
            else
            {
                _successes.Add($"Texture memory within target: {totalMemoryMB:F2} MB < {targetMemoryMB} MB");
                _report.AppendLine($"[OK] Texture memory within target ({totalMemoryMB:F2} MB < {targetMemoryMB} MB)");
            }

            _report.AppendLine();
        }

        private void GenerateSummary()
        {
            _report.AppendLine("=== SUMMARY ===");
            _report.AppendLine();

            int totalIssues = _criticalIssues.Count + _highIssues.Count + _mediumIssues.Count + _lowIssues.Count;

            _report.AppendLine($"Total Issues: {totalIssues}");
            _report.AppendLine($"  Critical: {_criticalIssues.Count}");
            _report.AppendLine($"  High: {_highIssues.Count}");
            _report.AppendLine($"  Medium: {_mediumIssues.Count}");
            _report.AppendLine($"  Low: {_lowIssues.Count}");
            _report.AppendLine();
            _report.AppendLine($"Successes: {_successes.Count}");
            _report.AppendLine();

            if (_criticalIssues.Count > 0)
            {
                _report.AppendLine("CRITICAL ISSUES:");
                foreach (var issue in _criticalIssues)
                    _report.AppendLine($"  - {issue}");
                _report.AppendLine();
            }

            if (_highIssues.Count > 0)
            {
                _report.AppendLine("HIGH PRIORITY ISSUES:");
                foreach (var issue in _highIssues)
                    _report.AppendLine($"  - {issue}");
                _report.AppendLine();
            }

            if (_mediumIssues.Count > 0)
            {
                _report.AppendLine("MEDIUM PRIORITY ISSUES:");
                foreach (var issue in _mediumIssues)
                    _report.AppendLine($"  - {issue}");
                _report.AppendLine();
            }

            if (_lowIssues.Count > 0)
            {
                _report.AppendLine("LOW PRIORITY ISSUES:");
                foreach (var issue in _lowIssues)
                    _report.AppendLine($"  - {issue}");
                _report.AppendLine();
            }

            _report.AppendLine("=== CHECKLIST ===");
            _report.AppendLine();
            _report.AppendLine($"[ {(_criticalIssues.Count == 0 ? "X" : " ")} ] No critical issues blocking import pipeline");
            _report.AppendLine($"[ {(_highIssues.Count == 0 ? "X" : " ")} ] All required sprites present (24+ sprites)");
            _report.AppendLine($"[ {(_mediumIssues.Count == 0 ? "X" : " ")} ] All technical specs compliant (256x256, PNG, ASTC)");
            _report.AppendLine($"[ {(AssetDatabase.FindAssets("t:SpriteAtlas").Length >= 2 ? "X" : " ")} ] 2 Sprite Atlases created (Marche, Cuisine)");
            _report.AppendLine($"[ {(_successes.Any(s => s.Contains("SO_TileSpriteConfig")) ? "X" : " ")} ] SO_TileSpriteConfig linked to all sprites");
            _report.AppendLine($"[ {(_successes.Any(s => s.Contains("Texture memory")) ? "X" : " ")} ] Performance target met (< 100MB texture memory)");
            _report.AppendLine();

            if (totalIssues == 0)
            {
                _report.AppendLine("VALIDATION PASSED: Sprite pipeline is complete and ready.");
            }
            else if (_criticalIssues.Count > 0)
            {
                _report.AppendLine("VALIDATION FAILED: Critical issues must be resolved before proceeding.");
            }
            else
            {
                _report.AppendLine("VALIDATION PARTIAL: Pipeline functional but has issues to address.");
            }
        }
    }
}
