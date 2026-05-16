using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Couche 2 - Hotesse entre niveaux: full-screen Mamie transition screens.
    /// Shows contextual Mamie dialogue before/after market and kitchen stages.
    ///
    /// Screen types:
    /// - PreMarket: "Aujourd'hui on fait du garba !" + dish name
    /// - PreKitchen: Mamie inspects basket, comments on quality (good/average/poor)
    /// - PostKitchen (1 star): moue, "C'est passable..."
    /// - PostKitchen (2 stars): smile, "Pas mal du tout !"
    /// - PostKitchen (3 stars): dance, "Mon petit(e) est devenu(e) chef !"
    /// - Defeat: consolation, "Ca va aller, on recommence"
    ///
    /// Features:
    /// - RPG-style letter-by-letter text scrolling
    /// - Tap to skip typing / advance to next
    /// - Auto-skip after HOSTESS_SCREEN_DURATION seconds
    /// - Skippable at any time by tap
    /// </summary>
    public class MamieHostessUI : MonoBehaviour, IMamieHostess
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private GameObject _hostessPanel;
        [SerializeField] private Image _mamiePortrait;
        [SerializeField] [Tooltip("Animated face controller (optional, fallback to portrait)")]
        private MamieFaceController _faceController;
        [SerializeField] private TextMeshProUGUI _mamieNameText;
        [SerializeField] private TextMeshProUGUI _dialogueText;
        [SerializeField] private TextMeshProUGUI _contextText;
        [SerializeField] private GameObject _tapToContinueIndicator;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Button _screenButton;

        [SerializeField] [Tooltip("Skip button to bypass the entire hostess screen (e.g. 'Passer >>')")]
        private Button _skipButton;

        [Header("Recipe Display")]
        [SerializeField] [Tooltip("Tile sprite config for ingredient icons")]
        private SO_TileSpriteConfig _tileSpriteConfig;

        [Header("Phase 1 - Visual Upgrade")]
        [SerializeField] [Tooltip("Background image for warm gradient/pattern (assign a wax pattern sprite)")]
        private Image _backgroundImage;
        [SerializeField] [Tooltip("Container RectTransform for Mamie portrait/face (for slide-in animation)")]
        private RectTransform _mamieContainer;
        [SerializeField] [Tooltip("Dialogue bubble background image (for rounded corners + shadow)")]
        private Image _dialogueBubbleImage;
        [SerializeField] [Tooltip("Bubble tail/queue pointing toward Mamie")]
        private Image _bubbleTail;
        [SerializeField] [Tooltip("Nameplate background behind Mamie's name")]
        private Image _nameplateBackground;
        [SerializeField] [Tooltip("Dish icon displayed in the nameplate area")]
        private Image _dishIcon;

        [Header("Animation States (placeholder sprites)")]
        [SerializeField] [Tooltip("Idle pose sprite")]
        private Sprite _idleSprite;
        [SerializeField] [Tooltip("Talking pose sprite")]
        private Sprite _talkingSprite;
        [SerializeField] [Tooltip("Moue (disappointed) pose sprite")]
        private Sprite _moueSprite;
        [SerializeField] [Tooltip("Smiling pose sprite")]
        private Sprite _smileSprite;
        [SerializeField] [Tooltip("Dancing pose sprite")]
        private Sprite _danceSprite;

        [Header("Live2D")]
        [SerializeField] [Tooltip("Master toggle for Live2D rendering. When false, Live2D is hidden and the static portrait is used instead. Default: false (use static MamieCharacter sprite).")]
        private bool _useLive2D = false;
        [SerializeField] [Tooltip("Live2D render setup (optional, shows Live2D model via RenderTexture)")]
        private MamieLive2DRenderSetup _live2DRenderSetup;
        [SerializeField] [Tooltip("Live2D controller for emotions/lip-sync")]
        private MamieLive2DController _live2DController;

        [Header("Face Controller")]
        [SerializeField] [Tooltip("Master toggle for the procedural face controller. When false, the static portrait is used. Default: false (use static MamieCharacter sprite).")]
        private bool _useFaceController = false;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private SO_DishData _currentDish;
        private Action _onComplete;
        private Coroutine _typingCoroutine;
        private Coroutine _autoSkipCoroutine;
        private bool _isTyping;
        private string _fullText;
        private bool _isFading;
        private float _showTimeUnscaled;

        // Grace period after ShowScreen before tap input is accepted — avoids
        // a stale click from the previous screen instantly dismissing this one.
        private const float TapAcceptDelay = 0.15f;

        // Phase 1 animation state
        private Vector2 _mamieContainerDefaultPos;
        private bool _mamieContainerPosCapured;
        private Tweener _tapPulseTween;

        private static readonly Color DialogueTextColor = new Color(0.08f, 0.05f, 0.02f, 1f);

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }

            if (_screenButton != null)
            {
                _screenButton.onClick.AddListener(OnScreenTapped);
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.AddListener(OnSkipButtonPressed);
            }
            else if (_enableDebugLogs)
            {
                Debug.LogWarning("[MamieHostessUI] _skipButton not assigned — tap-to-skip will rely on Update() fallback.");
            }

            if (_screenButton == null && _enableDebugLogs)
            {
                Debug.LogWarning("[MamieHostessUI] _screenButton not assigned — tap-to-skip will rely on Update() fallback.");
            }

            // Capture Mamie container default position for slide-in
            if (_mamieContainer != null)
            {
                _mamieContainerDefaultPos = _mamieContainer.anchoredPosition;
                _mamieContainerPosCapured = true;
            }
        }

        /// <summary>
        /// Fallback tap-to-skip: catches mouse/touch input directly via the New
        /// Input System whenever the hostess panel is visible. Works even if
        /// _screenButton / _skipButton are unassigned or get covered by the
        /// runtime dialogue panel (which is set as last sibling).
        /// </summary>
        private void Update()
        {
            if (_hostessPanel == null || !_hostessPanel.activeSelf) return;
            if (_isFading) return;
            if (Time.unscaledTime - _showTimeUnscaled < TapAcceptDelay) return;

            var mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (!clicked)
            {
                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                    clicked = true;
            }
            if (!clicked) return;

            OnScreenTapped();
        }

        // Cached runtime panel — created once, reused every ShowScreen
        private GameObject _runtimeDialoguePanel;
        private TextMeshProUGUI _runtimeDialogueText;
        private Vector2 _runtimePanelDefaultPos;
        private bool _runtimePanelPosCaptured;
        private GameObject _ingredientRow;
        private readonly List<Image> _ingredientIcons = new List<Image>();
        private readonly List<GameObject> _plusSeparators = new List<GameObject>();
        private GameObject _equalsGO;
        private TextMeshProUGUI _dishNameText;
        private bool _isPreMarket; // true = show ingredients only, false = show full equation

        /// <summary>
        /// Royal Match / Homescapes approach: ignore the decorative bubble entirely.
        /// Create a simple dark panel at the bottom of HostessPanel with white text.
        /// LayoutGroup guarantees the text always fits. No anchor guessing.
        /// </summary>
        private void SetupDialoguePanel()
        {
            var root = _hostessPanel != null ? _hostessPanel.transform : transform;

            // Hide the old decorative bubble — it's just visual noise now
            if (_dialogueBubbleImage != null)
                _dialogueBubbleImage.gameObject.SetActive(false);
            else
            {
                var oldBubble = root.Find("DialogueBubble");
                if (oldBubble != null) oldBubble.gameObject.SetActive(false);
            }

            // Hide old nameplate (we put the name in the new panel)
            if (_nameplateBackground != null)
                _nameplateBackground.gameObject.SetActive(false);

            // Reuse existing panel if already created
            if (_runtimeDialoguePanel != null)
            {
                _runtimeDialoguePanel.SetActive(true);
                _dialogueText = _runtimeDialogueText;
                UpdateIngredientIcons();
                return;
            }

            // ── Create the panel ──
            // Dark semi-transparent strip, anchored to bottom, full width
            var panelGO = new GameObject("RuntimeDialoguePanel");
            panelGO.transform.SetParent(root, false);
            panelGO.layer = 5; // UI

            var panelRT = panelGO.AddComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0f, 0f);
            panelRT.anchorMax = new Vector2(1f, 0.38f);
            panelRT.offsetMin = Vector2.zero;
            panelRT.offsetMax = Vector2.zero;
            panelRT.pivot = new Vector2(0.5f, 0f);

            // Dark background
            var panelImg = panelGO.AddComponent<Image>();
            panelImg.color = new Color(0.06f, 0.04f, 0.02f, 0.85f);
            panelImg.raycastTarget = false;

            // VerticalLayoutGroup: name on top, text below, tap at bottom
            var vlg = panelGO.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(32, 32, 16, 12);
            vlg.spacing = 8f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // ── Row 1: Mamie name ──
            var nameGO = new GameObject("PanelName");
            nameGO.transform.SetParent(panelGO.transform, false);
            nameGO.layer = 5;
            nameGO.AddComponent<RectTransform>();

            var nameTMP = nameGO.AddComponent<TextMeshProUGUI>();
            nameTMP.text = "Mamie";
            nameTMP.fontSize = 28f;
            nameTMP.fontStyle = FontStyles.Bold;
            nameTMP.color = new Color(1f, 0.75f, 0.25f, 1f); // gold
            nameTMP.alignment = TextAlignmentOptions.Left;
            nameTMP.raycastTarget = false;

            var nameLE = nameGO.AddComponent<LayoutElement>();
            nameLE.minHeight = 36f;
            nameLE.preferredHeight = 40f;

            // Keep reference to update name at runtime
            _mamieNameText = nameTMP;

            // ── Row 2: Recipe ingredients ──
            // PreMarket:  [ tomate ]  [ oignon ]  [ poisson ]  (just icons, big)
            // PreKitchen:  [ tomate ] + [ oignon ] + [ poisson ] = Garba
            _ingredientRow = new GameObject("IngredientRow");
            _ingredientRow.transform.SetParent(panelGO.transform, false);
            _ingredientRow.layer = 5;
            _ingredientRow.AddComponent<RectTransform>();
            // No background — transparent row

            var rowHLG = _ingredientRow.AddComponent<HorizontalLayoutGroup>();
            rowHLG.padding = new RectOffset(8, 8, 4, 4);
            rowHLG.spacing = 12f;
            rowHLG.childAlignment = TextAnchor.MiddleCenter;
            rowHLG.childControlWidth = false;
            rowHLG.childControlHeight = false;
            rowHLG.childForceExpandWidth = false;
            rowHLG.childForceExpandHeight = false;

            var rowLE = _ingredientRow.AddComponent<LayoutElement>();
            rowLE.minHeight = 90f;
            rowLE.preferredHeight = 100f;

            // Create 3 ingredient icons + 2 "+" separators + "=" + dish name
            _ingredientIcons.Clear();
            _plusSeparators.Clear();
            for (int idx = 0; idx < 3; idx++)
            {
                if (idx > 0)
                {
                    // "+" separator (hidden in PreMarket mode)
                    var plusGO = new GameObject($"Plus{idx}");
                    plusGO.transform.SetParent(_ingredientRow.transform, false);
                    plusGO.layer = 5;
                    var plusRT = plusGO.AddComponent<RectTransform>();
                    plusRT.sizeDelta = new Vector2(28f, 80f);

                    var plusTMP = plusGO.AddComponent<TextMeshProUGUI>();
                    plusTMP.text = "+";
                    plusTMP.fontSize = 32f;
                    plusTMP.fontStyle = FontStyles.Bold;
                    plusTMP.color = new Color(1f, 0.85f, 0.35f, 0.9f);
                    plusTMP.alignment = TextAlignmentOptions.Center;
                    plusTMP.raycastTarget = false;

                    _plusSeparators.Add(plusGO);
                }

                // Ingredient icon — just the sprite, no container bg
                var iconGO = new GameObject($"Ingredient{idx}");
                iconGO.transform.SetParent(_ingredientRow.transform, false);
                iconGO.layer = 5;
                var iconRT = iconGO.AddComponent<RectTransform>();
                iconRT.sizeDelta = new Vector2(80f, 80f);

                var iconImg = iconGO.AddComponent<Image>();
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                iconImg.color = Color.white;

                _ingredientIcons.Add(iconImg);
            }

            // "=" separator (hidden in PreMarket mode)
            _equalsGO = new GameObject("Equals");
            _equalsGO.transform.SetParent(_ingredientRow.transform, false);
            _equalsGO.layer = 5;
            var eqRT = _equalsGO.AddComponent<RectTransform>();
            eqRT.sizeDelta = new Vector2(28f, 80f);

            var eqTMP = _equalsGO.AddComponent<TextMeshProUGUI>();
            eqTMP.text = "=";
            eqTMP.fontSize = 32f;
            eqTMP.fontStyle = FontStyles.Bold;
            eqTMP.color = new Color(1f, 0.85f, 0.35f, 0.9f);
            eqTMP.alignment = TextAlignmentOptions.Center;
            eqTMP.raycastTarget = false;

            // Dish name (hidden in PreMarket mode)
            var dishGO = new GameObject("DishName");
            dishGO.transform.SetParent(_ingredientRow.transform, false);
            dishGO.layer = 5;
            var dishRT = dishGO.AddComponent<RectTransform>();
            dishRT.sizeDelta = new Vector2(200f, 80f);

            _dishNameText = dishGO.AddComponent<TextMeshProUGUI>();
            _dishNameText.text = "";
            _dishNameText.enableAutoSizing = true;
            _dishNameText.fontSizeMin = 18f;
            _dishNameText.fontSizeMax = 28f;
            _dishNameText.fontStyle = FontStyles.Bold;
            _dishNameText.color = Color.white;
            _dishNameText.alignment = TextAlignmentOptions.Left;
            _dishNameText.raycastTarget = false;

            // ── Row 3: Dialogue text ──
            var textGO = new GameObject("PanelDialogueText");
            textGO.transform.SetParent(panelGO.transform, false);
            textGO.layer = 5;
            textGO.AddComponent<RectTransform>();

            var textTMP = textGO.AddComponent<TextMeshProUGUI>();
            textTMP.text = "";
            textTMP.enableAutoSizing = true;
            textTMP.fontSizeMin = 22f;
            textTMP.fontSizeMax = 34f;
            textTMP.fontStyle = FontStyles.Normal;
            textTMP.color = Color.white;
            textTMP.alignment = TextAlignmentOptions.Left;
            textTMP.textWrappingMode = TextWrappingModes.Normal;
            textTMP.overflowMode = TextOverflowModes.Ellipsis;
            textTMP.raycastTarget = false;

            var textLE = textGO.AddComponent<LayoutElement>();
            textLE.flexibleHeight = 1f;
            textLE.minHeight = 80f;

            // ── Row 3: Tap to continue ──
            var tapGO = new GameObject("PanelTap");
            tapGO.transform.SetParent(panelGO.transform, false);
            tapGO.layer = 5;
            tapGO.AddComponent<RectTransform>();

            var tapTMP = tapGO.AddComponent<TextMeshProUGUI>();
            tapTMP.text = "Appuie pour continuer...";
            tapTMP.fontSize = 20f;
            tapTMP.fontStyle = FontStyles.Italic;
            tapTMP.color = new Color(1f, 1f, 1f, 0.5f);
            tapTMP.alignment = TextAlignmentOptions.Center;
            tapTMP.raycastTarget = false;

            var tapLE = tapGO.AddComponent<LayoutElement>();
            tapLE.minHeight = 32f;
            tapLE.preferredHeight = 36f;

            tapGO.AddComponent<CanvasGroup>();
            _tapToContinueIndicator = tapGO;

            // Move panel to render on top of bubble remnants
            panelGO.transform.SetAsLastSibling();

            // Cache references
            _runtimeDialoguePanel = panelGO;
            _runtimeDialogueText = textTMP;
            _dialogueText = textTMP;
            _runtimePanelDefaultPos = panelRT.anchoredPosition;
            _runtimePanelPosCaptured = true;

            UpdateIngredientIcons();
        }

        /// <summary>
        /// Updates ingredient icons based on current dish and mode:
        /// - PreMarket: show ingredients only (what to collect)
        /// - PreKitchen/PostKitchen/Defeat: show full equation (ingredients = dish name)
        /// </summary>
        private void UpdateIngredientIcons()
        {
            if (_ingredientRow == null) return;

            bool hasDish = _currentDish != null
                && _currentDish.requiredIngredients != null
                && _currentDish.requiredIngredients.Count > 0;

            _ingredientRow.SetActive(hasDish);
            if (!hasDish) return;

            var ingredients = _currentDish.requiredIngredients;
            bool showEquation = !_isPreMarket;

            // Show/hide "+" separators
            foreach (var plus in _plusSeparators)
                plus.SetActive(showEquation);

            // Show/hide "=" and dish name
            if (_equalsGO != null)
                _equalsGO.SetActive(showEquation);
            if (_dishNameText != null)
            {
                _dishNameText.gameObject.SetActive(showEquation);
                if (showEquation)
                    _dishNameText.text = _currentDish.dishName ?? "";
            }

            // Ingredient spacing: bigger when no equation (PreMarket)
            var hlg = _ingredientRow.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
                hlg.spacing = showEquation ? 12f : 24f;

            // Fill ingredient icons
            for (int i = 0; i < _ingredientIcons.Count; i++)
            {
                if (i < ingredients.Count)
                {
                    _ingredientIcons[i].gameObject.SetActive(true);
                    string ingredientName = ingredients[i];

                    Sprite sprite = null;
                    if (_tileSpriteConfig != null)
                        sprite = _tileSpriteConfig.GetSprite(ingredientName);

                    if (sprite != null)
                    {
                        _ingredientIcons[i].sprite = sprite;
                        _ingredientIcons[i].color = Color.white;
                    }
                    else
                    {
                        _ingredientIcons[i].sprite = null;
                        var tileType = TileTypeHelper.FromName(ingredientName);
                        _ingredientIcons[i].color = TileTypeHelper.GetColorForType(tileType);
                    }
                }
                else
                {
                    _ingredientIcons[i].gameObject.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            KillAllTweens();
            if (_screenButton != null)
                _screenButton.onClick.RemoveListener(OnScreenTapped);
            if (_skipButton != null)
                _skipButton.onClick.RemoveListener(OnSkipButtonPressed);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Sets the current dish so dish-specific dialogues take priority over
        /// generic Mamie lines. Pass null to clear.
        /// </summary>
        public void SetCurrentDish(SO_DishData dish)
        {
            _currentDish = dish;
        }

        /// <summary>
        /// Picks a dish-specific line first, falls back to a generic Mamie line,
        /// then to the provided default.
        /// </summary>
        private string PickLine(System.Collections.Generic.List<string> dishLines,
                                System.Collections.Generic.List<string> mamieLines,
                                string fallback)
        {
            string line = SO_DishData.PickRandom(dishLines);
            if (!string.IsNullOrEmpty(line)) return line;
            if (mamieLines != null && mamieLines.Count > 0)
                return mamieLines[UnityEngine.Random.Range(0, mamieLines.Count)];
            return fallback;
        }

        /// <summary>
        /// Shows the pre-market hostess screen.
        /// </summary>
        public void ShowPreMarket(SO_MamieData mamie, string dishName, Action onComplete)
        {
            _isPreMarket = true;
            string dialogue = PickLine(
                _currentDish != null ? _currentDish.preMarketDialogues : null,
                mamie != null ? mamie.preMarketDialogues : null,
                $"Aujourd'hui on fait du {dishName} ! Va me chercher ca au marche !");

            ShowScreen(mamie, dialogue, dishName, _talkingSprite, onComplete);
        }

        /// <summary>
        /// Shows the pre-kitchen hostess screen with basket quality comment.
        /// </summary>
        public void ShowPreKitchen(SO_MamieData mamie, string basketQuality, Action onComplete)
        {
            _isPreMarket = false;
            string fallback = basketQuality switch
            {
                "Good" => "Bon panier ! On va faire un bon plat !",
                "Poor" => "T'as pas beaucoup d'ingredients mais on va se debrouiller...",
                _ => "Voyons voir ce que tu as ramene..."
            };

            string dialogue = PickLine(
                _currentDish != null ? _currentDish.GetBasketDialogues(basketQuality) : null,
                null,
                null);

            if (string.IsNullOrEmpty(dialogue) && mamie != null)
            {
                dialogue = mamie.GetBasketDialogue(basketQuality);
            }
            if (string.IsNullOrEmpty(dialogue))
            {
                dialogue = fallback;
            }

            ShowScreen(mamie, dialogue, $"Panier: {basketQuality}", _talkingSprite, onComplete);
        }

        /// <summary>
        /// Shows the post-kitchen hostess screen based on stars earned.
        /// </summary>
        public void ShowPostKitchen(SO_MamieData mamie, int stars, Action onComplete)
        {
            _isPreMarket = false;
            string dialogue;
            Sprite pose;

            switch (stars)
            {
                case 3:
                    dialogue = PickLine(
                        _currentDish != null ? _currentDish.victory3StarDialogues : null,
                        mamie != null ? mamie.victory3StarDialogues : null,
                        "Mon petit(e) est devenu(e) chef !");
                    pose = _danceSprite;
                    break;
                case 2:
                    dialogue = PickLine(
                        _currentDish != null ? _currentDish.victory2StarDialogues : null,
                        mamie != null ? mamie.victory2StarDialogues : null,
                        "Pas mal du tout !");
                    pose = _smileSprite;
                    break;
                default:
                    dialogue = PickLine(
                        _currentDish != null ? _currentDish.victory1StarDialogues : null,
                        mamie != null ? mamie.victory1StarDialogues : null,
                        "C'est passable...");
                    pose = _moueSprite;
                    break;
            }

            ShowScreen(mamie, dialogue, $"{stars} etoile(s)", pose, onComplete);
        }

        /// <summary>
        /// Shows the defeat hostess screen.
        /// </summary>
        public void ShowDefeat(SO_MamieData mamie, Action onComplete)
        {
            _isPreMarket = false;
            string dialogue = PickLine(
                _currentDish != null ? _currentDish.defeatDialogues : null,
                mamie != null ? mamie.defeatDialogues : null,
                "Ca va aller, on recommence !");

            ShowScreen(mamie, dialogue, "", _moueSprite, onComplete);
        }

        #region SendMessage Wrappers (single parameter for Unity SendMessage)

        /// <summary>
        /// SendMessage wrapper for ShowPreMarket.
        /// args: object[] { SO_MamieData, string dishName, Action onComplete }
        /// </summary>
        public void ShowPreMarketSM(object[] args)
        {
            ShowPreMarket((SO_MamieData)args[0], (string)args[1], (Action)args[2]);
        }

        /// <summary>
        /// SendMessage wrapper for ShowPreKitchen.
        /// args: object[] { SO_MamieData, string basketQuality, Action onComplete }
        /// </summary>
        public void ShowPreKitchenSM(object[] args)
        {
            ShowPreKitchen((SO_MamieData)args[0], (string)args[1], (Action)args[2]);
        }

        /// <summary>
        /// SendMessage wrapper for ShowPostKitchen.
        /// args: object[] { SO_MamieData, int stars, Action onComplete }
        /// </summary>
        public void ShowPostKitchenSM(object[] args)
        {
            ShowPostKitchen((SO_MamieData)args[0], (int)args[1], (Action)args[2]);
        }

        /// <summary>
        /// SendMessage wrapper for ShowDefeat.
        /// args: object[] { SO_MamieData, Action onComplete }
        /// </summary>
        public void ShowDefeatSM(object[] args)
        {
            ShowDefeat((SO_MamieData)args[0], (Action)args[1]);
        }

        #endregion

        /// <summary>
        /// Hides the hostess screen immediately.
        /// </summary>
        public void Hide()
        {
            StopAllScreenCoroutines();
            KillAllTweens();

            _live2DRenderSetup?.Hide();
            _faceController?.Hide();

            // Reset Mamie container
            if (_mamieContainer != null && _mamieContainerPosCapured)
            {
                _mamieContainer.anchoredPosition = _mamieContainerDefaultPos;
            }

            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }
        }

        #endregion

        #region Private Methods

        private void ShowScreen(SO_MamieData mamie, string dialogue, string context, Sprite pose, Action onComplete)
        {
            if (mamie == null)
            {
                onComplete?.Invoke();
                return;
            }

            _onComplete = onComplete;
            _fullText = dialogue;
            _isFading = false;
            _showTimeUnscaled = Time.unscaledTime;

            // Kill any lingering DOTween animations from previous screen
            KillAllTweens();

            // Activate panel + canvas BEFORE measuring text (rect sizes need active hierarchy)
            var parentCanvas = GetComponent<Canvas>();
            if (parentCanvas != null)
                parentCanvas.enabled = true;
            if (_hostessPanel != null)
                _hostessPanel.SetActive(true);
            Canvas.ForceUpdateCanvases();

            // Create/show the dialogue panel (hides old decorative bubble)
            SetupDialoguePanel();

            // Priority: Live2D > Face Controller > Static Portrait.
            // Live2D and FaceController are gated behind explicit toggles so
            // the default is always the static MamieCharacter sprite.
            if (_useLive2D && _live2DRenderSetup != null)
            {
                _live2DRenderSetup.Show();
                if (_live2DController != null)
                {
                    var emotion = MapSpriteToLive2DEmotion(pose);
                    _live2DController.SetEmotion(emotion);
                }
                if (_mamiePortrait != null)
                    _mamiePortrait.gameObject.SetActive(false);
                if (_faceController != null)
                    _faceController.Hide();
            }
            else if (_useFaceController && mamie.faceParts != null && _faceController != null)
            {
                _faceController.Setup(mamie.faceParts);
                _faceController.Show();
                MamieExpression expression = MapSpriteToExpression(pose);
                _faceController.SetExpression(expression);
                if (_mamiePortrait != null)
                    _mamiePortrait.gameObject.SetActive(false);

                // Force Live2D off even if previously visible from another path.
                if (_live2DRenderSetup != null) _live2DRenderSetup.Hide();
            }
            else
            {
                if (_mamiePortrait != null)
                {
                    _mamiePortrait.sprite = pose != null ? pose : (mamie.portrait != null ? mamie.portrait : _idleSprite);
                    _mamiePortrait.gameObject.SetActive(true);
                    _mamiePortrait.preserveAspect = true;
                }
                if (_faceController != null)
                    _faceController.Hide();
                if (_live2DRenderSetup != null)
                    _live2DRenderSetup.Hide();
            }

            // --- Nameplate: show Mamie's name ---
            if (_mamieNameText != null)
            {
                _mamieNameText.text = mamie.mamieName ?? "Mamie";
                _mamieNameText.gameObject.SetActive(true);
            }

            // --- Dish icon ---
            if (_dishIcon != null && _currentDish != null && _currentDish.dishSprite != null)
            {
                _dishIcon.sprite = _currentDish.dishSprite;
                _dishIcon.gameObject.SetActive(true);
            }
            else if (_dishIcon != null)
            {
                _dishIcon.gameObject.SetActive(false);
            }

            // Context text hidden (info conveyed by dialogue itself)
            if (_contextText != null)
            {
                _contextText.text = string.Empty;
                _contextText.gameObject.SetActive(false);
            }

            if (_dialogueText != null)
            {
                _dialogueText.text = "";
                _dialogueText.alpha = 1f;
            }

            // Show tap indicator immediately (subtle during typing, animated after)
            if (_tapToContinueIndicator != null)
            {
                _tapToContinueIndicator.SetActive(true);
                // Start with low alpha during typing — full pulse starts after typing completes
                var tapCG = _tapToContinueIndicator.GetComponent<CanvasGroup>();
                if (tapCG != null)
                    tapCG.alpha = 0.4f;
            }

            // Show skip button
            if (_skipButton != null)
                _skipButton.gameObject.SetActive(true);

            var rootCG = GetComponent<CanvasGroup>();
            if (rootCG != null)
            {
                rootCG.alpha = 1f;
                rootCG.blocksRaycasts = true;
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }

            // --- Phase 1 Animations ---
            StopAllScreenCoroutines();

            // Fade in background + bubble
            if (_canvasGroup != null)
            {
                _canvasGroup.DOFade(1f, 0.35f).SetEase(Ease.OutQuad).SetUpdate(true);
            }

            // Mamie slide-in from top with elastic bounce
            AnimateMamieEntrance();

            // Dialogue panel slide-in from bottom (always from saved default pos)
            if (_runtimeDialoguePanel != null && _runtimePanelPosCaptured)
            {
                var panelRT = _runtimeDialoguePanel.GetComponent<RectTransform>();
                // Reset to default first, then start below and animate up
                panelRT.anchoredPosition = new Vector2(
                    _runtimePanelDefaultPos.x,
                    _runtimePanelDefaultPos.y - 200f);
                panelRT.DOAnchorPos(_runtimePanelDefaultPos, 0.35f)
                    .SetEase(Ease.OutBack)
                    .SetDelay(0.1f)
                    .SetUpdate(true);
            }

            // Start typing and auto-skip
            _typingCoroutine = StartCoroutine(TypeText(dialogue));
            _autoSkipCoroutine = StartCoroutine(AutoSkipAfterDelay(dialogue.Length));

        }

        /// <summary>
        /// Slide Mamie in from above with an OutBack ease (elastic bounce).
        /// </summary>
        private void AnimateMamieEntrance()
        {
            if (_mamieContainer == null) return;

            // Start 600px above default position
            _mamieContainer.anchoredPosition = new Vector2(
                _mamieContainerDefaultPos.x,
                _mamieContainerDefaultPos.y + 600f);

            _mamieContainer.DOAnchorPos(_mamieContainerDefaultPos, 0.5f)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
        }



        /// <summary>
        /// Start a looping pulse animation on the "tap to continue" indicator.
        /// </summary>
        private void StartTapPulseAnimation()
        {
            if (_tapToContinueIndicator == null) return;

            var rt = _tapToContinueIndicator.GetComponent<RectTransform>();
            if (rt == null) return;

            // Reset scale
            rt.localScale = Vector3.one;

            // Pulse scale loop
            _tapPulseTween = rt.DOScale(Vector3.one * 1.08f, 0.6f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);

            // Also pulse alpha if there's a CanvasGroup or TMP
            var tmp = _tapToContinueIndicator.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                DOTween.To(() => tmp.alpha, x => tmp.alpha = x, 0.5f, 0.6f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true)
                    .SetTarget(_tapToContinueIndicator);
            }
        }

        private void KillAllTweens()
        {
            _tapPulseTween?.Kill();
            _tapPulseTween = null;

            if (_mamieContainer != null)
                DOTween.Kill(_mamieContainer);
            if (_dialogueBubbleImage != null)
                DOTween.Kill(_dialogueBubbleImage.rectTransform);
            if (_canvasGroup != null)
                DOTween.Kill(_canvasGroup);
            if (_tapToContinueIndicator != null)
                DOTween.Kill(_tapToContinueIndicator);
        }

        /// <summary>
        /// Post-typing reading dwell — proportional to text length, tightly capped.
        /// The actual time the screen is visible is roughly typingDuration + this.
        /// Users can tap anywhere or the skip button to dismiss earlier.
        /// </summary>
        private static float CalculatePostTypingDwell(int textLength)
        {
            return Mathf.Clamp(textLength / 35f, 0.8f, 2.2f);
        }

        private void OnScreenTapped()
        {
            if (_isTyping)
            {
                // Skip typing, show full text
                if (_typingCoroutine != null)
                {
                    StopCoroutine(_typingCoroutine);
                    _typingCoroutine = null;
                }

                _isTyping = false;
                _faceController?.SetTalking(false);
                _live2DController?.SetLipSyncEnabled(false);

                if (_dialogueText != null)
                {
                    _dialogueText.text = _fullText;
                    _dialogueText.maxVisibleCharacters = _fullText.Length;
                }

                ShowTapToContinue();
            }
            else
            {
                CompleteScreen();
            }
        }

        /// <summary>
        /// Skip button pressed — immediately complete and dismiss the screen.
        /// </summary>
        private void OnSkipButtonPressed()
        {
            CompleteScreen();
        }

        private void ShowTapToContinue()
        {
            if (_tapToContinueIndicator == null) return;

            _tapToContinueIndicator.SetActive(true);

            // Bring to full alpha
            var tapCG = _tapToContinueIndicator.GetComponent<CanvasGroup>();
            if (tapCG != null)
                tapCG.alpha = 1f;

            StartTapPulseAnimation();
        }

        private void CompleteScreen()
        {
            if (_isFading) return;
            _isFading = true;
            StopAllScreenCoroutines();
            StartCoroutine(FadeOutAndComplete());
        }

        private void StopAllScreenCoroutines()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            if (_autoSkipCoroutine != null)
            {
                StopCoroutine(_autoSkipCoroutine);
                _autoSkipCoroutine = null;
            }
        }

        private IEnumerator FadeOutAndComplete()
        {
            KillAllTweens();

            // Mamie slides down
            if (_mamieContainer != null)
            {
                _mamieContainer.DOAnchorPosY(_mamieContainerDefaultPos.y - 400f, 0.15f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true);
            }

            // Panel slides down
            if (_runtimeDialoguePanel != null && _runtimePanelPosCaptured)
            {
                var panelRT = _runtimeDialoguePanel.GetComponent<RectTransform>();
                panelRT.DOAnchorPosY(_runtimePanelDefaultPos.y - 200f, 0.12f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true);
            }

            // Fade out
            if (_canvasGroup != null)
            {
                _canvasGroup.DOFade(0f, 0.15f).SetEase(Ease.InQuad).SetUpdate(true);
            }

            yield return new WaitForSecondsRealtime(0.15f);

            // Reset Mamie container position for next show
            if (_mamieContainer != null)
            {
                _mamieContainer.anchoredPosition = _mamieContainerDefaultPos;
            }

            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }

            GameEvents.Publish(new GameEvents.SubtitleEvent { Show = false });

            _isFading = false;
            _onComplete?.Invoke();
            _onComplete = null;
        }

        /// <summary>
        /// Types text letter by letter at HOSTESS_TYPING_SPEED using
        /// TMP maxVisibleCharacters (no reflow). Uses unscaledDeltaTime
        /// so typing works even when Time.timeScale is modified.
        /// </summary>
        private IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _faceController?.SetTalking(true);
            _live2DController?.SetLipSyncEnabled(true);

            if (_dialogueText == null)
            {
                _isTyping = false;
                _faceController?.SetTalking(false);
                _live2DController?.SetLipSyncEnabled(false);
                yield break;
            }

            _dialogueText.text = text;
            _dialogueText.maxVisibleCharacters = 0;

            float charAccumulator = 0f;
            int totalChars = text.Length;
            int visibleCount = 0;

            while (visibleCount < totalChars)
            {
                charAccumulator += GameConstants.HOSTESS_TYPING_SPEED * Time.unscaledDeltaTime;
                int newCount = Mathf.Min(Mathf.FloorToInt(charAccumulator), totalChars);
                if (newCount > visibleCount)
                {
                    visibleCount = newCount;
                    _dialogueText.maxVisibleCharacters = visibleCount;
                }
                yield return null;
            }

            _dialogueText.maxVisibleCharacters = totalChars;
            _isTyping = false;
            _faceController?.SetTalking(false);
            _live2DController?.SetLipSyncEnabled(false);

            ShowTapToContinue();
        }

        /// <summary>
        /// Auto-skip waits for typing to finish, then a brief reading dwell.
        /// Uses unscaled time so it works even when Time.timeScale is modified.
        /// </summary>
        private IEnumerator AutoSkipAfterDelay(int textLength)
        {
            // Wait until typing completes (or until tap-skip ends typing early)
            while (_isTyping)
                yield return null;

            yield return new WaitForSecondsRealtime(CalculatePostTypingDwell(textLength));
            CompleteScreen();
        }

        /// <summary>
        /// Maps a pose sprite to a MamieExpression enum for the face controller.
        /// </summary>
        private MamieExpression MapSpriteToExpression(Sprite pose)
        {
            if (pose == _idleSprite)
            {
                return MamieExpression.Neutral;
            }
            else if (pose == _talkingSprite)
            {
                return MamieExpression.Neutral; // Talking is handled by SetTalking, not expression
            }
            else if (pose == _moueSprite)
            {
                return MamieExpression.Moue;
            }
            else if (pose == _smileSprite)
            {
                return MamieExpression.Smile;
            }
            else if (pose == _danceSprite)
            {
                return MamieExpression.Dance;
            }
            else
            {
                return MamieExpression.Neutral;
            }
        }

        /// <summary>
        /// Maps a pose sprite to a Live2D emotion for the Live2D controller.
        /// </summary>
        private MamieLive2DController.Emotion MapSpriteToLive2DEmotion(Sprite pose)
        {
            if (pose == _moueSprite)
                return MamieLive2DController.Emotion.Disappointed;
            if (pose == _smileSprite)
                return MamieLive2DController.Emotion.Happy;
            if (pose == _danceSprite)
                return MamieLive2DController.Emotion.Laughing;
            if (pose == _talkingSprite)
                return MamieLive2DController.Emotion.Neutral;
            return MamieLive2DController.Emotion.Neutral;
        }

        #endregion
    }
}
