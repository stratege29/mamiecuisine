using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.InputSystem;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays the tutorial overlay with:
    ///   - Mamie portrait + speech bubble with typing effect
    ///   - Dynamic spotlight via <see cref="SpotlightController"/>
    ///   - Input gate via <see cref="TutorialInputGate"/>
    ///   - Animated hand pointer on targets
    ///   - Skip button (visible from step 2+)
    ///   - "Appuie pour continuer" tap prompt
    ///
    /// Subscribes to <see cref="GameEvents.TutorialStepChangedEvent"/> for reactive updates.
    /// </summary>
    public class TutorialOverlayUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Mamie Dialogue")]
        [SerializeField] [Tooltip("Mamie portrait image (bottom-left)")]
        private Image _mamiePortrait;

        [SerializeField] [Tooltip("Sprite used for Mamie's face base inside the bubble")]
        private Sprite _mamieFaceSprite;

        [Header("Mamie Face Layers (optional, stacked in order bottom→top)")]
        [SerializeField] private Sprite _mamieFaceHair;
        [SerializeField] private Sprite _mamieFaceEyeLeft;
        [SerializeField] private Sprite _mamieFaceEyeRight;
        [SerializeField] private Sprite _mamieFacePupilLeft;
        [SerializeField] private Sprite _mamieFacePupilRight;
        [SerializeField] private Sprite _mamieFaceEyebrowLeft;
        [SerializeField] private Sprite _mamieFaceEyebrowRight;
        [SerializeField] private Sprite _mamieFaceUpperLip;
        [SerializeField] private Sprite _mamieFaceLowerLip;

        [SerializeField] [Tooltip("Other Mamie displays to hide while tutorial is active (e.g. MamieBubble_Canvas)")]
        private GameObject[] _mamieDisplaysToHide;

        [SerializeField] [Tooltip("Speech bubble background")]
        private Image _bubbleBackground;

        [SerializeField] [Tooltip("Speech bubble tail pointing to Mamie")]
        private Image _bubbleTail;

        [SerializeField] [Tooltip("Main tutorial message text (inside bubble)")]
        private TextMeshProUGUI _messageText;

        [SerializeField] [Tooltip("Mamie name label above bubble")]
        private TextMeshProUGUI _mamieNameText;

        [Header("Tap Prompt")]
        [SerializeField] [Tooltip("Tap prompt text: 'Appuie pour continuer'")]
        private TextMeshProUGUI _tapPrompt;

        [Header("Pointer")]
        [SerializeField] [Tooltip("Animated hand pointer object")]
        private GameObject _pointerHand;

        [SerializeField] [Tooltip("Bounce amplitude in pixels")]
        private float _pointerBounceAmount = 20f;

        [Header("Skip")]
        [SerializeField] [Tooltip("Skip tutorial button (shown from step 2+)")]
        private Button _skipButton;

        [Header("Layout")]
        [SerializeField] [Tooltip("Canvas group for the dialogue section (bubble + portrait)")]
        private CanvasGroup _dialogueGroup;

        [Header("Typing")]
        [SerializeField] private float _typingSpeed = 50f;

        [Header("Colors")]
        [SerializeField] private Color _bubbleColor = new Color(0.95f, 0.92f, 0.85f, 0.95f);
        [SerializeField] private Color _textColor = new Color(0.20f, 0.12f, 0.05f, 1f);

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private Vector3 _pointerOriginalPosition;
        private Tweener _pointerBounceTween;
        private Coroutine _typingCoroutine;
        private int _currentStepIndex;
        private bool _typingComplete;
        private bool _isVisible;
        private string _currentMessage;
        private Canvas _parentCanvas;
        private Button _tapButton;
        private bool _tapToContinueActive;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _parentCanvas = GetComponentInParent<Canvas>();

            if (_pointerHand != null)
            {
                _pointerOriginalPosition = _pointerHand.transform.localPosition;
                _pointerHand.SetActive(false);
            }

            if (_skipButton != null)
            {
                _skipButton.onClick.AddListener(OnSkipClicked);
                _skipButton.gameObject.SetActive(false);
            }

            EnsureDialogueBuilt();

            // TapCatcher must be on top of the dialogue CanvasGroup (which has blocksRaycasts=true)
            // so it can receive taps. SkipButton goes above TapCatcher so it stays clickable.
            if (_tapButton != null)
                _tapButton.transform.SetAsLastSibling();
            if (_skipButton != null)
                _skipButton.transform.SetAsLastSibling();

            // Start hidden but stay active so OnEnable fires and events are subscribed
            HideImmediate();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
            Debug.Log("[TutorialOverlayUI] OnEnable — subscribed to TutorialStepChangedEvent");
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
            _pointerBounceTween?.Kill();
            _pointerBounceTween = null;
            StopTyping();
        }

        private void Update()
        {
            // Detect tap/click via new Input System — bypasses UI raycasting issues
            bool tapped = false;

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                tapped = true;

            if (!tapped)
            {
                var touch = Touchscreen.current;
                if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
                    tapped = true;
            }

            if (!tapped) return;

            if (!_isVisible || !_tapToContinueActive)
                return;

            OnTapClicked();
        }

        #endregion

        #region Event Handlers

        private void OnTutorialStepChanged(GameEvents.TutorialStepChangedEvent evt)
        {
            Debug.Log($"[TutorialOverlayUI] OnTutorialStepChanged received: StepIndex={evt.StepIndex}, msg=\"{evt.StepMessage}\"");

            if (evt.StepIndex >= 0)
            {
                _currentStepIndex = evt.StepIndex;
                ShowStep(evt);
                Debug.Log($"[TutorialOverlayUI] ShowStep done. dialogueGroup={(_dialogueGroup != null ? "OK alpha=" + _dialogueGroup.alpha : "NULL")}");
            }
            else
            {
                HideOverlay();
                Debug.Log("[TutorialOverlayUI] Tutorial ended, overlay hidden.");
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows a tutorial step with Mamie dialogue, pointer, and text positioning.
        /// </summary>
        public void ShowStep(GameEvents.TutorialStepChangedEvent evt)
        {
            _isVisible = true;
            _currentMessage = evt.StepMessage;

            // Hide other Mamie displays (e.g. MamieBubble_Canvas at the bottom of the screen)
            SetMamieDisplaysVisible(false);

            // Make all children visible
            SetVisible(true);

            // Tap-to-continue is active when the step has no specific required action
            // (RequiredAction = None → tap anywhere to continue).
            // When a swipe/match/tap-target is required, let taps pass through to the game.
            _tapToContinueActive = evt.RequiredAction == 0; // TutorialActionType.None
            if (_tapButton != null)
                _tapButton.gameObject.SetActive(_tapToContinueActive);

            // Skip button visible from step 2+
            if (_skipButton != null)
                _skipButton.gameObject.SetActive(evt.StepIndex >= 1);

            // Position text based on step setting
            PositionDialogue((TutorialTextPosition)evt.TextPosition, evt.TargetId);

            // Start typing the message
            StartTyping(evt.StepMessage);

            // Show/hide pointer
            if (evt.ShowPointer && !string.IsNullOrEmpty(evt.TargetId))
            {
                var target = SpotlightTargetRegistry.Get(evt.TargetId);
                if (target != null)
                    SetPointerOnTarget(target);
                else
                    SetPointerActive(true);
            }
            else
            {
                SetPointerActive(evt.ShowPointer);
            }

            // Show/hide tap prompt based on whether input is blocked
            if (_tapPrompt != null)
            {
                bool showTap = !evt.BlockInputOutsideTarget;
                _tapPrompt.gameObject.SetActive(showTap);
            }
        }

        /// <summary>
        /// Legacy show method for backwards compatibility.
        /// </summary>
        public void ShowOverlay(string message, bool showPointer, bool showSpotlight)
        {
            SetVisible(true);

            StartTyping(message);

            if (_tapPrompt != null)
            {
                _tapPrompt.gameObject.SetActive(true);
                _tapPrompt.text = "Appuie pour continuer";
            }

            SetPointerActive(showPointer);
        }

        public void HideOverlay()
        {
            StopTyping();
            SetPointerActive(false);
            _isVisible = false;
            _tapToContinueActive = false;

            // Restore other Mamie displays
            SetMamieDisplaysVisible(true);

            // Disable tap button immediately so post-tutorial taps don't get eaten
            if (_tapButton != null)
                _tapButton.gameObject.SetActive(false);
            if (_skipButton != null)
                _skipButton.gameObject.SetActive(false);

            if (_dialogueGroup != null)
            {
                _dialogueGroup.DOKill();
                _dialogueGroup.DOFade(0f, 0.2f).SetEase(Ease.InQuad).OnComplete(() =>
                {
                    SetVisible(false);
                });
            }
            else
            {
                SetVisible(false);
            }
        }

        /// <summary>
        /// Immediately hides the overlay without animation. Used at startup.
        /// The GameObject stays active so OnEnable/event subscriptions still work.
        /// </summary>
        private void HideImmediate()
        {
            _isVisible = false;
            _tapToContinueActive = false;
            if (_dialogueGroup != null)
            {
                _dialogueGroup.alpha = 0f;
                _dialogueGroup.blocksRaycasts = false;
                _dialogueGroup.interactable = false;
            }
            if (_tapButton != null) _tapButton.gameObject.SetActive(false);
            if (_skipButton != null) _skipButton.gameObject.SetActive(false);
            if (_tapPrompt != null) _tapPrompt.gameObject.SetActive(false);
            if (_pointerHand != null) _pointerHand.SetActive(false);
        }

        /// <summary>
        /// Adds a face layer Image as a child of the portrait, stretched to fill the parent.
        /// Each layer uses preserveAspect so the face parts stay registered to the same
        /// source texture coordinates (they all share the same original canvas size).
        /// </summary>
        private static void AddFaceLayer(Transform parent, string layerName, Sprite sprite)
        {
            if (sprite == null) return;

            var go = new GameObject(layerName);
            go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        /// <summary>
        /// Hides or shows other Mamie displays configured in the inspector
        /// (e.g. MamieBubble_Canvas at the bottom of the screen) so they don't
        /// overlap with the tutorial Mamie.
        /// </summary>
        private void SetMamieDisplaysVisible(bool visible)
        {
            if (_mamieDisplaysToHide == null) return;
            foreach (var go in _mamieDisplaysToHide)
            {
                if (go != null && go.activeSelf != visible)
                    go.SetActive(visible);
            }
        }

        /// <summary>
        /// Shows or hides child content without deactivating the GameObject itself.
        /// </summary>
        private void SetVisible(bool visible)
        {
            if (_dialogueGroup != null)
            {
                _dialogueGroup.blocksRaycasts = visible;
                _dialogueGroup.interactable = visible;
                _dialogueGroup.alpha = visible ? 1f : 0f;
                var rt = _dialogueGroup.GetComponent<RectTransform>();
                Debug.Log($"[TutorialOverlayUI] SetVisible({visible}) alpha={_dialogueGroup.alpha} " +
                          $"rect=size={(rt != null ? rt.rect.size.ToString() : "null")} " +
                          $"pos={(rt != null ? rt.anchoredPosition.ToString() : "null")} " +
                          $"children={transform.childCount}");
            }
            else
            {
                Debug.LogWarning("[TutorialOverlayUI] SetVisible: _dialogueGroup is NULL!");
            }
        }

        #endregion

        #region Typing Effect

        private void StartTyping(string message)
        {
            StopTyping();
            _typingComplete = false;
            _typingCoroutine = StartCoroutine(TypeMessage(message));
        }

        private void StopTyping()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }
        }

        private IEnumerator TypeMessage(string message)
        {
            if (_messageText == null) yield break;

            // Ensure the dialogue is visible (SetVisible already set alpha=1)
            if (_dialogueGroup != null)
            {
                _dialogueGroup.DOKill();
                _dialogueGroup.alpha = 1f;
                _dialogueGroup.blocksRaycasts = true;
                _dialogueGroup.transform.localScale = Vector3.one;
            }

            _messageText.text = string.Empty;

            int visibleCount = 0;
            float charAccum = 0f;
            int totalChars = message.Length;

            while (visibleCount < totalChars)
            {
                charAccum += _typingSpeed * Time.deltaTime;
                int newCount = Mathf.Min(Mathf.FloorToInt(charAccum), totalChars);
                if (newCount > visibleCount)
                {
                    visibleCount = newCount;
                    _messageText.text = message.Substring(0, visibleCount);
                }
                yield return null;
            }

            _messageText.text = message;
            _typingComplete = true;
            _typingCoroutine = null;
        }

        /// <summary>
        /// Call this when the player taps to skip typing animation.
        /// If typing is in progress, completes it immediately.
        /// Returns true if typing was skipped (caller should NOT advance step).
        /// Returns false if typing was already complete (caller should advance).
        /// </summary>
        public bool TrySkipTyping(string fullMessage)
        {
            if (!_typingComplete && _typingCoroutine != null)
            {
                StopTyping();
                if (_messageText != null)
                    _messageText.text = fullMessage;
                _typingComplete = true;
                return true;
            }
            return false;
        }

        #endregion

        #region Pointer

        public void SetPointerActive(bool active)
        {
            if (_pointerHand == null) return;

            _pointerHand.SetActive(active);

            if (active)
            {
                _pointerHand.transform.localPosition = _pointerOriginalPosition;

                _pointerBounceTween?.Kill();
                float cycleDuration = 1f / Mathf.Max(0.01f, GameConstants.TUTORIAL_POINTER_ANIM_SPEED);
                _pointerBounceTween = _pointerHand.transform
                    .DOLocalMoveY(_pointerOriginalPosition.y + _pointerBounceAmount, cycleDuration * 0.5f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetAutoKill(false);
            }
            else
            {
                _pointerBounceTween?.Kill();
                _pointerBounceTween = null;
            }
        }

        /// <summary>
        /// Positions the pointer hand on a specific RectTransform target.
        /// </summary>
        public void SetPointerOnTarget(RectTransform target)
        {
            if (_pointerHand == null || target == null) return;

            _pointerHand.SetActive(true);

            // Convert target center to our local space
            Vector3 worldCenter = target.TransformPoint(target.rect.center);
            Vector3 localPos = _pointerHand.transform.parent.InverseTransformPoint(worldCenter);
            localPos.y -= target.rect.height * 0.5f + 20f; // Below the target

            _pointerHand.transform.localPosition = localPos;

            _pointerBounceTween?.Kill();
            float cycleDuration = 1f / Mathf.Max(0.01f, GameConstants.TUTORIAL_POINTER_ANIM_SPEED);
            _pointerBounceTween = _pointerHand.transform
                .DOLocalMoveY(localPos.y + _pointerBounceAmount, cycleDuration * 0.5f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetAutoKill(false);
        }

        #endregion

        #region Text Positioning

        private void PositionDialogue(TutorialTextPosition position, string targetId)
        {
            if (_dialogueGroup == null) return;

            var dialogueRect = _dialogueGroup.GetComponent<RectTransform>();
            if (dialogueRect == null) return;

            // Determine position
            TutorialTextPosition resolved = position;
            if (resolved == TutorialTextPosition.Auto)
            {
                resolved = ResolveAutoPosition(targetId);
            }

            switch (resolved)
            {
                case TutorialTextPosition.Top:
                    dialogueRect.anchorMin = new Vector2(0f, 1f);
                    dialogueRect.anchorMax = new Vector2(1f, 1f);
                    dialogueRect.pivot = new Vector2(0.5f, 1f);
                    dialogueRect.anchoredPosition = new Vector2(0f, -60f);
                    break;

                case TutorialTextPosition.Bottom:
                    dialogueRect.anchorMin = new Vector2(0f, 0f);
                    dialogueRect.anchorMax = new Vector2(1f, 0f);
                    dialogueRect.pivot = new Vector2(0.5f, 0f);
                    dialogueRect.anchoredPosition = new Vector2(0f, 60f);
                    break;

                case TutorialTextPosition.Center:
                default:
                    dialogueRect.anchorMin = new Vector2(0f, 0.5f);
                    dialogueRect.anchorMax = new Vector2(1f, 0.5f);
                    dialogueRect.pivot = new Vector2(0.5f, 0.5f);
                    dialogueRect.anchoredPosition = Vector2.zero;
                    break;
            }
        }

        private TutorialTextPosition ResolveAutoPosition(string targetId)
        {
            if (string.IsNullOrEmpty(targetId))
                return TutorialTextPosition.Bottom;

            var target = SpotlightTargetRegistry.Get(targetId);
            if (target == null)
                return TutorialTextPosition.Bottom;

            // If target is in the top half of screen, put text at bottom, and vice versa
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            float targetScreenY = (RectTransformUtility.WorldToScreenPoint(null, corners[0]).y +
                                   RectTransformUtility.WorldToScreenPoint(null, corners[2]).y) * 0.5f;

            return targetScreenY > Screen.height * 0.5f
                ? TutorialTextPosition.Bottom
                : TutorialTextPosition.Top;
        }

        #endregion

        #region Tap & Skip

        private void OnTapClicked()
        {
            if (!_isVisible) return;

            // If typing is still in progress, complete it first
            if (TrySkipTyping(_currentMessage))
            {
                Debug.Log("[TutorialOverlayUI] Tap: completed typing animation");
                return;
            }

            // Typing already done — advance to next step
            Debug.Log("[TutorialOverlayUI] Tap: advancing step");
            GameEvents.Publish(new GameEvents.TutorialTapEvent());
        }

        private void OnSkipClicked()
        {
            Debug.Log("[TutorialOverlayUI] Skip clicked");
            GameEvents.Publish(new GameEvents.TutorialSkipRequestedEvent());
        }

        #endregion

        #region Auto-Build

        private void EnsureDialogueBuilt()
        {
            // If essential elements are wired, nothing to do
            if (_dialogueGroup != null && _messageText != null && _tapButton != null) return;

            // Full-screen tap catcher (FIRST child = behind everything)
            if (_tapButton == null)
            {
                var tapGO = new GameObject("TapCatcher");
                tapGO.transform.SetParent(transform, false);

                var tapRect = tapGO.AddComponent<RectTransform>();
                tapRect.anchorMin = Vector2.zero;
                tapRect.anchorMax = Vector2.one;
                tapRect.offsetMin = Vector2.zero;
                tapRect.offsetMax = Vector2.zero;

                var tapImg = tapGO.AddComponent<Image>();
                tapImg.color = Color.clear;
                tapImg.raycastTarget = true;

                _tapButton = tapGO.AddComponent<Button>();
                _tapButton.transition = Selectable.Transition.None;
                _tapButton.onClick.AddListener(OnTapClicked);
                tapGO.SetActive(false); // Hidden until ShowStep
            }

            // Create dialogue container
            var container = new GameObject("TutorialDialogue");
            container.transform.SetParent(transform, false);

            var containerRect = container.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 0f);
            containerRect.anchorMax = new Vector2(1f, 0f);
            containerRect.pivot = new Vector2(0.5f, 0f);
            containerRect.anchoredPosition = new Vector2(0f, 100f);
            containerRect.sizeDelta = new Vector2(-60f, 260f);

            _dialogueGroup = container.AddComponent<CanvasGroup>();

            // Bubble background
            var bgGO = new GameObject("BubbleBackground");
            bgGO.transform.SetParent(container.transform, false);

            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.25f, 0f);
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            _bubbleBackground = bgGO.AddComponent<Image>();
            _bubbleBackground.color = _bubbleColor;
            _bubbleBackground.raycastTarget = false;

            var outline = bgGO.AddComponent<Outline>();
            outline.effectColor = new Color(0.6f, 0.45f, 0.25f, 0.4f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Bubble tail
            var tailGO = new GameObject("BubbleTail");
            tailGO.transform.SetParent(container.transform, false);

            var tailRect = tailGO.AddComponent<RectTransform>();
            tailRect.anchorMin = new Vector2(0.30f, 0f);
            tailRect.anchorMax = new Vector2(0.30f, 0f);
            tailRect.pivot = new Vector2(0.5f, 1f);
            tailRect.anchoredPosition = Vector2.zero;
            tailRect.sizeDelta = new Vector2(24f, 16f);

            _bubbleTail = tailGO.AddComponent<Image>();
            _bubbleTail.color = _bubbleColor;
            _bubbleTail.raycastTarget = false;

            // Mamie name label
            var nameGO = new GameObject("MamieName");
            nameGO.transform.SetParent(bgGO.transform, false);

            var nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0f, 0f);
            nameRect.anchoredPosition = new Vector2(12f, 4f);
            nameRect.sizeDelta = new Vector2(-24f, 24f);

            _mamieNameText = nameGO.AddComponent<TextMeshProUGUI>();
            UITypography.ApplyPrimary(_mamieNameText, UITypography.Size.Caption);
            _mamieNameText.fontStyle = FontStyles.Bold;
            _mamieNameText.alignment = TextAlignmentOptions.Left;
            _mamieNameText.color = new Color(0.55f, 0.30f, 0.10f, 1f);
            _mamieNameText.raycastTarget = false;
            _mamieNameText.text = "Mamie";

            // Message text
            var textGO = new GameObject("MessageText");
            textGO.transform.SetParent(bgGO.transform, false);

            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 12f);
            textRect.offsetMax = new Vector2(-16f, -32f);

            _messageText = textGO.AddComponent<TextMeshProUGUI>();
            UITypography.ApplyPrimary(_messageText, UITypography.Size.Body);
            _messageText.fontStyle = FontStyles.Bold;
            _messageText.alignment = TextAlignmentOptions.Left;
            _messageText.color = _textColor;
            _messageText.raycastTarget = false;
            _messageText.enableWordWrapping = true;
            _messageText.overflowMode = TextOverflowModes.Overflow;

            // Mamie portrait placeholder (left side)
            var portraitGO = new GameObject("MamiePortrait");
            portraitGO.transform.SetParent(container.transform, false);

            var portraitRect = portraitGO.AddComponent<RectTransform>();
            portraitRect.anchorMin = new Vector2(0f, 0f);
            portraitRect.anchorMax = new Vector2(0.25f, 1f);
            portraitRect.offsetMin = Vector2.zero;
            portraitRect.offsetMax = Vector2.zero;

            _mamiePortrait = portraitGO.AddComponent<Image>();
            _mamiePortrait.raycastTarget = false;
            _mamiePortrait.preserveAspect = true;
            if (_mamieFaceSprite != null)
            {
                _mamiePortrait.sprite = _mamieFaceSprite;
                _mamiePortrait.color = Color.white;

                // Stack additional face layers as children (bottom → top)
                AddFaceLayer(portraitGO.transform, "Hair",         _mamieFaceHair);
                AddFaceLayer(portraitGO.transform, "EyeLeft",      _mamieFaceEyeLeft);
                AddFaceLayer(portraitGO.transform, "EyeRight",     _mamieFaceEyeRight);
                AddFaceLayer(portraitGO.transform, "PupilLeft",    _mamieFacePupilLeft);
                AddFaceLayer(portraitGO.transform, "PupilRight",   _mamieFacePupilRight);
                AddFaceLayer(portraitGO.transform, "EyebrowLeft",  _mamieFaceEyebrowLeft);
                AddFaceLayer(portraitGO.transform, "EyebrowRight", _mamieFaceEyebrowRight);
                AddFaceLayer(portraitGO.transform, "UpperLip",     _mamieFaceUpperLip);
                AddFaceLayer(portraitGO.transform, "LowerLip",     _mamieFaceLowerLip);
            }
            else
            {
                _mamiePortrait.color = new Color(0.85f, 0.75f, 0.60f, 1f);
            }

            // Tap prompt
            var promptGO = new GameObject("TapPrompt");
            promptGO.transform.SetParent(container.transform, false);

            var promptRect = promptGO.AddComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.25f, 0f);
            promptRect.anchorMax = new Vector2(1f, 0f);
            promptRect.pivot = new Vector2(0.5f, 1f);
            promptRect.anchoredPosition = new Vector2(0f, -8f);
            promptRect.sizeDelta = new Vector2(0f, 24f);

            _tapPrompt = promptGO.AddComponent<TextMeshProUGUI>();
            UITypography.ApplyPrimary(_tapPrompt, UITypography.Size.CaptionSmall);
            _tapPrompt.fontStyle = FontStyles.Italic;
            _tapPrompt.alignment = TextAlignmentOptions.Center;
            _tapPrompt.color = new Color(1f, 1f, 1f, 0.7f);
            _tapPrompt.raycastTarget = false;
            _tapPrompt.text = "Appuie pour continuer";

            // Skip button
            var skipGO = new GameObject("SkipButton");
            skipGO.transform.SetParent(transform, false);

            var skipRect = skipGO.AddComponent<RectTransform>();
            skipRect.anchorMin = new Vector2(1f, 1f);
            skipRect.anchorMax = new Vector2(1f, 1f);
            skipRect.pivot = new Vector2(1f, 1f);
            skipRect.anchoredPosition = new Vector2(-16f, -16f);
            skipRect.sizeDelta = new Vector2(100f, 40f);

            var skipImg = skipGO.AddComponent<Image>();
            skipImg.color = new Color(0f, 0f, 0f, 0.5f);

            _skipButton = skipGO.AddComponent<Button>();
            _skipButton.targetGraphic = skipImg;
            _skipButton.onClick.AddListener(OnSkipClicked);

            var skipTextGO = new GameObject("SkipText");
            skipTextGO.transform.SetParent(skipGO.transform, false);

            var skipTextRect = skipTextGO.AddComponent<RectTransform>();
            skipTextRect.anchorMin = Vector2.zero;
            skipTextRect.anchorMax = Vector2.one;
            skipTextRect.offsetMin = Vector2.zero;
            skipTextRect.offsetMax = Vector2.zero;

            var skipText = skipTextGO.AddComponent<TextMeshProUGUI>();
            UITypography.ApplyPrimary(skipText, UITypography.Size.Caption);
            skipText.alignment = TextAlignmentOptions.Center;
            skipText.color = Color.white;
            skipText.text = "Passer >";
            skipText.raycastTarget = false;

            _skipButton.gameObject.SetActive(false);

            // TapCatcher must be on top of the dialogue CanvasGroup (which has blocksRaycasts=true)
            // so it can receive taps. SkipButton goes above TapCatcher so it stays clickable.
            if (_tapButton != null)
                _tapButton.transform.SetAsLastSibling();
            if (_skipButton != null)
                _skipButton.transform.SetAsLastSibling();
        }

        #endregion
    }
}
