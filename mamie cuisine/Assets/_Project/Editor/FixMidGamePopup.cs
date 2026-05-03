using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MamieCuisine.Editor
{
    /// <summary>
    /// Re-wires MidGamePowerUpPopupUI references on all instances in the current scene.
    /// Run via menu: Mamie Cuisine > Fix MidGame Popup Wiring
    /// </summary>
    public static class FixMidGamePopup
    {
        [MenuItem("Mamie Cuisine/Fix MidGame Popup Wiring")]
        public static void Fix()
        {
            var popups = Object.FindObjectsByType<MamieCuisine.UI.MidGamePowerUpPopupUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (popups.Length == 0)
            {
                EditorUtility.DisplayDialog("Not Found",
                    "No MidGamePowerUpPopupUI found in scene.\nOpen Gameplay.unity first.", "OK");
                return;
            }

            int fixed_ = 0;
            foreach (var popup in popups)
            {
                var go = popup.gameObject;
                var so = new SerializedObject(popup);

                // _panel: child named "Panel" or the first child with an Image
                var panel = FindChild(go, "Panel");
                if (panel != null)
                    SetRef(so, "_panel", panel);

                // _itemContainer: child named "ItemContainer" or "Content" under Panel
                var container = FindChild(go, "ItemContainer");
                if (container == null) container = FindChild(go, "Content");
                if (container != null)
                    SetRef(so, "_itemContainer", container.transform);

                // _itemTemplate: child named "ItemTemplate" or "PowerUpItemTemplate"
                var template = FindChild(go, "ItemTemplate");
                if (template == null) template = FindChild(go, "PowerUpItemTemplate");
                if (template == null) template = FindChild(go, "Item");
                if (template != null)
                    SetRef(so, "_itemTemplate", template);

                // _closeButton: child named "CloseButton" or "CloseBtn"
                var closeBtn = FindChildComponent<Button>(go, "CloseButton");
                if (closeBtn == null) closeBtn = FindChildComponent<Button>(go, "CloseBtn");
                if (closeBtn == null) closeBtn = FindChildComponent<Button>(go, "Close");
                if (closeBtn != null)
                    SetRef(so, "_closeButton", closeBtn);

                // _titleText: child named "Title"
                var title = FindChildComponent<TextMeshProUGUI>(go, "Title");
                if (title != null)
                    SetRef(so, "_titleText", title);

                // _caurisBalanceText: child named "CaurisBalance" or "BalanceText"
                var balance = FindChildComponent<TextMeshProUGUI>(go, "CaurisBalance");
                if (balance == null) balance = FindChildComponent<TextMeshProUGUI>(go, "BalanceText");
                if (balance == null) balance = FindChildComponent<TextMeshProUGUI>(go, "CaurisText");
                if (balance != null)
                    SetRef(so, "_caurisBalanceText", balance);

                // _overlayButton: Button on "Overlay" or "Backdrop"
                var overlay = FindChildComponent<Button>(go, "Overlay");
                if (overlay == null) overlay = FindChildComponent<Button>(go, "Backdrop");
                if (overlay != null)
                    SetRef(so, "_overlayButton", overlay);

                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(popup);
                fixed_++;

                Debug.Log($"[FixMidGamePopup] Wired '{go.name}' (parent: {go.transform.parent?.name})");
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            EditorUtility.DisplayDialog("MidGame Popup Fixed",
                $"Re-wired {fixed_} MidGamePowerUpPopupUI instances.\n\nSave the scene (Ctrl+S).",
                "OK");
        }

        private static GameObject FindChild(GameObject parent, string name)
        {
            var transforms = parent.GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (t != parent.transform && t.gameObject.name == name)
                    return t.gameObject;
            }
            return null;
        }

        private static T FindChildComponent<T>(GameObject parent, string name) where T : Component
        {
            var components = parent.GetComponentsInChildren<T>(true);
            foreach (var c in components)
            {
                if (c.gameObject.name == name)
                    return c;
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
                    Debug.LogWarning($"[FixMidGamePopup] {propName} → null");
                else
                    Debug.Log($"[FixMidGamePopup] {propName} → {value.name}");
            }
        }
    }
}
