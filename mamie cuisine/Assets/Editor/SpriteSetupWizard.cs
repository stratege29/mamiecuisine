using UnityEngine;
using UnityEditor;
using UnityEngine.U2D;
using System.IO;
using System.Linq;
using MamieCuisine.Data;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Interactive wizard for setting up all sprite-related assets in Mamie Cuisine.
    /// Provides step-by-step guidance with visual feedback and one-click automation.
    /// </summary>
    public class SpriteSetupWizard : EditorWindow
    {
        private Vector2 scrollPosition;
        private bool expandedStep1 = true;
        private bool expandedStep2 = true;
        private bool expandedStep3 = true;
        private bool expandedStep4 = true;
        private bool expandedStep5 = true;

        // Cached references
        private SO_TileSpriteConfig spriteConfig;
        private SpriteAtlas marcheAtlas;
        private SpriteAtlas cuisineAtlas;

        // Status flags
        private bool step1Complete = false;
        private bool step2Complete = false;
        private bool step3Complete = false;
        private bool step4Complete = false;
        private bool step5Complete = false;

        // Sprite counts
        private int rawSpriteCount = 0;
        private int cookedSpriteCount = 0;
        private int fillerSpriteCount = 0;
        private int specialSpriteCount = 0;

        [MenuItem("Mamie Cuisine/Setup/Sprite Setup Wizard")]
        public static void ShowWindow()
        {
            SpriteSetupWizard window = GetWindow<SpriteSetupWizard>("Sprite Setup Wizard");
            window.minSize = new Vector2(500, 600);
            window.maxSize = new Vector2(800, 1200);
            window.Show();
        }

        private void OnEnable()
        {
            RefreshStatus();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            // Header
            DrawHeader();

            EditorGUILayout.Space(10);

            // Progress overview
            DrawProgressOverview();

            EditorGUILayout.Space(20);

            // Setup steps
            DrawStep1_ValidateSprites();
            DrawStep2_CreateTileSpriteConfig();
            DrawStep3_CreateSpriteAtlases();
            DrawStep4_AssignSpritesToConfig();
            DrawStep5_FinalValidation();

            EditorGUILayout.Space(20);

            // Footer buttons
            DrawFooter();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            EditorGUILayout.BeginVertical("box");

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("Mamie Cuisine - Sprite Setup Wizard", titleStyle);

            EditorGUILayout.Space(5);

            GUIStyle subtitleStyle = new GUIStyle(EditorStyles.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            EditorGUILayout.LabelField(
                "Follow these steps to configure all sprite assets for optimal mobile performance",
                subtitleStyle
            );

            EditorGUILayout.EndVertical();
        }

        private void DrawProgressOverview()
        {
            EditorGUILayout.BeginVertical("box");

            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 14 };
            EditorGUILayout.LabelField("Overall Progress", headerStyle);

            EditorGUILayout.Space(5);

            int completedSteps = 0;
            if (step1Complete) completedSteps++;
            if (step2Complete) completedSteps++;
            if (step3Complete) completedSteps++;
            if (step4Complete) completedSteps++;
            if (step5Complete) completedSteps++;

            float progress = completedSteps / 5f;
            Rect progressRect = EditorGUILayout.GetControlRect(false, 25);
            EditorGUI.ProgressBar(progressRect, progress, $"{completedSteps}/5 Steps Complete");

            EditorGUILayout.Space(5);

            // Status indicators
            EditorGUILayout.BeginHorizontal();
            DrawStatusIndicator("Sprites", step1Complete);
            DrawStatusIndicator("Config", step2Complete);
            DrawStatusIndicator("Atlases", step3Complete);
            DrawStatusIndicator("Assignment", step4Complete);
            DrawStatusIndicator("Validation", step5Complete);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawStatusIndicator(string label, bool complete)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(90));

            GUIStyle statusStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = complete ? new Color(0.2f, 0.8f, 0.2f) : Color.gray }
            };

            EditorGUILayout.LabelField(complete ? "✓" : "○", statusStyle, GUILayout.Height(20));
            EditorGUILayout.LabelField(label, EditorStyles.centeredGreyMiniLabel);

            EditorGUILayout.EndVertical();
        }

        private void DrawStep1_ValidateSprites()
        {
            DrawStepHeader("Step 1: Validate Sprite Files", ref expandedStep1, step1Complete);

            if (expandedStep1)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.HelpBox(
                    "Ensure all sprite files are imported with correct settings (PPU, compression, etc.)",
                    MessageType.Info
                );

                EditorGUILayout.Space(5);

                // Display sprite counts
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Raw Ingredients: {rawSpriteCount}/7", EditorStyles.label);
                EditorGUILayout.LabelField($"Cooked Ingredients: {cookedSpriteCount}/6", EditorStyles.label);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"Fillers: {fillerSpriteCount}/5", EditorStyles.label);
                EditorGUILayout.LabelField($"Specials: {specialSpriteCount}/3", EditorStyles.label);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(10);

                // Action buttons
                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button("Reimport All Sprites", GUILayout.Height(30)))
                {
                    SpriteImportMenu.ReimportAllTileSprites();
                    RefreshStatus();
                }

                if (GUILayout.Button("Validate Settings", GUILayout.Height(30)))
                {
                    SpriteImportMenu.ValidateSpriteSettings();
                    RefreshStatus();
                }

                EditorGUILayout.EndHorizontal();

                // Generate missing specials
                if (specialSpriteCount < 3)
                {
                    EditorGUILayout.Space(5);
                    EditorGUILayout.HelpBox(
                        $"Missing {3 - specialSpriteCount} special sprite(s). Generate placeholders?",
                        MessageType.Warning
                    );

                    if (GUILayout.Button("Generate Placeholder Specials", GUILayout.Height(25)))
                    {
                        CreatePlaceholderSpecials.GeneratePlaceholders();
                        RefreshStatus();
                    }
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawStep2_CreateTileSpriteConfig()
        {
            DrawStepHeader("Step 2: Create Tile Sprite Config", ref expandedStep2, step2Complete);

            if (expandedStep2)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.HelpBox(
                    "Create the ScriptableObject that maps tile types to their sprite references.",
                    MessageType.Info
                );

                EditorGUILayout.Space(5);

                if (spriteConfig != null)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField("Config Asset:", EditorStyles.boldLabel, GUILayout.Width(100));
                    EditorGUILayout.ObjectField(spriteConfig, typeof(SO_TileSpriteConfig), false);
                    EditorGUILayout.EndHorizontal();

                    if (GUILayout.Button("Ping Asset in Project", GUILayout.Height(25)))
                    {
                        EditorGUIUtility.PingObject(spriteConfig);
                        Selection.activeObject = spriteConfig;
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "No TileSpriteConfig found. Click below to create one.",
                        MessageType.Warning
                    );

                    if (GUILayout.Button("Create Tile Sprite Config", GUILayout.Height(30)))
                    {
                        CreateTileSpriteConfigAsset();
                        RefreshStatus();
                    }
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawStep3_CreateSpriteAtlases()
        {
            DrawStepHeader("Step 3: Create Sprite Atlases", ref expandedStep3, step3Complete);

            if (expandedStep3)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.HelpBox(
                    "Create two sprite atlases: Marche (raw) and Cuisine (cooked + fillers + specials).\n" +
                    "Atlases reduce draw calls and improve performance on budget devices.",
                    MessageType.Info
                );

                EditorGUILayout.Space(5);

                // Display atlas status
                EditorGUILayout.BeginHorizontal();
                DrawAtlasStatus("Marche Atlas", marcheAtlas);
                DrawAtlasStatus("Cuisine Atlas", cuisineAtlas);
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(10);

                // Action buttons
                if (GUILayout.Button("Create/Update Sprite Atlases", GUILayout.Height(30)))
                {
                    CreateSpriteAtlases.CreateAllAtlases();
                    RefreshStatus();
                }

                EditorGUILayout.BeginHorizontal();

                if (GUILayout.Button("Pack Atlases", GUILayout.Height(25)))
                {
                    CreateSpriteAtlases.PackAtlases();
                }

                if (GUILayout.Button("Validate Atlases", GUILayout.Height(25)))
                {
                    CreateSpriteAtlases.ValidateAtlases();
                    RefreshStatus();
                }

                EditorGUILayout.EndHorizontal();

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawStep4_AssignSpritesToConfig()
        {
            DrawStepHeader("Step 4: Assign Sprites to Config", ref expandedStep4, step4Complete);

            if (expandedStep4)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.HelpBox(
                    "Automatically assign all sprite references to the TileSpriteConfig.\n" +
                    "This step matches sprite files by naming convention.",
                    MessageType.Info
                );

                EditorGUILayout.Space(5);

                if (spriteConfig == null)
                {
                    EditorGUILayout.HelpBox(
                        "Complete Step 2 first to create the TileSpriteConfig.",
                        MessageType.Warning
                    );
                }
                else
                {
                    if (GUILayout.Button("Auto-Assign All Sprites", GUILayout.Height(30)))
                    {
                        AutoAssignSpritesToConfig();
                        RefreshStatus();
                    }

                    EditorGUILayout.Space(5);

                    if (GUILayout.Button("Open Config for Manual Assignment", GUILayout.Height(25)))
                    {
                        Selection.activeObject = spriteConfig;
                        EditorGUIUtility.PingObject(spriteConfig);
                    }
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawStep5_FinalValidation()
        {
            DrawStepHeader("Step 5: Final Validation", ref expandedStep5, step5Complete);

            if (expandedStep5)
            {
                EditorGUILayout.BeginVertical("box");

                EditorGUILayout.HelpBox(
                    "Run final validation to ensure all sprites are properly configured and referenced.",
                    MessageType.Info
                );

                EditorGUILayout.Space(10);

                if (GUILayout.Button("Run Full Validation", GUILayout.Height(30)))
                {
                    RunFullValidation();
                }

                if (step5Complete)
                {
                    EditorGUILayout.Space(10);
                    EditorGUILayout.HelpBox(
                        "✓ All sprite setup steps are complete!\n\n" +
                        "You can now use the sprite system in your game.",
                        MessageType.Info
                    );
                }

                EditorGUILayout.EndVertical();
            }
        }

        private void DrawStepHeader(string title, ref bool expanded, bool complete)
        {
            EditorGUILayout.Space(5);

            Rect headerRect = EditorGUILayout.GetControlRect(false, 30);

            // Background color
            Color bgColor = complete ? new Color(0.2f, 0.6f, 0.2f, 0.3f) : new Color(0.3f, 0.3f, 0.3f, 0.3f);
            EditorGUI.DrawRect(headerRect, bgColor);

            // Foldout arrow
            Rect foldoutRect = new Rect(headerRect.x + 5, headerRect.y + 5, 20, 20);
            expanded = EditorGUI.Foldout(foldoutRect, expanded, GUIContent.none, true);

            // Status icon
            Rect iconRect = new Rect(headerRect.x + 30, headerRect.y + 5, 20, 20);
            GUIStyle iconStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16,
                normal = { textColor = complete ? new Color(0.2f, 0.8f, 0.2f) : Color.gray }
            };
            GUI.Label(iconRect, complete ? "✓" : "○", iconStyle);

            // Title
            Rect titleRect = new Rect(headerRect.x + 60, headerRect.y + 5, headerRect.width - 60, 20);
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            GUI.Label(titleRect, title, titleStyle);
        }

        private void DrawAtlasStatus(string name, SpriteAtlas atlas)
        {
            EditorGUILayout.BeginVertical("box", GUILayout.ExpandWidth(true));

            GUIStyle statusStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                normal = { textColor = atlas != null ? new Color(0.2f, 0.8f, 0.2f) : Color.red }
            };

            EditorGUILayout.LabelField(atlas != null ? "✓" : "✗", statusStyle, GUILayout.Height(20));
            EditorGUILayout.LabelField(name, EditorStyles.centeredGreyMiniLabel);

            if (atlas != null)
            {
                EditorGUILayout.LabelField($"{atlas.spriteCount} sprites", EditorStyles.centeredGreyMiniLabel);
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawFooter()
        {
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Refresh Status", GUILayout.Height(35)))
            {
                RefreshStatus();
            }

            GUI.enabled = step1Complete && step2Complete && step3Complete && step4Complete;
            if (GUILayout.Button("Complete Setup", GUILayout.Height(35)))
            {
                CompleteSetup();
            }
            GUI.enabled = true;

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void RefreshStatus()
        {
            // Count sprites in each category
            rawSpriteCount = CountSpritesInFolder("Assets/_Project/Sprites/Tiles/Ingredients/Raw");
            cookedSpriteCount = CountSpritesInFolder("Assets/_Project/Sprites/Tiles/Ingredients/Cooked");
            fillerSpriteCount = CountSpritesInFolder("Assets/_Project/Sprites/Tiles/Fillers");
            specialSpriteCount = CountSpritesInFolder("Assets/_Project/Sprites/Tiles/Specials");

            // Step 1: Check sprite files
            step1Complete = rawSpriteCount >= 7 && cookedSpriteCount >= 6 && fillerSpriteCount >= 5 && specialSpriteCount >= 1;

            // Step 2: Check sprite config
            spriteConfig = FindTileSpriteConfig();
            step2Complete = spriteConfig != null;

            // Step 3: Check atlases
            marcheAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>("Assets/_Project/SpriteAtlases/MarcheAtlas.spriteatlas");
            cuisineAtlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>("Assets/_Project/SpriteAtlases/CuisineAtlas.spriteatlas");
            step3Complete = marcheAtlas != null && cuisineAtlas != null;

            // Step 4: Check if sprites are assigned (basic check)
            step4Complete = step2Complete && spriteConfig != null && IsSpriteConfigPopulated();

            // Step 5: All previous steps complete
            step5Complete = step1Complete && step2Complete && step3Complete && step4Complete;

            Repaint();
        }

        private int CountSpritesInFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath))
                return 0;

            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
            return guids.Length;
        }

        private SO_TileSpriteConfig FindTileSpriteConfig()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<SO_TileSpriteConfig>(path);
            }
            return null;
        }

        private bool IsSpriteConfigPopulated()
        {
            if (spriteConfig == null)
                return false;

            // Check if at least some sprites are assigned
            Sprite testSprite = spriteConfig.GetSprite("Tomate_Raw");
            return testSprite != null;
        }

        private void CreateTileSpriteConfigAsset()
        {
            string assetPath = "Assets/_Project/ScriptableObjects/TileSpriteConfig.asset";

            // Ensure directory exists
            string directory = Path.GetDirectoryName(assetPath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            // Create the asset
            SO_TileSpriteConfig config = ScriptableObject.CreateInstance<SO_TileSpriteConfig>();
            AssetDatabase.CreateAsset(config, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            spriteConfig = config;

            Debug.Log($"[SpriteSetupWizard] Created TileSpriteConfig at {assetPath}");
            EditorUtility.DisplayDialog("Success",
                "Tile Sprite Config created successfully!\n\nLocation: " + assetPath,
                "OK");

            EditorGUIUtility.PingObject(config);
        }

        private void AutoAssignSpritesToConfig()
        {
            if (spriteConfig == null)
            {
                Debug.LogError("[SpriteSetupWizard] No TileSpriteConfig found!");
                return;
            }

            // Use SerializedObject for proper undo support
            SerializedObject so = new SerializedObject(spriteConfig);

            int assignedCount = 0;

            // Assign raw ingredients
            assignedCount += AssignSprite(so, "tomateRaw", "Ingredient_Tomate_Raw", "Tomate", Color.red);
            assignedCount += AssignSprite(so, "oignonRaw", "Ingredient_Oignon_Raw", "Oignon", new Color(0.8f, 0.6f, 0.4f));
            assignedCount += AssignSprite(so, "ailRaw", "Ingredient_Ail_Raw", "Ail", Color.white);
            assignedCount += AssignSprite(so, "poissonRaw", "Ingredient_Poisson_Raw", "Poisson", new Color(0.7f, 0.85f, 0.9f));
            assignedCount += AssignSprite(so, "viandeRaw", "Ingredient_Viande_Raw", "Viande", new Color(0.7f, 0.3f, 0.3f));
            assignedCount += AssignSprite(so, "bananePlantainRaw", "Ingredient_BananePlantain_Raw", "Banane Plantain", Color.yellow);
            assignedCount += AssignSprite(so, "attiekeRaw", "Ingredient_Attieke_Raw", "Attieke", new Color(0.95f, 0.95f, 0.8f));

            // Assign cooked ingredients
            assignedCount += AssignSprite(so, "tomateCooked", "Ingredient_Tomate_Cooked", "Tomate Cuite", new Color(0.8f, 0.2f, 0.2f));
            assignedCount += AssignSprite(so, "oignonCooked", "Ingredient_Oignon_Cooked", "Oignon Cuit", new Color(0.6f, 0.4f, 0.2f));
            assignedCount += AssignSprite(so, "ailCooked", "Ingredient_Ail_Cooked", "Ail Cuit", new Color(0.9f, 0.85f, 0.7f));
            assignedCount += AssignSprite(so, "poissonCooked", "Ingredient_Poisson_Cooked", "Poisson Cuit", new Color(0.9f, 0.75f, 0.6f));
            assignedCount += AssignSprite(so, "viandeCooked", "Ingredient_Viande_Cooked", "Viande Cuite", new Color(0.5f, 0.3f, 0.2f));
            assignedCount += AssignSprite(so, "bananePlantainCooked", "Ingredient_BananePlantain_Cooked", "Banane Plantain Cuite", new Color(0.8f, 0.6f, 0.2f));

            // Assign fillers
            assignedCount += AssignSprite(so, "charbon", "Filler_Charbon", "Charbon", Color.black);
            assignedCount += AssignSprite(so, "maggi", "Filler_Maggi", "Maggi", new Color(1f, 0.8f, 0f));
            assignedCount += AssignSprite(so, "piment", "Filler_Piment", "Piment", Color.red);
            assignedCount += AssignSprite(so, "eau", "Filler_Eau", "Eau", Color.cyan);
            assignedCount += AssignSprite(so, "ustensile", "Filler_Ustensile", "Ustensile", Color.gray);

            // Assign specials
            assignedCount += AssignSprite(so, "elan", "Special_Elan", "Elan", Color.green);
            assignedCount += AssignSprite(so, "tornade", "Special_Tornade", "Tornade", new Color(0.6f, 0.3f, 0.7f));
            assignedCount += AssignSprite(so, "explosion", "Special_Explosion", "Explosion", new Color(1f, 0.5f, 0f));

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(spriteConfig);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SpriteSetupWizard] Auto-assigned {assignedCount} sprites to config");
            EditorUtility.DisplayDialog("Success",
                $"Auto-assigned {assignedCount} sprite references!\n\nCheck the TileSpriteConfig asset for details.",
                "OK");
        }

        private int AssignSprite(SerializedObject so, string fieldName, string spriteFileName, string displayName, Color fallbackColor)
        {
            // Find sprite by file name
            string[] guids = AssetDatabase.FindAssets($"{spriteFileName} t:Sprite", new[] { "Assets/_Project/Sprites/Tiles" });

            if (guids.Length == 0)
            {
                Debug.LogWarning($"[SpriteSetupWizard] Sprite not found: {spriteFileName}");
                return 0;
            }

            string spritePath = AssetDatabase.GUIDToAssetPath(guids[0]);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

            if (sprite == null)
            {
                Debug.LogWarning($"[SpriteSetupWizard] Could not load sprite at: {spritePath}");
                return 0;
            }

            // Find the serialized property (nested in TileSpriteData)
            SerializedProperty tileProp = so.FindProperty(fieldName);
            if (tileProp == null)
            {
                Debug.LogWarning($"[SpriteSetupWizard] Property not found: {fieldName}");
                return 0;
            }

            // Set sprite, displayName, and fallbackColor
            tileProp.FindPropertyRelative("sprite").objectReferenceValue = sprite;
            tileProp.FindPropertyRelative("displayName").stringValue = displayName;
            tileProp.FindPropertyRelative("fallbackColor").colorValue = fallbackColor;
            tileProp.FindPropertyRelative("pixelsPerUnit").floatValue = 32f;

            return 1;
        }

        private void RunFullValidation()
        {
            RefreshStatus();

            string report = "=== FULL SPRITE SETUP VALIDATION ===\n\n";

            // Step 1: Sprite files
            report += "STEP 1 - Sprite Files:\n";
            report += $"  {(rawSpriteCount >= 7 ? "✓" : "✗")} Raw Ingredients: {rawSpriteCount}/7\n";
            report += $"  {(cookedSpriteCount >= 6 ? "✓" : "✗")} Cooked Ingredients: {cookedSpriteCount}/6\n";
            report += $"  {(fillerSpriteCount >= 5 ? "✓" : "✗")} Fillers: {fillerSpriteCount}/5\n";
            report += $"  {(specialSpriteCount >= 1 ? "✓" : "✗")} Specials: {specialSpriteCount}/3\n";
            report += $"  Overall: {(step1Complete ? "✓ PASS" : "✗ FAIL")}\n\n";

            // Step 2: Sprite config
            report += "STEP 2 - Tile Sprite Config:\n";
            report += $"  {(spriteConfig != null ? "✓" : "✗")} Config asset exists\n";
            report += $"  Overall: {(step2Complete ? "✓ PASS" : "✗ FAIL")}\n\n";

            // Step 3: Sprite atlases
            report += "STEP 3 - Sprite Atlases:\n";
            report += $"  {(marcheAtlas != null ? "✓" : "✗")} Marche Atlas";
            if (marcheAtlas != null) report += $" ({marcheAtlas.spriteCount} sprites)";
            report += "\n";
            report += $"  {(cuisineAtlas != null ? "✓" : "✗")} Cuisine Atlas";
            if (cuisineAtlas != null) report += $" ({cuisineAtlas.spriteCount} sprites)";
            report += "\n";
            report += $"  Overall: {(step3Complete ? "✓ PASS" : "✗ FAIL")}\n\n";

            // Step 4: Sprite assignment
            report += "STEP 4 - Sprite Assignment:\n";
            report += $"  {(step4Complete ? "✓" : "✗")} Sprites assigned to config\n";
            report += $"  Overall: {(step4Complete ? "✓ PASS" : "✗ FAIL")}\n\n";

            // Final result
            report += "=================================\n";
            if (step5Complete)
            {
                report += "✓✓✓ ALL STEPS COMPLETE ✓✓✓\n";
                report += "The sprite system is ready to use!";
            }
            else
            {
                report += "✗ SETUP INCOMPLETE\n";
                report += "Complete the failed steps above.";
            }

            Debug.Log(report);
            EditorUtility.DisplayDialog("Sprite Setup Validation", report, "OK");
        }

        private void CompleteSetup()
        {
            RunFullValidation();

            if (step5Complete)
            {
                bool openReadme = EditorUtility.DisplayDialog(
                    "Setup Complete!",
                    "Sprite setup is complete!\n\n" +
                    "All sprites are configured and ready to use in Mamie Cuisine.\n\n" +
                    "Would you like to open the Sprite Atlas README for additional information?",
                    "Yes, Open README",
                    "No, I'm Good"
                );

                if (openReadme)
                {
                    string readmePath = "Assets/_Project/SpriteAtlases/README_SpriteAtlas.md";
                    Object readme = AssetDatabase.LoadAssetAtPath<Object>(readmePath);
                    if (readme != null)
                    {
                        AssetDatabase.OpenAsset(readme);
                    }
                }
            }
        }
    }
}
