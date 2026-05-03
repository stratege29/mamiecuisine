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
    /// World-class popup for purchasing power-ups mid-game.
    /// Rebuilds each card at runtime from the template skeleton to achieve
    /// a premium mobile look (Candy Crush / Clash Royale style).
    /// Works with any template structure (legacy or new).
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
        [SerializeField] private Button _overlayButton;

        private int _targetSlotIndex;
        private System.Action<PowerUpType, int> _onPurchased;
        private System.Action _onClosed;
        private List<GameObject> _spawnedItems = new List<GameObject>();
        private bool _closeButtonFixed;

        // ── Premium Colors ──
        static readonly Color COL_PANEL = new Color(0.10f, 0.07f, 0.03f, 0.97f);
        static readonly Color COL_CARD = new Color(0.18f, 0.12f, 0.06f, 0.95f);
        static readonly Color COL_CARD_BORDER = new Color(0.30f, 0.22f, 0.12f, 1f);
        static readonly Color COL_ICON_RING = new Color(0.25f, 0.18f, 0.10f, 1f);
        static readonly Color COL_TITLE = new Color(1f, 0.88f, 0.35f);
        static readonly Color COL_CAURIS = new Color(1f, 0.85f, 0f);
        static readonly Color COL_CAURIS_DIM = new Color(0.55f, 0.50f, 0.30f);
        static readonly Color COL_DESC = new Color(0.72f, 0.67f, 0.55f);
        static readonly Color COL_BUY = new Color(0.18f, 0.62f, 0.12f, 1f);
        static readonly Color COL_BUY_DISABLED = new Color(0.30f, 0.25f, 0.20f, 1f);
        static readonly Color COL_CLOSE = new Color(0.55f, 0.12f, 0.10f, 0.95f);
        static readonly Color COL_DIVIDER = new Color(1f, 0.85f, 0.3f, 0.12f);

        private void Awake()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(Close);
            if (_overlayButton != null) _overlayButton.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
            if (_overlayButton != null) _overlayButton.onClick.RemoveListener(Close);
        }

        public void Show(MidGamePopupArgs args)
        {
            Show(args.StageType, args.SlotIndex, args.OnPurchased, args.OnClosed);
        }

        public void Show(string stageType, int slotIndex,
            System.Action<PowerUpType, int> onPurchased, System.Action onClosed)
        {
            _targetSlotIndex = slotIndex;
            _onPurchased = onPurchased;
            _onClosed = onClosed;

            ClearItems();
            FixCloseButton();
            StylePanel();

            // Title
            SetAnyText(transform, "Title", "ACHETER UN POUVOIR", _titleText);
            UpdateCaurisDisplay();

            // Sort by cost
            var available = PowerUpTypeHelper.GetMidGamePowerUps(stageType);
            System.Array.Sort(available, (a, b) =>
                PowerUpTypeHelper.GetMidGameCost(a).CompareTo(PowerUpTypeHelper.GetMidGameCost(b)));

            for (int i = 0; i < available.Length; i++)
                BuildCard(available[i]);

            // Ensure overlay close
            if (_overlayButton == null)
            {
                var overlayTr = transform.Find("DarkOverlay");
                if (overlayTr != null)
                {
                    _overlayButton = overlayTr.GetComponent<Button>();
                    if (_overlayButton == null)
                    {
                        _overlayButton = overlayTr.gameObject.AddComponent<Button>();
                        _overlayButton.transition = Selectable.Transition.None;
                    }
                    _overlayButton.onClick.AddListener(Close);
                }
            }

            gameObject.SetActive(true);

            if (_panel != null)
            {
                _panel.SetActive(true);
                _panel.transform.localScale = Vector3.one * 0.85f;
                _panel.transform.DOScale(Vector3.one, 0.3f)
                    .SetEase(Ease.OutBack, 1.2f)
                    .SetUpdate(true);

                AnimateCardsEntrance();
            }

            // Force layout rebuild
            if (_panel != null)
            {
                Canvas.ForceUpdateCanvases();
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(
                    _panel.GetComponent<RectTransform>());
            }

            // Debug layout info
            var panelRT = _panel != null ? _panel.GetComponent<RectTransform>() : null;
            var scrollTr = _panel != null ? FindChild(_panel.transform, "ScrollView") : null;
            var scrollRT = scrollTr != null ? scrollTr.GetComponent<RectTransform>() : null;
            var vpTr = scrollTr != null ? FindChild(scrollTr, "Viewport") : null;
            var vpRT = vpTr != null ? vpTr.GetComponent<RectTransform>() : null;
            var contRT = _itemContainer != null ? _itemContainer.GetComponent<RectTransform>() : null;
            Debug.Log($"[MidGamePowerUpPopupUI] Opened for {stageType}, slot {slotIndex}. {available.Length} power-ups.\n" +
                $"  Panel rect: {panelRT?.rect}, anchors: {panelRT?.anchorMin}-{panelRT?.anchorMax}\n" +
                $"  ScrollView rect: {scrollRT?.rect}, sizeDelta: {scrollRT?.sizeDelta}\n" +
                $"  Viewport rect: {vpRT?.rect}\n" +
                $"  Container rect: {contRT?.rect}, childCount: {_itemContainer?.childCount}\n" +
                $"  SpawnedItems: {_spawnedItems.Count}");
        }

        // ═══════════════════════════════════════════════════════
        //  PANEL STYLING
        // ═══════════════════════════════════════════════════════

        private void StylePanel()
        {
            if (_panel == null) return;

            // Fix ScrollView width: the VLG sets childControlWidth but the ScrollView
            // has sizeDelta.x=0 and no minWidth, so it collapses to 0.
            var scrollView = FindChild(_panel.transform, "ScrollView");
            if (scrollView != null)
            {
                var scrollLE = scrollView.GetComponent<LayoutElement>();
                if (scrollLE == null) scrollLE = scrollView.gameObject.AddComponent<LayoutElement>();
                scrollLE.flexibleWidth = 1f;
                scrollLE.flexibleHeight = 1f;
                scrollLE.minHeight = 300f;

                // Remove the Mask on ScrollView — its transparent Image (alpha=0)
                // causes the stencil to reject all children. Keep only the Viewport Mask.
                var scrollMask = scrollView.GetComponent<Mask>();
                if (scrollMask != null) Destroy(scrollMask);

                // Make ScrollView Image non-transparent so it doesn't interfere
                var scrollImg = scrollView.GetComponent<Image>();
                if (scrollImg != null) scrollImg.raycastTarget = false;
            }

            // Ensure the VLG controls height so flexibleHeight works
            var vlg = _panel.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.childControlHeight = true;
                vlg.childForceExpandHeight = false;
            }

            var panelImg = _panel.GetComponent<Image>();
            if (panelImg != null) panelImg.color = COL_PANEL;

            // Style title text
            var titleTr = FindChild(_panel.transform, "Title");
            if (titleTr != null)
            {
                var tmp = titleTr.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.color = COL_TITLE;
                    tmp.fontSize = Mathf.Max(tmp.fontSize, 30);
                }
                var legacy = titleTr.GetComponent<Text>();
                if (legacy != null)
                {
                    legacy.color = COL_TITLE;
                    legacy.fontSize = Mathf.Max(legacy.fontSize, 26);
                }
            }
        }

        // ═══════════════════════════════════════════════════════
        //  CLOSE BUTTON FIX (FERMER → X top-right)
        // ═══════════════════════════════════════════════════════

        private void FixCloseButton()
        {
            if (_closeButtonFixed) return;
            if (_panel == null) return;

            if (_closeButton == null)
            {
                var closeTr = _panel.transform.Find("CloseButton");
                if (closeTr != null)
                {
                    _closeButton = closeTr.GetComponent<Button>();
                    if (_closeButton != null)
                        _closeButton.onClick.AddListener(Close);
                }
            }
            if (_closeButton == null) return;

            var closeGO = _closeButton.gameObject;

            // Pull out of layout flow
            var le = closeGO.GetComponent<LayoutElement>();
            if (le != null) le.ignoreLayout = true;

            // Position top-right of panel
            var rect = closeGO.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = new Vector2(1f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 1f);
                rect.sizeDelta = new Vector2(52, 52);
                rect.anchoredPosition = new Vector2(-6, -6);
            }

            // Style
            SetTextContent(closeGO, "X", true);
            var img = closeGO.GetComponent<Image>();
            if (img != null) img.color = COL_CLOSE;
            closeGO.transform.SetAsLastSibling();

            _closeButtonFixed = true;
        }

        // ═══════════════════════════════════════════════════════
        //  CARD BUILDER — world-class layout from any template
        // ═══════════════════════════════════════════════════════

        private void BuildCard(PowerUpType type)
        {
            if (_itemTemplate == null || _itemContainer == null) return;

            var card = Instantiate(_itemTemplate, _itemContainer);
            card.SetActive(true);
            card.name = $"Card_{type}";
            _spawnedItems.Add(card);

            var rarity = PowerUpTypeHelper.GetRarity(type);
            var rarityColor = PowerUpTypeHelper.GetRarityColor(rarity);
            int cost = PowerUpTypeHelper.GetMidGameCost(type);
            bool canAfford = CaurisManager.CanAfford(cost);
            string displayName = PowerUpTypeHelper.GetDisplayName(type);
            string desc = PowerUpTypeHelper.GetDescription(type);

            // ── Destroy all template children — we rebuild from scratch ──
            var childrenToDestroy = new List<GameObject>();
            for (int i = 0; i < card.transform.childCount; i++)
                childrenToDestroy.Add(card.transform.GetChild(i).gameObject);
            foreach (var child in childrenToDestroy)
                DestroyImmediate(child);

            // ── Remove old HorizontalLayoutGroup if present ──
            var oldHLG = card.GetComponent<HorizontalLayoutGroup>();
            if (oldHLG != null) DestroyImmediate(oldHLG);

            // ── Card sizing: tall enough for premium layout ──
            var cardRect = card.GetComponent<RectTransform>();
            if (cardRect != null) cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, 120);
            var cardLE = card.GetComponent<LayoutElement>();
            if (cardLE == null) cardLE = card.AddComponent<LayoutElement>();
            cardLE.preferredHeight = 120;

            // ── Card background ──
            var cardBg = card.GetComponent<Image>();
            if (cardBg == null) cardBg = card.AddComponent<Image>();
            cardBg.color = COL_CARD;
            cardBg.raycastTarget = true;

            // ── Rarity border (left accent bar, 6px) ──
            var bar = CreateChild(card.transform, "RarityBar");
            var barRect = bar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0, 0.05f);
            barRect.anchorMax = new Vector2(0, 0.95f);
            barRect.pivot = new Vector2(0, 0.5f);
            barRect.sizeDelta = new Vector2(6, 0);
            barRect.anchoredPosition = Vector2.zero;
            bar.AddComponent<Image>().color = rarityColor;

            // ── Icon circle (96px with colored ring) ──
            var iconRing = CreateChild(card.transform, "IconRing");
            var ringRect = iconRing.GetComponent<RectTransform>();
            ringRect.anchorMin = new Vector2(0, 0.5f);
            ringRect.anchorMax = new Vector2(0, 0.5f);
            ringRect.pivot = new Vector2(0, 0.5f);
            ringRect.sizeDelta = new Vector2(100, 100);
            ringRect.anchoredPosition = new Vector2(18, 0);
            var ringImg = iconRing.AddComponent<Image>();
            ringImg.color = new Color(rarityColor.r * 0.4f, rarityColor.g * 0.4f, rarityColor.b * 0.4f, 0.8f);
            ringImg.raycastTarget = false;

            // Icon sprite inside ring
            var icon = CreateChild(iconRing.transform, "Icon");
            var iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.06f, 0.06f);
            iconRect.anchorMax = new Vector2(0.94f, 0.94f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var iconImg = icon.AddComponent<Image>();
            iconImg.sprite = PowerUpTypeHelper.GetIcon(type);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // ── Text block: Name + Description ──
            // Name
            var nameGO = CreateChild(card.transform, "NameText");
            var nameRect = nameGO.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0, 0.52f);
            nameRect.anchorMax = new Vector2(1, 0.95f);
            nameRect.offsetMin = new Vector2(126, 0);
            nameRect.offsetMax = new Vector2(-110, 0);
            var nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
            nameTMP.text = displayName;
            UITypography.ApplyPrimary(nameTMP, UITypography.Size.BodySmall);
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.color = Color.white;
            nameTMP.alignment = TextAlignmentOptions.Left;
            nameTMP.enableWordWrapping = true;
            nameTMP.overflowMode = TextOverflowModes.Ellipsis;
            nameTMP.raycastTarget = false;

            // Description
            var descGO = CreateChild(card.transform, "DescText");
            var descRect = descGO.GetComponent<RectTransform>();
            descRect.anchorMin = new Vector2(0, 0.08f);
            descRect.anchorMax = new Vector2(1, 0.52f);
            descRect.offsetMin = new Vector2(126, 0);
            descRect.offsetMax = new Vector2(-110, 0);
            var descTMP = descGO.AddComponent<TextMeshProUGUI>();
            descTMP.text = desc;
            UITypography.ApplyPrimary(descTMP, UITypography.Size.CaptionSmall);
            descTMP.fontStyle = FontStyles.Italic;
            descTMP.color = COL_DESC;
            descTMP.alignment = TextAlignmentOptions.Left;
            descTMP.enableWordWrapping = true;
            descTMP.overflowMode = TextOverflowModes.Ellipsis;
            descTMP.maxVisibleLines = 2;
            descTMP.raycastTarget = false;

            // ── Buy button (right side) ──
            var buyGO = CreateChild(card.transform, "BuyBtn");
            var buyRect = buyGO.GetComponent<RectTransform>();
            buyRect.anchorMin = new Vector2(1, 0.15f);
            buyRect.anchorMax = new Vector2(1, 0.85f);
            buyRect.pivot = new Vector2(1, 0.5f);
            buyRect.sizeDelta = new Vector2(100, 0);
            buyRect.anchoredPosition = new Vector2(-10, 0);
            var buyImg = buyGO.AddComponent<Image>();
            buyImg.color = canAfford ? COL_BUY : COL_BUY_DISABLED;
            buyImg.raycastTarget = true;

            // Buy button label
            var buyLabel = CreateChild(buyGO.transform, "Label");
            var buyLabelRect = buyLabel.GetComponent<RectTransform>();
            buyLabelRect.anchorMin = Vector2.zero;
            buyLabelRect.anchorMax = Vector2.one;
            buyLabelRect.offsetMin = Vector2.zero;
            buyLabelRect.offsetMax = Vector2.zero;
            var buyTMP = buyLabel.AddComponent<TextMeshProUGUI>();
            buyTMP.text = canAfford ? $"{cost}c" : "---";
            UITypography.ApplyImpact(buyTMP, UITypography.Size.Caption);
            buyTMP.fontStyle = FontStyles.Bold;
            buyTMP.color = canAfford ? Color.white : new Color(0.5f, 0.5f, 0.5f);
            buyTMP.alignment = TextAlignmentOptions.Center;
            buyTMP.raycastTarget = false;

            // Buy button interaction
            var buyBtn = buyGO.AddComponent<Button>();
            buyBtn.targetGraphic = buyImg;
            buyBtn.interactable = true;
            var ct = type; var cc = cost; var ca = canAfford; var ci = card;
            buyBtn.onClick.AddListener(() =>
            {
                if (ca) OnItemClicked(ct, cc); else OnItemClickedNoFunds(ci);
            });

            // ── Affordability ──
            var cg = card.GetComponent<CanvasGroup>();
            if (cg == null) cg = card.AddComponent<CanvasGroup>();
            cg.alpha = 0f; // start invisible for stagger anim
            card.transform.localScale = Vector3.one * 0.9f;
        }

        private static GameObject CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        // ═══════════════════════════════════════════════════════
        //  ANIMATIONS
        // ═══════════════════════════════════════════════════════

        private void AnimateCardsEntrance()
        {
            for (int i = 0; i < _spawnedItems.Count; i++)
            {
                var item = _spawnedItems[i];
                if (item == null) continue;

                float delay = i * 0.06f;

                var cg = item.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.DOFade(1f, 0.25f)
                        .SetDelay(delay)
                        .SetEase(Ease.OutCubic)
                        .SetUpdate(true);
                }

                item.transform.DOScale(Vector3.one, 0.3f)
                    .SetDelay(delay)
                    .SetEase(Ease.OutBack, 1.2f)
                    .SetUpdate(true);
            }
        }

        // ═══════════════════════════════════════════════════════
        //  INTERACTIONS
        // ═══════════════════════════════════════════════════════

        private void OnItemClickedNoFunds(GameObject card)
        {
            if (card == null) return;

            var rect = card.GetComponent<RectTransform>();
            if (rect != null)
            {
                var startPos = rect.anchoredPosition;
                rect.DOShakeAnchorPos(0.4f, new Vector2(15f, 0f), 12, 0f, false, true, ShakeRandomnessMode.Harmonic)
                    .SetUpdate(true)
                    .OnComplete(() => rect.anchoredPosition = startPos);
            }

            // Flash buy button red
            var buyTr = card.transform.Find("BuyBtn");
            if (buyTr != null)
            {
                var buyImg = buyTr.GetComponent<Image>();
                if (buyImg != null)
                {
                    var orig = buyImg.color;
                    buyImg.DOColor(new Color(0.7f, 0.1f, 0.1f), 0.12f)
                        .SetLoops(2, LoopType.Yoyo)
                        .SetUpdate(true)
                        .OnComplete(() => buyImg.color = orig);
                }
            }

            SpawnToast("Pas assez de cauris !", new Color(1f, 0.35f, 0.25f));

            GameEvents.Publish(new GameEvents.PowerUpActivationFailedEvent
            {
                PowerUpType = "MidGamePurchase",
                Reason = "PasAssezCauris"
            });
        }

        private void OnItemClicked(PowerUpType type, int cost)
        {
            if (!CaurisManager.CanAfford(cost)) return;

            bool spent = CaurisManager.Spend(cost, $"MidGamePurchase_{type}");
            if (!spent) return;

            Debug.Log($"[MidGamePowerUpPopupUI] Purchased {type} for {cost}c");

            var purchasedType = type;
            var slotIndex = _targetSlotIndex;
            var callback = _onPurchased;

            Close();
            callback?.Invoke(purchasedType, slotIndex);
        }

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

        // ═══════════════════════════════════════════════════════
        //  UTILITIES
        // ═══════════════════════════════════════════════════════

        private void UpdateCaurisDisplay()
        {
            string text = $"{CaurisManager.Balance}c";
            if (_caurisBalanceText != null)
            {
                _caurisBalanceText.text = text;
            }
            else
            {
                SetAnyText(transform, "CaurisBalance", text, null);
            }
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
            rect.sizeDelta = new Vector2(500, 60);
            rect.anchoredPosition = Vector2.zero;

            DOTween.Sequence()
                .Append(rect.DOAnchorPosY(100f, 1.2f).SetEase(Ease.OutQuad))
                .Join(toastText.DOFade(0f, 1.2f).SetEase(Ease.InQuad).SetDelay(0.5f))
                .SetUpdate(true)
                .OnComplete(() => Destroy(toastGO));
        }

        private void ClearItems()
        {
            foreach (var item in _spawnedItems)
            {
                if (item != null)
                {
                    DOTween.Kill(item.transform);
                    var cg = item.GetComponent<CanvasGroup>();
                    if (cg != null) DOTween.Kill(cg);
                    Destroy(item);
                }
            }
            _spawnedItems.Clear();
        }

        // ── Text helpers (TMP + legacy Text compat) ──

        private static Transform FindChild(Transform root, string name)
        {
            var direct = root.Find(name);
            if (direct != null) return direct;
            for (int i = 0; i < root.childCount; i++)
            {
                var nested = root.GetChild(i).Find(name);
                if (nested != null) return nested;
            }
            return null;
        }

        private static void SetAnyText(Transform root, string childName, string text, TextMeshProUGUI directRef)
        {
            if (directRef != null) { directRef.text = text; return; }
            var panel = root.Find("Panel");
            Transform search = panel != null ? panel : root;
            var header = search.Find("Header");
            Transform target = null;
            if (header != null) target = header.Find(childName);
            if (target == null) target = search.Find(childName);
            if (target == null) target = FindChild(root, childName);
            if (target != null) SetTextContent(target.gameObject, text);
        }

        private static void SetTextContent(GameObject go, string text, bool searchChildren = false)
        {
            var tmp = searchChildren ? go.GetComponentInChildren<TextMeshProUGUI>() : go.GetComponent<TextMeshProUGUI>();
            if (tmp != null) { tmp.text = text; return; }
            var legacy = searchChildren ? go.GetComponentInChildren<Text>() : go.GetComponent<Text>();
            if (legacy != null) { legacy.text = text; return; }
        }
    }
}
