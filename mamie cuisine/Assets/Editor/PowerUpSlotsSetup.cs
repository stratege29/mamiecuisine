using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.UI;
using MamieCuisine.Gameplay;

/// <summary>
/// Editor tool: Creates PowerUpSlotsHUD hierarchy and wires it into
/// KitchenHudUI, MarketHudUI, and GameManagers.
///
/// Menu: Mamie Cuisine > Setup PowerUp Slots HUD
/// </summary>
public class PowerUpSlotsSetup : EditorWindow
{
    [MenuItem("Mamie Cuisine/Setup PowerUp Slots HUD")]
    public static void SetupPowerUpSlotsHUD()
    {
        // --- Create for Kitchen HUD ---
        var kitchenHud = FindFirstObjectByType<KitchenHudUI>(FindObjectsInactive.Include);
        if (kitchenHud != null)
        {
            var existingSlots = FindChildRecursive(kitchenHud.transform, "PowerUpSlotsHUD");
            if (existingSlots != null)
            {
                // Delete existing and recreate
                Undo.DestroyObjectImmediate(existingSlots.gameObject);
                Debug.Log("[PowerUpSlotsSetup] Removed existing PowerUpSlotsHUD from KitchenHud.");
            }

            // Find SafeArea child (Sprint11UISetup places all UI inside SafeArea)
            Transform kitchenParent = FindChildRecursive(kitchenHud.transform, "SafeArea");
            if (kitchenParent == null) kitchenParent = kitchenHud.transform;

            // Remove old PowerUpZone placeholder if it exists
            var oldPowerUpZone = FindChildRecursive(kitchenParent, "PowerUpZone");
            if (oldPowerUpZone != null)
            {
                Undo.DestroyObjectImmediate(oldPowerUpZone.gameObject);
                Debug.Log("[PowerUpSlotsSetup] Removed old PowerUpZone placeholder.");
            }

            var slotsHUD = CreatePowerUpSlotsHUD(kitchenParent);
            WireToKitchenHud(kitchenHud, slotsHUD);
            Debug.Log("[PowerUpSlotsSetup] PowerUpSlotsHUD created and wired into KitchenHudUI.");
        }
        else
        {
            Debug.LogWarning("[PowerUpSlotsSetup] KitchenHudUI not found in scene.");
        }

        // --- Create for Market HUD ---
        var marketHud = FindFirstObjectByType<MarketHudUI>(FindObjectsInactive.Include);
        if (marketHud != null)
        {
            var existingSlots = FindChildRecursive(marketHud.transform, "PowerUpSlotsHUD");
            if (existingSlots != null)
            {
                Undo.DestroyObjectImmediate(existingSlots.gameObject);
                Debug.Log("[PowerUpSlotsSetup] Removed existing PowerUpSlotsHUD from MarketHud.");
            }

            // Find SafeArea child
            Transform marketParent = FindChildRecursive(marketHud.transform, "SafeArea");
            if (marketParent == null) marketParent = marketHud.transform;

            // Remove old PowerUpZone placeholder if it exists
            var oldPowerUpZone = FindChildRecursive(marketParent, "PowerUpZone");
            if (oldPowerUpZone != null)
            {
                Undo.DestroyObjectImmediate(oldPowerUpZone.gameObject);
                Debug.Log("[PowerUpSlotsSetup] Removed old PowerUpZone placeholder from Market.");
            }

            var slotsHUD = CreatePowerUpSlotsHUD(marketParent);
            WireToMarketHud(marketHud, slotsHUD);
            Debug.Log("[PowerUpSlotsSetup] PowerUpSlotsHUD created and wired into MarketHudUI.");
        }
        else
        {
            Debug.LogWarning("[PowerUpSlotsSetup] MarketHudUI not found in scene.");
        }

        // --- Wire to GameManagers ---
        WireToGameManagers();

        EditorUtility.DisplayDialog("PowerUp Slots Setup",
            "PowerUpSlotsHUD created and wired.\nCheck Console for details.", "OK");
    }

    /// <summary>
    /// Creates the PowerUpSlotsHUD GameObject hierarchy under the given parent.
    /// Returns the PowerUpSlotsHUD component.
    /// </summary>
    private static PowerUpSlotsHUD CreatePowerUpSlotsHUD(Transform parent)
    {
        // Root: PowerUpSlotsHUD
        var hudGO = new GameObject("PowerUpSlotsHUD");
        hudGO.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(hudGO, "Create PowerUpSlotsHUD");

        var hudRect = hudGO.AddComponent<RectTransform>();
        // Anchor bottom-center
        hudRect.anchorMin = new Vector2(0.1f, 0f);
        hudRect.anchorMax = new Vector2(0.9f, 0.1f);
        hudRect.offsetMin = Vector2.zero;
        hudRect.offsetMax = Vector2.zero;

        // HorizontalLayoutGroup
        var layout = hudGO.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        // PowerUpSlotsHUD component
        var slotsHUD = hudGO.AddComponent<PowerUpSlotsHUD>();

        // Create 4 slot children
        PowerUpSlotView[] slotViews = new PowerUpSlotView[4];
        for (int i = 0; i < 4; i++)
        {
            slotViews[i] = CreateSlotView(hudGO.transform, $"Slot_{i}");
        }

        // Wire the _slots array on PowerUpSlotsHUD
        SerializedObject hudSO = new SerializedObject(slotsHUD);
        var slotsArrayProp = hudSO.FindProperty("_slots");
        slotsArrayProp.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            slotsArrayProp.GetArrayElementAtIndex(i).objectReferenceValue = slotViews[i];
        }
        hudSO.ApplyModifiedPropertiesWithoutUndo();

        return slotsHUD;
    }

    /// <summary>
    /// Creates a single PowerUpSlotView GameObject (64x64) with all sub-elements.
    /// </summary>
    private static PowerUpSlotView CreateSlotView(Transform parent, string name)
    {
        // Slot root (64x64)
        var slotGO = new GameObject(name);
        slotGO.transform.SetParent(parent, false);
        var slotRect = slotGO.AddComponent<RectTransform>();
        slotRect.sizeDelta = new Vector2(64, 64);

        // Background image (gives the slot a visible area)
        var bgImage = slotGO.AddComponent<Image>();
        bgImage.color = new Color(0.2f, 0.15f, 0.1f, 0.6f); // Dark semi-transparent

        // Icon Image (centered, fills slot)
        var iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(slotGO.transform, false);
        var iconRect = iconGO.AddComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.1f, 0.1f);
        iconRect.anchorMax = new Vector2(0.9f, 0.9f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;
        var iconImage = iconGO.AddComponent<Image>();
        iconImage.color = Color.white;
        iconGO.SetActive(false); // Hidden by default (empty state)

        // Badge root (24x24 circle, anchored top-right)
        var badgeGO = new GameObject("Badge");
        badgeGO.transform.SetParent(slotGO.transform, false);
        var badgeRect = badgeGO.AddComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0.65f, 0.65f);
        badgeRect.anchorMax = new Vector2(1f, 1f);
        badgeRect.offsetMin = Vector2.zero;
        badgeRect.offsetMax = Vector2.zero;
        var badgeBgImage = badgeGO.AddComponent<Image>();
        badgeBgImage.color = new Color(0.9f, 0.2f, 0.2f, 1f); // Red circle
        badgeGO.SetActive(false); // Hidden by default

        // Badge text
        var badgeTextGO = new GameObject("BadgeText");
        badgeTextGO.transform.SetParent(badgeGO.transform, false);
        var badgeTextRect = badgeTextGO.AddComponent<RectTransform>();
        badgeTextRect.anchorMin = Vector2.zero;
        badgeTextRect.anchorMax = Vector2.one;
        badgeTextRect.offsetMin = Vector2.zero;
        badgeTextRect.offsetMax = Vector2.zero;
        var badgeText = badgeTextGO.AddComponent<Text>();
        badgeText.text = "0";
        badgeText.alignment = TextAnchor.MiddleCenter;
        badgeText.fontSize = 14;
        badgeText.color = Color.white;
        badgeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Highlight border (hidden by default)
        var highlightGO = new GameObject("HighlightBorder");
        highlightGO.transform.SetParent(slotGO.transform, false);
        var highlightRect = highlightGO.AddComponent<RectTransform>();
        highlightRect.anchorMin = Vector2.zero;
        highlightRect.anchorMax = Vector2.one;
        highlightRect.offsetMin = new Vector2(-3, -3);
        highlightRect.offsetMax = new Vector2(3, 3);
        var highlightImage = highlightGO.AddComponent<Image>();
        highlightImage.color = new Color(1f, 0.85f, 0f, 0.8f); // Gold highlight
        // Make it a border by setting as background (behind slot content)
        highlightGO.transform.SetAsFirstSibling();
        highlightGO.SetActive(false);

        // Empty overlay ("+" text)
        var emptyOverlayGO = new GameObject("EmptyOverlay");
        emptyOverlayGO.transform.SetParent(slotGO.transform, false);
        var emptyRect = emptyOverlayGO.AddComponent<RectTransform>();
        emptyRect.anchorMin = Vector2.zero;
        emptyRect.anchorMax = Vector2.one;
        emptyRect.offsetMin = Vector2.zero;
        emptyRect.offsetMax = Vector2.zero;
        var emptyText = emptyOverlayGO.AddComponent<Text>();
        emptyText.text = "+";
        emptyText.alignment = TextAnchor.MiddleCenter;
        emptyText.fontSize = 32;
        emptyText.color = new Color(1f, 1f, 1f, 0.4f);
        emptyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Button component on slot root
        var button = slotGO.AddComponent<Button>();
        button.targetGraphic = bgImage;
        button.interactable = false; // Starts as empty/non-interactable

        // Add PowerUpSlotView component and wire fields
        var slotView = slotGO.AddComponent<PowerUpSlotView>();
        SerializedObject slotSO = new SerializedObject(slotView);
        slotSO.FindProperty("_iconImage").objectReferenceValue = iconImage;
        slotSO.FindProperty("_badgeRoot").objectReferenceValue = badgeGO;
        slotSO.FindProperty("_badgeText").objectReferenceValue = badgeText;
        slotSO.FindProperty("_highlightBorder").objectReferenceValue = highlightGO;
        slotSO.FindProperty("_button").objectReferenceValue = button;
        slotSO.FindProperty("_emptyOverlay").objectReferenceValue = emptyOverlayGO;
        slotSO.ApplyModifiedPropertiesWithoutUndo();

        return slotView;
    }

    private static void WireToKitchenHud(KitchenHudUI kitchenHud, PowerUpSlotsHUD slotsHUD)
    {
        SerializedObject so = new SerializedObject(kitchenHud);
        so.FindProperty("_powerUpSlotsHUD").objectReferenceValue = slotsHUD;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireToMarketHud(MarketHudUI marketHud, PowerUpSlotsHUD slotsHUD)
    {
        SerializedObject so = new SerializedObject(marketHud);
        so.FindProperty("_powerUpSlotsHUD").objectReferenceValue = slotsHUD;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WireToGameManagers()
    {
        // Find KitchenGameManager and wire _activeBonusUIObject
        var kitchenGMs = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var mb in kitchenGMs)
        {
            if (mb.GetType().Name == "KitchenGameManager")
            {
                var kitchenSlotsHUD = FindFirstObjectByType<KitchenHudUI>(FindObjectsInactive.Include);
                if (kitchenSlotsHUD != null)
                {
                    var slotsHUD = FindChildRecursive(kitchenSlotsHUD.transform, "PowerUpSlotsHUD");
                    if (slotsHUD != null)
                    {
                        SerializedObject so = new SerializedObject(mb);
                        var prop = so.FindProperty("_activeBonusUIObject");
                        if (prop != null)
                        {
                            prop.objectReferenceValue = slotsHUD.gameObject;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            Debug.Log("[PowerUpSlotsSetup] Wired _activeBonusUIObject on KitchenGameManager.");
                        }
                    }
                }
                break;
            }
        }

        // Find MarketGameManager and wire _activeBonusUIObject
        foreach (var mb in kitchenGMs)
        {
            if (mb.GetType().Name == "MarketGameManager")
            {
                var marketHud = FindFirstObjectByType<MarketHudUI>(FindObjectsInactive.Include);
                if (marketHud != null)
                {
                    var slotsHUD = FindChildRecursive(marketHud.transform, "PowerUpSlotsHUD");
                    if (slotsHUD != null)
                    {
                        SerializedObject so = new SerializedObject(mb);
                        var prop = so.FindProperty("_activeBonusUIObject");
                        if (prop != null)
                        {
                            prop.objectReferenceValue = slotsHUD.gameObject;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            Debug.Log("[PowerUpSlotsSetup] Wired _activeBonusUIObject on MarketGameManager.");
                        }
                    }
                }
                break;
            }
        }
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            var result = FindChildRecursive(child, name);
            if (result != null) return result;
        }
        return null;
    }

    private static T FindFirstObjectByType<T>(FindObjectsInactive includeInactive) where T : Object
    {
        var results = Object.FindObjectsByType<T>(includeInactive, FindObjectsSortMode.None);
        return results.Length > 0 ? results[0] : null;
    }
}
