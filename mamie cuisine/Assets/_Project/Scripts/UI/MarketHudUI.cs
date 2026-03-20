using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// HUD orchestrator for the Market phase.
    /// Layout: basket side-panel on the right, moves counter top-center, power-ups bottom.
    /// Uses CanvasGroup for visibility so event subscriptions remain active when hidden.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MarketHudUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Sub-Components")]
        [SerializeField] private BasketUI _basketUI;
        [SerializeField] private PowerUpSlotsHUD _powerUpSlotsHUD;

        [Header("Moves Display (new TMP)")]
        [SerializeField] private TextMeshProUGUI _movesText;   // large count "21"
        [SerializeField] private TextMeshProUGUI _movesLabel;  // small "COUPS"

        [Header("Legacy — assign old budget objects to auto-hide them")]
        [Tooltip("Drag any old BudgetText / BudgetUI / MovesText GameObjects here.")]
        [SerializeField] private GameObject[] _legacyBudgetObjects;

        [Header("Controls")]
        [SerializeField] private Button _pauseButton;

        [Header("Basket Panel Layout")]
        [SerializeField] private float _basketPanelWidth  = 150f;
        [SerializeField] private float _basketEdgeMargin  = 4f;
        [SerializeField] private float _basketAnchorYMin  = 0.10f;
        [SerializeField] private float _basketAnchorYMax  = 0.90f;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private CanvasGroup _canvasGroup;
        private int _currentMoves;
        private int _startingMoves;
        private bool _isVisible;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            if (_pauseButton != null)
                _pauseButton.onClick.AddListener(OnPauseButtonClicked);

            gameObject.SetActive(true);
            Hide();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Subscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.GameStateChangedEvent>(OnGameStateChanged);
            GameEvents.Unsubscribe<GameEvents.MarketBudgetChangedEvent>(OnMarketBudgetChanged);
        }

        private void Start()
        {
            HideLegacyBudgetObjects();
            SetupBasketSidePanel();
            SetupMovesCounter();
        }

        private void OnDestroy()
        {
            if (_pauseButton != null)
                _pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
        }

        #endregion

        #region Public API

        public void Show()
        {
            if (_isVisible) return;
            _isVisible = true;

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.interactable = true;
                _canvasGroup.blocksRaycasts = true;
            }

            EnsurePowerUpSlotsHUD();
            if (_powerUpSlotsHUD != null)
                _powerUpSlotsHUD.gameObject.SetActive(true);

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] HUD shown");
        }

        public void Hide()
        {
            _isVisible = false;

            if (_canvasGroup == null)
                _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.interactable = false;
                _canvasGroup.blocksRaycasts = false;
            }

            if (_enableDebugLogs)
                Debug.Log("[MarketHudUI] HUD hidden");
        }

        #endregion

        #region Event Handlers

        private void OnGameStateChanged(GameEvents.GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Market)
                Show();
            else if (evt.PreviousState == GameState.Market)
                Hide();
        }

        private void OnMarketBudgetChanged(GameEvents.MarketBudgetChangedEvent evt)
        {
            _currentMoves  = evt.RemainingBudget;
            _startingMoves = evt.StartingBudget;
            UpdateMovesDisplay();
        }

        private void OnPauseButtonClicked()
        {
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = true });
        }

        #endregion

        #region Layout Setup

        /// <summary>Hide all legacy budget GameObjects (array — supports any number).</summary>
        private void HideLegacyBudgetObjects()
        {
            if (_legacyBudgetObjects == null) return;
            foreach (var go in _legacyBudgetObjects)
            {
                if (go != null)
                {
                    go.SetActive(false);
                    if (_enableDebugLogs)
                        Debug.Log($"[MarketHudUI] Hidden legacy: {go.name}");
                }
            }
        }

        /// <summary>
        /// Anchors the basket panel to the right edge, narrow vertical strip.
        /// </summary>
        private void SetupBasketSidePanel()
        {
            if (_basketUI == null) return;

            var rect = _basketUI.GetComponent<RectTransform>();
            if (rect == null) return;

            rect.anchorMin        = new Vector2(1f, _basketAnchorYMin);
            rect.anchorMax        = new Vector2(1f, _basketAnchorYMax);
            rect.pivot            = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-_basketEdgeMargin, 0f);
            rect.sizeDelta        = new Vector2(_basketPanelWidth, 0f);

            if (_enableDebugLogs)
                Debug.Log($"[MarketHudUI] Basket panel: right side, {_basketPanelWidth}px wide");
        }

        /// <summary>
        /// Builds a compact moves counter (large number + small "COUPS" label) at top-center
        /// if _movesText is not already wired in the Inspector.
        /// </summary>
        private void SetupMovesCounter()
        {
            if (_movesText != null) return; // already wired

            var containerGO = new GameObject("MovesCounter");
            containerGO.transform.SetParent(transform, false);

            var cRect = containerGO.AddComponent<RectTransform>();
            cRect.anchorMin        = new Vector2(0.3f, 1f);
            cRect.anchorMax        = new Vector2(0.7f, 1f);
            cRect.pivot            = new Vector2(0.5f, 1f);
            cRect.anchoredPosition = new Vector2(0f, -12f);
            cRect.sizeDelta        = new Vector2(0f, 80f);

            var vlg = containerGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment       = TextAnchor.UpperCenter;
            vlg.spacing              = 0f;
            vlg.childControlWidth    = true;
            vlg.childControlHeight   = false;
            vlg.childForceExpandWidth = true;

            // Big number
            var numGO = new GameObject("MovesNumber");
            numGO.transform.SetParent(containerGO.transform, false);
            numGO.AddComponent<LayoutElement>().preferredHeight = 52f;
            _movesText = numGO.AddComponent<TextMeshProUGUI>();
            _movesText.text          = "—";
            _movesText.alignment     = TextAlignmentOptions.Center;
            _movesText.fontSize      = 44f;
            _movesText.fontStyle     = FontStyles.Bold;
            _movesText.color         = Color.white;
            _movesText.raycastTarget = false;

            // Small label
            var lblGO = new GameObject("MovesLabel");
            lblGO.transform.SetParent(containerGO.transform, false);
            lblGO.AddComponent<LayoutElement>().preferredHeight = 20f;
            _movesLabel = lblGO.AddComponent<TextMeshProUGUI>();
            _movesLabel.text          = "COUPS";
            _movesLabel.alignment     = TextAlignmentOptions.Center;
            _movesLabel.fontSize      = 12f;
            _movesLabel.color         = new Color(1f, 1f, 1f, 0.7f);
            _movesLabel.raycastTarget = false;
        }

        private void UpdateMovesDisplay()
        {
            if (_movesText != null)
            {
                _movesText.text  = _currentMoves.ToString();
                _movesText.color = _currentMoves <= 5
                    ? new Color(1f, 0.35f, 0.25f)
                    : Color.white;
            }
        }

        private void EnsurePowerUpSlotsHUD()
        {
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = GetComponentInChildren<PowerUpSlotsHUD>(true);
            if (_powerUpSlotsHUD != null) return;

            _powerUpSlotsHUD = PowerUpSlotsHUDFactory.Create(transform);
            Debug.Log("[MarketHudUI] Created PowerUpSlotsHUD at runtime");
        }

        #endregion
    }
}
