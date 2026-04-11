using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Economy;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Compact popup for purchasing power-ups mid-game.
    /// Shown when the player taps an empty power-up slot during gameplay.
    /// Pauses gameplay while open; auto-resumes on close.
    ///
    /// Layout (built by GameplayUISetupEditor):
    ///   - Dark overlay (blocks input to grid)
    ///   - Centered panel with title "ACHETER UN POUVOIR"
    ///   - Vertical list of available power-ups (icon + name + cost)
    ///   - Close button (X)
    ///
    /// Prefab lives under MarketHud/KitchenHud, wired via SendMessage.
    /// </summary>
    public class MidGamePowerUpPopupUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private Transform _itemContainer;
        [SerializeField] private GameObject _itemTemplate;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TextMeshProUGUI _titleText;
        [SerializeField] private TextMeshProUGUI _caurisBalanceText;

        private int _targetSlotIndex;
        private System.Action<PowerUpType, int> _onPurchased;
        private System.Action _onClosed;
        private List<GameObject> _spawnedItems = new List<GameObject>();

        [SerializeField] private Button _overlayButton;

        private void Awake()
        {
            if (_closeButton != null)
                _closeButton.onClick.AddListener(Close);

            if (_overlayButton != null)
                _overlayButton.onClick.AddListener(Close);

            // Don't touch panel/root visibility here — the factory or prefab handles initial state
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
                _closeButton.onClick.RemoveListener(Close);
            if (_overlayButton != null)
                _overlayButton.onClick.RemoveListener(Close);
        }

        /// <summary>
        /// SendMessage-compatible overload accepting MidGamePopupArgs.
        /// </summary>
        public void Show(MidGamePopupArgs args)
        {
            Show(args.StageType, args.SlotIndex, args.OnPurchased, args.OnClosed);
        }

        /// <summary>
        /// Opens the popup showing purchasable power-ups for the given stage.
        /// </summary>
        /// <param name="stageType">"Market" or "Kitchen"</param>
        /// <param name="slotIndex">Which slot to fill on purchase</param>
        /// <param name="onPurchased">Callback(PowerUpType, slotIndex) when a purchase succeeds</param>
        /// <param name="onClosed">Callback when popup closes (for resume)</param>
        public void Show(string stageType, int slotIndex, System.Action<PowerUpType, int> onPurchased, System.Action onClosed)
        {
            _targetSlotIndex = slotIndex;
            _onPurchased = onPurchased;
            _onClosed = onClosed;

            ClearItems();

            if (_titleText != null)
                _titleText.text = "ACHETER UN POUVOIR";

            UpdateCaurisDisplay();

            // Get available power-ups for this stage
            var available = PowerUpTypeHelper.GetMidGamePowerUps(stageType);

            foreach (var type in available)
            {
                CreateItem(type);
            }

            // Activate root (overlay + panel) — was hidden to avoid blocking input
            gameObject.SetActive(true);

            if (_panel != null)
            {
                _panel.SetActive(true);
                _panel.transform.localScale = Vector3.one * 0.8f;
                _panel.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack).SetUpdate(true);
            }

            Debug.Log($"[MidGamePowerUpPopupUI] Opened for {stageType}, slot {slotIndex}. {available.Length} power-ups available.");
        }

        /// <summary>
        /// Creates a single purchasable power-up row in the popup.
        /// </summary>
        private void CreateItem(PowerUpType type)
        {
            if (_itemTemplate == null || _itemContainer == null) return;

            var item = Instantiate(_itemTemplate, _itemContainer);
            item.SetActive(true);
            _spawnedItems.Add(item);

            // Icon
            var iconImage = item.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null)
                iconImage.sprite = PowerUpTypeHelper.GetIcon(type);

            // Name
            var nameText = item.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            if (nameText != null)
                nameText.text = PowerUpTypeHelper.GetDisplayName(type);

            // Cost (with surcoat)
            int midGameCost = PowerUpTypeHelper.GetMidGameCost(type);
            bool canAfford = CaurisManager.CanAfford(midGameCost);

            var costText = item.transform.Find("Cost")?.GetComponent<TextMeshProUGUI>();
            if (costText != null)
            {
                costText.text = $"{midGameCost}c";
                costText.color = canAfford ? new Color(1f, 0.85f, 0f) : new Color(0.5f, 0.5f, 0.5f);
            }

            // Button
            var button = item.GetComponent<Button>();
            if (button == null)
                button = item.AddComponent<Button>();

            // Always interactable — unaffordable items give shake feedback instead of being dead
            button.interactable = true;

            var capturedType = type;
            var capturedCost = midGameCost;
            var capturedCanAfford = canAfford;
            var capturedItem = item;
            button.onClick.AddListener(() =>
            {
                if (capturedCanAfford)
                    OnItemClicked(capturedType, capturedCost);
                else
                    OnItemClickedNoFunds(capturedItem);
            });

            // Dim the whole row if unaffordable
            var canvasGroup = item.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = item.AddComponent<CanvasGroup>();
            canvasGroup.alpha = canAfford ? 1f : 0.5f;
        }

        private void OnItemClickedNoFunds(GameObject item)
        {
            if (item == null) return;

            // Shake the row
            var rect = item.GetComponent<RectTransform>();
            if (rect != null)
            {
                var startPos = rect.anchoredPosition;
                rect.DOShakeAnchorPos(0.4f, new Vector2(15f, 0f), 12, 0f, false, true, ShakeRandomnessMode.Harmonic)
                    .SetUpdate(true)
                    .OnComplete(() => rect.anchoredPosition = startPos);
            }

            // Flash cost text red
            var costText = item.transform.Find("Cost")?.GetComponent<TextMeshProUGUI>();
            if (costText != null)
            {
                var origColor = costText.color;
                costText.DOColor(new Color(1f, 0.2f, 0.2f), 0.1f)
                    .SetLoops(2, LoopType.Yoyo)
                    .SetUpdate(true)
                    .OnComplete(() => costText.color = origColor);
            }

            // Toast message
            SpawnToast("Pas assez de cauris !", new Color(1f, 0.35f, 0.25f));

            // Mamie comment via PowerUpActivationFailed (VoiceManager listens)
            GameEvents.Publish(new GameEvents.PowerUpActivationFailedEvent
            {
                PowerUpType = "MidGamePurchase",
                Reason = "PasAssezCauris"
            });

            Debug.Log("[MidGamePowerUpPopupUI] Not enough cauris — shake feedback.");
        }

        private void OnItemClicked(PowerUpType type, int cost)
        {
            if (!CaurisManager.CanAfford(cost))
            {
                Debug.LogWarning($"[MidGamePowerUpPopupUI] Cannot afford {type} ({cost}c)");
                return;
            }

            bool spent = CaurisManager.Spend(cost, $"MidGamePurchase_{type}");
            if (!spent) return;

            Debug.Log($"[MidGamePowerUpPopupUI] Purchased {type} for {cost}c (surcoat x{GameConstants.MIDGAME_POWERUP_PRICE_MULTIPLIER})");

            var purchasedType = type;
            var slotIndex = _targetSlotIndex;
            var callback = _onPurchased;

            Close();

            callback?.Invoke(purchasedType, slotIndex);
        }

        /// <summary>
        /// Closes the popup and invokes the onClosed callback for resume.
        /// </summary>
        public void Close()
        {
            if (_panel != null)
            {
                _panel.transform.DOScale(Vector3.one * 0.8f, 0.15f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        _panel.SetActive(false);
                        ClearItems();
                        // Hide entire root to stop overlay from blocking input
                        gameObject.SetActive(false);
                    });
            }
            else
            {
                ClearItems();
                gameObject.SetActive(false);
            }

            var onClosed = _onClosed;
            _onClosed = null;
            _onPurchased = null;
            onClosed?.Invoke();
        }

        private void UpdateCaurisDisplay()
        {
            if (_caurisBalanceText != null)
                _caurisBalanceText.text = $"{CaurisManager.Balance}c";
        }

        private void SpawnToast(string text, Color color)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var toastGO = new GameObject("Toast");
            toastGO.transform.SetParent(canvas.transform, false);

            var toastText = toastGO.AddComponent<TextMeshProUGUI>();
            toastText.text = text;
            UITypography.ApplyImpact(toastText, UITypography.Size.Body);
            toastText.fontStyle = FontStyles.Bold;
            toastText.color = color;
            toastText.alignment = TextAlignmentOptions.Center;
            toastText.raycastTarget = false;
            toastText.enableWordWrapping = false;
            toastText.overflowMode = TextOverflowModes.Overflow;

            var rect = toastGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400, 50);
            rect.anchoredPosition = Vector2.zero;

            DOTween.Sequence()
                .Append(rect.DOAnchorPosY(80f, 1.2f).SetEase(Ease.OutQuad))
                .Join(toastText.DOFade(0f, 1.2f).SetEase(Ease.InQuad).SetDelay(0.5f))
                .SetUpdate(true)
                .OnComplete(() => Destroy(toastGO));
        }

        private void ClearItems()
        {
            foreach (var item in _spawnedItems)
            {
                if (item != null) Destroy(item);
            }
            _spawnedItems.Clear();
        }

        /// <summary>
        /// Creates a fully functional MidGamePowerUpPopupUI at runtime under the given canvas.
        /// Called automatically by GameManagers if no prefab exists in the scene.
        /// </summary>
        public static GameObject CreateRuntimePopup(Transform canvasTransform)
        {

            // Root
            var root = new GameObject("MidGamePowerUpPopup");
            root.transform.SetParent(canvasTransform, false);
            var rootRect = root.AddComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Dark overlay (tap to close)
            var overlay = new GameObject("DarkOverlay");
            overlay.transform.SetParent(root.transform, false);
            var overlayRect = overlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            var overlayImg = overlay.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.6f);
            overlayImg.raycastTarget = true;
            var overlayBtn = overlay.AddComponent<Button>();
            overlayBtn.transition = Selectable.Transition.None;

            // Panel
            var panel = new GameObject("Panel");
            panel.transform.SetParent(root.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.08f, 0.15f);
            panelRect.anchorMax = new Vector2(0.92f, 0.85f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            var panelImg = panel.AddComponent<Image>();
            panelImg.color = new Color(0.15f, 0.10f, 0.05f, 0.95f);

            var panelLayout = panel.AddComponent<VerticalLayoutGroup>();
            panelLayout.padding = new RectOffset(16, 16, 16, 16);
            panelLayout.spacing = 10;
            panelLayout.childAlignment = TextAnchor.UpperCenter;
            panelLayout.childControlHeight = false;
            panelLayout.childControlWidth = true;
            panelLayout.childForceExpandWidth = true;
            panelLayout.childForceExpandHeight = false;

            // Title
            var title = CreateText(panel.transform, "Title", "ACHETER UN POUVOIR",
                UITypography.Size.BodySmall, FontStyles.Bold, new Color(1f, 0.85f, 0f), 40);

            // Cauris balance
            var cauris = CreateText(panel.transform, "CaurisBalance", "---c",
                UITypography.Size.Caption, FontStyles.Normal, new Color(1f, 0.9f, 0.5f), 28);

            // Item container
            var container = new GameObject("ItemContainer");
            container.transform.SetParent(panel.transform, false);
            var containerRect = container.AddComponent<RectTransform>();
            containerRect.sizeDelta = new Vector2(0, 300);
            container.AddComponent<LayoutElement>().flexibleHeight = 1;
            var containerLayout = container.AddComponent<VerticalLayoutGroup>();
            containerLayout.spacing = 8;
            containerLayout.childAlignment = TextAnchor.UpperCenter;
            containerLayout.childControlHeight = false;
            containerLayout.childControlWidth = true;
            containerLayout.childForceExpandWidth = true;
            containerLayout.childForceExpandHeight = false;

            // Item template
            var template = CreateItemTemplate(container.transform);
            template.SetActive(false);

            // Close button
            var closeGO = new GameObject("CloseButton");
            closeGO.transform.SetParent(panel.transform, false);
            closeGO.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 44);
            closeGO.AddComponent<LayoutElement>().preferredHeight = 44;
            var closeImg = closeGO.AddComponent<Image>();
            closeImg.color = new Color(0.6f, 0.2f, 0.2f, 0.9f);
            var closeBtn = closeGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            CreateText(closeGO.transform, "Label", "FERMER",
                UITypography.Size.Caption, FontStyles.Bold, Color.white, 0, true);

            // Wire component
            var comp = root.AddComponent<MidGamePowerUpPopupUI>();
            comp._panel = panel;
            comp._itemContainer = container.transform;
            comp._itemTemplate = template;
            comp._closeButton = closeBtn;
            comp._overlayButton = overlayBtn;
            comp._titleText = title.GetComponent<TextMeshProUGUI>();
            comp._caurisBalanceText = cauris.GetComponent<TextMeshProUGUI>();

            closeBtn.onClick.AddListener(comp.Close);
            overlayBtn.onClick.AddListener(comp.Close);
            panel.SetActive(false);

            Debug.Log("[MidGamePowerUpPopupUI] Runtime popup created.");
            return root;
        }

        private static GameObject CreateText(Transform parent, string name, string text,
            float fontSize, FontStyles style, Color color, float height, bool fill = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            if (fill)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            else
            {
                rect.sizeDelta = new Vector2(0, height);
                go.AddComponent<LayoutElement>().preferredHeight = height;
            }
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            UITypography.ApplyPrimary(t, fontSize);
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return go;
        }

        private static GameObject CreateItemTemplate(Transform parent)
        {
            var item = new GameObject("ItemTemplate");
            item.transform.SetParent(parent, false);
            item.AddComponent<RectTransform>().sizeDelta = new Vector2(0, 80);
            item.AddComponent<LayoutElement>().preferredHeight = 80;
            var bg = item.AddComponent<Image>();
            bg.color = new Color(0.25f, 0.18f, 0.10f, 0.85f);

            var layout = item.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 6, 6);
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandWidth = false;

            // Icon (much larger)
            var icon = new GameObject("Icon");
            icon.transform.SetParent(item.transform, false);
            icon.AddComponent<RectTransform>().sizeDelta = new Vector2(64, 64);
            var iconLE = icon.AddComponent<LayoutElement>();
            iconLE.preferredWidth = 64;
            iconLE.preferredHeight = 64;
            icon.AddComponent<Image>().color = Color.white;

            // Name
            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(item.transform, false);
            nameGO.AddComponent<RectTransform>().sizeDelta = new Vector2(160, 64);
            var nameLE = nameGO.AddComponent<LayoutElement>();
            nameLE.flexibleWidth = 1;
            nameLE.preferredHeight = 64;
            var nameT = nameGO.AddComponent<TextMeshProUGUI>();
            nameT.text = "Power-Up";
            UITypography.ApplyPrimary(nameT, UITypography.Size.Caption);
            nameT.color = Color.white;
            nameT.alignment = TextAlignmentOptions.Left;
            nameT.enableWordWrapping = true;

            // Cost
            var cost = new GameObject("Cost");
            cost.transform.SetParent(item.transform, false);
            cost.AddComponent<RectTransform>().sizeDelta = new Vector2(70, 64);
            var costLE = cost.AddComponent<LayoutElement>();
            costLE.preferredWidth = 70;
            costLE.preferredHeight = 64;
            var costT = cost.AddComponent<TextMeshProUGUI>();
            costT.text = "50c";
            UITypography.ApplyImpact(costT, UITypography.Size.Body);
            costT.fontStyle = FontStyles.Bold;
            costT.color = new Color(1f, 0.85f, 0f);
            costT.alignment = TextAlignmentOptions.Right;

            return item;
        }
    }
}
