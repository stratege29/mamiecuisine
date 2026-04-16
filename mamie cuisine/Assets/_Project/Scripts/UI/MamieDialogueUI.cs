using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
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

        [Header("Animation")]
        [SerializeField] [Tooltip("Enable skip to full text on tap during typing")]
        private bool _allowSkipTyping = true;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private List<string> _dialogueQueue;
        private int _currentDialogueIndex;
        private bool _isTyping;
        private Coroutine _typingCoroutine;
        private System.Action _onDialogueComplete;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Wire up continue button
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }

            EnsureReadableStyle();

            // Hide panel by default
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }

        /// <summary>
        /// Hardens the dialogue panel at runtime so Mamie's lines are always
        /// readable regardless of the scene prefab state:
        ///  - Adds a dark semi-opaque background if the panel has no Image.
        ///  - Positions the name at the top of the panel and the dialogue
        ///    below it so the two TMPs never overlap.
        ///  - Forces white text + outline + word-wrap + comfortable font size.
        /// </summary>
        private void EnsureReadableStyle()
        {
            // 1. Panel background.
            if (_dialoguePanel != null)
            {
                var bg = _dialoguePanel.GetComponent<Image>();
                if (bg == null) bg = _dialoguePanel.AddComponent<Image>();
                if (bg.color.a < 0.35f)
                    bg.color = new Color(0.08f, 0.05f, 0.03f, 0.82f);
                bg.raycastTarget = true;
            }

            // 2. Name: small, top of panel, left aligned.
            if (_mamieNameText != null)
            {
                var rt = _mamieNameText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot     = new Vector2(0.5f, 1f);
                rt.offsetMin = new Vector2(24f, -56f);
                rt.offsetMax = new Vector2(-24f, -8f);

                _mamieNameText.fontSize        = 32f;
                _mamieNameText.alignment       = TextAlignmentOptions.Left;
                _mamieNameText.color           = new Color(1f, 0.85f, 0.35f, 1f);
                _mamieNameText.fontStyle       = FontStyles.Bold;
                _mamieNameText.textWrappingMode = TextWrappingModes.NoWrap;
                _mamieNameText.raycastTarget   = false;
                TrySetOutline(_mamieNameText, 0.2f);
            }

            // 3. Dialogue: large, below the name, wrapped.
            if (_dialogueText != null)
            {
                var rt = _dialogueText.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot     = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(24f, 56f);  // leave room for continue button
                rt.offsetMax = new Vector2(-24f, -64f); // leave room for name
                rt.anchoredPosition = rt.anchoredPosition; // force layout refresh

                _dialogueText.enableAutoSizing = true;
                _dialogueText.fontSizeMin      = 24f;
                _dialogueText.fontSizeMax       = 40f;
                _dialogueText.alignment        = TextAlignmentOptions.TopLeft;
                _dialogueText.color            = Color.white;
                _dialogueText.textWrappingMode = TextWrappingModes.Normal;
                _dialogueText.overflowMode     = TextOverflowModes.Truncate;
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
            // Cleanup button listener
            if (_continueButton != null)
            {
                _continueButton.onClick.RemoveListener(OnContinueClicked);
            }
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

            // Show panel
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(true);
            }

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

            // Clear text and start typing
            if (_dialogueText != null)
            {
                _dialogueText.text = "";
            }

            // Stop previous typing coroutine if any
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
            }

            // Start typing
            _typingCoroutine = StartCoroutine(TypeText(line));
        }

        /// <summary>
        /// Character-by-character typing effect coroutine.
        /// </summary>
        private IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _faceController?.SetTalking(true);

            float charsPerSecond = GameConstants.MAMIE_DIALOGUE_CHARS_PER_SECOND;
            float delay = 1f / charsPerSecond;

            for (int i = 0; i <= text.Length; i++)
            {
                if (_dialogueText != null)
                {
                    _dialogueText.text = text.Substring(0, i);
                }

                yield return new WaitForSeconds(delay);
            }

            _isTyping = false;
            _faceController?.SetTalking(false);
            _typingCoroutine = null;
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

            // Show full text
            if (_currentDialogueIndex < _dialogueQueue.Count && _dialogueText != null)
            {
                _dialogueText.text = _dialogueQueue[_currentDialogueIndex];
            }
        }

        /// <summary>
        /// Finish the entire dialogue sequence and invoke callback.
        /// </summary>
        private void FinishDialogue()
        {
            // Stop typing if still active
            if (_typingCoroutine != null)
            {
                StopCoroutine(_typingCoroutine);
                _typingCoroutine = null;
            }

            _isTyping = false;
            _faceController?.SetTalking(false);

            // Hide face controller before hiding panel
            _faceController?.Hide();

            // Hide panel
            Hide();

            // Invoke callback
            System.Action callback = _onDialogueComplete;
            _onDialogueComplete = null;
            callback?.Invoke();

            if (_enableDebugLogs)
            {
                Debug.Log("[MamieDialogueUI] Dialogue sequence complete.");
            }
        }

        /// <summary>
        /// Hide the dialogue panel.
        /// </summary>
        private void Hide()
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
        }

        #endregion
    }
}
