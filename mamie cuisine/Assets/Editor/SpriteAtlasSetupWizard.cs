using UnityEngine;
using UnityEditor;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// One-click wizard to set up sprite atlases for Mamie Cuisine.
    /// Combines creation, population, and validation into a single workflow.
    /// </summary>
    public class SpriteAtlasSetupWizard : EditorWindow
    {
        private Vector2 scrollPosition;
        private bool step1Complete = false;
        private bool step2Complete = false;
        private bool step3Complete = false;

        [MenuItem("Mamie Cuisine/Setup/Sprite Atlas Setup Wizard")]
        public static void ShowWindow()
        {
            SpriteAtlasSetupWizard window = GetWindow<SpriteAtlasSetupWizard>("Atlas Setup Wizard");
            window.minSize = new Vector2(500, 400);
            window.Show();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            // Header
            GUILayout.Space(10);
            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("Mamie Cuisine - Sprite Atlas Setup", headerStyle);
            GUILayout.Space(10);

            EditorGUILayout.HelpBox(
                "This wizard will guide you through setting up sprite atlases for the game.\n\n" +
                "Two atlases will be created:\n" +
                "• MarcheAtlas: Raw ingredients for the Market (7x8 grid)\n" +
                "• CuisineAtlas: Cooked ingredients + fillers + specials for the Kitchen (6x7 grid)",
                MessageType.Info
            );

            GUILayout.Space(10);

            // Step 1: Create Atlases
            DrawStep(
                "Step 1: Create Atlas Assets",
                "Creates empty sprite atlas assets with optimal settings for mobile devices.",
                step1Complete,
                CreateAtlases
            );

            GUILayout.Space(5);

            // Step 2: Populate Atlases
            DrawStep(
                "Step 2: Populate Atlases with Sprites",
                "Loads all sprites from the project and adds them to the appropriate atlases.",
                step2Complete,
                PopulateAtlases,
                !step1Complete
            );

            GUILayout.Space(5);

            // Step 3: Validate
            DrawStep(
                "Step 3: Validate Setup",
                "Verifies that all atlases are correctly populated and ready to use.",
                step3Complete,
                ValidateAtlases,
                !step2Complete
            );

            GUILayout.Space(20);

            // Quick Actions
            EditorGUILayout.LabelField("Quick Actions", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("List Atlas Contents", GUILayout.Height(30)))
            {
                PopulateSpriteAtlases.ListAtlasContents();
            }

            if (GUILayout.Button("Pack Atlases", GUILayout.Height(30)))
            {
                CreateSpriteAtlases.PackAtlases();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Clear All Atlases", GUILayout.Height(30)))
            {
                PopulateSpriteAtlases.ClearAllAtlases();
                step1Complete = false;
                step2Complete = false;
                step3Complete = false;
            }

            if (GUILayout.Button("Open Documentation", GUILayout.Height(30)))
            {
                string docPath = "Assets/Editor/SPRITE_ATLAS_WORKFLOW.md";
                var asset = AssetDatabase.LoadAssetAtPath<Object>(docPath);
                if (asset != null)
                {
                    Selection.activeObject = asset;
                    EditorGUIUtility.PingObject(asset);
                }
                else
                {
                    Debug.LogWarning("Documentation not found at: " + docPath);
                }
            }

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            // One-Click Setup
            EditorGUILayout.HelpBox(
                "First time setup? Click 'Complete Setup' to run all steps automatically.",
                MessageType.None
            );

            GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
            if (GUILayout.Button("Complete Setup (All Steps)", GUILayout.Height(40)))
            {
                CompleteSetup();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(10);

            EditorGUILayout.EndScrollView();
        }

        private void DrawStep(string title, string description, bool completed, System.Action action, bool disabled = false)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();

            // Status icon
            string icon = completed ? "✓" : "○";
            Color iconColor = completed ? new Color(0.3f, 0.8f, 0.3f) : Color.gray;
            GUIStyle iconStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 18,
                normal = { textColor = iconColor }
            };
            GUILayout.Label(icon, iconStyle, GUILayout.Width(30));

            // Title and description
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();

            GUILayout.Space(5);

            // Action button
            EditorGUI.BeginDisabledGroup(disabled);
            if (GUILayout.Button(completed ? "Run Again" : "Run Step", GUILayout.Height(30)))
            {
                action?.Invoke();
            }
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.EndVertical();
        }

        private void CreateAtlases()
        {
            CreateSpriteAtlases.CreateAllAtlases();
            step1Complete = true;
            Repaint();
        }

        private void PopulateAtlases()
        {
            PopulateSpriteAtlases.PopulateAllAtlases();
            step2Complete = true;
            Repaint();
        }

        private void ValidateAtlases()
        {
            CreateSpriteAtlases.ValidateAtlases();
            step3Complete = true;
            Repaint();
        }

        private void CompleteSetup()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Complete Atlas Setup",
                "This will run all three steps:\n\n" +
                "1. Create atlas assets\n" +
                "2. Populate with sprites\n" +
                "3. Validate setup\n\n" +
                "This may take a few moments. Continue?",
                "Yes, Continue",
                "Cancel"
            );

            if (!confirmed)
                return;

            EditorUtility.DisplayProgressBar("Atlas Setup", "Creating atlases...", 0.33f);
            CreateAtlases();

            EditorUtility.DisplayProgressBar("Atlas Setup", "Populating atlases...", 0.66f);
            PopulateAtlases();

            EditorUtility.DisplayProgressBar("Atlas Setup", "Validating setup...", 1.0f);
            ValidateAtlases();

            EditorUtility.ClearProgressBar();

            EditorUtility.DisplayDialog(
                "Setup Complete!",
                "Sprite atlas setup is complete.\n\n" +
                "Your atlases are ready to use in the game.\n" +
                "Check the Console for detailed statistics.",
                "OK"
            );
        }
    }
}
