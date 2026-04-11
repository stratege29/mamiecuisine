using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Popup shown when a new power-up is unlocked via milestone progression.
    /// Displays the power-up name, description, and a "Compris !" button.
    /// Created at runtime if not present in scene.
    /// Subscribes to PowerUpUnlockedEvent via GameEvents.
    /// </summary>
    public class PowerUpUnlockPopupUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private TextMeshProUGUI _inventoryText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private GameObject _panel;

        private System.Action _onDismissed;

        private void Awake()
        {
            if (_confirmButton != null)
                _confirmButton.onClick.AddListener(OnConfirmClicked);

            if (_panel != null)
                _panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.PowerUpUnlockedEvent>(OnPowerUpUnlocked);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.PowerUpUnlockedEvent>(OnPowerUpUnlocked);
        }

        private void OnDestroy()
        {
            if (_confirmButton != null)
                _confirmButton.onClick.RemoveListener(OnConfirmClicked);
        }

        /// <summary>
        /// Shows the unlock popup with the given text.
        /// Called via SendMessage from LevelFlowManager for cross-assembly compatibility.
        /// </summary>
        /// <param name="args">object[]: [string title, string description, System.Action onDismissed]</param>
        public void ShowUnlock(object[] args)
        {
            if (args == null || args.Length < 2) return;

            string title = args[0] as string ?? "";
            string description = args[1] as string ?? "";
            _onDismissed = args.Length > 2 ? args[2] as System.Action : null;

            Show(title, description);
        }

        /// <summary>
        /// Shows the unlock popup directly.
        /// </summary>
        public void Show(string title, string description, System.Action onDismissed = null)
        {
            _onDismissed = onDismissed;

            if (_titleText != null)
                _titleText.text = title;
            if (_descriptionText != null)
                _descriptionText.text = description;
            if (_inventoryText != null)
                _inventoryText.text = "1x ajoute a ton inventaire";

            if (_panel != null)
                _panel.SetActive(true);

            gameObject.SetActive(true);
        }

        private void OnPowerUpUnlocked(GameEvents.PowerUpUnlockedEvent evt)
        {
            Show(evt.TitleFR, evt.DescriptionFR);
        }

        private void OnConfirmClicked()
        {
            if (_panel != null)
                _panel.SetActive(false);

            var callback = _onDismissed;
            _onDismissed = null;
            callback?.Invoke();
        }

        #region Runtime Creation

        private static PowerUpUnlockPopupUI _runtimeInstance;

        /// <summary>
        /// Gets or creates a runtime instance of the popup.
        /// </summary>
        public static PowerUpUnlockPopupUI GetOrCreate()
        {
            if (_runtimeInstance != null) return _runtimeInstance;

            // Search for existing
            var existing = FindFirstObjectByType<PowerUpUnlockPopupUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                _runtimeInstance = existing;
                return existing;
            }

            // Create at runtime
            _runtimeInstance = CreateRuntime();
            return _runtimeInstance;
        }

        private static PowerUpUnlockPopupUI CreateRuntime()
        {
            // Canvas
            var canvasGO = new GameObject("PowerUpUnlockPopup_Canvas", typeof(RectTransform));
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            canvasGO.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGO.AddComponent<GraphicRaycaster>();
            DontDestroyOnLoad(canvasGO);

            // Dark overlay
            var overlayGO = CreateUI("Overlay", canvasGO.transform);
            var overlayRT = overlayGO.GetComponent<RectTransform>();
            overlayRT.anchorMin = Vector2.zero;
            overlayRT.anchorMax = Vector2.one;
            overlayRT.offsetMin = Vector2.zero;
            overlayRT.offsetMax = Vector2.zero;
            var overlayImg = overlayGO.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.6f);

            // Panel
            var panelGO = CreateUI("Panel", overlayGO.transform);
            var panelRT = panelGO.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.1f, 0.25f);
            panelRT.anchorMax = new Vector2(0.9f, 0.75f);
            panelRT.offsetMin = Vector2.zero;
            panelRT.offsetMax = Vector2.zero;
            var panelImg = panelGO.AddComponent<Image>();
            panelImg.color = new Color(0.15f, 0.1f, 0.05f, 0.95f);

            // Title
            var titleGO = CreateUI("Title", panelGO.transform);
            var titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.05f, 0.75f);
            titleRT.anchorMax = new Vector2(0.95f, 0.95f);
            titleRT.offsetMin = Vector2.zero;
            titleRT.offsetMax = Vector2.zero;
            var titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.text = "NOUVEAU POWER-UP !";
            UITypography.ApplyImpact(titleText, UITypography.Size.Title);
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(1f, 0.85f, 0.2f);

            // Description
            var descGO = CreateUI("Description", panelGO.transform);
            var descRT = descGO.GetComponent<RectTransform>();
            descRT.anchorMin = new Vector2(0.1f, 0.35f);
            descRT.anchorMax = new Vector2(0.9f, 0.72f);
            descRT.offsetMin = Vector2.zero;
            descRT.offsetMax = Vector2.zero;
            var descText = descGO.AddComponent<TextMeshProUGUI>();
            descText.text = "";
            UITypography.ApplyPrimary(descText, UITypography.Size.Body);
            descText.alignment = TextAlignmentOptions.Center;
            descText.enableWordWrapping = true;
            descText.color = Color.white;

            // Inventory note
            var invGO = CreateUI("InventoryNote", panelGO.transform);
            var invRT = invGO.GetComponent<RectTransform>();
            invRT.anchorMin = new Vector2(0.1f, 0.2f);
            invRT.anchorMax = new Vector2(0.9f, 0.35f);
            invRT.offsetMin = Vector2.zero;
            invRT.offsetMax = Vector2.zero;
            var invText = invGO.AddComponent<TextMeshProUGUI>();
            invText.text = "1x ajoute a ton inventaire";
            UITypography.ApplyPrimary(invText, UITypography.Size.CaptionSmall);
            invText.fontStyle = FontStyles.Italic;
            invText.alignment = TextAlignmentOptions.Center;
            invText.color = new Color(0.7f, 0.9f, 0.7f);

            // Button
            var btnGO = CreateUI("ConfirmButton", panelGO.transform);
            var btnRT = btnGO.GetComponent<RectTransform>();
            btnRT.anchorMin = new Vector2(0.25f, 0.05f);
            btnRT.anchorMax = new Vector2(0.75f, 0.18f);
            btnRT.offsetMin = Vector2.zero;
            btnRT.offsetMax = Vector2.zero;
            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.6f, 0.2f);
            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = btnImg;

            var btnTextGO = CreateUI("ButtonText", btnGO.transform);
            var btnTextRT = btnTextGO.GetComponent<RectTransform>();
            btnTextRT.anchorMin = Vector2.zero;
            btnTextRT.anchorMax = Vector2.one;
            btnTextRT.offsetMin = Vector2.zero;
            btnTextRT.offsetMax = Vector2.zero;
            var btnText = btnTextGO.AddComponent<TextMeshProUGUI>();
            btnText.text = "Compris !";
            UITypography.ApplyPrimary(btnText, UITypography.Size.Caption);
            btnText.fontStyle = FontStyles.Bold;
            btnText.alignment = TextAlignmentOptions.Center;
            btnText.color = Color.white;

            // Wire component
            var popup = canvasGO.AddComponent<PowerUpUnlockPopupUI>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var t = typeof(PowerUpUnlockPopupUI);
            t.GetField("_titleText", flags)?.SetValue(popup, titleText);
            t.GetField("_descriptionText", flags)?.SetValue(popup, descText);
            t.GetField("_inventoryText", flags)?.SetValue(popup, invText);
            t.GetField("_confirmButton", flags)?.SetValue(popup, btn);
            t.GetField("_panel", flags)?.SetValue(popup, overlayGO);

            overlayGO.SetActive(false);

            Debug.Log("[PowerUpUnlockPopupUI] Created runtime popup");
            return popup;
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static new T FindFirstObjectByType<T>(FindObjectsInactive mode) where T : Object
        {
            var results = Object.FindObjectsByType<T>(mode, FindObjectsSortMode.None);
            return results.Length > 0 ? results[0] : null;
        }

        #endregion
    }
}
