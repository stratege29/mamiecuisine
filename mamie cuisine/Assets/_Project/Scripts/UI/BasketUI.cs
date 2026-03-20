using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Market basket displayed as a compact vertical side panel on the right.
    /// Each ingredient row: [square icon 52px] [bold count number] — no name text, no slider.
    /// Built programmatically at runtime — no prefab needed.
    /// </summary>
    public class BasketUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _ingredientContainer;
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Visual Settings")]
        [SerializeField] private Color _normalCountColor = Color.white;
        [SerializeField] private Color _cappedCountColor = new Color(0.4f, 1f, 0.4f);
        [SerializeField] private Color _panelBgColor = new Color(0f, 0f, 0f, 0.55f);

        [Header("Sizes")]
        [SerializeField] private float _iconSize = 52f;
        [SerializeField] private float _rowHeight = 60f;
        [Tooltip("Font size of the collected count number.")]
        [SerializeField] private float _countFontSize = 28f;
        [Tooltip("Top offset (px) to clear the PANIER title above the ingredient list.")]
        [SerializeField] private float _containerTopOffset = 46f;

        [Header("Total Counter")]
        [SerializeField] private TextMeshProUGUI _totalCountText;

        private BasketManager _basketManager;
        private Dictionary<string, IngredientRow> _ingredientRows;
        private int _totalCount;
        private const int GLOBAL_CAP = 24;
        private const int INDIVIDUAL_CAP = 8;

        private class IngredientRow
        {
            public GameObject GameObject;
            public Image IconImage;
            public TextMeshProUGUI CountText;
            public Image CappedBadge;
        }

        // Unity Reset callback — sets good defaults when you click Reset on the component.
        private void Reset()
        {
            _iconSize           = 52f;
            _rowHeight          = 60f;
            _countFontSize      = 28f;
            _containerTopOffset = 46f;
            _normalCountColor   = Color.white;
            _cappedCountColor   = new Color(0.4f, 1f, 0.4f);
            _panelBgColor       = new Color(0f, 0f, 0f, 0.55f);
        }

        private void Awake()
        {
            _ingredientRows = new Dictionary<string, IngredientRow>();
            EnsureIngredientContainer();
            SetupContainerLayout();
            SetupPanelBackground();
        }

        #region Layout Setup

        /// <summary>
        /// Ensures _ingredientContainer exists as a direct child of this BasketUI.
        /// If the reference is null or points to an object outside this panel,
        /// creates a new child container automatically.
        /// </summary>
        private void EnsureIngredientContainer()
        {
            // Check: is the container assigned AND actually a child of this panel?
            if (_ingredientContainer != null && _ingredientContainer.IsChildOf(transform))
                return;

            // Look for an existing child named "IngredientContainer"
            var existing = transform.Find("IngredientContainer");
            if (existing != null)
            {
                _ingredientContainer = existing;
                Debug.Log("[BasketUI] Found existing IngredientContainer child");
                return;
            }

            // Create a new container as a direct child
            var containerGO = new GameObject("IngredientContainer");
            containerGO.transform.SetParent(transform, false);
            containerGO.AddComponent<RectTransform>();
            _ingredientContainer = containerGO.transform;
            Debug.Log("[BasketUI] Created IngredientContainer as child of BasketUI");
        }

        /// <summary>
        /// Forces the ingredient container to stretch full width inside the panel,
        /// pushed down by _containerTopOffset so it clears the PANIER title.
        /// </summary>
        private void SetupContainerLayout()
        {
            if (_ingredientContainer == null) return;

            var rect = _ingredientContainer.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin        = new Vector2(0f, 1f);
                rect.anchorMax        = new Vector2(1f, 1f);
                rect.pivot            = new Vector2(0.5f, 1f);
                rect.offsetMin        = Vector2.zero;
                rect.offsetMax        = Vector2.zero;
                rect.anchoredPosition = new Vector2(0f, -_containerTopOffset);
            }

            var vlg = _ingredientContainer.GetComponent<VerticalLayoutGroup>();
            if (vlg == null) vlg = _ingredientContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment         = TextAnchor.UpperLeft;
            vlg.spacing                = 6f;
            vlg.padding                = new RectOffset(8, 8, 6, 6);
            vlg.childControlWidth      = true;
            vlg.childControlHeight     = false;
            vlg.childForceExpandWidth  = true;
            vlg.childForceExpandHeight = false;

            var csf = _ingredientContainer.GetComponent<ContentSizeFitter>();
            if (csf == null) csf = _ingredientContainer.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit   = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        private void SetupPanelBackground()
        {
            var img = GetComponent<Image>();
            if (img == null) img = gameObject.AddComponent<Image>();
            img.color = _panelBgColor;
            img.raycastTarget = false;
        }

        #endregion

        #region Public API

        public void Initialize(BasketManager basketManager)
        {
            if (basketManager == null)
            {
                Debug.LogError("[BasketUI] Initialize called with null basketManager!");
                return;
            }

            _basketManager = basketManager;
            _basketManager.OnIngredientCollected += OnIngredientCollected;
            _basketManager.OnIngredientCapped += OnIngredientCapped;

            ClearAllRows();
            UpdateTotalCountText(0);
            Debug.Log("[BasketUI] Initialized — compact side panel ready");
        }

        public void RefreshDisplay()
        {
            if (_basketManager == null) return;
            ClearAllRows();

            var allCounts = _basketManager.GetAllCounts();
            foreach (var kvp in allCounts)
            {
                CreateIngredientRow(kvp.Key);
                bool capped = _basketManager.IsIngredientCapped(kvp.Key);
                UpdateIngredientRow(kvp.Key, kvp.Value, capped);
                if (capped) OnIngredientCapped(kvp.Key);
            }

            _totalCount = _basketManager.GetTotalCount();
            UpdateTotalCountText(_totalCount);
        }

        public RectTransform GetIngredientIconTransform(string ingredientName)
        {
            if (!_ingredientRows.TryGetValue(ingredientName, out var row)) return null;
            return row.IconImage?.rectTransform;
        }

        public RectTransform GetContainerTransform()
            => _ingredientContainer as RectTransform;

        #endregion

        #region Event Handlers

        private void OnIngredientCollected(string ingredientName, int newCount, bool isCapped)
        {
            if (!_ingredientRows.ContainsKey(ingredientName))
                CreateIngredientRow(ingredientName);

            UpdateIngredientRow(ingredientName, newCount, isCapped);

            _totalCount = _basketManager?.GetTotalCount() ?? _totalCount + 1;
            UpdateTotalCountText(_totalCount);
        }

        private void OnIngredientCapped(string ingredientName)
        {
            if (!_ingredientRows.TryGetValue(ingredientName, out var row)) return;

            if (row.CountText != null)
                row.CountText.color = _cappedCountColor;
            if (row.CappedBadge != null)
                row.CappedBadge.gameObject.SetActive(true);
        }

        #endregion

        #region Row Creation

        /// <summary>
        /// Builds a compact horizontal row: [square icon] [bold count].
        /// Icon stays square (flexibleHeight/Width = 0), count fills remaining space.
        /// </summary>
        private void CreateIngredientRow(string ingredientName)
        {
            if (_ingredientContainer == null) return;

            // ── Row root ──────────────────────────────────────────────────────
            var rowGO = new GameObject($"Row_{ingredientName}");
            rowGO.transform.SetParent(_ingredientContainer, false);

            var rowLE = rowGO.AddComponent<LayoutElement>();
            rowLE.preferredHeight = _rowHeight;
            rowLE.flexibleWidth   = 1f;

            var hlg = rowGO.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment          = TextAnchor.MiddleCenter;
            hlg.spacing                 = 8f;
            hlg.padding                 = new RectOffset(4, 4, 4, 4);
            hlg.childControlWidth       = true;
            hlg.childControlHeight      = true;
            hlg.childForceExpandWidth   = false;
            hlg.childForceExpandHeight  = false; // keeps icon square

            var row = new IngredientRow { GameObject = rowGO };

            // ── Icon square container ─────────────────────────────────────────
            var iconContGO = new GameObject("IconContainer");
            iconContGO.transform.SetParent(rowGO.transform, false);

            var icLE = iconContGO.AddComponent<LayoutElement>();
            icLE.preferredWidth  = _iconSize;
            icLE.preferredHeight = _iconSize;
            icLE.minWidth        = _iconSize;
            icLE.minHeight       = _iconSize;
            icLE.flexibleWidth   = 0f;
            icLE.flexibleHeight  = 0f;

            // Background square
            TileType tileType = TileTypeHelper.FromName(ingredientName);
            string spriteKey  = TileTypeHelper.GetRawSpriteKey(tileType);
            Sprite sprite     = (spriteKey != null && _tileSpriteConfig != null)
                                ? _tileSpriteConfig.GetSprite(spriteKey) : null;

            var bgImage = iconContGO.AddComponent<Image>();
            bgImage.color         = sprite != null
                                    ? new Color(1f, 1f, 1f, 0.15f)
                                    : TileTypeHelper.GetColorForType(tileType);
            bgImage.raycastTarget = false;

            // Sprite inside the container (5% inset for visual padding)
            var iconGO   = new GameObject("Icon");
            iconGO.transform.SetParent(iconContGO.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.05f, 0.05f);
            iconRect.anchorMax = new Vector2(0.95f, 0.95f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            row.IconImage = iconGO.AddComponent<Image>();
            row.IconImage.preserveAspect = true;
            row.IconImage.raycastTarget  = false;

            if (sprite != null)
            {
                row.IconImage.sprite = sprite;
                row.IconImage.color  = Color.white;
            }
            else
            {
                row.IconImage.color = Color.clear; // bg square colour shows through
            }

            // ── Capped badge ✓ (top-right of icon, hidden initially) ──────────
            var badgeGO   = new GameObject("CappedBadge");
            badgeGO.transform.SetParent(iconContGO.transform, false);
            var badgeRect = badgeGO.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.55f, 0.55f);
            badgeRect.anchorMax = new Vector2(1.1f,  1.1f);
            badgeRect.offsetMin = Vector2.zero;
            badgeRect.offsetMax = Vector2.zero;
            row.CappedBadge = badgeGO.AddComponent<Image>();
            row.CappedBadge.color = new Color(0.15f, 0.8f, 0.25f, 0.95f);
            row.CappedBadge.raycastTarget = false;
            badgeGO.SetActive(false);

            var badgeLblGO    = new GameObject("Lbl");
            badgeLblGO.transform.SetParent(badgeGO.transform, false);
            var badgeLblRect = badgeLblGO.AddComponent<RectTransform>();
            badgeLblRect.anchorMin = Vector2.zero;
            badgeLblRect.anchorMax = Vector2.one;
            badgeLblRect.offsetMin = Vector2.zero;
            badgeLblRect.offsetMax = Vector2.zero;
            var badgeTMP = badgeLblGO.AddComponent<TextMeshProUGUI>();
            badgeTMP.text      = "\u2713";
            badgeTMP.alignment = TextAlignmentOptions.Center;
            badgeTMP.fontSize  = 10f;
            badgeTMP.fontStyle = FontStyles.Bold;
            badgeTMP.color     = Color.white;
            badgeTMP.raycastTarget = false;

            // ── Count text (fills remaining width) ────────────────────────────
            var countGO = new GameObject("Count");
            countGO.transform.SetParent(rowGO.transform, false);

            var countLE = countGO.AddComponent<LayoutElement>();
            countLE.preferredHeight = _iconSize;
            countLE.flexibleWidth   = 1f;

            row.CountText                    = countGO.AddComponent<TextMeshProUGUI>();
            row.CountText.text               = "0";
            row.CountText.alignment          = TextAlignmentOptions.MidlineLeft;
            row.CountText.fontSize           = _countFontSize;
            row.CountText.fontStyle          = FontStyles.Bold;
            row.CountText.color              = _normalCountColor;
            row.CountText.raycastTarget      = false;
            row.CountText.overflowMode       = TextOverflowModes.Truncate;
            row.CountText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;

            rowGO.SetActive(true);
            _ingredientRows[ingredientName] = row;
        }

        #endregion

        #region Row Updates

        private void UpdateIngredientRow(string ingredientName, int count, bool isCapped)
        {
            if (!_ingredientRows.TryGetValue(ingredientName, out var row)) return;

            if (row.CountText != null)
            {
                row.CountText.text  = count.ToString();
                row.CountText.color = isCapped ? _cappedCountColor : _normalCountColor;
            }

            // Pulse the icon container on collect
            var iconCont = row.IconImage?.transform.parent;
            if (iconCont != null)
                StartCoroutine(PulseIcon(iconCont));
        }

        private void UpdateTotalCountText(int total)
        {
            if (_totalCountText != null)
                _totalCountText.text = $"{total}/{GLOBAL_CAP}";
        }

        private void ClearAllRows()
        {
            foreach (var row in _ingredientRows.Values)
            {
                if (row.GameObject != null)
                    Destroy(row.GameObject);
            }
            _ingredientRows.Clear();
            _totalCount = 0;
        }

        #endregion

        #region Animations

        private IEnumerator PulseIcon(Transform t)
        {
            if (t == null) yield break;

            float half = 0.09f;
            float elapsed = 0f;
            Vector3 from = Vector3.one;
            Vector3 peak = Vector3.one * 1.25f;

            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                t.localScale = Vector3.Lerp(from, peak, elapsed / half);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                t.localScale = Vector3.Lerp(peak, from, elapsed / half);
                yield return null;
            }

            t.localScale = from;
        }

        #endregion

        private void OnDestroy()
        {
            if (_basketManager != null)
            {
                _basketManager.OnIngredientCollected -= OnIngredientCollected;
                _basketManager.OnIngredientCapped -= OnIngredientCapped;
            }
        }
    }
}
