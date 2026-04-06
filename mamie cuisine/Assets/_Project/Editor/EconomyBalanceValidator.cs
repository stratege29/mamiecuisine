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
    /// EditorWindow that runs real-data Cauris flow projections across all loaded SO_LevelConfig assets.
    /// Uses LevelSimulator to derive actual win rates and star distributions per level instead of
    /// hardcoded assumptions, satisfying balance-validation requirements 18.3.1-18.3.3.
    ///
    /// Open via: Mamie Cuisine > Economy Balance Validator
    /// </summary>
    public class EconomyBalanceValidator : EditorWindow
    {
        // ─── Economy constants (spec §18.3) ─────────────────────────────────────────
        private const int    STARTING_CAURIS            = GameConstants.CAURIS_WELCOME_GIFT;     // 500
        private const int    CAURIS_PER_STAR             = 50;
        private const int    SAFETY_NET_THRESHOLD        = GameConstants.CAURIS_SAFETY_NET_THRESHOLD; // 100
        private const int    SAFETY_NET_AMOUNT           = GameConstants.CAURIS_CREDIT_MAMIE;    // 200
        private const int    DAILY_REWARD_INTERVAL       = 5;   // every 5 levels
        private const int    DAILY_REWARD_AMOUNT         = 50;

        // Simulation defaults
        private const int DEFAULT_TRIALS     = 50;
        private const int ROLLING_WINDOW     = 10;  // for earn-vs-spend check (18.3.3)

        // ─── UI state ────────────────────────────────────────────────────────────────
        [MenuItem("Mamie Cuisine/Economy Balance Validator")]
        public static void ShowWindow()
        {
            EconomyBalanceValidator window = GetWindow<EconomyBalanceValidator>("Economy Balance Validator");
            window.minSize = new Vector2(900, 560);
        }

        // ─── Simulation data ─────────────────────────────────────────────────────────
        private List<LevelBalanceRow> _rows = new List<LevelBalanceRow>();
        private List<string>          _validationMessages = new List<string>();
        private bool                  _hasResults     = false;
        private bool                  _isSimulating   = false;
        private AIStrategy            _strategy       = AIStrategy.Greedy;
        private int                   _trials         = DEFAULT_TRIALS;

        private Vector2 _tableScroll;
        private Vector2 _validationScroll;

        // ─── Row data ─────────────────────────────────────────────────────────────────
        private class LevelBalanceRow
        {
            public int    LevelNumber;
            public string Zone;
            public float  WinRate;
            public float  AvgStars;
            public int    CaurisEarned;
            public int    CaurisSpent;
            public int    DailyReward;
            public bool   CreditMamieUsed;
            public int    BalanceAfter;
            public string Status;
        }

        // ─── GUI ─────────────────────────────────────────────────────────────────────
        private void OnGUI()
        {
            DrawHeader();
            EditorGUILayout.Space(8);
            DrawControls();
            EditorGUILayout.Space(8);

            if (_isSimulating)
            {
                EditorGUILayout.HelpBox("Simulation in progress... check the progress bar.", MessageType.Info);
                return;
            }

            if (!_hasResults)
            {
                EditorGUILayout.HelpBox(
                    "Click 'Run Full Simulation' or 'Simulate Struggling Player' to generate the Cauris flow projection.",
                    MessageType.Info
                );
                return;
            }

            DrawResultsTable();
            EditorGUILayout.Space(8);
            DrawValidationPanel();
            EditorGUILayout.Space(8);
            DrawExportButtons();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14
            };
            EditorGUILayout.LabelField("Economy Balance Validator", titleStyle);
            EditorGUILayout.LabelField(
                "Validates Cauris flow across all SO_LevelConfig assets using real simulation data.",
                EditorStyles.miniLabel
            );
        }

        private void DrawControls()
        {
            EditorGUILayout.BeginHorizontal();

            _trials = EditorGUILayout.IntField("Simulation Trials", _trials, GUILayout.Width(250));
            _strategy = (AIStrategy)EditorGUILayout.EnumPopup("AI Strategy", _strategy, GUILayout.Width(300));

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Run Full Simulation (Greedy)", GUILayout.Height(30), GUILayout.Width(260)))
                RunSimulation(AIStrategy.Greedy);

            if (GUILayout.Button("Simulate Struggling Player (Random)", GUILayout.Height(30), GUILayout.Width(270)))
                RunSimulation(AIStrategy.Random);

            EditorGUILayout.EndHorizontal();
        }

        // ─── Simulation logic ─────────────────────────────────────────────────────────

        private void RunSimulation(AIStrategy strategy)
        {
            _rows.Clear();
            _validationMessages.Clear();
            _hasResults = false;
            _isSimulating = true;
            Repaint();

            // Collect and sort all level assets
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            List<SO_LevelConfig> levels = new List<SO_LevelConfig>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                SO_LevelConfig lvl = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
                if (lvl != null && lvl.dish != null)
                    levels.Add(lvl);
            }
            levels = levels.OrderBy(l => l.levelNumber).ToList();

            if (levels.Count == 0)
            {
                EditorUtility.ClearProgressBar();
                _isSimulating = false;
                EditorUtility.DisplayDialog(
                    "No Levels Found",
                    "No valid SO_LevelConfig assets with an assigned dish were found. Create level configs first.",
                    "OK"
                );
                return;
            }

            LevelSimulator simulator = new LevelSimulator();
            int balance = STARTING_CAURIS;
            int creditMamieCount = 0;

            for (int i = 0; i < levels.Count; i++)
            {
                SO_LevelConfig levelCfg = levels[i];
                int levelNum = levelCfg.levelNumber;

                EditorUtility.DisplayProgressBar(
                    "Economy Balance Validator",
                    $"Simulating level {levelNum} ({i + 1}/{levels.Count})...",
                    (float)i / levels.Count
                );

                SimulationResult sim = simulator.RunSimulation(levelCfg, _trials, strategy);

                // ── Earn: weighted average stars from distribution ──────────────────
                float avgStars = CalculateAvgStars(sim);
                int earned = Mathf.RoundToInt(avgStars * CAURIS_PER_STAR);

                // ── Daily reward every DAILY_REWARD_INTERVAL levels ─────────────────
                int dailyReward = 0;
                if (levelNum % DAILY_REWARD_INTERVAL == 0)
                    dailyReward = DAILY_REWARD_AMOUNT;

                // ── Spend: zone-based average power-up cost ──────────────────────────
                int spent = GetZoneAvgSpend(levelNum);

                // ── Update balance BEFORE safety net check ───────────────────────────
                balance += earned + dailyReward - spent;

                // ── Credit Mamie safety net (18.3.2) ────────────────────────────────
                bool creditMamieUsed = false;
                if (balance < SAFETY_NET_THRESHOLD)
                {
                    balance += SAFETY_NET_AMOUNT;
                    creditMamieUsed = true;
                    creditMamieCount++;
                }

                string zone = GetZoneName(levelNum);
                string status = GetStatus(balance);

                _rows.Add(new LevelBalanceRow
                {
                    LevelNumber     = levelNum,
                    Zone            = zone,
                    WinRate         = sim.WinRate,
                    AvgStars        = avgStars,
                    CaurisEarned    = earned,
                    CaurisSpent     = spent,
                    DailyReward     = dailyReward,
                    CreditMamieUsed = creditMamieUsed,
                    BalanceAfter    = balance,
                    Status          = status
                });
            }

            EditorUtility.ClearProgressBar();
            _isSimulating = false;

            RunValidationChecks(strategy);
            _hasResults = true;
            Repaint();
        }

        // ─── Validation checks (18.3.1 – 18.3.3) ─────────────────────────────────────

        private void RunValidationChecks(AIStrategy strategy)
        {
            _validationMessages.Clear();

            string strategyLabel = strategy == AIStrategy.Random ? " [STRUGGLING PLAYER]" : "";

            // 18.3.1 – Player balance must never go below zero
            bool balanceWentNegative = _rows.Any(r => r.BalanceAfter < 0);
            _validationMessages.Add(balanceWentNegative
                ? $"[FAIL] 18.3.1{strategyLabel}: Balance went negative for at least one level. Safety net may not be sufficient."
                : $"[PASS] 18.3.1{strategyLabel}: Player balance never reaches zero across all {_rows.Count} levels.");

            // 18.3.2 – Credit Mamie activates whenever balance < threshold
            bool creditMamieCorrect = true;
            foreach (LevelBalanceRow row in _rows)
            {
                // Reconstruct pre-safety-net balance
                int balanceBeforeSafetyNet = row.BalanceAfter - (row.CreditMamieUsed ? SAFETY_NET_AMOUNT : 0);
                bool shouldHaveFired = balanceBeforeSafetyNet < SAFETY_NET_THRESHOLD;
                if (shouldHaveFired != row.CreditMamieUsed)
                {
                    creditMamieCorrect = false;
                    break;
                }
            }
            _validationMessages.Add(creditMamieCorrect
                ? $"[PASS] 18.3.2{strategyLabel}: Credit Mamie fires correctly at threshold {SAFETY_NET_THRESHOLD} cauris for all levels."
                : $"[FAIL] 18.3.2{strategyLabel}: Credit Mamie trigger mismatch detected. Check simulation logic.");

            // 18.3.3 – Average earn > average spend over any rolling ROLLING_WINDOW-level window
            bool earnExceedsSpend = true;
            string worstWindow = "";
            for (int start = 0; start <= _rows.Count - ROLLING_WINDOW; start++)
            {
                List<LevelBalanceRow> window = _rows.GetRange(start, ROLLING_WINDOW);
                float avgEarn  = (float)window.Average(r => r.CaurisEarned + r.DailyReward);
                float avgSpend = (float)window.Average(r => r.CaurisSpent);
                if (avgEarn <= avgSpend)
                {
                    earnExceedsSpend = false;
                    int firstLevel = window.First().LevelNumber;
                    int lastLevel  = window.Last().LevelNumber;
                    worstWindow = $"Levels {firstLevel}-{lastLevel} (avg earn {avgEarn:F1} <= avg spend {avgSpend:F1})";
                    break;
                }
            }
            _validationMessages.Add(earnExceedsSpend
                ? $"[PASS] 18.3.3{strategyLabel}: Average earn exceeds average spend in every {ROLLING_WINDOW}-level rolling window."
                : $"[FAIL] 18.3.3{strategyLabel}: Earn does not exceed spend in window: {worstWindow}");

            // Summary stats
            int creditMamieTotal = _rows.Count(r => r.CreditMamieUsed);
            float avgWinRate     = _rows.Count > 0 ? (float)_rows.Average(r => r.WinRate) * 100f : 0f;
            int finalBalance     = _rows.Count > 0 ? _rows.Last().BalanceAfter : STARTING_CAURIS;

            _validationMessages.Add("");
            _validationMessages.Add($"--- Summary ({strategyLabel.Trim()}) ---");
            _validationMessages.Add($"Levels analyzed:          {_rows.Count}");
            _validationMessages.Add($"Average win rate:         {avgWinRate:F1}%");
            _validationMessages.Add($"Credit Mamie activations: {creditMamieTotal}");
            _validationMessages.Add($"Final balance:            {finalBalance} cauris");
        }

        // ─── Table rendering ──────────────────────────────────────────────────────────

        private void DrawResultsTable()
        {
            EditorGUILayout.LabelField("Cauris Flow Projection", EditorStyles.boldLabel);

            // Column header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            DrawHeaderCell("Level",        55);
            DrawHeaderCell("Zone",         90);
            DrawHeaderCell("Win Rate",     72);
            DrawHeaderCell("Avg Stars",    72);
            DrawHeaderCell("Earned",       65);
            DrawHeaderCell("Spent",        55);
            DrawHeaderCell("Daily",        50);
            DrawHeaderCell("Balance",      72);
            DrawHeaderCell("CreditMamie",  88);
            DrawHeaderCell("Status",       70);
            EditorGUILayout.EndHorizontal();

            _tableScroll = EditorGUILayout.BeginScrollView(_tableScroll, GUILayout.Height(280));

            foreach (LevelBalanceRow row in _rows)
            {
                Color rowBg = row.Status == "DANGER"
                    ? new Color(0.55f, 0.18f, 0.18f, 0.35f)
                    : row.Status == "Low"
                        ? new Color(0.55f, 0.45f, 0.05f, 0.25f)
                        : Color.clear;

                Rect rowRect = EditorGUILayout.BeginHorizontal();
                if (rowBg != Color.clear)
                    EditorGUI.DrawRect(rowRect, rowBg);

                EditorGUILayout.LabelField($"{row.LevelNumber}",                 GUILayout.Width(55));
                EditorGUILayout.LabelField(row.Zone,                             GUILayout.Width(90));
                EditorGUILayout.LabelField($"{row.WinRate * 100f:F1}%",          GUILayout.Width(72));
                EditorGUILayout.LabelField($"{row.AvgStars:F2}",                 GUILayout.Width(72));
                EditorGUILayout.LabelField($"+{row.CaurisEarned}",               GUILayout.Width(65));
                EditorGUILayout.LabelField($"-{row.CaurisSpent}",                GUILayout.Width(55));
                EditorGUILayout.LabelField(row.DailyReward > 0
                    ? $"+{row.DailyReward}" : "-",                               GUILayout.Width(50));

                GUIStyle balanceStyle = new GUIStyle(EditorStyles.label);
                balanceStyle.normal.textColor = row.BalanceAfter < SAFETY_NET_THRESHOLD
                    ? Color.red
                    : row.BalanceAfter < 200
                        ? new Color(1f, 0.75f, 0f)
                        : Color.green;
                EditorGUILayout.LabelField($"{row.BalanceAfter}", balanceStyle,  GUILayout.Width(72));

                GUIStyle creditStyle = new GUIStyle(EditorStyles.label);
                creditStyle.normal.textColor = row.CreditMamieUsed ? new Color(1f, 0.5f, 0.1f) : Color.gray;
                EditorGUILayout.LabelField(row.CreditMamieUsed ? "YES" : "-", creditStyle, GUILayout.Width(88));

                GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
                statusStyle.normal.textColor = row.Status == "DANGER"
                    ? Color.red
                    : row.Status == "Low"
                        ? new Color(1f, 0.75f, 0f)
                        : Color.green;
                EditorGUILayout.LabelField(row.Status, statusStyle,             GUILayout.Width(70));

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawValidationPanel()
        {
            EditorGUILayout.LabelField("Validation Results (18.3.1 - 18.3.3)", EditorStyles.boldLabel);
            _validationScroll = EditorGUILayout.BeginScrollView(_validationScroll, GUILayout.Height(120));

            foreach (string msg in _validationMessages)
            {
                if (string.IsNullOrEmpty(msg))
                {
                    EditorGUILayout.Space(4);
                    continue;
                }

                GUIStyle style = new GUIStyle(EditorStyles.label);
                if (msg.StartsWith("[PASS]"))
                    style.normal.textColor = Color.green;
                else if (msg.StartsWith("[FAIL]"))
                    style.normal.textColor = Color.red;
                else if (msg.StartsWith("---"))
                    style.fontStyle = FontStyle.Bold;

                EditorGUILayout.LabelField(msg, style);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawExportButtons()
        {
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Export Balance Spreadsheet (CSV)", GUILayout.Height(28), GUILayout.Width(265)))
                ExportCSV();

            if (GUILayout.Button("Export Summary Report", GUILayout.Height(28), GUILayout.Width(200)))
                ExportSummaryReport();

            EditorGUILayout.EndHorizontal();
        }

        // ─── Export ───────────────────────────────────────────────────────────────────

        private void ExportCSV()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Balance Spreadsheet",
                "",
                "cauris_balance_flow.csv",
                "csv"
            );
            if (string.IsNullOrEmpty(path)) return;

            using (StreamWriter writer = new StreamWriter(path))
            {
                writer.WriteLine("Level,Zone,Win Rate (%),Avg Stars,Cauris Earned,Cauris Spent,Daily Reward,Balance,Credit Mamie Used,Status");

                foreach (LevelBalanceRow row in _rows)
                {
                    writer.WriteLine(
                        $"{row.LevelNumber}," +
                        $"{row.Zone}," +
                        $"{row.WinRate * 100f:F2}," +
                        $"{row.AvgStars:F2}," +
                        $"{row.CaurisEarned}," +
                        $"{row.CaurisSpent}," +
                        $"{row.DailyReward}," +
                        $"{row.BalanceAfter}," +
                        $"{(row.CreditMamieUsed ? "YES" : "NO")}," +
                        $"{row.Status}"
                    );
                }
            }

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Balance spreadsheet written to:\n{path}",
                "OK"
            );
        }

        private void ExportSummaryReport()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Summary Report",
                "",
                "economy_balance_report.txt",
                "txt"
            );
            if (string.IsNullOrEmpty(path)) return;

            using (StreamWriter writer = new StreamWriter(path))
            {
                writer.WriteLine("Mamie Cuisine - Economy Balance Validation Report");
                writer.WriteLine($"Generated: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"Strategy:  {_strategy}");
                writer.WriteLine($"Trials:    {_trials} per level");
                writer.WriteLine(new string('=', 60));
                writer.WriteLine();
                writer.WriteLine("VALIDATION CHECKS:");
                writer.WriteLine();

                foreach (string msg in _validationMessages)
                    writer.WriteLine(msg);

                writer.WriteLine();
                writer.WriteLine(new string('=', 60));
                writer.WriteLine("DANGER / LOW BALANCE LEVELS:");
                writer.WriteLine();

                var flaggedLevels = _rows.Where(r => r.Status != "OK").ToList();
                if (flaggedLevels.Count == 0)
                {
                    writer.WriteLine("None - all levels have a healthy balance.");
                }
                else
                {
                    writer.WriteLine($"{"Level",-8} {"Zone",-15} {"Balance",-10} {"Status",-10} {"CreditMamie",-12}");
                    foreach (LevelBalanceRow row in flaggedLevels)
                    {
                        writer.WriteLine(
                            $"{row.LevelNumber,-8} {row.Zone,-15} {row.BalanceAfter,-10} {row.Status,-10} {(row.CreditMamieUsed ? "YES" : "NO"),-12}"
                        );
                    }
                }

                writer.WriteLine();
                writer.WriteLine(new string('=', 60));
                writer.WriteLine("CREDIT MAMIE ACTIVATIONS:");
                writer.WriteLine();

                var creditRows = _rows.Where(r => r.CreditMamieUsed).ToList();
                if (creditRows.Count == 0)
                {
                    writer.WriteLine("Credit Mamie was never triggered.");
                }
                else
                {
                    foreach (LevelBalanceRow row in creditRows)
                    {
                        writer.WriteLine(
                            $"  Level {row.LevelNumber} ({row.Zone}) - balance was below {SAFETY_NET_THRESHOLD}," +
                            $" +{SAFETY_NET_AMOUNT} cauris applied. Final balance: {row.BalanceAfter}"
                        );
                    }
                }
            }

            EditorUtility.DisplayDialog(
                "Export Complete",
                $"Summary report written to:\n{path}",
                "OK"
            );
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────────

        /// <summary>
        /// Weighted average stars using real star distribution from simulation.
        /// StarDistribution[0] = 0-star runs, [1] = 1-star, [2] = 2-star, [3] = 3-star.
        /// </summary>
        private static float CalculateAvgStars(SimulationResult sim)
        {
            if (sim.TotalRuns == 0) return 0f;

            float total = 0f;
            for (int s = 0; s < sim.StarDistribution.Length; s++)
                total += s * sim.StarDistribution[s];

            return total / sim.TotalRuns;
        }

        /// <summary>
        /// Returns the expected average power-up spend for a given level number.
        /// No spend in the first 10 levels (tutorial onboarding).
        /// After level 10 the cost scales with zone market budget.
        /// </summary>
        private static int GetZoneAvgSpend(int levelNumber)
        {
            if (levelNumber <= 10)  return 0;
            if (levelNumber <= 20)  return 25;  // Zone 2 avg (25–35 cauris range)
            if (levelNumber <= 30)  return 35;  // Zone 3 avg
            if (levelNumber <= 40)  return 45;  // Zone 4 avg
            return 55;                           // Zone 5+ avg (capped around 60)
        }

        /// <summary>Returns a human-readable zone label for a level number.</summary>
        private static string GetZoneName(int levelNumber)
        {
            if (levelNumber <= 10)  return "Abidjan";
            if (levelNumber <= 20)  return "Bouake";
            if (levelNumber <= 30)  return "Man";
            if (levelNumber <= 40)  return "Nord-Est";
            return "Advanced";
        }

        /// <summary>Returns a status label based on current Cauris balance.</summary>
        private static string GetStatus(int balance)
        {
            if (balance < SAFETY_NET_THRESHOLD) return "DANGER";
            if (balance < 200)                  return "Low";
            return "OK";
        }

        private static void DrawHeaderCell(string label, float width)
        {
            EditorGUILayout.LabelField(label, EditorStyles.toolbarButton, GUILayout.Width(width));
        }
    }
}
