using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Auto-wires all serialized fields on IngredientPurchasePopupUI by searching
    /// child GameObjects by name. Works on both prefab and scene instances.
    ///
    /// Run via menu: Mamie Cuisine > Wire Ingredient Purchase Popup
    /// </summary>
    public static class IngredientPurchasePopupWiring
    {
        [MenuItem("Mamie Cuisine/Wire Ingredient Purchase Popup")]
        public static void Wire()
        {
            // Find the popup in the scene or prefab stage
            var popup = FindPopup();
            if (popup == null)
            {
                // Try opening the prefab
                string prefabPath = "Assets/_Project/Prefabs/UI/IngredientPurchasePopup.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab != null)
                {
                    popup = prefab;
                }
                else
                {
                    EditorUtility.DisplayDialog("Error",
                        "IngredientPurchasePopup not found in scene or prefab!", "OK");
                    return;
                }
            }

            var ui = popup.GetComponent<MamieCuisine.UI.IngredientPurchasePopupUI>();
            if (ui == null)
            {
                EditorUtility.DisplayDialog("Error",
                    "IngredientPurchasePopupUI component not found!", "OK");
                return;
            }

            var so = new SerializedObject(ui);

            // Popup Structure
            SetRef(so, "_popupCanvasGroup", popup.GetComponent<CanvasGroup>());
            SetRef(so, "_panelRT", FindChild<RectTransform>(popup, "Panel"));
            SetRef(so, "_backdropImage", FindChild<Image>(popup, "Backdrop"));
            SetRef(so, "_panelBackground", FindChild<Image>(popup, "Panel"));

            // Title
            SetRef(so, "_titleText", FindChild<TextMeshProUGUI>(popup, "Title"));
            SetRef(so, "_titleDivider", FindChild<Image>(popup, "TitleDivider"));

            // Ingredient Slots
            for (int i = 0; i < 3; i++)
            {
                string slotName = $"IngredientSlot_{i}";
                var slot = FindChildGO(popup, slotName);
                SetArrayRef(so, "_ingredientSlots", i, slot);

                if (slot != null)
                {
                    SetArrayRef(so, "_ingredientIcons", i, FindChild<Image>(slot, "Icon"));
                    SetArrayRef(so, "_ingredientBgs", i, FindChild<Image>(slot, "IconBg"));
                    SetArrayRef(so, "_ingredientNames", i, FindChild<TextMeshProUGUI>(slot, "Name"));
                    SetArrayRef(so, "_ingredientBorders", i, FindChild<Image>(slot, "Border"));
                }
            }

            // Description & Balance
            SetRef(so, "_descriptionText", FindChild<TextMeshProUGUI>(popup, "Description"));
            var balanceRow = FindChildGO(popup, "BalanceRow");
            if (balanceRow != null)
            {
                SetRef(so, "_balanceText", FindChild<TextMeshProUGUI>(balanceRow, "BalanceText"));
                SetRef(so, "_caurisIcon", FindChild<Image>(balanceRow, "CaurisIcon"));
            }
            else
            {
                SetRef(so, "_balanceText", FindChild<TextMeshProUGUI>(popup, "BalanceText"));
                SetRef(so, "_caurisIcon", FindChild<Image>(popup, "CaurisIcon"));
            }

            // Buttons
            WireButton(so, popup, "BuyButton", "_buyButton", "_buyButtonText", "_buyButtonImage");
            WireButton(so, popup, "WatchAdButton", "_watchAdButton", "_watchAdButtonText", "_watchAdButtonImage");
            WireButton(so, popup, "DeclineButton", "_declineButton", "_declineButtonText", "_declineButtonImage");

            // Theme - find MapSpriteConfig asset
            var spriteConfigs = AssetDatabase.FindAssets("t:MapSpriteConfig");
            if (spriteConfigs.Length > 0)
            {
                var config = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.MapSpriteConfig>(
                    AssetDatabase.GUIDToAssetPath(spriteConfigs[0]));
                SetRef(so, "_spriteConfig", config);
            }

            // TileSpriteConfig
            var tileConfigs = AssetDatabase.FindAssets("t:SO_TileSpriteConfig");
            if (tileConfigs.Length > 0)
            {
                var config = AssetDatabase.LoadAssetAtPath<MamieCuisine.Data.SO_TileSpriteConfig>(
                    AssetDatabase.GUIDToAssetPath(tileConfigs[0]));
                SetRef(so, "_tileSpriteConfig", config);
            }

            so.ApplyModifiedProperties();

            // Mark dirty
            EditorUtility.SetDirty(ui);
            if (PrefabUtility.IsPartOfPrefabInstance(popup))
                PrefabUtility.RecordPrefabInstancePropertyModifications(ui);

            Debug.Log("[IngredientPurchasePopupWiring] All fields wired successfully.");
            EditorUtility.DisplayDialog("Wiring Complete",
                "IngredientPurchasePopupUI fields wired.\n\nSave the scene/prefab to persist.",
                "OK");
        }

        // ─── Helpers ─────────────────────────────────────────────

        private static GameObject FindPopup()
        {
            // Search in scene
            var all = Object.FindObjectsByType<MamieCuisine.UI.IngredientPurchasePopupUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all.Length > 0) return all[0].gameObject;
            return null;
        }

        private static T FindChild<T>(GameObject parent, string name) where T : Component
        {
            var children = parent.GetComponentsInChildren<T>(true);
            foreach (var c in children)
            {
                if (c.gameObject.name == name)
                    return c;
            }
            return null;
        }

        private static GameObject FindChildGO(GameObject parent, string name)
        {
            var transforms = parent.GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (t.gameObject.name == name)
                    return t.gameObject;
            }
            return null;
        }

        private static void SetRef(SerializedObject so, string propName, Object value)
        {
            var prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                if (value == null)
                    Debug.LogWarning($"[Wiring] {propName} → null (not found)");
            }
        }

        private static void SetArrayRef(SerializedObject so, string arrayPropName, int index, Object value)
        {
            var prop = so.FindProperty(arrayPropName);
            if (prop != null && prop.isArray)
            {
                if (prop.arraySize <= index)
                    prop.arraySize = index + 1;
                prop.GetArrayElementAtIndex(index).objectReferenceValue = value;
                if (value == null)
                    Debug.LogWarning($"[Wiring] {arrayPropName}[{index}] → null (not found)");
            }
        }

        private static void WireButton(SerializedObject so, GameObject root,
            string buttonName, string btnProp, string txtProp, string imgProp)
        {
            var btnGO = FindChildGO(root, buttonName);
            if (btnGO != null)
            {
                SetRef(so, btnProp, btnGO.GetComponent<Button>());
                SetRef(so, txtProp, FindChild<TextMeshProUGUI>(btnGO, "Text"));
                SetRef(so, imgProp, btnGO.GetComponent<Image>());
            }
            else
            {
                Debug.LogWarning($"[Wiring] Button '{buttonName}' not found");
            }
        }
    }
}
