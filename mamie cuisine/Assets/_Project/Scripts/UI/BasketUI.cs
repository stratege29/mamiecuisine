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
            hlg.spacing                = 4f;
            hlg.padding                = new RectOffset(4, 4, 2, 2);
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

            // Try serialized sprite first, then load from Resources
            if (_panelBgSprite == null)
                _panelBgSprite = Resources.Load<Sprite>("MarketTheme/BasketPanel_Wood");

            if (_panelBgSprite != null)
            {
                img.sprite = _panelBgSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
                Debug.Log($"[BasketUI] Panel bg sprite applied: {_panelBgSprite.name}, border={_panelBgSprite.border}");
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

            // Fix Count text: keep it as sibling of IconContainer but ensure
            // it renders properly with correct size and overflow
            if (row.CountText != null)
            {
                var countRect = row.CountText.GetComponent<RectTransform>();

                // Give it a fixed preferred width so the HorizontalLayoutGroup allocates space
                var countLE = row.CountText.GetComponent<LayoutElement>();
                if (countLE != null)
                {
                    countLE.preferredWidth  = 36f;
                    countLE.preferredHeight = 64f;
                    countLE.flexibleWidth   = 0f;
                }

                // Style: "x4" format, left-aligned next to the icon, bold with outline
                row.CountText.fontSize          = 28f;
                row.CountText.fontStyle         = FontStyles.Bold;
                row.CountText.alignment         = TextAlignmentOptions.MidlineLeft;
                row.CountText.overflowMode      = TextOverflowModes.Overflow;
                row.CountText.enableWordWrapping = false;
                row.CountText.outlineWidth      = 0.2f;
                row.CountText.outlineColor      = new Color32(0, 0, 0, 180);
            }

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
