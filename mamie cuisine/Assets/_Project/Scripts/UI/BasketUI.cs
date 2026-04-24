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
    /// Rows are instantiated from the BasketIngredientRow prefab (no runtime UI).
    /// </summary>
    public class BasketUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _ingredientContainer;
        [SerializeField] private SO_TileSpriteConfig _tileSpriteConfig;
        [Tooltip("Prefab: BasketIngredientRow. Structure: IconContainer/Icon, IconContainer/CappedBadge/BadgeLabel, Count.")]
        [SerializeField] private GameObject _ingredientRowPrefab;

        [Header("Visual Settings")]
        [SerializeField] private Color _normalCountColor = Color.white;
        [SerializeField] private Color _cappedCountColor = new Color(0.4f, 1f, 0.4f);
        [SerializeField] private Color _panelBgColor = new Color(0.2f, 0.13f, 0.07f, 0.85f);
        [Tooltip("Optional 9-slice background sprite (e.g. wood panel). If set, used instead of solid color.")]
        [SerializeField] private Sprite _panelBgSprite;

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
            _iconSize = 100f;
            _countFontSize = 28f;

            _ingredientRows = new Dictionary<string, IngredientRow>();
            EnsureIngredientContainer();
            SetupContainerLayout();
            SetupPanelBackground();
            EnsureTotalCountText();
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
        /// Sets up the ingredient container as a centered horizontal strip.
        /// Uses ContentSizeFitter so the container wraps its content and stays centered.
        /// Total counter is placed at the far right of the panel.
        /// </summary>
        private void SetupContainerLayout()
        {
            if (_ingredientContainer == null) return;

            var rect = _ingredientContainer.GetComponent<RectTransform>();
            if (rect != null)
            {
                // Center the container horizontally, stretch vertically
                rect.anchorMin        = new Vector2(0.5f, 0f);
                rect.anchorMax        = new Vector2(0.5f, 1f);
                rect.pivot            = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta        = new Vector2(0f, 0f); // CSF will size it
            }

            // Remove old layout groups
            var oldVlg = _ingredientContainer.GetComponent<VerticalLayoutGroup>();
            if (oldVlg != null) DestroyImmediate(oldVlg);

            var hlg = _ingredientContainer.GetComponent<HorizontalLayoutGroup>();
            if (hlg == null) hlg = _ingredientContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment         = TextAnchor.MiddleCenter;
            hlg.spacing                = 12f;
            hlg.padding                = new RectOffset(8, 8, 4, 4);
            hlg.childControlWidth      = false;
            hlg.childControlHeight     = false;
            hlg.childForceExpandWidth  = false;
            hlg.childForceExpandHeight = false;

            // Remove old CSF and add fresh one to wrap content
            var oldCsf = _ingredientContainer.GetComponent<ContentSizeFitter>();
            if (oldCsf != null) DestroyImmediate(oldCsf);

            var csf = _ingredientContainer.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit   = ContentSizeFitter.FitMode.Unconstrained;
        }

        /// <summary>
        /// Creates the total count text (e.g. "17/24") anchored to the right side of the panel.
        /// </summary>
        private void EnsureTotalCountText()
        {
            if (_totalCountText != null) return;

            // Look for existing
            var existing = transform.Find("TotalCount");
            if (existing != null)
            {
                _totalCountText = existing.GetComponent<TextMeshProUGUI>();
                if (_totalCountText != null) return;
            }

            var totalGO = new GameObject("TotalCount");
            totalGO.transform.SetParent(transform, false);

            var totalRect = totalGO.AddComponent<RectTransform>();
            totalRect.anchorMin        = new Vector2(1f, 0f);
            totalRect.anchorMax        = new Vector2(1f, 1f);
            totalRect.pivot            = new Vector2(1f, 0.5f);
            totalRect.anchoredPosition = new Vector2(-12f, 0f);
            totalRect.sizeDelta        = new Vector2(70f, 0f);

            var le = totalGO.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            _totalCountText = totalGO.AddComponent<TextMeshProUGUI>();
            _totalCountText.alignment     = TextAlignmentOptions.Center;
            _totalCountText.fontSize      = 22f;
            _totalCountText.fontStyle     = FontStyles.Bold;
            _totalCountText.color         = new Color(1f, 0.9f, 0.7f, 0.9f);
            _totalCountText.raycastTarget = false;
            _totalCountText.enableWordWrapping = false;
            _totalCountText.text          = "0/24";
            UITypography.ApplyImpact(_totalCountText, UITypography.Size.Caption);
        }

        private void SetupPanelBackground()
        {
            var img = GetComponent<Image>();
            if (img == null) img = gameObject.AddComponent<Image>();

            // Try serialized sprite first, then load from Resources
            if (_panelBgSprite == null)
                _panelBgSprite = Resources.Load<Sprite>("MarketTheme/BasketPanel_Wood");

            if (_panelBgSprite != null)
            {
                img.sprite = _panelBgSprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                img.color = Color.white;
                Debug.Log($"[BasketUI] Panel bg sprite applied: {_panelBgSprite.name}");
            }
            else
            {
                Debug.LogWarning("[BasketUI] No panel bg sprite found! Using fallback color.");
                if (_panelBgColor.a < 0.6f || (_panelBgColor.r + _panelBgColor.g + _panelBgColor.b) < 0.15f)
                    _panelBgColor = new Color(0.2f, 0.13f, 0.07f, 0.85f);
                img.color = _panelBgColor;
            }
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
        /// Instantiates the BasketIngredientRow prefab and wires references by
        /// child name. The Count TMP is reparented into the IconContainer as a
        /// bottom-center overlay badge so it always stays visible on top of the icon.
        /// Expected prefab structure:
        ///   BasketIngredientRow
        ///     IconContainer          (Image = background tint)
        ///       Icon                 (Image = ingredient sprite)
        ///       CappedBadge          (Image, initially inactive)
        ///         BadgeLabel         (TMP "✓")
        ///     Count                  (TMP count — reparented to overlay)
        /// </summary>
        private void CreateIngredientRow(string ingredientName)
        {
            if (_ingredientContainer == null) return;
            if (_ingredientRowPrefab == null)
            {
                Debug.LogError("[BasketUI] _ingredientRowPrefab is not assigned. Drag Assets/_Project/Prefabs/UI/BasketIngredientRow.prefab onto BasketUI in the scene.");
                return;
            }

            var cellGO = Instantiate(_ingredientRowPrefab, _ingredientContainer, false);
            cellGO.name = $"Cell_{ingredientName}";

            var row = new IngredientRow { GameObject = cellGO };

            // Resolve children by name — prefab structure is load-bearing here.
            var iconContainer = cellGO.transform.Find("IconContainer");
            var iconTr        = iconContainer != null ? iconContainer.Find("Icon")            : null;
            var cappedTr      = iconContainer != null ? iconContainer.Find("CappedBadge")     : null;
            var countTr       = cellGO.transform.Find("Count");

            var bgImage   = iconContainer != null ? iconContainer.GetComponent<Image>() : null;
            row.IconImage = iconTr        != null ? iconTr.GetComponent<Image>()        : null;
            row.CappedBadge = cappedTr    != null ? cappedTr.GetComponent<Image>()      : null;
            row.CountText = countTr       != null ? countTr.GetComponent<TextMeshProUGUI>() : null;

            // Style count badge: compact "x4" overlaid at bottom-right of icon
            if (row.CountText != null)
            {
                // Reparent count into IconContainer as overlay badge
                if (iconContainer != null)
                {
                    row.CountText.transform.SetParent(iconContainer, false);
                    row.CountText.transform.SetAsLastSibling();

                    var countRect = row.CountText.GetComponent<RectTransform>();
                    // Anchor to bottom-right of icon container
                    countRect.anchorMin        = new Vector2(1f, 0f);
                    countRect.anchorMax        = new Vector2(1f, 0f);
                    countRect.pivot            = new Vector2(1f, 0f);
                    countRect.anchoredPosition = new Vector2(6f, -4f);
                    countRect.sizeDelta        = new Vector2(40f, 24f);
                }

                // Remove LayoutElement so it doesn't affect parent HLG
                var countLE = row.CountText.GetComponent<LayoutElement>();
                if (countLE != null) DestroyImmediate(countLE);

                row.CountText.fontSize          = _countFontSize;
                row.CountText.fontStyle         = FontStyles.Bold;
                row.CountText.alignment         = TextAlignmentOptions.Center;
                row.CountText.overflowMode      = TextOverflowModes.Overflow;
                row.CountText.enableWordWrapping = false;
                row.CountText.outlineWidth      = 0.3f;
                row.CountText.outlineColor      = new Color32(0, 0, 0, 220);
            }

            // Set fixed cell size via LayoutElement on the root cell
            var cellLE = cellGO.GetComponent<LayoutElement>();
            if (cellLE == null) cellLE = cellGO.AddComponent<LayoutElement>();
            cellLE.preferredWidth  = _iconSize + 16f;
            cellLE.preferredHeight = _iconSize + 8f;
            cellLE.flexibleWidth   = 0f;

            // Assign the ingredient sprite / fallback color.
            TileType tileType = TileTypeHelper.FromName(ingredientName);
            string spriteKey  = TileTypeHelper.GetRawSpriteKey(tileType);
            Sprite sprite     = (spriteKey != null && _tileSpriteConfig != null)
                                ? _tileSpriteConfig.GetSprite(spriteKey) : null;

            // Transparent background — ingredients float on the basket panel
            if (bgImage != null)
                bgImage.color = Color.clear;

            if (row.IconImage != null)
            {
                if (sprite != null)
                {
                    row.IconImage.sprite = sprite;
                    row.IconImage.color  = Color.white;
                }
                else
                {
                    row.IconImage.color = Color.clear;
                }
            }

            if (row.CountText != null)
            {
                row.CountText.text  = "x0";
                row.CountText.color = _normalCountColor;
            }

            if (row.CappedBadge != null)
                row.CappedBadge.gameObject.SetActive(false);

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
                row.CountText.text  = $"x{count}";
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
