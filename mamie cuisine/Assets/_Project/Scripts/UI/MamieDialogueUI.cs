using System.Collections;
using System.Collections.Generic;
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
    /// Dialogue system showing Mamie's portrait with text bubble and scrolling text effect.
    /// Displays intro, victory, and defeat dialogues from SO_MamieData.
    /// Text scrolls character-by-character at MAMIE_DIALOGUE_CHARS_PER_SECOND speed.
    ///
    /// Usage:
    ///   ShowIntroDialogue(mamieData, onComplete);
    ///   ShowVictoryDialogue(mamieData, stars, onComplete);
    ///   ShowDefeatDialogue(mamieData, onComplete);
    /// </summary>
    public class MamieDialogueUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] [Tooltip("Mamie portrait image")]
        private Image _portraitImage;

        [SerializeField] [Tooltip("Animated face controller (optional, fallback to portrait)")]
        private MamieFaceController _faceController;

        [SerializeField] [Tooltip("Text component for dialogue lines")]
        private TextMeshProUGUI _dialogueText;

        [SerializeField] [Tooltip("Text component showing Mamie's name")]
        private TextMeshProUGUI _mamieNameText;

        [SerializeField] [Tooltip("Root panel for the dialogue system")]
        private GameObject _dialoguePanel;

        [SerializeField] [Tooltip("Continue button to advance dialogue")]
        private Button _continueButton;

        [SerializeField] [Tooltip("Text hint shown on continue button (e.g. 'Tap to continue')")]
        private TextMeshProUGUI _continueHintText;

        [Header("Animation & Polish")]
        [SerializeField] [Tooltip("Enable skip to full text on tap during typing")]
        private bool _allowSkipTyping = true;

        [SerializeField] [Tooltip("CanvasGroup on the dialogue panel for fade in/out")]
        private CanvasGroup _panelCanvasGroup;

        [SerializeField] [Tooltip("Full-screen invisible button for tap-anywhere-to-advance")]
        private Button _fullScreenTapButton;

        [SerializeField] [Tooltip("Animated continue indicator (chevron arrow or text)")]
        private GameObject _continueIndicator;

        [SerializeField] [Tooltip("Portrait container RectTransform for slide-in animation")]
        private RectTransform _portraitContainer;

        [SerializeField] [Tooltip("Dialogue line counter text (e.g. '1/3')")]
        private TextMeshProUGUI _lineCounterText;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private List<string> _dialogueQueue;
        private int _currentDialogueIndex;
        private bool _isTyping;
        private bool _isFadingOut;
        private Coroutine _typingCoroutine;
        private System.Action _onDialogueComplete;
        private Tweener _continuePulseTween;
        private Vector2 _portraitDefaultPos;
        private bool _portraitPosCaptured;

        // Animation constants
        private const float FADE_IN_DURATION = 0.3f;
        private const float FADE_OUT_DURATION = 0.25f;
        private const float PORTRAIT_SLIDE_DURATION = 0.4f;
        private const float PORTRAIT_SLIDE_OFFSET = 300f;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Wire up continue button
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }

            // Wire up full-screen tap button (tap anywhere to advance)
            if (_fullScreenTapButton != null)
            {
                _fullScreenTapButton.onClick.AddListener(OnContinueClicked);
            }

            // Capture portrait default position for slide-in
            if (_portraitContainer != null && !_portraitPosCaptured)
            {
                _portraitDefaultPos = _portraitContainer.anchoredPosition;
                _portraitPosCaptured = true;
            }

            EnsureReadableStyle();

            // Hide continue indicator by default
            if (_continueIndicator != null)
                _continueIndicator.SetActive(false);

            // Hide panel by default
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }

        /// <summary>
        /// Applies text styling only — layout/anchors are defined in the scene prefab
        /// and are NOT overridden at runtime.
        /// </summary>
        private void EnsureReadableStyle()
        {
            if (_mamieNameText != null)
            {
                _mamieNameText.fontStyle       = FontStyles.Bold;
                _mamieNameText.textWrappingMode = TextWrappingModes.NoWrap;
                _mamieNameText.raycastTarget   = false;
                TrySetOutline(_mamieNameText, 0.2f);
            }

            if (_dialogueText != null)
            {
                _dialogueText.enableAutoSizing = true;
                _dialogueText.fontSizeMin      = 18f;
                _dialogueText.fontSizeMax       = 36f;
                _dialogueText.alignment        = TextAlignmentOptions.TopLeft;
                _dialogueText.textWrappingMode = TextWrappingModes.Normal;
                _dialogueText.overflowMode     = TextOverflowModes.Ellipsis;
                _dialogueText.raycastTarget    = false;
                TrySetOutline(_dialogueText, 0.22f);
            }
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

        private void OnDestroy()
        {
            KillAllTweens();
            if (_continueButton != null)
                _continueButton.onClick.RemoveListener(OnContinueClicked);
            if (_fullScreenTapButton != null)
                _fullScreenTapButton.onClick.RemoveListener(OnContinueClicked);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Show a sequence of dialogue lines from a Mamie.
        /// </summary>
        /// <param name="mamie">SO_MamieData containing portrait and name</param>
        /// <param name="dialogues">List of dialogue lines to display sequentially</param>
        /// <param name="onComplete">Callback invoked when all dialogues finish</param>
        public void ShowDialogue(SO_MamieData mamie, List<string> dialogues, System.Action onComplete)
        {
            if (mamie == null)
            {
                Debug.LogError("[MamieDialogueUI] ShowDialogue called with null SO_MamieData.");
                onComplete?.Invoke();
                return;
            }

            if (dialogues == null || dialogues.Count == 0)
            {
                Debug.LogWarning("[MamieDialogueUI] ShowDialogue called with no dialogues. Skipping.");
                onComplete?.Invoke();
                return;
            }

            // Initialize state
            _dialogueQueue = new List<string>(dialogues);
            _currentDialogueIndex = 0;
            _onDialogueComplete = onComplete;
            _isTyping = false;

            // Check if we should use face controller or static portrait
            if (mamie.faceParts != null && _faceController != null)
            {
                // Use animated face controller
                _faceController.Setup(mamie.faceParts);
                _faceController.Show();
                _faceController.SetExpression(MamieExpression.Neutral);

                // Hide static portrait
                if (_portraitImage != null)
                {
                    _portraitImage.gameObject.SetActive(false);
                }
            }
            else
            {
                // Use static portrait (existing behavior)
                if (_portraitImage != null)
                {
                    _portraitImage.sprite = mamie.portrait;
                    _portraitImage.gameObject.SetActive(true);
                }

                // Hide face controller if present
                if (_faceController != null)
                {
                    _faceController.Hide();
                }
            }

            if (_mamieNameText != null)
            {
                _mamieNameText.text = mamie.mamieName;
            }

            _isFadingOut = false;

            // Show panel with fade-in
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }

            // Fade in via CanvasGroup
            if (_panelCanvasGroup != null)
            {
                _panelCanvasGroup.alpha = 0f;
                _panelCanvasGroup.DOFade(1f, FADE_IN_DURATION)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true);
            }

            // Portrait slide-in from left with bounce
            AnimatePortraitEntrance();

            // Hide continue indicator at start
            if (_continueIndicator != null)
                _continueIndicator.SetActive(false);

            // Show first line
            ShowNextLine();

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieDialogueUI] Showing dialogue for {mamie.mamieName} ({dialogues.Count} lines)");
            }
        }

        /// <summary>
        /// Show intro dialogue (convenience wrapper).
        /// </summary>
        public void ShowIntroDialogue(SO_MamieData mamie, System.Action onComplete)
        {
            if (mamie == null || mamie.introDialogues == null || mamie.introDialogues.Count == 0)
            {
                Debug.LogWarning("[MamieDialogueUI] No intro dialogues for this Mamie.");
                onComplete?.Invoke();
                return;
            }

            ShowDialogue(mamie, mamie.introDialogues, onComplete);
        }

        /// <summary>
        /// SendMessage-compatible wrapper for ShowIntroDialogue.
        /// Unity's SendMessage only supports methods with 0 or 1 parameter,
        /// so we accept object[] and unpack it.
        /// </summary>
        public void ShowIntroDialogue(object[] args)
        {
            if (args == null || args.Length < 2) { Debug.LogError("[MamieDialogueUI] ShowIntroDialogue: invalid args"); return; }
            ShowIntroDialogue(args[0] as SO_MamieData, args[1] as System.Action);
        }

        /// <summary>
        /// Show victory dialogue based on stars.
        /// </summary>
        public void ShowVictoryDialogue(SO_MamieData mamie, int stars, System.Action onComplete)
        {
            if (mamie == null)
            {
                Debug.LogError("[MamieDialogueUI] ShowVictoryDialogue called with null mamie.");
                onComplete?.Invoke();
                return;
            }

            List<string> victoryDialogues = mamie.GetVictoryDialogues(stars);

            if (victoryDialogues == null || victoryDialogues.Count == 0)
            {
                Debug.LogWarning($"[MamieDialogueUI] No victory dialogues for {stars} stars.");
                onComplete?.Invoke();
                return;
            }

            ShowDialogue(mamie, victoryDialogues, onComplete);
        }

        /// <summary>
        /// SendMessage-compatible wrapper for ShowVictoryDialogue.
        /// </summary>
        public void ShowVictoryDialogue(object[] args)
        {
            if (args == null || args.Length < 3) { Debug.LogError("[MamieDialogueUI] ShowVictoryDialogue: invalid args"); return; }
            ShowVictoryDialogue(args[0] as SO_MamieData, (int)args[1], args[2] as System.Action);
        }

        /// <summary>
        /// Show defeat dialogue.
        /// </summary>
        public void ShowDefeatDialogue(SO_MamieData mamie, System.Action onComplete)
        {
            if (mamie == null || mamie.defeatDialogues == null || mamie.defeatDialogues.Count == 0)
            {
                Debug.LogWarning("[MamieDialogueUI] No defeat dialogues for this Mamie.");
                onComplete?.Invoke();
                return;
            }

            ShowDialogue(mamie, mamie.defeatDialogues, onComplete);
        }

        /// <summary>
        /// SendMessage-compatible wrapper for ShowDefeatDialogue.
        /// </summary>
        public void ShowDefeatDialogue(object[] args)
        {
            if (args == null || args.Length < 2) { Debug.LogError("[MamieDialogueUI] ShowDefeatDialogue: invalid args"); return; }
            ShowDefeatDialogue(args[0] as SO_MamieData, args[1] as System.Action);
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Advance to next dialogue line or finish.
        /// If currently typing, complete the line instantly.
        /// </summary>
        public void OnContinueClicked()
        {
            if (_isFadingOut) return;

            if (_isTyping && _allowSkipTyping)
            {
                // Skip typing animation - show full text immediately
                CompleteLine();
            }
            else
            {
                // Advance to next line or finish
                _currentDialogueIndex++;

                if (_currentDialogueIndex < _dialogueQueue.Count)
                {
                    ShowNextLine();
                }
                else
                {
                    FinishDialogue();
                }
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Display the next dialogue line with typing effect.
        /// </summary>
        private void ShowNextLine()
        {
            if (_currentDialogueIndex >= _dialogueQueue.Count)
            {
                FinishDialogue();
                return;
            }

            string line = _dialogueQueue[_currentDialogueIndex];

            // Update line counter (e.g. "1/3")
            if (_lineCounterText != null && _dialogueQueue.Count > 1)
            {
                _lineCounterText.text = $"{_currentDialogueIndex + 1}/{_dialogueQueue.Count}";
                _lineCounterText.gameObject.SetActive(true);
            }

            // Hide continue indicator while typing
            if (_continueIndicator != null)
                _continueIndicator.SetActive(false);
            KillContinuePulseTween();

            // Stop previous typing coroutine if any
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
            }

            // Start typing
            _typingCoroutine = StartCoroutine(TypeText(line));
        }

        /// <summary>
        /// Character-by-character typing effect using TMP maxVisibleCharacters
        /// to avoid text reflow/layout jumps.
        /// </summary>
        private IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _faceController?.SetTalking(true);

            if (_dialogueText != null)
            {
                _dialogueText.text = text;
                _dialogueText.maxVisibleCharacters = 0;
            }

            float charsPerSecond = GameConstants.MAMIE_DIALOGUE_CHARS_PER_SECOND;
            float charAccumulator = 0f;
            int totalChars = text.Length;
            int visibleCount = 0;

            while (visibleCount < totalChars)
            {
                charAccumulator += charsPerSecond * Time.unscaledDeltaTime;
                int newCount = Mathf.Min(Mathf.FloorToInt(charAccumulator), totalChars);
                if (newCount > visibleCount)
                {
                    visibleCount = newCount;
                    if (_dialogueText != null)
                        _dialogueText.maxVisibleCharacters = visibleCount;
                }
                yield return null;
            }

            if (_dialogueText != null)
                _dialogueText.maxVisibleCharacters = totalChars;

            _isTyping = false;
            _faceController?.SetTalking(false);
            _typingCoroutine = null;

            // Show animated continue indicator
            ShowContinueIndicator();
        }

        /// <summary>
        /// Skip typing animation and show full text immediately.
        /// </summary>
        private void CompleteLine()
        {
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            _isTyping = false;
            _faceController?.SetTalking(false);

            // Reveal all characters instantly
            if (_currentDialogueIndex < _dialogueQueue.Count && _dialogueText != null)
            {
                _dialogueText.text = _dialogueQueue[_currentDialogueIndex];
                _dialogueText.maxVisibleCharacters = _dialogueText.text.Length;
            }
        }

        /// <summary>
        /// Finish the entire dialogue sequence with fade-out and invoke callback.
        /// </summary>
        private void FinishDialogue()
        {
            if (_isFadingOut) return;
            _isFadingOut = true;

            // Stop typing if still active
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            _isTyping = false;
            _faceController?.SetTalking(false);
            KillContinuePulseTween();

            StartCoroutine(FadeOutAndComplete());
        }

        private IEnumerator FadeOutAndComplete()
        {
            KillAllTweens();

            // Portrait slides out
            if (_portraitContainer != null && _portraitPosCaptured)
            {
                _portraitContainer.DOAnchorPosX(
                    _portraitDefaultPos.x - PORTRAIT_SLIDE_OFFSET, FADE_OUT_DURATION)
                    .SetEase(Ease.InBack)
                    .SetUpdate(true);
            }

            // Fade out via CanvasGroup
            if (_panelCanvasGroup != null)
            {
                _panelCanvasGroup.DOFade(0f, FADE_OUT_DURATION)
                    .SetEase(Ease.InQuad)
                    .SetUpdate(true);
            }

            yield return new WaitForSecondsRealtime(FADE_OUT_DURATION + 0.05f);

            // Reset portrait position
            if (_portraitContainer != null && _portraitPosCaptured)
                _portraitContainer.anchoredPosition = _portraitDefaultPos;

            _faceController?.Hide();

            if (_dialoguePanel != null)
                _dialoguePanel.SetActive(false);

            System.Action callback = _onDialogueComplete;
            _onDialogueComplete = null;
            callback?.Invoke();

            if (_enableDebugLogs)
                Debug.Log("[MamieDialogueUI] Dialogue sequence complete.");
        }

        /// <summary>
        /// Slide portrait in from the left with OutBack ease.
        /// </summary>
        private void AnimatePortraitEntrance()
        {
            if (_portraitContainer == null || !_portraitPosCaptured) return;

            _portraitContainer.anchoredPosition = new Vector2(
                _portraitDefaultPos.x - PORTRAIT_SLIDE_OFFSET,
                _portraitDefaultPos.y);

            _portraitContainer.DOAnchorPos(_portraitDefaultPos, PORTRAIT_SLIDE_DURATION)
                .SetEase(Ease.OutBack)
                .SetUpdate(true);
        }

        /// <summary>
        /// Show and animate the "tap to continue" indicator with a pulse.
        /// </summary>
        private void ShowContinueIndicator()
        {
            if (_continueIndicator == null) return;

            _continueIndicator.SetActive(true);

            var rt = _continueIndicator.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                _continuePulseTween = rt.DOScale(Vector3.one * 1.1f, 0.5f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true);
            }

            // Also pulse alpha on TMP if present
            var tmp = _continueIndicator.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.alpha = 1f;
                DOTween.To(() => tmp.alpha, x => tmp.alpha = x, 0.4f, 0.5f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true)
                    .SetTarget(_continueIndicator);
            }
        }

        private void KillContinuePulseTween()
        {
            _continuePulseTween?.Kill();
            _continuePulseTween = null;
            if (_continueIndicator != null)
                DOTween.Kill(_continueIndicator);
        }

        private void KillAllTweens()
        {
            KillContinuePulseTween();
            if (_panelCanvasGroup != null)
                DOTween.Kill(_panelCanvasGroup);
            if (_portraitContainer != null)
                DOTween.Kill(_portraitContainer);
        }

        #endregion
    }
}
