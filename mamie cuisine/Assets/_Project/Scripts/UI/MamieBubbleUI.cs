using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Speech bubble displayed above Mamie's portrait during gameplay.
    /// Lives on a dedicated MamieBubble_Canvas (always active, independent of HUDs).
    /// Subscribes to VoiceCommentEvent — works in both Market and Kitchen phases.
    ///
    /// IMPORTANT: This script must be on the Canvas root (always active).
    /// The _bubbleGroup child is what gets shown/hidden via CanvasGroup alpha.
    /// Never SetActive(false) on this script's gameObject or events are lost.
    /// </summary>
    public class MamieBubbleUI : MonoBehaviour
    {
        [Header("Bubble")]
        [SerializeField] private CanvasGroup _bubbleGroup;
        [SerializeField] private Image _bubbleBackground;
        [SerializeField] private Image _bubbleTail;

        [Header("Text")]
        [SerializeField] private TextMeshProUGUI _bubbleText;

        [Header("Timing")]
        [SerializeField] private float _typingSpeed = 40f;
        [SerializeField] private float _displayDuration = 5f;
        [SerializeField] private float _fadeInDuration = 0.2f;
        [SerializeField] private float _fadeOutDuration = 0.4f;

        [Header("Colors")]
        [SerializeField] private Color _bubbleColor = new Color(0.95f, 0.92f, 0.85f, 0.95f);
        [SerializeField] private Color _textColor   = new Color(0.20f, 0.12f, 0.05f, 1.00f);

        // Layout fields are now baked into MamieBubble.prefab — no runtime use.

        [Header("Mamie Name")]
        [SerializeField] private TextMeshProUGUI _mamieNameText;

        [Header("Interaction")]
        [SerializeField] [Tooltip("Button on the bubble background for tap-to-dismiss")]
        private Button _dismissButton;

        private Coroutine _activeRoutine;
        private bool _isBuilt;
        private Canvas _parentCanvas;
        private CanvasGroup _rootCanvasGroup;

        private void Awake()
        {
            // Cache root canvas and its CanvasGroup
            _parentCanvas = GetComponent<Canvas>();
            _rootCanvasGroup = GetComponent<CanvasGroup>();

            if (_dismissButton != null)
                _dismissButton.onClick.AddListener(DismissBubble);

            EnsureBubbleBuilt();
            ApplyColors();
            HideBubble();
        }

        private bool _tutorialActive;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
            GameEvents.Subscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
            GameEvents.Unsubscribe<GameEvents.TutorialStepChangedEvent>(OnTutorialStepChanged);
        }

        private void OnTutorialStepChanged(GameEvents.TutorialStepChangedEvent evt)
        {
            _tutorialActive = evt.StepIndex >= 0;

            // Dismiss any active bubble immediately when tutorial starts
            if (_tutorialActive)
                DismissBubble();
        }

        private void OnDestroy()
        {
            if (_dismissButton != null)
                _dismissButton.onClick.RemoveListener(DismissBubble);
        }

        /// <summary>
        /// Tap-to-dismiss: immediately hides the speech bubble.
        /// </summary>
        private void DismissBubble()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            HideBubble();
        }

        private void OnVoiceComment(GameEvents.VoiceCommentEvent evt)
        {
            if (string.IsNullOrEmpty(evt.PhraseText)) return;

            // Suppress voice bubbles while tutorial is active
            if (_tutorialActive) return;

            // Force-ensure the canvas is fully visible before showing bubble
            EnsureCanvasVisible();

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
                HideBubble();
            }

            // Name label intentionally hidden — see EnsureBubbleBuilt.

            _activeRoutine = StartCoroutine(ShowBubble(evt.PhraseText));
        }

        /// <summary>
        /// Forces the parent canvas and all CanvasGroups in the hierarchy to be visible.
        /// Counteracts any alpha=0 or canvas.enabled=false set by menu screens.
        /// </summary>
        private void EnsureCanvasVisible()
        {
            // Re-enable Canvas component if disabled
            if (_parentCanvas != null && !_parentCanvas.enabled)
            {
                _parentCanvas.enabled = true;
                Debug.Log("[MamieBubbleUI] Re-enabled Canvas component");
            }

            // Force root CanvasGroup alpha to 1
            if (_rootCanvasGroup != null && _rootCanvasGroup.alpha < 0.99f)
            {
                _rootCanvasGroup.alpha = 1f;
                Debug.Log("[MamieBubbleUI] Reset root CanvasGroup alpha to 1");
            }

            // Ensure scale is not zero
            if (transform.localScale.x < 0.01f)
            {
                transform.localScale = Vector3.one;
                Debug.Log("[MamieBubbleUI] Reset canvas scale to (1,1,1)");
            }

            // Ensure the bubble container itself is active
            if (_bubbleGroup != null && !_bubbleGroup.gameObject.activeSelf)
            {
                _bubbleGroup.gameObject.SetActive(true);
                Debug.Log("[MamieBubbleUI] Re-activated bubble container GameObject");
            }
        }

        private IEnumerator ShowBubble(string phrase)
        {
            EnsureBubbleBuilt();
            if (_bubbleGroup == null) yield break;

            // Reset bubble state
            _bubbleGroup.alpha = 0f;
            _bubbleGroup.blocksRaycasts = false;
            _bubbleGroup.interactable = false;
            _bubbleGroup.transform.localScale = Vector3.one;

            if (_bubbleText != null)
                _bubbleText.text = string.Empty;

            // Fade in (direct alpha interpolation — no DOTween dependency)
            float fadeElapsed = 0f;
            while (fadeElapsed < _fadeInDuration)
            {
                fadeElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(fadeElapsed / _fadeInDuration);
                _bubbleGroup.alpha = t;
                // Slight scale punch: 0.9 → 1.0
                float s = Mathf.Lerp(0.9f, 1f, t);
                _bubbleGroup.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            _bubbleGroup.alpha = 1f;
            _bubbleGroup.transform.localScale = Vector3.one;

            // Set full text and use maxVisibleCharacters to avoid reflow
            if (_bubbleText != null)
            {
                _bubbleText.text = phrase;
                _bubbleText.maxVisibleCharacters = 0;
            }

            // Type text letter-by-letter via maxVisibleCharacters
            int visibleCount = 0;
            float charAccumulator = 0f;
            int totalChars = phrase.Length;

            while (visibleCount < totalChars)
            {
                charAccumulator += _typingSpeed * Time.deltaTime;
                int newCount = Mathf.Min(Mathf.FloorToInt(charAccumulator), totalChars);
                if (newCount > visibleCount)
                {
                    visibleCount = newCount;
                    if (_bubbleText != null)
                        _bubbleText.maxVisibleCharacters = visibleCount;
                }
                yield return null;
            }

            // Reveal all characters
            if (_bubbleText != null)
                _bubbleText.maxVisibleCharacters = totalChars;

            // Dynamic hold: longer phrases get more reading time
            float holdTime = _displayDuration + Mathf.Max(0f, (totalChars - 30) * 0.04f);
            float elapsed = 0f;
            while (elapsed < holdTime)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Fade out
            fadeElapsed = 0f;
            while (fadeElapsed < _fadeOutDuration)
            {
                fadeElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(fadeElapsed / _fadeOutDuration);
                _bubbleGroup.alpha = 1f - t;
                yield return null;
            }

            HideBubble();
            _activeRoutine = null;
        }

        private void HideBubble()
        {
            if (_bubbleGroup == null) return;
            _bubbleGroup.alpha = 0f;
            _bubbleGroup.blocksRaycasts = false;
            _bubbleGroup.interactable = false;
            if (_bubbleText != null)
                _bubbleText.text = string.Empty;
        }

        private void ApplyColors()
        {
            if (_bubbleBackground != null)
                _bubbleBackground.color = _bubbleColor;
            if (_bubbleTail != null)
                _bubbleTail.color = _bubbleColor;
            if (_bubbleText != null)
                _bubbleText.color = _textColor;
            if (_mamieNameText != null)
                _mamieNameText.color = new Color(0.55f, 0.30f, 0.10f, 1f);
        }

        /// <summary>
        /// Trusts the prefab MamieBubble.prefab: references must be wired in the
        /// editor. This method only logs an error if something essential is
        /// missing — no runtime layout mutation.
        /// </summary>
        private void EnsureBubbleBuilt()
        {
            if (_isBuilt) return;
            _isBuilt = true;

            if (_bubbleGroup == null || _bubbleText == null)
            {
                Debug.LogError("[MamieBubbleUI] _bubbleGroup or _bubbleText not wired. Use the MamieBubble.prefab (Assets/_Project/Prefabs/UI/).");
                return;
            }

            // Hide the legacy name label if it's still hanging around on the
            // prefab instance — we render the dialogue text only.
            if (_mamieNameText != null)
            {
                _mamieNameText.text = string.Empty;
                _mamieNameText.gameObject.SetActive(false);
            }
        }
    }
}
