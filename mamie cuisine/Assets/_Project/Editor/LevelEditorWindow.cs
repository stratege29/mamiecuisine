using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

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

        // TileType values: Ingredient1=0, Ingredient2=1, Ingredient3=2,
        //                  Charbon=10, Maggi=11, Piment=12, Eau=13, Ustensile=14
        private static readonly int[] TILE_TYPE_VALUES = { 0, 1, 2, 10, 11, 12, 13, 14 };
        private static readonly string[] TILE_TYPE_NAMES = { "Ingr1", "Ingr2", "Ingr3", "Charbon", "Maggi", "Piment", "Eau", "Ustensile" };
        private static readonly Color[] TILE_TYPE_COLORS =
        {
            new Color(0.25f, 0.75f, 0.25f),  // Ingredient1 - green
            new Color(0.20f, 0.55f, 0.90f),  // Ingredient2 - blue
            new Color(0.85f, 0.70f, 0.10f),  // Ingredient3 - yellow
            new Color(0.25f, 0.25f, 0.25f),  // Charbon     - dark gray
            new Color(0.90f, 0.50f, 0.15f),  // Maggi       - orange
            new Color(0.85f, 0.20f, 0.20f),  // Piment      - red
            new Color(0.35f, 0.75f, 0.90f),  // Eau         - light blue
            new Color(0.65f, 0.45f, 0.25f),  // Ustensile   - brown
        };

        /// <summary>
        /// Set by the Play Test button. Other scripts can check this on play mode start
        /// to load the level directly instead of going through the main menu.
        /// </summary>
        public static SO_LevelConfig PlayTestLevel;

        [MenuItem("Mamie Cuisine/Level Editor")]
        public static void ShowWindow()
        {
            LevelEditorWindow window = GetWindow<LevelEditorWindow>("Level Editor");
            window.minSize = new Vector2(620, 520);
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
        private Dictionary<string, SimulationResult> difficultyResults;
        private Vector2 difficultyScrollPos;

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

        // Interactive grid editor
        private int[,] designGrid;
        private Vector2 gridScrollPos;

        private void OnEnable()
        {
            InitDesignGrid();
        }

        private void InitDesignGrid()
        {
            designGrid = new int[KITCHEN_ROWS, KITCHEN_COLS];
            // Default: fill with a mix - ingredients at ~25%, rest fillers cycling through types
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    int index = (r * KITCHEN_COLS + c) % TILE_TYPE_VALUES.Length;
                    designGrid[r, c] = TILE_TYPE_VALUES[index];
                }
            }
        }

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
                DrawInteractiveGrid();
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

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(currentLevel);
            }

            EditorGUILayout.Space(10);
            DrawInteractiveGrid();

            // Play Test button
            EditorGUILayout.Space(15);
            DrawPlayTestButton();
        }

        private void DrawInteractiveGrid()
        {
            EditorGUILayout.LabelField("Kitchen Grid Editor", EditorStyles.boldLabel);

            if (designGrid == null)
                InitDesignGrid();

            // Compute stats
            int totalCells = KITCHEN_ROWS * KITCHEN_COLS;
            int ingredientCount = 0;
            int fillerCount = 0;
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    if (designGrid[r, c] <= 2)
                        ingredientCount++;
                    else
                        fillerCount++;
                }
            }
            float ingPct = totalCells > 0 ? ingredientCount * 100f / totalCells : 0f;
            float fillPct = totalCells > 0 ? fillerCount * 100f / totalCells : 0f;

            EditorGUILayout.HelpBox(
                $"Grid: {KITCHEN_COLS}x{KITCHEN_ROWS}  |  Ingredients: {ingredientCount} ({ingPct:F0}%)  |  Fillers: {fillerCount} ({fillPct:F0}%)",
                MessageType.None
            );

            // Randomize / Clear buttons
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Randomize Grid", GUILayout.Height(22)))
            {
                RandomizeGrid();
                Repaint();
            }
            if (GUILayout.Button("Clear Grid", GUILayout.Height(22)))
            {
                ClearGrid();
                Repaint();
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(5);

            // Draw the interactive grid
            // Cell size is fixed at 34px so the grid is always legible
            const float CELL = 34f;
            const float GAP = 2f;
            float gridW = KITCHEN_COLS * (CELL + GAP);
            float gridH = KITCHEN_ROWS * (CELL + GAP);

            Rect gridRect = GUILayoutUtility.GetRect(gridW, gridH);

            if (Event.current.type == EventType.MouseDown && gridRect.Contains(Event.current.mousePosition))
            {
                Vector2 local = Event.current.mousePosition - gridRect.position;
                int col = Mathf.FloorToInt(local.x / (CELL + GAP));
                int row = Mathf.FloorToInt(local.y / (CELL + GAP));

                if (col >= 0 && col < KITCHEN_COLS && row >= 0 && row < KITCHEN_ROWS)
                {
                    CycleTileType(row, col);
                    Event.current.Use();
                    Repaint();
                }
            }

            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    Rect cellRect = new Rect(
                        gridRect.x + c * (CELL + GAP),
                        gridRect.y + r * (CELL + GAP),
                        CELL,
                        CELL
                    );

                    int typeValue = designGrid[r, c];
                    Color cellColor = GetTileColor(typeValue);
                    EditorGUI.DrawRect(cellRect, cellColor);

                    // Draw abbreviation label
                    string label = GetTileAbbreviation(typeValue);
                    GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 8
                    };
                    labelStyle.normal.textColor = Color.white;
                    EditorGUI.LabelField(cellRect, label, labelStyle);
                }
            }

            GUILayout.Space(5);
            DrawTileLegend();
        }

        private void DrawTileLegend()
        {
            EditorGUILayout.LabelField("Legend (click a cell to cycle its type):", EditorStyles.miniLabel);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < TILE_TYPE_VALUES.Length; i++)
            {
                Rect swatch = GUILayoutUtility.GetRect(12, 12, GUILayout.Width(12), GUILayout.Height(12));
                EditorGUI.DrawRect(swatch, TILE_TYPE_COLORS[i]);
                GUILayout.Space(2);
                GUILayout.Label(TILE_TYPE_NAMES[i], EditorStyles.miniLabel);
                GUILayout.Space(6);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void CycleTileType(int row, int col)
        {
            int current = designGrid[row, col];
            int currentIndex = System.Array.IndexOf(TILE_TYPE_VALUES, current);
            int nextIndex = (currentIndex + 1) % TILE_TYPE_VALUES.Length;
            designGrid[row, col] = TILE_TYPE_VALUES[nextIndex];
        }

        private void RandomizeGrid()
        {
            System.Random rng = new System.Random();
            for (int r = 0; r < KITCHEN_ROWS; r++)
            {
                for (int c = 0; c < KITCHEN_COLS; c++)
                {
                    // ~25% ingredients, ~75% fillers to reflect KITCHEN_INGREDIENT_RARITY
                    float roll = (float)rng.NextDouble();
                    if (roll < KITCHEN_INGREDIENT_RARITY)
                    {
                        designGrid[r, c] = TILE_TYPE_VALUES[rng.Next(0, 3)]; // ingredients
                    }
                    else
                    {
                        designGrid[r, c] = TILE_TYPE_VALUES[rng.Next(3, TILE_TYPE_VALUES.Length)]; // fillers
                    }
                }
            }
        }

        private void ClearGrid()
        {
            for (int r = 0; r < KITCHEN_ROWS; r++)
                for (int c = 0; c < KITCHEN_COLS; c++)
                    designGrid[r, c] = TILE_TYPE_VALUES[3]; // default to Charbon (first filler)
        }

        private Color GetTileColor(int typeValue)
        {
            int idx = System.Array.IndexOf(TILE_TYPE_VALUES, typeValue);
            if (idx >= 0 && idx < TILE_TYPE_COLORS.Length)
                return TILE_TYPE_COLORS[idx];
            return new Color(0.5f, 0.5f, 0.5f);
        }

        private string GetTileAbbreviation(int typeValue)
        {
            int idx = System.Array.IndexOf(TILE_TYPE_VALUES, typeValue);
            if (idx >= 0 && idx < TILE_TYPE_NAMES.Length)
                return TILE_TYPE_NAMES[idx];
            return "?";
        }

        private void DrawPlayTestButton()
        {
            EditorGUILayout.LabelField("Play Testing", EditorStyles.boldLabel);

            bool canPlayTest = currentLevel != null && currentLevel.dish != null;

            if (!canPlayTest)
            {
                EditorGUILayout.HelpBox(
                    "Assign a Dish to this level before play testing.",
                    MessageType.Warning
                );
            }

            EditorGUI.BeginDisabledGroup(!canPlayTest);

            GUIStyle playStyle = new GUIStyle(GUI.skin.button)
            {
                fontStyle = FontStyle.Bold,
                fontSize = 13
            };

            if (GUILayout.Button("Play Test in Editor", playStyle, GUILayout.Height(32)))
            {
                if (EditorApplication.isPlaying)
                {
                    EditorUtility.DisplayDialog(
                        "Already in Play Mode",
                        "The editor is already in play mode. Stop play mode first, then use Play Test again.",
                        "OK"
                    );
                }
                else
                {
                    bool enter = EditorUtility.DisplayDialog(
                        "Enter Play Mode",
                        "Play Test requires entering Play Mode. Enter Play Mode now?",
                        "Enter Play Mode",
                        "Cancel"
                    );

                    if (enter)
                    {
                        PlayTestLevel = currentLevel;
                        EditorApplication.EnterPlaymode();
                    }
                }
            }

            EditorGUI.EndDisabledGroup();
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
            }
            else
            {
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

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Validate Difficulty Curve", GUILayout.Height(30)))
            {
                ValidateDifficultyCurve();
            }

            if (difficultyResults != null && difficultyResults.Count > 0)
            {
                EditorGUILayout.Space(10);
                DrawDifficultyCurveTable();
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
            if ((winRate >= 20f && winRate < 40f) || (winRate > 70f && winRate <= 90f)) return new Color(1f, 0.8f, 0f);
            return Color.red;
        }

        private void DrawStarDistributionChart(int[] distribution, int total)
        {
            string[] labels = { "0 Star", "1 Star", "2 Star", "3 Star" };
            Color[] colors =
            {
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

        // -------------------------------------------------------------------------
        // Difficulty curve validation
        // -------------------------------------------------------------------------

        private void ValidateDifficultyCurve()
        {
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            difficultyResults = new Dictionary<string, SimulationResult>();

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                SO_LevelConfig level = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);

                if (level != null && level.dish != null)
                {
                    EditorUtility.DisplayProgressBar(
                        "Validating Difficulty Curve",
                        $"Level {level.levelNumber} ({i + 1}/{guids.Length})",
                        (float)i / guids.Length
                    );

                    SimulationResult result = simulator.RunSimulation(level, 50, AIStrategy.Greedy);
                    difficultyResults[level.name] = result;
                }
            }

            EditorUtility.ClearProgressBar();
        }

        /// <summary>
        /// Returns the expected win rate range (min, max) for a given level number.
        /// Level  1-10: 60-90%
        /// Level 11-25: 45-75%
        /// Level 26-35: 35-65%
        /// Level 36-50: 25-55%
        /// Outside range: 25-55% (fallback)
        /// </summary>
        private (float min, float max) GetExpectedWinRateRange(int levelNumber)
        {
            if (levelNumber <= 10)  return (60f, 90f);
            if (levelNumber <= 25)  return (45f, 75f);
            if (levelNumber <= 35)  return (35f, 65f);
            return (25f, 55f);
        }

        private void DrawDifficultyCurveTable()
        {
            EditorGUILayout.LabelField("Difficulty Curve Validation", EditorStyles.boldLabel);

            // Load the actual level configs so we can get level numbers
            var levelConfigs = new Dictionary<string, SO_LevelConfig>();
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            foreach (string g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                SO_LevelConfig lc = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(p);
                if (lc != null) levelConfigs[lc.name] = lc;
            }

            // Header
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Level #", EditorStyles.boldLabel, GUILayout.Width(60));
            EditorGUILayout.LabelField("Asset Name", EditorStyles.boldLabel, GUILayout.Width(160));
            EditorGUILayout.LabelField("Win Rate", EditorStyles.boldLabel, GUILayout.Width(80));
            EditorGUILayout.LabelField("Expected Range", EditorStyles.boldLabel, GUILayout.Width(120));
            EditorGUILayout.LabelField("Status", EditorStyles.boldLabel, GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            EditorGUI.DrawRect(
                GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, GUILayout.Height(1), GUILayout.ExpandWidth(true)),
                new Color(0.5f, 0.5f, 0.5f, 0.5f)
            );

            int passCount = 0;
            int failCount = 0;

            difficultyScrollPos = EditorGUILayout.BeginScrollView(difficultyScrollPos, GUILayout.Height(280));

            foreach (var kvp in difficultyResults.OrderBy(x =>
            {
                levelConfigs.TryGetValue(x.Key, out SO_LevelConfig lc);
                return lc != null ? lc.levelNumber : int.MaxValue;
            }))
            {
                levelConfigs.TryGetValue(kvp.Key, out SO_LevelConfig config);
                int levelNum = config != null ? config.levelNumber : -1;
                float winRate = kvp.Value.WinRate * 100f;
                (float min, float max) = GetExpectedWinRateRange(levelNum);
                bool pass = winRate >= min && winRate <= max;

                if (pass) passCount++; else failCount++;

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(levelNum >= 0 ? levelNum.ToString() : "?", GUILayout.Width(60));
                EditorGUILayout.LabelField(kvp.Key, GUILayout.Width(160));

                GUIStyle winStyle = new GUIStyle(EditorStyles.label);
                winStyle.normal.textColor = pass ? Color.green : Color.red;
                EditorGUILayout.LabelField($"{winRate:F1}%", winStyle, GUILayout.Width(80));

                EditorGUILayout.LabelField($"{min:F0}% - {max:F0}%", GUILayout.Width(120));

                GUIStyle statusStyle = new GUIStyle(EditorStyles.boldLabel);
                statusStyle.normal.textColor = pass ? Color.green : Color.red;
                EditorGUILayout.LabelField(pass ? "PASS" : "FAIL", statusStyle, GUILayout.Width(60));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();

            // Summary line
            EditorGUILayout.Space(5);
            GUIStyle summaryStyle = new GUIStyle(EditorStyles.boldLabel);
            summaryStyle.normal.textColor = failCount == 0 ? Color.green : Color.red;
            EditorGUILayout.LabelField(
                $"Result: {passCount} PASS / {failCount} FAIL out of {passCount + failCount} levels",
                summaryStyle
            );

            EditorGUILayout.Space(5);
            if (GUILayout.Button("Export Difficulty Report CSV", GUILayout.Height(25)))
            {
                ExportDifficultyReportCSV(levelConfigs);
            }
        }

        private void ExportDifficultyReportCSV(Dictionary<string, SO_LevelConfig> levelConfigs)
        {
            string path = EditorUtility.SaveFilePanel("Export Difficulty Report", "", "difficulty_report.csv", "csv");
            if (string.IsNullOrEmpty(path)) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Level #,Asset Name,Win Rate (%),Expected Min (%),Expected Max (%),Status");

            foreach (var kvp in difficultyResults.OrderBy(x =>
            {
                levelConfigs.TryGetValue(x.Key, out SO_LevelConfig lc);
                return lc != null ? lc.levelNumber : int.MaxValue;
            }))
            {
                levelConfigs.TryGetValue(kvp.Key, out SO_LevelConfig config);
                int levelNum = config != null ? config.levelNumber : -1;
                float winRate = kvp.Value.WinRate * 100f;
                (float min, float max) = GetExpectedWinRateRange(levelNum);
                bool pass = winRate >= min && winRate <= max;

                sb.AppendLine($"{levelNum},{kvp.Key},{winRate:F1},{min:F0},{max:F0},{(pass ? "PASS" : "FAIL")}");
            }

            File.WriteAllText(path, sb.ToString());
            EditorUtility.DisplayDialog("Export Complete", $"Difficulty report exported to:\n{path}", "OK");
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

            int balance = 500;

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
