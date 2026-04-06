using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MamieCuisine.Core;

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
        [SerializeField] private Text _bubbleText;

        [Header("Timing")]
        [SerializeField] private float _typingSpeed = 40f;
        [SerializeField] private float _displayDuration = 5f;
        [SerializeField] private float _fadeInDuration = 0.2f;
        [SerializeField] private float _fadeOutDuration = 0.4f;

        [Header("Colors")]
        [SerializeField] private Color _bubbleColor = new Color(0.95f, 0.92f, 0.85f, 0.95f);
        [SerializeField] private Color _textColor   = new Color(0.20f, 0.12f, 0.05f, 1.00f);

        [Header("Layout")]
        [SerializeField] private float _bubbleWidth = 540f;
        [SerializeField] private float _bubbleMinHeight = 120f;
        [SerializeField] private int _fontSize = 28;

        [Header("Mamie Name")]
        [SerializeField] private Text _mamieNameText;

        private Coroutine _activeRoutine;
        private bool _isBuilt;
        private Canvas _parentCanvas;
        private CanvasGroup _rootCanvasGroup;

        private void Awake()
        {
            // Cache root canvas and its CanvasGroup
            _parentCanvas = GetComponent<Canvas>();
            _rootCanvasGroup = GetComponent<CanvasGroup>();

            EnsureBubbleBuilt();
            ApplyColors();
            HideBubble();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.VoiceCommentEvent>(OnVoiceComment);
        }

        private void OnVoiceComment(GameEvents.VoiceCommentEvent evt)
        {
            if (string.IsNullOrEmpty(evt.PhraseText)) return;

            // Force-ensure the canvas is fully visible before showing bubble
            EnsureCanvasVisible();

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
                HideBubble();
            }

            // Show Mamie name if available
            if (_mamieNameText != null && !string.IsNullOrEmpty(evt.MamieName))
                _mamieNameText.text = evt.MamieName;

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

            Debug.Log($"[MamieBubbleUI] Bubble visible! alpha={_bubbleGroup.alpha}, rootAlpha={(_rootCanvasGroup != null ? _rootCanvasGroup.alpha : -1f)}, canvasEnabled={(_parentCanvas != null ? _parentCanvas.enabled : false)}, phrase='{phrase}'");

            // Type text letter-by-letter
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
                        _bubbleText.text = phrase.Substring(0, visibleCount);
                }
                yield return null;
            }

            // Ensure full phrase displayed
            if (_bubbleText != null)
                _bubbleText.text = phrase;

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
        /// Applies sizing to existing scene elements, or auto-creates bubble UI if not wired.
        /// </summary>
        private void EnsureBubbleBuilt()
        {
            if (_isBuilt) return;
            _isBuilt = true;

            // If essential elements are already wired from scene, just fix sizes
            if (_bubbleGroup != null && _bubbleText != null)
            {
                _bubbleText.fontSize = _fontSize;
                _bubbleText.fontStyle = FontStyle.Bold;
                _bubbleText.verticalOverflow = VerticalWrapMode.Overflow;
                return;
            }

            // Auto-create bubble elements
            var bubbleContainer = new GameObject("BubbleContainer_Auto");
            bubbleContainer.transform.SetParent(transform, false);

            var containerRect = bubbleContainer.AddComponent<RectTransform>();
            containerRect.anchorMin        = new Vector2(0f, 0f);
            containerRect.anchorMax        = new Vector2(0f, 0f);
            containerRect.pivot            = new Vector2(0f, 0f);
            containerRect.anchoredPosition = new Vector2(10f, 240f);
            containerRect.sizeDelta        = new Vector2(_bubbleWidth, _bubbleMinHeight);

            _bubbleGroup = bubbleContainer.AddComponent<CanvasGroup>();

            // Background
            var bgGO = new GameObject("BubbleBackground");
            bgGO.transform.SetParent(bubbleContainer.transform, false);

            var bgRect = bgGO.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            _bubbleBackground = bgGO.AddComponent<Image>();
            _bubbleBackground.color = _bubbleColor;
            _bubbleBackground.raycastTarget = false;

            var outline = bgGO.AddComponent<Outline>();
            outline.effectColor = new Color(0.6f, 0.45f, 0.25f, 0.4f);
            outline.effectDistance = new Vector2(2f, -2f);

            // Tail pointing down toward Mamie
            var tailGO = new GameObject("BubbleTail");
            tailGO.transform.SetParent(bubbleContainer.transform, false);

            var tailRect = tailGO.AddComponent<RectTransform>();
            tailRect.anchorMin        = new Vector2(0.15f, 0f);
            tailRect.anchorMax        = new Vector2(0.15f, 0f);
            tailRect.pivot            = new Vector2(0.5f, 1f);
            tailRect.anchoredPosition = new Vector2(0f, 0f);
            tailRect.sizeDelta        = new Vector2(24f, 16f);

            _bubbleTail = tailGO.AddComponent<Image>();
            _bubbleTail.color = _bubbleColor;
            _bubbleTail.raycastTarget = false;

            // Mamie name label
            var nameGO = new GameObject("MamieName");
            nameGO.transform.SetParent(bubbleContainer.transform, false);

            var nameRect = nameGO.AddComponent<RectTransform>();
            nameRect.anchorMin        = new Vector2(0f, 1f);
            nameRect.anchorMax        = new Vector2(1f, 1f);
            nameRect.pivot            = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0f, 4f);
            nameRect.sizeDelta        = new Vector2(0f, 24f);

            _mamieNameText = nameGO.AddComponent<Text>();
            _mamieNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _mamieNameText.fontSize = 20;
            _mamieNameText.fontStyle = FontStyle.Bold;
            _mamieNameText.alignment = TextAnchor.MiddleLeft;
            _mamieNameText.color = new Color(0.55f, 0.30f, 0.10f, 1f);
            _mamieNameText.raycastTarget = false;
            _mamieNameText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // Text content
            var textGO = new GameObject("BubbleText");
            textGO.transform.SetParent(bubbleContainer.transform, false);

            var textRect = textGO.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16f, 12f);
            textRect.offsetMax = new Vector2(-16f, -12f);

            _bubbleText = textGO.AddComponent<Text>();
            _bubbleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _bubbleText.fontSize = _fontSize;
            _bubbleText.fontStyle = FontStyle.Bold;
            _bubbleText.alignment = TextAnchor.MiddleLeft;
            _bubbleText.color = _textColor;
            _bubbleText.raycastTarget = false;
            _bubbleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _bubbleText.verticalOverflow = VerticalWrapMode.Overflow;

            var fitter = bubbleContainer.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Debug.Log("[MamieBubbleUI] Auto-created bubble UI elements");
        }
    }
}
