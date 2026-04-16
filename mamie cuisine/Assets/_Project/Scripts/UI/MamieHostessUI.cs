using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Data;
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
        [SerializeField] [Tooltip("Live2D render setup (optional, shows Live2D model via RenderTexture)")]
        private MamieLive2DRenderSetup _live2DRenderSetup;
        [SerializeField] [Tooltip("Live2D controller for emotions/lip-sync")]
        private MamieLive2DController _live2DController;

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

        // Phase 1 animation state
        private Vector2 _mamieContainerDefaultPos;
        private bool _mamieContainerPosCapured;
        private Tweener _tapPulseTween;

        // Modern fun palette (amber-orange / coral)
        private static readonly Color BgFallbackColor = new Color(0.96f, 0.65f, 0.14f, 1f);   // amber #F5A623
        private static readonly Color BubbleColor = new Color(1f, 0.99f, 0.97f, 0.97f);       // warm white #FFFDF8
        private static readonly Color NameplateColor = new Color(1f, 0.44f, 0.26f, 1f);       // coral #FF7043
        private static readonly Color NameplateTextColor = Color.white;
        private static readonly Color DialogueTextColor = new Color(0.08f, 0.05f, 0.02f, 1f); // near-black for max readability

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Self-heal: scene may still wire legacy UnityEngine.UI.Text components
            // (from before the TMP migration). Convert them to TextMeshProUGUI here so
            // dialogue/name/context fields are not silently null.
            UpgradeLegacyTextComponents();

            // Auto-discover TMP fields by GameObject name if not wired
            AutoDiscoverTMPFields();

            EnsureReadableStyle();

            if (_hostessPanel != null)
            {
                _hostessPanel.SetActive(false);
            }

            if (_screenButton != null)
            {
                _screenButton.onClick.AddListener(OnScreenTapped);
            }
        }

        /// <summary>
        /// Sets up the visual style for the hostess screen: warm background,
        /// themed dialogue bubble, nameplate, and typography.
        /// </summary>
        private void EnsureReadableStyle()
        {
            // --- Background: modern gradient (sprite takes priority over fallback color) ---
            if (_backgroundImage != null)
            {
                if (_backgroundImage.sprite == null)
                    _backgroundImage.color = BgFallbackColor;
                else
                    _backgroundImage.color = Color.white; // tint white so sprite shows correctly
                _backgroundImage.raycastTarget = true;
            }

            // Ensure HostessPanel's own Image (if any) is transparent —
            // the dedicated HostessBG child handles the background now.
            if (_hostessPanel != null)
            {
                var panelBg = _hostessPanel.GetComponent<Image>();
                if (panelBg != null)
                {
                    panelBg.color = Color.clear;
                    panelBg.raycastTarget = false;
                }
            }

            // --- Dialogue bubble: beige with rounded feel ---
            if (_dialogueBubbleImage != null)
            {
                _dialogueBubbleImage.color = BubbleColor;
            }

            // --- Bubble tail ---
            if (_bubbleTail != null)
            {
                _bubbleTail.color = BubbleColor;
            }

            // --- Nameplate: show Mamie name in orange banner ---
            if (_nameplateBackground != null)
            {
                _nameplateBackground.color = NameplateColor;
            }

            if (_mamieNameText != null)
            {
                _mamieNameText.gameObject.SetActive(true);
                _mamieNameText.color = NameplateTextColor;
                UITypography.ApplyPrimary(_mamieNameText, UITypography.Size.Title);
                _mamieNameText.alignment = TextAlignmentOptions.Center;
            }

            // Dialogue text positioning is now handled by ForceDialogueTextIntoBubble()
            // which runs at the start of every ShowScreen() call.

            // --- TapToContinue: force into bubble at runtime ---
            if (_tapToContinueIndicator != null && _dialogueBubbleImage != null)
            {
                var bubbleT = _dialogueBubbleImage.transform;
                if (_tapToContinueIndicator.transform.parent != bubbleT)
                {
                    _tapToContinueIndicator.transform.SetParent(bubbleT, false);
                    var tapRT = _tapToContinueIndicator.GetComponent<RectTransform>();
                    if (tapRT != null)
                    {
                        tapRT.anchorMin = new Vector2(0.1f, 0f);
                        tapRT.anchorMax = new Vector2(0.9f, 0f);
                        tapRT.pivot = new Vector2(0.5f, 0f);
                        tapRT.sizeDelta = new Vector2(0f, 36f);
                        tapRT.anchoredPosition = new Vector2(0f, 10f);
                    }
                }
            }

            // --- Capture Mamie container default position for slide-in ---
            if (_mamieContainer != null && !_mamieContainerPosCapured)
            {
                _mamieContainerDefaultPos = _mamieContainer.anchoredPosition;
                _mamieContainerPosCapured = true;
            }
        }

        /// <summary>
        /// Nuclear fix: finds or creates the dialogue TMP directly inside the
        /// DialogueBubble, bypassing any stale serialized references.
        /// Also fixes the bubble's own anchors to match the intended layout.
        /// Called every ShowScreen to guarantee correct positioning.
        /// </summary>
        private void ForceDialogueTextIntoBubble()
        {
            // --- Step 1: find the bubble transform ---
            Transform bubbleT = null;
            if (_dialogueBubbleImage != null)
            {
                bubbleT = _dialogueBubbleImage.transform;
            }
            else
            {
                var root = _hostessPanel != null ? _hostessPanel.transform : transform;
                var found = root.Find("DialogueBubble");
                if (found != null)
                {
                    _dialogueBubbleImage = found.GetComponent<Image>();
                    bubbleT = found;
                }
            }
            if (bubbleT == null) return;

            // --- Step 2: find or create DialogueText TMP inside bubble ---
            TextMeshProUGUI dialogueTMP = null;
            for (int i = 0; i < bubbleT.childCount; i++)
            {
                var child = bubbleT.GetChild(i);
                var tmp = child.GetComponent<TextMeshProUGUI>();
                if (tmp != null && child.name.Contains("Dialogue"))
                {
                    dialogueTMP = tmp;
                    break;
                }
            }
            if (dialogueTMP == null)
            {
                var go = new GameObject("DialogueText_Runtime");
                go.transform.SetParent(bubbleT, false);
                go.layer = 5;
                dialogueTMP = go.AddComponent<TextMeshProUGUI>();
            }
            _dialogueText = dialogueTMP;

            if (_dialogueText.transform.parent != bubbleT)
                _dialogueText.transform.SetParent(bubbleT, false);
            _dialogueText.transform.SetAsLastSibling();

            // --- Step 3: text styling ---
            _dialogueText.enableAutoSizing  = true;
            _dialogueText.fontSizeMin       = 22f;
            _dialogueText.fontSizeMax       = 36f;
            _dialogueText.fontStyle         = FontStyles.Bold;
            _dialogueText.alignment         = TextAlignmentOptions.TopLeft;
            _dialogueText.color             = DialogueTextColor;
            _dialogueText.alpha             = 1f;
            _dialogueText.textWrappingMode  = TextWrappingModes.Normal;
            _dialogueText.overflowMode      = TextOverflowModes.Truncate;
            _dialogueText.raycastTarget     = false;

            // --- Step 4: measure text height and size bubble to fit ---
            var bubbleRT = bubbleT.GetComponent<RectTransform>();
            var parentRT = _hostessPanel != null
                ? _hostessPanel.GetComponent<RectTransform>()
                : bubbleRT.parent as RectTransform;
            float parentHeight = parentRT != null ? parentRT.rect.height : 1920f;
            float parentWidth  = parentRT != null ? parentRT.rect.width  : 1080f;

            float hPad = 32f;   // horizontal padding inside bubble
            float vPad = 24f;   // vertical padding inside bubble
            float tapH = 48f;   // space for "Touche pour continuer"
            float sideMargin = 40f; // left+right margin from screen edges
            float availWidth = parentWidth - sideMargin * 2 - hPad * 2;

            // Temporarily set full text to measure (use max font size for measurement)
            _dialogueText.enableAutoSizing = false;
            _dialogueText.fontSize = 36f;
            _dialogueText.text = _fullText ?? "";
            var preferred = _dialogueText.GetPreferredValues(_dialogueText.text, availWidth, 0f);
            float neededTextH = preferred.y;
            float bubbleH = neededTextH + vPad * 2 + tapH;

            // Re-enable auto-sizing after measurement
            _dialogueText.enableAutoSizing = true;
            _dialogueText.fontSizeMin = 22f;
            _dialogueText.fontSizeMax = 36f;

            // Clamp bubble height — generous max to fit longer dialogues
            float minH = 200f;
            float maxH = parentHeight * 0.30f;
            bubbleH = Mathf.Clamp(bubbleH, minH, maxH);

            // Position bubble: anchored at bottom with comfortable margin
            float bottomMargin = 40f;
            float anchorBot = bottomMargin / parentHeight;
            float anchorTop = (bottomMargin + bubbleH) / parentHeight;

            bubbleRT.anchorMin = new Vector2(0f, anchorBot);
            bubbleRT.anchorMax = new Vector2(1f, anchorTop);
            bubbleRT.offsetMin = new Vector2(sideMargin, 0f);
            bubbleRT.offsetMax = new Vector2(-sideMargin, 0f);

            // --- Step 5: position text inside bubble (fill bubble with padding) ---
            var rt = _dialogueText.rectTransform;
            rt.localRotation = Quaternion.identity;
            rt.localScale    = Vector3.one;
            rt.anchorMin     = Vector2.zero;
            rt.anchorMax     = Vector2.one;
            rt.pivot         = new Vector2(0.5f, 0.5f);
            rt.offsetMin     = new Vector2(hPad, tapH);      // left, bottom (above tap indicator)
            rt.offsetMax     = new Vector2(-hPad, -vPad);    // right, top

            // Clear text (TypeText will fill it character by character)
            _dialogueText.text = "";

            Canvas.ForceUpdateCanvases();
        }

        private static void TrySetOutline(TMP_Text tmp, float width)
        {
            if (tmp == null || tmp.font == null) return;
            try
            {
                var _ = tmp.fontMaterial;
                tmp.outlineWidth = width;
                tmp.outlineColor = new Color(0f, 0f, 0f, 1f);
            }
            catch { /* cosmetic */ }
        }

        private void UpgradeLegacyTextComponents()
        {
            var root = _hostessPanel != null ? _hostessPanel.transform : transform;
            var legacy = root.GetComponentsInChildren<UnityEngine.UI.Text>(true);
            foreach (var old in legacy)
            {
                var go        = old.gameObject;
                var color     = old.color;
                var anchor    = old.alignment;
                var goName    = go.name;
                var contents  = old.text;
                DestroyImmediate(old);

                var tmp = go.AddComponent<TextMeshProUGUI>();
                if (tmp == null) continue;
                UITypography.ApplyPrimary(tmp, UITypography.Size.Body);
                tmp.color           = color;
                tmp.text            = contents;
                tmp.alignment       = ConvertAnchorToTMP(anchor);
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode    = TextOverflowModes.Overflow;
                tmp.raycastTarget   = false;

                // Re-wire by GameObject name (matches the names used in the scene prefab).
                // Only overwrite if the field is currently null to avoid
                // replacing a valid serialized TMP reference with a legacy upgrade.
                var lower = goName.ToLowerInvariant();
                if (_dialogueText == null && (lower.Contains("dialogue") || lower.Contains("message")))
                    _dialogueText = tmp;
                else if (_mamieNameText == null && lower.Contains("name"))
                    _mamieNameText = tmp;
                else if (_contextText == null && (lower.Contains("context") || lower.Contains("dish")))
                    _contextText = tmp;
            }
        }

        /// <summary>
        /// If serialized TMP fields are null, find them by GameObject name
        /// among existing TMP components in the hierarchy.
        /// </summary>
        private void AutoDiscoverTMPFields()
        {
            var root = _hostessPanel != null ? _hostessPanel.transform : transform;
            var allTMP = root.GetComponentsInChildren<TextMeshProUGUI>(true);

            // Pass 1: match by name
            foreach (var tmp in allTMP)
            {
                var lower = tmp.gameObject.name.ToLowerInvariant();

                if (_dialogueText == null &&
                    (lower.Contains("dialogue") || lower.Contains("message")))
                {
                    _dialogueText = tmp;
                    Debug.Log($"[MamieHostessUI] Auto-discovered _dialogueText on '{tmp.gameObject.name}'");
                }
                else if (_mamieNameText == null &&
                    (lower.Contains("mamiename") || lower == "nametext" || lower == "mamienametext"))
                {
                    _mamieNameText = tmp;
                    Debug.Log($"[MamieHostessUI] Auto-discovered _mamieNameText on '{tmp.gameObject.name}'");
                }
                else if (_contextText == null &&
                    (lower.Contains("context") || lower.Contains("dishname")))
                {
                    _contextText = tmp;
                }
            }

            // Pass 2: fallback — if _dialogueText is still null, pick the first
            // TMP that isn't already assigned to another role
            if (_dialogueText == null)
            {
                foreach (var tmp in allTMP)
                {
                    if (tmp == _mamieNameText || tmp == _contextText) continue;
                    // Skip very small text (likely labels or tap-to-continue)
                    var lower = tmp.gameObject.name.ToLowerInvariant();
                    if (lower.Contains("tap") || lower.Contains("continue")) continue;

                    _dialogueText = tmp;
                    Debug.Log($"[MamieHostessUI] Fallback: assigned _dialogueText to '{tmp.gameObject.name}'");
                    break;
                }
            }

            if (_dialogueText == null)
            {
                Debug.LogWarning("[MamieHostessUI] _dialogueText is NULL — no TMP found in HostessPanel hierarchy!");
            }
        }

        private static TextAlignmentOptions ConvertAnchorToTMP(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft:    return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter:  return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight:   return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft:   return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight:  return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft:    return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter:  return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight:   return TextAlignmentOptions.BottomRight;
                default:                      return TextAlignmentOptions.Center;
            }
        }

        private void OnDestroy()
        {
            KillAllTweens();
            if (_screenButton != null)
            {
                _screenButton.onClick.RemoveListener(OnScreenTapped);
            }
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

            // Kill any lingering DOTween animations from previous screen
            KillAllTweens();

            // Activate panel + canvas BEFORE measuring text (rect sizes need active hierarchy)
            var parentCanvas = GetComponent<Canvas>();
            if (parentCanvas != null)
                parentCanvas.enabled = true;
            if (_hostessPanel != null)
                _hostessPanel.SetActive(true);
            Canvas.ForceUpdateCanvases();

            // Now measure text and size bubble to fit
            ForceDialogueTextIntoBubble();

            // Priority: Live2D > Face Controller > Static Portrait
            if (_live2DRenderSetup != null)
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
            else if (mamie.faceParts != null && _faceController != null)
            {
                _faceController.Setup(mamie.faceParts);
                _faceController.Show();
                MamieExpression expression = MapSpriteToExpression(pose);
                _faceController.SetExpression(expression);
                if (_mamiePortrait != null)
                    _mamiePortrait.gameObject.SetActive(false);
            }
            else
            {
                if (_mamiePortrait != null)
                {
                    _mamiePortrait.sprite = pose != null ? pose : (mamie.portrait != null ? mamie.portrait : _idleSprite);
                    _mamiePortrait.gameObject.SetActive(true);
                }
                if (_faceController != null)
                    _faceController.Hide();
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

            // Clear dialogue text and force readable color
            if (_dialogueText != null)
            {
                _dialogueText.text = "";
                _dialogueText.color = DialogueTextColor;
                _dialogueText.alpha = 1f;
            }

            // Hide tap indicator (shown after typing completes)
            if (_tapToContinueIndicator != null)
            {
                _tapToContinueIndicator.SetActive(false);
            }

            // Panel and canvas already activated before ForceDialogueTextIntoBubble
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

            // Dialogue bubble punch-scale entrance
            AnimateBubbleEntrance();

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
        /// Punch-scale the dialogue bubble for a lively entrance.
        /// </summary>
        private void AnimateBubbleEntrance()
        {
            if (_dialogueBubbleImage == null) return;

            var rt = _dialogueBubbleImage.rectTransform;
            rt.localScale = Vector3.one * 0.85f;
            rt.DOScale(Vector3.one, 0.35f)
                .SetEase(Ease.OutBack)
                .SetDelay(0.15f)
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
        /// Calculates auto-skip duration based on text length.
        /// Minimum 5s, adds time for longer dialogues.
        /// </summary>
        private static float CalculateAutoSkipDuration(int textLength)
        {
            // ~15 chars/second reading speed for casual players + 2s buffer
            float readingTime = textLength / 15f + 2f;
            return Mathf.Max(GameConstants.HOSTESS_SCREEN_DURATION, readingTime);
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
                }

                ShowTapToContinue();
            }
            else
            {
                CompleteScreen();
            }
        }

        private void ShowTapToContinue()
        {
            if (_tapToContinueIndicator != null)
            {
                _tapToContinueIndicator.SetActive(true);
                StartTapPulseAnimation();
            }
        }

        private void CompleteScreen()
        {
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
                _mamieContainer.DOAnchorPosY(_mamieContainerDefaultPos.y - 400f, 0.3f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true);
            }

            // Bubble shrinks
            if (_dialogueBubbleImage != null)
            {
                _dialogueBubbleImage.rectTransform.DOScale(Vector3.one * 0.8f, 0.25f)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true);
            }

            // Fade out
            if (_canvasGroup != null)
            {
                _canvasGroup.DOFade(0f, 0.3f).SetEase(Ease.InQuad).SetUpdate(true);
            }

            yield return new WaitForSecondsRealtime(0.35f);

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

            _onComplete?.Invoke();
            _onComplete = null;
        }

        /// <summary>
        /// Types text letter by letter at HOSTESS_TYPING_SPEED.
        /// </summary>
        private IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _faceController?.SetTalking(true);
            _live2DController?.SetLipSyncEnabled(true);
            float charInterval = 1f / GameConstants.HOSTESS_TYPING_SPEED;

            if (_dialogueText == null)
            {
                _isTyping = false;
                _faceController?.SetTalking(false);
                _live2DController?.SetLipSyncEnabled(false);
                yield break;
            }

            for (int i = 0; i <= text.Length; i++)
            {
                _dialogueText.text = text.Substring(0, i);
                yield return new WaitForSeconds(charInterval);
            }

            _isTyping = false;
            _faceController?.SetTalking(false);
            _live2DController?.SetLipSyncEnabled(false);

            ShowTapToContinue();
        }

        /// <summary>
        /// Auto-skips the hostess screen after a duration based on text length.
        /// </summary>
        private IEnumerator AutoSkipAfterDelay(int textLength)
        {
            float duration = CalculateAutoSkipDuration(textLength);
            yield return new WaitForSeconds(duration);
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
