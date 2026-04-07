using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Gameplay;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Market basket displayed as a compact horizontal top bar.
    /// Each ingredient: small icon with count badge — laid out horizontally.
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
        [SerializeField] private Color _panelBgColor = new Color(0.2f, 0.13f, 0.07f, 0.85f);

        [Header("Sizes")]
        [SerializeField] private float _iconSize = 72f;
        [Tooltip("Font size of the collected count badge.")]
        [SerializeField] private float _countFontSize = 22f;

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
            _iconSize           = 72f;
            _countFontSize      = 22f;
            _normalCountColor   = Color.white;
            _cappedCountColor   = new Color(0.4f, 1f, 0.4f);
            _panelBgColor       = new Color(0.2f, 0.13f, 0.07f, 0.85f);
        }

        private void Awake()
        {
            // Force values — old serialized values override C# defaults
            _iconSize = 72f;
            _countFontSize = 22f;

            _ingredientRows = new Dictionary<string, IngredientRow>();
            EnsureIngredientContainer();
            SetupContainerLayout();
            SetupPanelBackground();
            Debug.Log($"[BasketUI] Awake done — bg color={_panelBgColor}, rect={GetComponent<RectTransform>()?.rect}");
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
        /// Sets up the ingredient container as a horizontal flow inside the bar,
        /// leaving space for the total counter on the right.
        /// </summary>
        private void SetupContainerLayout()
        {
            if (_ingredientContainer == null) return;

            var rect = _ingredientContainer.GetComponent<RectTransform>();
            if (rect != null)
            {
                // Stretch to fill the bar, leave right margin for total counter
                rect.anchorMin        = new Vector2(0f, 0f);
                rect.anchorMax        = new Vector2(1f, 1f);
                rect.pivot            = new Vector2(0f, 0.5f);
                rect.offsetMin        = new Vector2(8f, 4f);   // small left margin
                rect.offsetMax        = new Vector2(-80f, -4f); // before total counter
            }

            // Remove old VLG immediately — Destroy() is deferred and would cause
            // two LayoutGroups to co-exist during the first frame, breaking layout.
            var oldVlg = _ingredientContainer.GetComponent<VerticalLayoutGroup>();
            if (oldVlg != null) DestroyImmediate(oldVlg);

            var hlg = _ingredientContainer.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = _ingredientContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment         = TextAnchor.MiddleCenter;
            hlg.spacing                = 8f;
            hlg.padding                = new RectOffset(8, 8, 4, 4);
            hlg.childControlWidth      = false;
            hlg.childControlHeight     = false;
            hlg.childForceExpandWidth  = true;   // spread evenly across full width
            hlg.childForceExpandHeight = false;

            // Remove old CSF immediately — same reason as VLG above
            var csf = _ingredientContainer.GetComponent<ContentSizeFitter>();
            if (csf != null) DestroyImmediate(csf);
        }

        private void SetupPanelBackground()
        {
            var img = GetComponent<Image>();
            if (img == null) img = gameObject.AddComponent<Image>();
            // Force visible warm brown if color is too dark (old serialized black)
            if (_panelBgColor.a < 0.6f || (_panelBgColor.r + _panelBgColor.g + _panelBgColor.b) < 0.15f)
                _panelBgColor = new Color(0.2f, 0.13f, 0.07f, 0.85f);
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
            Debug.Log($"[BasketUI] Initialized — container={(_ingredientContainer != null ? _ingredientContainer.name : "NULL")}, containerRect={(_ingredientContainer?.GetComponent<RectTransform>()?.rect)}");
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
            Debug.Log($"[BasketUI] OnIngredientCollected: {ingredientName} count={newCount} container={(_ingredientContainer != null ? _ingredientContainer.name : "NULL")} childCount={(_ingredientContainer != null ? _ingredientContainer.childCount : -1)}");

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
        /// Builds a compact ingredient cell: square icon with count badge overlay.
        /// Cells are laid out horizontally in the top bar.
        /// </summary>
        private void CreateIngredientRow(string ingredientName)
        {
            if (_ingredientContainer == null) return;

            // ── Cell root (fixed square) ──────────────────────────────────────
            var cellGO = new GameObject($"Cell_{ingredientName}");
            cellGO.transform.SetParent(_ingredientContainer, false);

            var cellRect = cellGO.AddComponent<RectTransform>();
            cellRect.sizeDelta = new Vector2(_iconSize, _iconSize);

            var row = new IngredientRow { GameObject = cellGO };

            // Background square
            TileType tileType = TileTypeHelper.FromName(ingredientName);
            string spriteKey  = TileTypeHelper.GetRawSpriteKey(tileType);
            Sprite sprite     = (spriteKey != null && _tileSpriteConfig != null)
                                ? _tileSpriteConfig.GetSprite(spriteKey) : null;

            var bgImage = cellGO.AddComponent<Image>();
            bgImage.color         = sprite != null
                                    ? new Color(1f, 1f, 1f, 0.15f)
                                    : TileTypeHelper.GetColorForType(tileType);
            bgImage.raycastTarget = false;

            // Sprite inside the cell (10% inset)
            var iconGO   = new GameObject("Icon");
            iconGO.transform.SetParent(cellGO.transform, false);
            var iconRect = iconGO.AddComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.1f, 0.1f);
            iconRect.anchorMax = new Vector2(0.9f, 0.9f);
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
                row.IconImage.color = Color.clear;
            }

            // ── Count badge (bottom-right corner) ─────────────────────────────
            // Background and text must be on SEPARATE GameObjects (both are Graphic)
            var countBadgeGO = new GameObject("CountBadge");
            countBadgeGO.transform.SetParent(cellGO.transform, false);
            var countRect = countBadgeGO.AddComponent<RectTransform>();
            countRect.anchorMin = new Vector2(0.5f, 0f);
            countRect.anchorMax = new Vector2(1.15f, 0.5f);
            countRect.offsetMin = Vector2.zero;
            countRect.offsetMax = Vector2.zero;

            var countBg = countBadgeGO.AddComponent<Image>();
            countBg.color = new Color(0f, 0f, 0f, 0.7f);
            countBg.raycastTarget = false;

            var countTextGO = new GameObject("CountText");
            countTextGO.transform.SetParent(countBadgeGO.transform, false);
            var countTextRect = countTextGO.AddComponent<RectTransform>();
            countTextRect.anchorMin = Vector2.zero;
            countTextRect.anchorMax = Vector2.one;
            countTextRect.offsetMin = Vector2.zero;
            countTextRect.offsetMax = Vector2.zero;

            row.CountText = countTextGO.AddComponent<TextMeshProUGUI>();
            row.CountText.text               = "0";
            row.CountText.alignment          = TextAlignmentOptions.Center;
            row.CountText.fontSize           = _countFontSize;
            row.CountText.fontStyle          = FontStyles.Bold;
            row.CountText.color              = _normalCountColor;
            row.CountText.raycastTarget      = false;
            row.CountText.overflowMode       = TextOverflowModes.Truncate;
            row.CountText.textWrappingMode   = TextWrappingModes.NoWrap;

            // ── Capped badge ✓ (top-right, hidden initially) ──────────────────
            var cappedGO = new GameObject("CappedBadge");
            cappedGO.transform.SetParent(cellGO.transform, false);
            var cappedRect = cappedGO.AddComponent<RectTransform>();
            cappedRect.anchorMin = new Vector2(0.6f, 0.6f);
            cappedRect.anchorMax = new Vector2(1.1f, 1.1f);
            cappedRect.offsetMin = Vector2.zero;
            cappedRect.offsetMax = Vector2.zero;
            row.CappedBadge = cappedGO.AddComponent<Image>();
            row.CappedBadge.color = new Color(0.15f, 0.8f, 0.25f, 0.95f);
            row.CappedBadge.raycastTarget = false;
            cappedGO.SetActive(false);

            var checkGO = new GameObject("Lbl");
            checkGO.transform.SetParent(cappedGO.transform, false);
            var checkRect = checkGO.AddComponent<RectTransform>();
            checkRect.anchorMin = Vector2.zero;
            checkRect.anchorMax = Vector2.one;
            checkRect.offsetMin = Vector2.zero;
            checkRect.offsetMax = Vector2.zero;
            var checkTMP = checkGO.AddComponent<TextMeshProUGUI>();
            checkTMP.text      = "\u2713";
            checkTMP.alignment = TextAlignmentOptions.Center;
            UITypography.ApplyPrimary(checkTMP, UITypography.Size.CaptionSmall);
            checkTMP.fontStyle = FontStyles.Bold;
            checkTMP.color     = Color.white;
            checkTMP.raycastTarget = false;

            cellGO.SetActive(true);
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
