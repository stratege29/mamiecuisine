using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Custom Unity EditorWindow for level design, simulation, and balance analysis.
    /// Opens via: Mamie Cuisine > Level Editor
    /// </summary>
    public class LevelEditorWindow : EditorWindow
    {
        private const int KITCHEN_ROWS = GameConstants.KITCHEN_ROWS;
        private const int KITCHEN_COLS = GameConstants.KITCHEN_COLS;
        private const float KITCHEN_INGREDIENT_RARITY = GameConstants.KITCHEN_INGREDIENT_RARITY;

        [MenuItem("Mamie Cuisine/Level Editor")]
        public static void ShowWindow()
        {
            LevelEditorWindow window = GetWindow<LevelEditorWindow>("Level Editor");
            window.minSize = new Vector2(600, 500);
        }

        private SO_LevelConfig currentLevel;
        private int selectedTab = 0;
        private readonly string[] tabNames = { "Design", "Simulate", "Balance", "Export" };

        // Simulation tab
        private LevelSimulator simulator = new LevelSimulator();
        private SimulationResult lastSimResult;
        private int simTrials = 100;
        private AIStrategy simStrategy = AIStrategy.Greedy;
        private Vector2 simScrollPos;
        private Dictionary<string, SimulationResult> allLevelsResults;

        // Balance tab
        private Vector2 balanceScrollPos;
        private int balanceRangeStart = 1;
        private int balanceRangeEnd = 50;

        // Export tab
        private int batchStartLevel = 1;
        private int batchEndLevel = 10;
        private float batchBaseBudget = 150f;
        private float batchBudgetIncrement = 10f;
        private float batchBaseDecay = 1f;
        private float batchDecayIncrement = 0.05f;

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            selectedTab = GUILayout.Toolbar(selectedTab, tabNames, GUILayout.Height(30));
            EditorGUILayout.Space(10);

            switch (selectedTab)
            {
                case 0:
                    DrawDesignTab();
                    break;
                case 1:
                    DrawSimulateTab();
                    break;
                case 2:
                    DrawBalanceTab();
                    break;
                case 3:
                    DrawExportTab();
                    break;
            }
        }

        #region Design Tab

        private void DrawDesignTab()
        {
            EditorGUILayout.LabelField("Level Configuration", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            SO_LevelConfig newLevel = (SO_LevelConfig)EditorGUILayout.ObjectField(
                "Level Config",
                currentLevel,
                typeof(SO_LevelConfig),
                false
            );

            if (newLevel != currentLevel)
            {
                currentLevel = newLevel;
                GUI.FocusControl(null);
            }

            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New Level", GUILayout.Height(25)))
            {
                CreateNewLevel();
            }
            EditorGUI.BeginDisabledGroup(currentLevel == null);
            if (GUILayout.Button("Duplicate Level", GUILayout.Height(25)))
            {
                DuplicateLevel();
            }
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            if (currentLevel == null)
            {
                EditorGUILayout.HelpBox("Select or create a level config to begin editing.", MessageType.Info);
                return;
            }

            // Edit level fields
            EditorGUI.BeginChangeCheck();

            EditorGUILayout.LabelField("Level Identity", EditorStyles.boldLabel);
            currentLevel.levelNumber = EditorGUILayout.IntField("Level Number", currentLevel.levelNumber);
            currentLevel.dish = (SO_DishData)EditorGUILayout.ObjectField("Dish", currentLevel.dish, typeof(SO_DishData), false);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Market Phase", EditorStyles.boldLabel);
            currentLevel.marketBudget = EditorGUILayout.Slider("Market Budget", currentLevel.marketBudget, 100f, 500f);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Kitchen Phase", EditorStyles.boldLabel);
            currentLevel.targetDishes = EditorGUILayout.IntSlider("Target Dishes", currentLevel.targetDishes, 1, 15);
            currentLevel.fireStartValue = EditorGUILayout.Slider("Fire Start Value", currentLevel.fireStartValue, 20f, 100f);
            currentLevel.fireDecayMultiplier = EditorGUILayout.Slider("Fire Decay Multiplier", currentLevel.fireDecayMultiplier, 0.5f, 3f);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Star Thresholds (0 = use defaults)", EditorStyles.boldLabel);
            currentLevel.star1Threshold = EditorGUILayout.IntField("1 Star Threshold", currentLevel.star1Threshold);
            currentLevel.star2Threshold = EditorGUILayout.IntField("2 Star Threshold", currentLevel.star2Threshold);
            currentLevel.star3Threshold = EditorGUILayout.IntField("3 Star Threshold", currentLevel.star3Threshold);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Mamie Challenge", EditorStyles.boldLabel);
            currentLevel.skipMamieChallenge = EditorGUILayout.Toggle("Skip Mamie Challenge", currentLevel.skipMamieChallenge);
            if (!currentLevel.skipMamieChallenge)
            {
                currentLevel.mamie = (SO_MamieData)EditorGUILayout.ObjectField("Mamie", currentLevel.mamie, typeof(SO_MamieData), false);
                currentLevel.mamieConstraintType = (MamieConstraintType)EditorGUILayout.EnumPopup("Constraint Type", currentLevel.mamieConstraintType);

                if (currentLevel.mamieConstraintType == MamieConstraintType.SansMaggi)
                {
                    currentLevel.mamieObstacleCount = EditorGUILayout.IntField("Obstacle Count", currentLevel.mamieObstacleCount);
                }
                else if (currentLevel.mamieConstraintType == MamieConstraintType.CommandeSpeciale)
                {
                    currentLevel.mamieMoveLimit = EditorGUILayout.IntField("Move Limit", currentLevel.mamieMoveLimit);
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(currentLevel);
            }

            EditorGUILayout.Space(10);
            DrawGridPreview();
        }

        private void DrawGridPreview()
        {
            EditorGUILayout.LabelField("Kitchen Grid Preview", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                $"Grid: {KITCHEN_COLS}x{KITCHEN_ROWS} | Ingredients: ~{KITCHEN_INGREDIENT_RARITY * 100:F0}% | Fillers: ~{(1 - KITCHEN_INGREDIENT_RARITY) * 100:F0}%",
                MessageType.None
            );

            GUILayout.Space(5);
            Rect rect = GUILayoutUtility.GetRect(300, 200);
            float cellSize = Mathf.Min(rect.width / KITCHEN_COLS, rect.height / KITCHEN_ROWS);

            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    Rect cellRect = new Rect(
                        rect.x + c * cellSize,
                        rect.y + r * cellSize,
                        cellSize - 2,
                        cellSize - 2
                    );

                    // Color: ingredients green, fillers gray
                    Color color = (r + c) % 5 == 0 ? new Color(0.3f, 0.8f, 0.3f) : new Color(0.6f, 0.6f, 0.6f);
                    EditorGUI.DrawRect(cellRect, color);
                }
            }
        }

        private void CreateNewLevel()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create New Level Config",
                "Level_New",
                "asset",
                "Enter a name for the new level"
            );

            if (string.IsNullOrEmpty(path)) return;

            SO_LevelConfig newLevel = CreateInstance<SO_LevelConfig>();
            newLevel.levelNumber = 1;
            newLevel.marketBudget = 150f;
            newLevel.targetDishes = 5;
            newLevel.fireStartValue = 50f;
            newLevel.fireDecayMultiplier = 1f;

            AssetDatabase.CreateAsset(newLevel, path);
            AssetDatabase.SaveAssets();

            currentLevel = newLevel;
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = newLevel;
        }

        private void DuplicateLevel()
        {
            if (currentLevel == null) return;

            string path = AssetDatabase.GetAssetPath(currentLevel);
            string newPath = AssetDatabase.GenerateUniqueAssetPath(path);

            AssetDatabase.CopyAsset(path, newPath);
            SO_LevelConfig duplicated = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(newPath);
            duplicated.levelNumber = currentLevel.levelNumber + 1;

            EditorUtility.SetDirty(duplicated);
            AssetDatabase.SaveAssets();

            currentLevel = duplicated;
            Selection.activeObject = duplicated;
        }

        #endregion

        #region Simulate Tab

        private void DrawSimulateTab()
        {
            EditorGUILayout.LabelField("Level Simulation", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            if (currentLevel == null)
            {
                EditorGUILayout.HelpBox("Select a level in the Design tab to simulate.", MessageType.Warning);
                return;
            }

            simTrials = EditorGUILayout.IntField("Number of Trials", simTrials);
            simStrategy = (AIStrategy)EditorGUILayout.EnumPopup("AI Strategy", simStrategy);

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Run Simulation", GUILayout.Height(30)))
            {
                RunSimulation();
            }

            EditorGUILayout.Space(10);

            if (lastSimResult != null && lastSimResult.TotalRuns > 0)
            {
                DrawSimulationResults(lastSimResult);
            }

            EditorGUILayout.Space(20);

            if (GUILayout.Button("Simulate All Levels", GUILayout.Height(30)))
            {
                SimulateAllLevels();
            }

            if (allLevelsResults != null && allLevelsResults.Count > 0)
            {
                EditorGUILayout.Space(10);
                DrawAllLevelsResults();
            }
        }

        private void RunSimulation()
        {
            EditorUtility.DisplayProgressBar("Simulating Level", $"Running {simTrials} trials...", 0f);
            lastSimResult = simulator.RunSimulation(currentLevel, simTrials, simStrategy);
            EditorUtility.ClearProgressBar();
        }

        private void DrawSimulationResults(SimulationResult result)
        {
            EditorGUILayout.LabelField("Simulation Results", EditorStyles.boldLabel);

            float winRate = result.WinRate * 100f;
            Color winRateColor = GetWinRateColor(winRate);

            GUIStyle winRateStyle = new GUIStyle(EditorStyles.boldLabel);
            winRateStyle.normal.textColor = winRateColor;

            EditorGUILayout.LabelField($"Win Rate: {winRate:F1}%", winRateStyle);
            EditorGUILayout.LabelField($"Wins: {result.Wins} / {result.TotalRuns}");
            EditorGUILayout.LabelField($"Avg Score: {result.AvgScore:F0}");
            EditorGUILayout.LabelField($"Score Range: {result.MinScore} - {result.MaxScore}");
            EditorGUILayout.LabelField($"Avg Fire: {result.AvgFireValue:F1}");

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Star Distribution", EditorStyles.boldLabel);
            DrawStarDistributionChart(result.StarDistribution, result.TotalRuns);
        }

        private Color GetWinRateColor(float winRate)
        {
            if (winRate >= 40f && winRate <= 70f) return Color.green;
            if (winRate >= 20f && winRate < 40f || winRate > 70f && winRate <= 90f) return new Color(1f, 0.8f, 0f); // Yellow
            return Color.red;
        }

        private void DrawStarDistributionChart(int[] distribution, int total)
        {
            string[] labels = { "0 Star", "1 Star", "2 Star", "3 Star" };
            Color[] colors = {
                new Color(0.8f, 0.3f, 0.3f),
                new Color(0.8f, 0.6f, 0.3f),
                new Color(0.6f, 0.8f, 0.4f),
                new Color(0.3f, 0.8f, 0.3f)
            };

            for (int i = 0; i < distribution.Length; i++)
            {
                float percentage = total > 0 ? (float)distribution[i] / total : 0f;
                Rect rect = GUILayoutUtility.GetRect(200, 20);

                EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width * percentage, rect.height), colors[i]);
                EditorGUI.LabelField(rect, $"{labels[i]}: {distribution[i]} ({percentage * 100:F1}%)");
            }
        }

        private void SimulateAllLevels()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            allLevelsResults = new Dictionary<string, SimulationResult>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                SO_LevelConfig level = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);

                if (level != null && level.dish != null)
                {
                    EditorUtility.DisplayProgressBar(
                        "Simulating All Levels",
                        $"Level {level.levelNumber} ({i + 1}/{guids.Length})",
                        (float)i / guids.Length
                    );

                    SimulationResult result = simulator.RunSimulation(level, 50, AIStrategy.Greedy);
                    allLevelsResults[level.name] = result;
                }
            }

            EditorUtility.ClearProgressBar();
        }

        private void DrawAllLevelsResults()
        {
            EditorGUILayout.LabelField("All Levels Summary", EditorStyles.boldLabel);
            simScrollPos = EditorGUILayout.BeginScrollView(simScrollPos, GUILayout.Height(300));

            foreach (var kvp in allLevelsResults.OrderBy(x => x.Key))
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(kvp.Key, GUILayout.Width(150));

                float winRate = kvp.Value.WinRate * 100f;
                GUIStyle style = new GUIStyle(EditorStyles.label);
                style.normal.textColor = GetWinRateColor(winRate);

                EditorGUILayout.LabelField($"Win: {winRate:F1}%", style, GUILayout.Width(80));
                EditorGUILayout.LabelField($"Avg Score: {kvp.Value.AvgScore:F0}", GUILayout.Width(120));
                EditorGUILayout.LabelField($"Avg Fire: {kvp.Value.AvgFireValue:F1}", GUILayout.Width(100));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        #endregion

        #region Balance Tab

        private void DrawBalanceTab()
        {
            EditorGUILayout.LabelField("Economy Balance Analysis", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            balanceRangeStart = EditorGUILayout.IntField("Start Level", balanceRangeStart);
            balanceRangeEnd = EditorGUILayout.IntField("End Level", balanceRangeEnd);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Calculate Cauris Flow", GUILayout.Height(25)))
            {
                // Trigger recalculation
                Repaint();
            }

            EditorGUILayout.Space(10);

            DrawCaurisFlowTable();

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Export CSV", GUILayout.Height(25)))
            {
                ExportCaurisFlowCSV();
            }
        }

        private void DrawCaurisFlowTable()
        {
            EditorGUILayout.LabelField("Cauris Flow Projection", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Assumptions: 500 starting cauris, 50 per star reward, 50 avg spend per level after level 10",
                MessageType.Info
            );

            balanceScrollPos = EditorGUILayout.BeginScrollView(balanceScrollPos, GUILayout.Height(300));

            int balance = 500; // Starting cauris

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Level", EditorStyles.boldLabel, GUILayout.Width(60));
            EditorGUILayout.LabelField("Earned", EditorStyles.boldLabel, GUILayout.Width(80));
            EditorGUILayout.LabelField("Spent", EditorStyles.boldLabel, GUILayout.Width(80));
            EditorGUILayout.LabelField("Balance", EditorStyles.boldLabel, GUILayout.Width(80));
            EditorGUILayout.LabelField("Status", EditorStyles.boldLabel, GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();

            for (int level = balanceRangeStart; level <= balanceRangeEnd; level++)
            {
                int earned = 50 * 2; // Assume avg 2 stars
                int spent = level > 10 ? 50 : 0;
                balance += earned - spent;

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField($"{level}", GUILayout.Width(60));
                EditorGUILayout.LabelField($"+{earned}", GUILayout.Width(80));
                EditorGUILayout.LabelField($"-{spent}", GUILayout.Width(80));

                GUIStyle balanceStyle = new GUIStyle(EditorStyles.label);
                if (balance < 100)
                    balanceStyle.normal.textColor = Color.red;

                EditorGUILayout.LabelField($"{balance}", balanceStyle, GUILayout.Width(80));

                string status = balance < 100 ? "DANGER" : balance < 200 ? "Low" : "OK";
                Color statusColor = balance < 100 ? Color.red : balance < 200 ? new Color(1f, 0.8f, 0f) : Color.green;
                GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
                statusStyle.normal.textColor = statusColor;
                EditorGUILayout.LabelField(status, statusStyle, GUILayout.Width(100));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void ExportCaurisFlowCSV()
        {
            string path = EditorUtility.SaveFilePanel("Export Cauris Flow", "", "cauris_flow.csv", "csv");
            if (string.IsNullOrEmpty(path)) return;

            using (StreamWriter writer = new StreamWriter(path))
            {
                writer.WriteLine("Level,Earned,Spent,Balance,Status");

                int balance = 500;
                for (int level = balanceRangeStart; level <= balanceRangeEnd; level++)
                {
                    int earned = 50 * 2;
                    int spent = level > 10 ? 50 : 0;
                    balance += earned - spent;
                    string status = balance < 100 ? "DANGER" : balance < 200 ? "Low" : "OK";

                    writer.WriteLine($"{level},{earned},{spent},{balance},{status}");
                }
            }

            EditorUtility.DisplayDialog("Export Complete", $"Cauris flow exported to:\n{path}", "OK");
        }

        #endregion

        #region Export Tab

        private void DrawExportTab()
        {
            EditorGUILayout.LabelField("Import / Export", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            if (currentLevel != null)
            {
                if (GUILayout.Button("Export to JSON", GUILayout.Height(25)))
                {
                    ExportLevelToJSON();
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Select a level in the Design tab to export.", MessageType.Info);
            }

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Import from JSON", GUILayout.Height(25)))
            {
                ImportLevelFromJSON();
            }

            EditorGUILayout.Space(20);
            EditorGUILayout.LabelField("Batch Generate Levels", EditorStyles.boldLabel);

            batchStartLevel = EditorGUILayout.IntField("Start Level", batchStartLevel);
            batchEndLevel = EditorGUILayout.IntField("End Level", batchEndLevel);
            batchBaseBudget = EditorGUILayout.FloatField("Base Budget", batchBaseBudget);
            batchBudgetIncrement = EditorGUILayout.FloatField("Budget Increment", batchBudgetIncrement);
            batchBaseDecay = EditorGUILayout.FloatField("Base Decay", batchBaseDecay);
            batchDecayIncrement = EditorGUILayout.FloatField("Decay Increment", batchDecayIncrement);

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Generate Levels", GUILayout.Height(30)))
            {
                BatchGenerateLevels();
            }
        }

        private void ExportLevelToJSON()
        {
            string json = JsonUtility.ToJson(currentLevel, true);
            string path = EditorUtility.SaveFilePanel("Export Level to JSON", "", $"{currentLevel.name}.json", "json");

            if (string.IsNullOrEmpty(path)) return;

            File.WriteAllText(path, json);
            EditorUtility.DisplayDialog("Export Complete", $"Level exported to:\n{path}", "OK");
        }

        private void ImportLevelFromJSON()
        {
            string path = EditorUtility.OpenFilePanel("Import Level from JSON", "", "json");
            if (string.IsNullOrEmpty(path)) return;

            string json = File.ReadAllText(path);
            SO_LevelConfig imported = CreateInstance<SO_LevelConfig>();
            JsonUtility.FromJsonOverwrite(json, imported);

            string assetPath = EditorUtility.SaveFilePanelInProject(
                "Save Imported Level",
                "Level_Imported",
                "asset",
                "Enter a name for the imported level"
            );

            if (string.IsNullOrEmpty(assetPath)) return;

            AssetDatabase.CreateAsset(imported, assetPath);
            AssetDatabase.SaveAssets();

            currentLevel = imported;
            Selection.activeObject = imported;
            EditorUtility.DisplayDialog("Import Complete", $"Level imported and saved to:\n{assetPath}", "OK");
        }

        private void BatchGenerateLevels()
        {
            if (batchStartLevel > batchEndLevel)
            {
                EditorUtility.DisplayDialog("Invalid Range", "Start level must be <= end level.", "OK");
                return;
            }

            int count = batchEndLevel - batchStartLevel + 1;
            if (!EditorUtility.DisplayDialog(
                "Batch Generate",
                $"Generate {count} level configs?",
                "Yes", "Cancel"))
            {
                return;
            }

            string[] dishGuids = AssetDatabase.FindAssets("t:SO_DishData");
            List<SO_DishData> dishes = new List<SO_DishData>();
            foreach (string guid in dishGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                SO_DishData dish = AssetDatabase.LoadAssetAtPath<SO_DishData>(path);
                if (dish != null) dishes.Add(dish);
            }

            if (dishes.Count == 0)
            {
                EditorUtility.DisplayDialog("No Dishes", "No SO_DishData assets found. Create dishes first.", "OK");
                return;
            }

            for (int i = 0; i < count; i++)
            {
                int levelNum = batchStartLevel + i;
                float budget = batchBaseBudget + i * batchBudgetIncrement;
                float decay = batchBaseDecay + i * batchDecayIncrement;

                SO_LevelConfig level = CreateInstance<SO_LevelConfig>();
                level.levelNumber = levelNum;
                level.marketBudget = budget;
                level.fireDecayMultiplier = decay;
                level.fireStartValue = 50f;
                level.targetDishes = 5 + (i / 5); // Increase target every 5 levels
                level.dish = dishes[i % dishes.Count]; // Cycle through dishes

                string assetPath = $"Assets/_Project/Data/Levels/Level_{levelNum:D3}.asset";
                string directory = Path.GetDirectoryName(assetPath);

                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                AssetDatabase.CreateAsset(level, assetPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Batch Generate Complete",
                $"Generated {count} levels in Assets/_Project/Data/Levels/",
                "OK"
            );
        }

        #endregion
    }
}
