using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Debug tools for quickly testing the Beverage stage without playing the full game.
    ///
    /// Usage:
    ///   1. Enter Play Mode normally (the level scene should load)
    ///   2. Mamie Cuisine → Debug → [PlayMode] Jump to Beverage Stage
    ///
    /// Or at runtime, press Ctrl+Shift+B (configurable in BeverageDebugStarter).
    /// </summary>
    public static class BeverageDebugEditor
    {
        [MenuItem("Mamie Cuisine/Debug/[PlayMode] Jump to Beverage Stage")]
        public static void JumpToBeverageStage()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Not in Play Mode",
                    "Enter Play Mode first, then run this command.", "OK");
                return;
            }

            // 1. Activate BeverageSection
            var beverageSection = GameObject.Find("BeverageSection");
            if (beverageSection == null)
            {
                // Search inactive objects
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                beverageSection = Array.Find(all, g =>
                    g.name == "BeverageSection" && g.scene.IsValid());
            }

            if (beverageSection != null && !beverageSection.activeSelf)
                beverageSection.SetActive(true);

            // 2. Activate BeverageHud_Canvas
            ActivateByName("BeverageHud_Canvas");
            ActivateByName("BeverageBg_Canvas");

            // 3. Ensure BeverageGameManager has data; assign first found SO_BeverageData if empty
            var managerType = FindType("BeverageGameManager");
            if (managerType != null)
            {
                var mgr = UnityEngine.Object.FindAnyObjectByType(managerType) as MonoBehaviour;
                if (mgr == null && beverageSection != null)
                    mgr = beverageSection.GetComponent(managerType) as MonoBehaviour;

                if (mgr != null)
                {
                    // Check if _beverageData is null via reflection; assign first found asset
                    var dataField = managerType.GetField("_beverageData",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (dataField != null && dataField.GetValue(mgr) == null)
                    {
                        var guids = AssetDatabase.FindAssets("t:SO_BeverageData");
                        if (guids.Length > 0)
                        {
                            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                            var data = AssetDatabase.LoadAssetAtPath(path,
                                FindType("SO_BeverageData") ?? typeof(ScriptableObject));
                            dataField.SetValue(mgr, data);
                            Debug.Log($"[BeverageDebug] Auto-assigned beverage data: {data?.name}");
                        }
                        else
                        {
                            Debug.LogWarning("[BeverageDebug] No SO_BeverageData found. " +
                                "Run 'Create Sample Beverage Data' first.");
                        }
                    }
                }
            }

            // 4. Publish StageStartedEvent("Beverage") via GameEvents reflection
            var gameEventsType = FindType("GameEvents");
            if (gameEventsType == null)
            {
                Debug.LogError("[BeverageDebug] GameEvents type not found.");
                return;
            }

            // Find nested StageStartedEvent type
            var evtType = gameEventsType.GetNestedType("StageStartedEvent");
            if (evtType == null)
            {
                Debug.LogError("[BeverageDebug] GameEvents.StageStartedEvent not found.");
                return;
            }

            var publishMethod = gameEventsType.GetMethod("Publish");
            if (publishMethod == null)
            {
                Debug.LogError("[BeverageDebug] GameEvents.Publish not found.");
                return;
            }

            var evt = Activator.CreateInstance(evtType);
            evtType.GetField("StageType")?.SetValue(evt, "Beverage");
            var genericPublish = publishMethod.MakeGenericMethod(evtType);
            genericPublish.Invoke(null, new[] { evt });

            Debug.Log("[BeverageDebug] StageStartedEvent('Beverage') published.");
        }

        [MenuItem("Mamie Cuisine/Debug/[PlayMode] Jump to Beverage Stage", true)]
        public static bool JumpToBeverageStageValidate() => true; // always shown, dialog handles non-play

        // ────────────────────────────────────────────────────────────────

        private static void ActivateByName(string name)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                go = Array.Find(all, g => g.name == name && g.scene.IsValid());
            }
            if (go != null && !go.activeSelf)
            {
                go.SetActive(true);
                Debug.Log($"[BeverageDebug] Activated '{name}'.");
            }
        }

        private static Type FindType(string typeName) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.Name == typeName);
    }
}
