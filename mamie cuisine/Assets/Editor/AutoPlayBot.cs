using UnityEditor;
using UnityEngine;
using MamieCuisine.Data;
using MamieCuisine.Utils;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MamieCuisine.Editor
{
    public class AutoPlayBot : EditorWindow
    {
        [MenuItem("Mamie Cuisine/Auto-Play Bot")]
        static void Open()
        {
            var window = GetWindow<AutoPlayBot>("Auto-Play Bot");
            window.minSize = new Vector2(500, 400);
        }

        private int _startLevel = 1;
        private int _endLevel = 50;
        private AIStrategy _strategy = AIStrategy.Greedy;
        private int _trialsPerLevel = 50;
        private List<LevelBotResult> _results = new();
        private Vector2 _scrollPos;
        private bool _isRunning;

        private struct LevelBotResult
        {
            public int LevelNumber;
            public string DishName;
            public float WinRate;
            public float AvgScore;
            public string Status; // "OK", "TOO_HARD", "TOO_EASY", "ERROR"
        }

        private void OnGUI()
        {
            GUILayout.Label("Auto-Play Bot", EditorStyles.boldLabel);
            GUILayout.Space(5);

            EditorGUILayout.BeginHorizontal();
            _startLevel = EditorGUILayout.IntField("Start Level", _startLevel);
            _endLevel = EditorGUILayout.IntField("End Level", _endLevel);
            EditorGUILayout.EndHorizontal();

            _strategy = (AIStrategy)EditorGUILayout.EnumPopup("AI Strategy", _strategy);
            _trialsPerLevel = EditorGUILayout.IntSlider("Trials per Level", _trialsPerLevel, 10, 200);

            GUILayout.Space(10);

            EditorGUI.BeginDisabledGroup(_isRunning);
            if (GUILayout.Button("Run Bot", GUILayout.Height(30)))
            {
                RunBot();
            }
            EditorGUI.EndDisabledGroup();

            if (_results.Count > 0)
            {
                GUILayout.Space(10);
                DrawResultsSummary();
                GUILayout.Space(5);
                DrawResultsTable();

                GUILayout.Space(10);
                if (GUILayout.Button("Export CSV"))
                {
                    ExportCSV();
                }
            }
        }

        private void RunBot()
        {
            _isRunning = true;
            _results.Clear();

            var simulator = new LevelSimulator();
            string[] guids = AssetDatabase.FindAssets("t:SO_LevelConfig");
            var allConfigs = new Dictionary<int, SO_LevelConfig>();

            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var config = AssetDatabase.LoadAssetAtPath<SO_LevelConfig>(path);
                if (config != null && !allConfigs.ContainsKey(config.levelNumber))
                    allConfigs[config.levelNumber] = config;
            }

            for (int level = _startLevel; level <= _endLevel; level++)
            {
                if (!allConfigs.TryGetValue(level, out var config))
                {
                    _results.Add(new LevelBotResult
                    {
                        LevelNumber = level,
                        DishName = "NOT FOUND",
                        WinRate = 0,
                        AvgScore = 0,
                        Status = "ERROR"
                    });
                    continue;
                }

                var simResult = simulator.RunSimulation(config, _trialsPerLevel, _strategy);
                string status = "OK";
                if (simResult.WinRate < 0.20f) status = "TOO_HARD";
                else if (simResult.WinRate > 0.90f) status = "TOO_EASY";

                _results.Add(new LevelBotResult
                {
                    LevelNumber = level,
                    DishName = config.dish != null ? config.dish.dishName : "None",
                    WinRate = simResult.WinRate,
                    AvgScore = simResult.AvgScore,
                    Status = status
                });

                EditorUtility.DisplayProgressBar("Auto-Play Bot",
                    $"Level {level}/{_endLevel} - Win: {simResult.WinRate:P0}",
                    (float)(level - _startLevel) / (_endLevel - _startLevel + 1));
            }

            EditorUtility.ClearProgressBar();
            _isRunning = false;

            Debug.Log($"[AutoPlayBot] Completed! {_results.Count} levels tested.");
        }

        private void DrawResultsSummary()
        {
            int ok = _results.Count(r => r.Status == "OK");
            int hard = _results.Count(r => r.Status == "TOO_HARD");
            int easy = _results.Count(r => r.Status == "TOO_EASY");
            int error = _results.Count(r => r.Status == "ERROR");

            EditorGUILayout.HelpBox(
                $"Results: {ok} OK | {hard} Too Hard | {easy} Too Easy | {error} Errors",
                hard > 0 || error > 0 ? MessageType.Warning : MessageType.Info);
        }

        private void DrawResultsTable()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.MaxHeight(300));

            // Header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Lvl", EditorStyles.miniLabel, GUILayout.Width(35));
            GUILayout.Label("Dish", EditorStyles.miniLabel, GUILayout.Width(150));
            GUILayout.Label("Win Rate", EditorStyles.miniLabel, GUILayout.Width(70));
            GUILayout.Label("Avg Score", EditorStyles.miniLabel, GUILayout.Width(70));
            GUILayout.Label("Status", EditorStyles.miniLabel, GUILayout.Width(80));
            EditorGUILayout.EndHorizontal();

            foreach (var r in _results)
            {
                Color bgColor = r.Status switch
                {
                    "TOO_HARD" => new Color(1f, 0.7f, 0.7f),
                    "TOO_EASY" => new Color(1f, 1f, 0.7f),
                    "ERROR" => new Color(1f, 0.5f, 0.5f),
                    _ => Color.white
                };

                var prevBg = GUI.backgroundColor;
                GUI.backgroundColor = bgColor;
                EditorGUILayout.BeginHorizontal("box");
                GUI.backgroundColor = prevBg;

                GUILayout.Label(r.LevelNumber.ToString(), GUILayout.Width(35));
                GUILayout.Label(r.DishName, GUILayout.Width(150));
                GUILayout.Label($"{r.WinRate:P0}", GUILayout.Width(70));
                GUILayout.Label($"{r.AvgScore:F0}", GUILayout.Width(70));
                GUILayout.Label(r.Status, GUILayout.Width(80));
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }

        private void ExportCSV()
        {
            string path = EditorUtility.SaveFilePanel("Export Bot Results", "", "bot_results.csv", "csv");
            if (string.IsNullOrEmpty(path)) return;

            var lines = new List<string> { "Level,Dish,WinRate,AvgScore,Status" };
            foreach (var r in _results)
            {
                lines.Add($"{r.LevelNumber},{r.DishName},{r.WinRate:F3},{r.AvgScore:F0},{r.Status}");
            }

            File.WriteAllLines(path, lines);
            EditorUtility.DisplayDialog("Export Complete", $"Results exported to:\n{path}", "OK");
            Debug.Log($"[AutoPlayBot] Results exported to {path}");
        }
    }
}
