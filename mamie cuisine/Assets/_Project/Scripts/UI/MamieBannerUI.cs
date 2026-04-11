using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Data;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Banner shown at top of screen during Mamie challenge.
    /// Displays Mamie portrait + constraint text.
    /// Auto-hides after MAMIE_BANNER_DURATION seconds with slide-in and fade-out animations.
    ///
    /// Usage:
    ///   ShowBanner(mamieData, "Vite Vite !");
    ///   HideBanner(); // Force hide immediately
    /// </summary>
    public class MamieBannerUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] [Tooltip("Root banner panel")]
        private GameObject _bannerPanel;

        [SerializeField] [Tooltip("Mamie portrait image")]
        private Image _portraitImage;

        [SerializeField] [Tooltip("Mini animated face (optional, fallback to portrait)")]
        private MamieFaceController _faceController;

        [SerializeField] [Tooltip("Constraint text (e.g. 'Sans Maggi !')")]
        private TextMeshProUGUI _constraintText;

        [SerializeField] [Tooltip("Mamie name text")]
        private TextMeshProUGUI _mamieNameText;

        [SerializeField] [Tooltip("Canvas group for fade effects")]
        private CanvasGroup _canvasGroup;

        [Header("Animation")]
        [SerializeField] [Tooltip("Slide-in animation duration (seconds)")]
        private float _slideInDuration = 0.3f;

        [SerializeField] [Tooltip("Display duration before fade-out (seconds)")]
        private float _displayDuration = 3f; // MAMIE_BANNER_DURATION

        [SerializeField] [Tooltip("Fade-out animation duration (seconds)")]
        private float _fadeOutDuration = 0.5f;

        [SerializeField] [Tooltip("Slide-in offset (pixels from top)")]
        private float _slideInOffset = -100f;

        [Header("Constraint Bubble")]
        [SerializeField] [Tooltip("Speech bubble background behind constraint text")]
        private Image _constraintBubble;

        [SerializeField] [Tooltip("Mamie name badge background")]
        private Image _nameBadge;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private RectTransform _bannerRectTransform;
        private Coroutine _bannerSequenceCoroutine;
        private Vector2 _originalPosition;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Cache rect transform
            if (_bannerPanel != null)
            {
                _bannerRectTransform = _bannerPanel.GetComponent<RectTransform>();
                if (_bannerRectTransform != null)
                {
                    _originalPosition = _bannerRectTransform.anchoredPosition;
                }
            }

            // Hide by default
            if (_bannerPanel != null)
            {
                _bannerPanel.SetActive(false);
            }

            // Initialize canvas group
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
            }

            // Use constant if not overridden
            if (_displayDuration == 3f)
            {
                _displayDuration = GameConstants.MAMIE_BANNER_DURATION;
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Show the banner with Mamie info and constraint.
        /// Automatically hides after _displayDuration seconds.
        /// </summary>
        /// <param name="mamie">SO_MamieData with portrait and name</param>
        /// <param name="constraintName">Short constraint text (e.g., "Sans Maggi !")</param>
        public void ShowBanner(SO_MamieData mamie, string constraintName)
        {
            if (mamie == null)
            {
                Debug.LogError("[MamieBannerUI] ShowBanner called with null SO_MamieData.");
                return;
            }

            // Check if we should use face controller or static portrait
            if (mamie.faceParts != null && _faceController != null)
            {
                // Use animated face controller
                _faceController.Setup(mamie.faceParts);
                _faceController.Show();
                _faceController.SetExpression(MamieExpression.Anger); // Banners show during challenge constraints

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

            // Set constraint text
            if (_constraintText != null)
            {
                _constraintText.text = constraintName;
            }

            // Set Mamie name
            if (_mamieNameText != null)
            {
                _mamieNameText.text = mamie.mamieName;
            }

            // Stop any existing sequence
            if (_bannerSequenceCoroutine != null)
            {
                StopCoroutine(_bannerSequenceCoroutine);
            }

            // Start banner sequence
            _bannerSequenceCoroutine = StartCoroutine(BannerSequence());

            if (_enableDebugLogs)
            {
                Debug.Log($"[MamieBannerUI] Showing banner for {mamie.mamieName}: {constraintName}");
            }
        }

        /// <summary>
        /// SendMessage-compatible wrapper for ShowBanner.
        /// Unity SendMessage only supports 0 or 1 parameter methods.
        /// </summary>
        public void ShowBanner(object[] args)
        {
            if (args == null || args.Length < 2) { Debug.LogError("[MamieBannerUI] ShowBanner: invalid args"); return; }
            ShowBanner(args[0] as SO_MamieData, args[1] as string);
        }

        /// <summary>
        /// Force hide the banner immediately.
        /// </summary>
        public void HideBanner()
        {
            // Stop sequence if running
            if (_bannerSequenceCoroutine != null)
            {
                StopCoroutine(_bannerSequenceCoroutine);
                _bannerSequenceCoroutine = null;
            }

            // Hide face controller
            _faceController?.Hide();

            // Hide panel
            if (_bannerPanel != null)
            {
                _bannerPanel.SetActive(false);
            }

            // Reset alpha
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
            }

            // Reset position
            if (_bannerRectTransform != null)
            {
                _bannerRectTransform.anchoredPosition = _originalPosition;
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MamieBannerUI] Banner hidden.");
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Banner animation sequence: slide down + fade in -> display -> slide up + fade out.
        /// Sprint 12 polish: refined ease-out-back for slide-in, smooth ease-in for slide-out.
        /// </summary>
        private IEnumerator BannerSequence()
        {
            // Reset state
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }

            // Show panel
            if (_bannerPanel != null)
            {
                _bannerPanel.SetActive(true);
            }

            // PHASE 1: Slide down + fade in (from top)
            if (_bannerRectTransform != null)
            {
                Vector2 startPosition = _originalPosition + new Vector2(0, -_slideInOffset);
                _bannerRectTransform.anchoredPosition = startPosition;

                float elapsed = 0f;
                while (elapsed < _slideInDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / _slideInDuration);

                    // Ease out back (slight overshoot for playful feel)
                    float c1 = 1.70158f;
                    float c3 = c1 + 1f;
                    float eased = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

                    _bannerRectTransform.anchoredPosition = Vector2.Lerp(startPosition, _originalPosition, eased);

                    // Fade in simultaneously
                    if (_canvasGroup != null)
                    {
                        _canvasGroup.alpha = Mathf.Clamp01(t * 2f); // Fade in faster than slide
                    }

                    yield return null;
                }

                _bannerRectTransform.anchoredPosition = _originalPosition;
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
            }

            // PHASE 2: Display for _displayDuration
            yield return new WaitForSeconds(_displayDuration);

            // PHASE 3: Slide up + fade out
            if (_bannerRectTransform != null && _canvasGroup != null)
            {
                Vector2 endPosition = _originalPosition + new Vector2(0, -_slideInOffset);
                float elapsed = 0f;

                while (elapsed < _fadeOutDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / _fadeOutDuration);

                    // Ease in quad for smooth exit
                    float eased = t * t;

                    _bannerRectTransform.anchoredPosition = Vector2.Lerp(_originalPosition, endPosition, eased);
                    _canvasGroup.alpha = 1f - eased;

                    yield return null;
                }

                _canvasGroup.alpha = 0f;
            }
            else if (_canvasGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < _fadeOutDuration)
                {
                    elapsed += Time.deltaTime;
                    _canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / _fadeOutDuration);
                    yield return null;
                }
                _canvasGroup.alpha = 0f;
            }

            // Hide panel
            if (_bannerPanel != null)
            {
                _bannerPanel.SetActive(false);
            }

            // Reset for next time
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
            }

            if (_bannerRectTransform != null)
            {
                _bannerRectTransform.anchoredPosition = _originalPosition;
            }

            _bannerSequenceCoroutine = null;

            if (_enableDebugLogs)
            {
                Debug.Log("[MamieBannerUI] Banner sequence complete.");
            }
        }

        #endregion
    }
}
