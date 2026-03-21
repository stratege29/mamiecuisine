using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.Gameplay.Beverage
{
    /// <summary>
    /// Debug helper — attach to any GameObject in the scene.
    /// Lets you start the Beverage stage instantly without replaying Market + Kitchen.
    ///
    /// Keyboard shortcut (Play Mode): Ctrl + Shift + B
    /// Inspector: right-click → "Start Beverage Stage Now"
    /// </summary>
    public class BeverageDebugStarter : MonoBehaviour
    {
        [Header("Override (leave empty to use first found)")]
        [SerializeField] private SO_BeverageData _testBeverageData;
        [SerializeField] private BeverageGameManager _beverageManager;

        private void Update()
        {
#if UNITY_EDITOR
            if (Input.GetKey(KeyCode.LeftControl) &&
                Input.GetKey(KeyCode.LeftShift) &&
                Input.GetKeyDown(KeyCode.B))
            {
                StartBeverageStageNow();
            }
#endif
        }

        [ContextMenu("Start Beverage Stage Now")]
        public void StartBeverageStageNow()
        {
            // Deactivate other stage sections to avoid stale UI
            DeactivateSection("MarketSection");
            DeactivateSection("KitchenSection");
            DeactivateSection("MamieSection");

            // Activate BeverageSection parent if inactive
            ActivateSection("BeverageSection");
            ActivateSection("BeverageHud_Canvas");
            ActivateSection("BeverageBg_Canvas");

            // Assign test data if manager has none
            if (_beverageManager == null)
            {
                var results = FindObjectsByType<BeverageGameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (results.Length > 0) _beverageManager = results[0];
            }

            if (_beverageManager != null && _testBeverageData != null)
                _beverageManager.SetBeverageData(_testBeverageData);

            // Publish event — BeverageGameManager + BeverageGridController will pick it up
            GameEvents.Publish(new GameEvents.StageStartedEvent { StageType = "Beverage" });

            Debug.Log("[BeverageDebugStarter] Beverage stage started.");
        }

        private static void ActivateSection(string name)
        {
            var go = FindSceneObject(name);
            if (go != null && !go.activeSelf)
                go.SetActive(true);
        }

        private static void DeactivateSection(string name)
        {
            var go = FindSceneObject(name);
            if (go != null && go.activeSelf)
                go.SetActive(false);
        }

        private static GameObject FindSceneObject(string name)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                var all = Resources.FindObjectsOfTypeAll<GameObject>();
                foreach (var g in all)
                {
                    if (g.name == name && g.scene.IsValid()) { go = g; break; }
                }
            }
            return go;
        }
    }
}
