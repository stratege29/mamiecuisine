using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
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
        private Text _dialogueText;

        [SerializeField] [Tooltip("Text component showing Mamie's name")]
        private Text _mamieNameText;

        [SerializeField] [Tooltip("Root panel for the dialogue system")]
        private GameObject _dialoguePanel;

        [SerializeField] [Tooltip("Continue button to advance dialogue")]
        private Button _continueButton;

        [SerializeField] [Tooltip("Text hint shown on continue button (e.g. 'Tap to continue')")]
        private Text _continueHintText;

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

            // Hide panel by default
            if (_dialoguePanel != null)
            {
                _dialoguePanel.SetActive(false);
            }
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
