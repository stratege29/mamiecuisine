using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Sets up the IngredientFlyAnimator in the MarketPrototype scene.
    ///
    /// What it does:
    ///   1. Finds (or creates) an Overlay Canvas in the scene
    ///   2. Adds IngredientFlyAnimator GO as child of that Canvas
    ///   3. Adds FlyingIconPool child (poolContainer)
    ///   4. Wires: _flyingIconPrefab, _poolContainer, _basketUI, _tileSpriteConfig
    ///   5. Assigns the IngredientFlyAnimator GO to MarketGameManager._flyAnimatorObject
    ///
    /// Run via: Mamie Cuisine > Setup Ingredient Fly Animator
    /// </summary>
    public static class IngredientFlyAnimatorSetup
    {
        [MenuItem("Mamie Cuisine/Setup Ingredient Fly Animator")]
        public static void SetupFlyAnimator()
        {
            // ── 1. Find MarketGameManager ────────────────────────────────────────
            // Search including inactive GameObjects (MarketSection may be disabled at edit time)
            var mgr = Object.FindFirstObjectByType<MamieCuisine.Gameplay.MarketGameManager>(FindObjectsInactive.Include);
            if (mgr == null)
            {
                Debug.LogError("[IngredientFlyAnimatorSetup] MarketGameManager not found in scene. Open a scene containing MarketGameManager (e.g. LevelPlay).");
                return;
            }

            // ── 2. Find or create an overlay canvas ─────────────────────────────
            Canvas overlayCanvas = FindOrCreateOverlayCanvas();

            // ── 3. Find or create IngredientFlyAnimator GO ──────────────────────
            const string animatorName = "IngredientFlyAnimator";
            Transform existing = overlayCanvas.transform.Find(animatorName);
            GameObject animatorGO = existing != null
                ? existing.gameObject
                : new GameObject(animatorName, typeof(RectTransform));

            if (existing == null)
            {
                animatorGO.transform.SetParent(overlayCanvas.transform, false);
                var rt = animatorGO.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            // Add the component if missing
            var animator = animatorGO.GetComponent<MamieCuisine.UI.IngredientFlyAnimator>()
                        ?? animatorGO.AddComponent<MamieCuisine.UI.IngredientFlyAnimator>();

            // ── 4. Create FlyingIconPool child (poolContainer) ──────────────────
            const string poolName = "FlyingIconPool";
            Transform poolTransform = animatorGO.transform.Find(poolName);
            GameObject poolGO = poolTransform != null
                ? poolTransform.gameObject
                : new GameObject(poolName, typeof(RectTransform));

            if (poolTransform == null)
            {
                poolGO.transform.SetParent(animatorGO.transform, false);
                var rt = poolGO.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            // ── 5. Wire serialized fields via SerializedObject ──────────────────
            var so = new SerializedObject(animator);

            // _poolContainer
            var poolContainerProp = so.FindProperty("_poolContainer");
            if (poolContainerProp != null)
                poolContainerProp.objectReferenceValue = poolGO.GetComponent<RectTransform>();

            // _flyingIconPrefab — load from Assets
            var prefabProp = so.FindProperty("_flyingIconPrefab");
            if (prefabProp != null && prefabProp.objectReferenceValue == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Prefabs/UI/FlyingIngredientIcon.prefab");
                if (prefab != null)
                    prefabProp.objectReferenceValue = prefab;
                else
                    Debug.LogWarning("[IngredientFlyAnimatorSetup] FlyingIngredientIcon.prefab not found at Assets/_Project/Prefabs/UI/. Wire _flyingIconPrefab manually.");
            }

            // _basketUI — find in scene
            var basketUIProp = so.FindProperty("_basketUI");
            if (basketUIProp != null && basketUIProp.objectReferenceValue == null)
            {
                var basketUI = Object.FindFirstObjectByType<MamieCuisine.UI.BasketUI>(FindObjectsInactive.Include);
                if (basketUI != null)
                    basketUIProp.objectReferenceValue = basketUI;
                else
                    Debug.LogWarning("[IngredientFlyAnimatorSetup] BasketUI not found in scene. Wire _basketUI manually.");
            }

            // _tileSpriteConfig — find in scene or load from Assets
            var spriteConfigProp = so.FindProperty("_tileSpriteConfig");
            if (spriteConfigProp != null && spriteConfigProp.objectReferenceValue == null)
            {
                // Try to find via MarketGameManager's GridView first
                var gridView = Object.FindFirstObjectByType<MamieCuisine.Gameplay.GridView>(FindObjectsInactive.Include);
                if (gridView != null)
                {
                    var gridViewSO = new SerializedObject(gridView);
                    var configInGrid = gridViewSO.FindProperty("_tileSpriteConfig");
                    if (configInGrid != null && configInGrid.objectReferenceValue != null)
                        spriteConfigProp.objectReferenceValue = configInGrid.objectReferenceValue;
                }

                if (spriteConfigProp.objectReferenceValue == null)
                {
                    // Fallback: find any SO_TileSpriteConfig in assets
                    var guids = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
                    if (guids.Length > 0)
                    {
                        var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                        spriteConfigProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                    }
                    else
                        Debug.LogWarning("[IngredientFlyAnimatorSetup] SO_TileSpriteConfig not found. Wire _tileSpriteConfig manually.");
                }
            }

            so.ApplyModifiedProperties();

            // ── 6. Assign to MarketGameManager._flyAnimatorObject ────────────────
            var mgrSO = new SerializedObject(mgr);
            var flyAnimProp = mgrSO.FindProperty("_flyAnimatorObject");
            if (flyAnimProp != null)
            {
                flyAnimProp.objectReferenceValue = animatorGO;
                mgrSO.ApplyModifiedProperties();
                Debug.Log("[IngredientFlyAnimatorSetup] MarketGameManager._flyAnimatorObject assigned.");
            }
            else
            {
                Debug.LogWarning("[IngredientFlyAnimatorSetup] _flyAnimatorObject field not found on MarketGameManager. Check field name.");
            }

            // ── 7. Mark scene dirty ──────────────────────────────────────────────
            EditorSceneManager.MarkSceneDirty(mgr.gameObject.scene);

            Debug.Log($"[IngredientFlyAnimatorSetup] Done! IngredientFlyAnimator wired under '{overlayCanvas.gameObject.name}'. Save the scene to persist.");
        }

        private static Canvas FindOrCreateOverlayCanvas()
        {
            // Prefer an existing overlay canvas with a HUD-like name
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay &&
                    (canvas.name.Contains("Hud") || canvas.name.Contains("HUD") ||
                     canvas.name.Contains("Market") || canvas.name.Contains("UI") ||
                     canvas.name.Contains("Overlay")))
                {
                    return canvas;
                }
            }

            // Fallback: any overlay canvas
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return canvas;
            }

            // Last resort: create one
            Debug.LogWarning("[IngredientFlyAnimatorSetup] No overlay canvas found, creating 'FlyAnimatorCanvas'.");
            var go = new GameObject("FlyAnimatorCanvas");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            go.AddComponent<UnityEngine.UI.CanvasScaler>();
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return c;
        }
    }
}
