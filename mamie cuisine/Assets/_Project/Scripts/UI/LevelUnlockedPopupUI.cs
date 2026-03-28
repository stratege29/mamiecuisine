using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Festive popup displayed when a new level is unlocked.
    /// Shows the dish name, city name, and optional dish icon with a DOTween-driven
    /// celebration sequence.
    ///
    /// Hierarchy expected:
    ///   LevelUnlockedPopupUI (this MonoBehaviour, root GO)
    ///   |- BackdropCG          (full-screen dark overlay, CanvasGroup)
    ///   |- Panel               (RectTransform = _panelTransform)
    ///       |- TitleText       (TextMeshProUGUI = _titleText)
    ///       |- DishIcon        (Image = _dishIconPlaceholder,  RectTransform = _dishIconRT)
    ///       |- DishNameText    (TextMeshProUGUI = _dishNameText,  CanvasGroup for fade)
    ///       |- CityNameText    (TextMeshProUGUI = _cityNameText)
    ///       |- Stars[]         (Image[] = _celebrationStars)
    ///       |- ContinueButton  (Button = _continueButton,  RectTransform = _continueButtonRT)
    /// </summary>
    public class LevelUnlockedPopupUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI Elements")]
        [SerializeField] [Tooltip("Title text (e.g., 'Nouveau niveau déverrouillé!')")]
        private TextMeshProUGUI _titleText;

        [SerializeField] [Tooltip("Dish name text (e.g., 'Alloco')")]
        private TextMeshProUGUI _dishNameText;

        [SerializeField] [Tooltip("City name text (e.g., 'Abidjan')")]
        private TextMeshProUGUI _cityNameText;

        [SerializeField] [Tooltip("Dish icon placeholder image")]
        private Image _dishIconPlaceholder;

        [Header("Animation Targets")]
        [SerializeField] [Tooltip("Panel RectTransform to scale-pop on show")]
        private RectTransform _panelTransform;

        [SerializeField] [Tooltip("RectTransform of the dish icon for scale + rotation animation")]
        private RectTransform _dishIconRT;

        [SerializeField] [Tooltip("RectTransform of the continue button for slide-up animation")]
        private RectTransform _continueButtonRT;

        [SerializeField] [Tooltip("Full-screen semi-transparent backdrop CanvasGroup")]
        private CanvasGroup _backdropCG;

        [SerializeField] [Tooltip("CanvasGroup on the dish name text for fade-in")]
        private CanvasGroup _dishNameCG;

        [SerializeField] [Tooltip("Array of celebration star images, stagger-animated on reveal")]
        private Image[] _celebrationStars;

        [Header("Button")]
        [SerializeField] [Tooltip("Continue button to dismiss the popup")]
        private Button _continueButton;

        [Header("Animation Timing")]
        [SerializeField] [Tooltip("Duration for backdrop fade-in")]
        private float _backdropFadeDuration = 0.2f;

        [SerializeField] [Tooltip("Duration for panel scale pop-in")]
        private float _panelPopDuration = 0.35f;

        [SerializeField] [Tooltip("Duration for dish icon scale + rotation")]
        private float _dishIconDuration = 0.5f;

        [SerializeField] [Tooltip("Duration for dish name fade + slide")]
        private float _dishNameFadeDuration = 0.25f;

        [SerializeField] [Tooltip("Duration for each star pop")]
        private float _starPopDuration = 0.35f;

        [SerializeField] [Tooltip("Stagger delay between consecutive star pops")]
        private float _starStaggerDelay = 0.12f;

        [SerializeField] [Tooltip("Duration for continue button slide-up")]
        private float _continueButtonSlideDuration = 0.3f;

        [SerializeField] [Tooltip("Slide offset (px) for the continue button entrance")]
        private float _continueButtonSlideOffset = 80f;

        [SerializeField] [Tooltip("Slide offset (px) for the dish name entrance")]
        private float _dishNameSlideOffset = 24f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging for this component")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        // Gold color used for star flash target.
        private static readonly Color _goldColor = new Color(1f, 0.843f, 0f, 1f);  // #FFD700

        // Cached anchored position of the continue button for slide animation.
        private Vector2 _continueButtonAnchoredPosCache;
        private Vector2 _dishNameAnchoredPosCache;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_continueButton != null)
            {
                _continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (_titleText != null && string.IsNullOrEmpty(_titleText.text))
            {
                _titleText.text = "Nouveau niveau déverrouillé!";
            }

            // Cache baseline positions before any animation modifies them.
            if (_continueButtonRT != null)
            {
                _continueButtonAnchoredPosCache = _continueButtonRT.anchoredPosition;
            }

            if (_dishNameText != null)
            {
                _dishNameAnchoredPosCache = ((RectTransform)_dishNameText.transform).anchoredPosition;
            }

            // Stars start hidden; we scale them in during the sequence.
            if (_celebrationStars != null)
            {
                foreach (var star in _celebrationStars)
                {
                    if (star != null)
                    {
                        star.transform.localScale = Vector3.zero;
                        star.gameObject.SetActive(true); // keep active, driven by scale
                    }
                }
            }

            // Popup is hidden until an event arrives.
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.LevelUnlockedEvent>(OnLevelUnlocked);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.LevelUnlockedEvent>(OnLevelUnlocked);
        }

        private void OnDestroy()
        {
            if (_continueButton != null)
            {
                _continueButton.onClick.RemoveListener(OnContinueClicked);
            }
        }

        #endregion

        #region Event Handlers

        private void OnLevelUnlocked(GameEvents.LevelUnlockedEvent evt)
        {
            Show(evt.DishName, evt.CityName, evt.LevelNumber);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Shows the level unlocked popup and plays the full DOTween celebration sequence.
        /// </summary>
        /// <param name="dishName">Name of the dish unlocked.</param>
        /// <param name="cityName">Name of the city.</param>
        /// <param name="levelNumber">Level number unlocked.</param>
        public void Show(string dishName, string cityName, int levelNumber)
        {
            if (_dishNameText != null) _dishNameText.text = dishName;
            if (_cityNameText != null) _cityNameText.text = cityName;

            // Kill any in-flight sequence before starting fresh.
            DOTween.Kill("unlock_popup");

            // Reset visual state so the sequence always starts clean.
            ResetVisualState();

            gameObject.SetActive(true);

            BuildCelebrationSequence();

            if (_enableDebugLogs)
            {
                Debug.Log($"[LevelUnlockedPopupUI] Showing popup – Level {levelNumber}: {dishName} ({cityName})");
            }
        }

        /// <summary>
        /// Hides the popup with a brief collapse animation then deactivates the GameObject.
        /// </summary>
        public void Hide()
        {
            DOTween.Kill("unlock_popup");

            Sequence hideSeq = DOTween.Sequence();

            if (_panelTransform != null)
            {
                hideSeq.Join(_panelTransform.DOScale(0.9f, 0.15f).SetEase(Ease.InBack));
            }

            if (_backdropCG != null)
            {
                hideSeq.Join(_backdropCG.DOFade(0f, 0.18f).SetEase(Ease.Linear));
            }

            hideSeq.OnComplete(() => gameObject.SetActive(false));

            if (_enableDebugLogs)
            {
                Debug.Log("[LevelUnlockedPopupUI] Popup hiding");
            }
        }

        #endregion

        #region Button Handlers

        private void OnContinueClicked()
        {
            if (_enableDebugLogs)
            {
                Debug.Log("[LevelUnlockedPopupUI] Continue button clicked");
            }

            Hide();
        }

        #endregion

        #region Animation

        /// <summary>
        /// Resets all animated elements to their pre-show visual state so that
        /// calling Show() a second time produces an identical result.
        /// </summary>
        private void ResetVisualState()
        {
            if (_backdropCG != null)
            {
                _backdropCG.alpha = 0f;
            }

            if (_panelTransform != null)
            {
                _panelTransform.localScale = Vector3.zero;
            }

            if (_dishIconRT != null)
            {
                _dishIconRT.localScale = Vector3.zero;
                _dishIconRT.localEulerAngles = new Vector3(0f, 0f, -15f);
            }

            if (_dishNameCG != null)
            {
                _dishNameCG.alpha = 0f;
            }

            if (_dishNameText != null)
            {
                RectTransform rt = (RectTransform)_dishNameText.transform;
                rt.anchoredPosition = _dishNameAnchoredPosCache - new Vector2(0f, _dishNameSlideOffset);
            }

            if (_continueButtonRT != null)
            {
                _continueButtonRT.anchoredPosition = _continueButtonAnchoredPosCache
                    - new Vector2(0f, _continueButtonSlideOffset);
            }

            if (_celebrationStars != null)
            {
                foreach (var star in _celebrationStars)
                {
                    if (star != null)
                    {
                        star.transform.localScale = Vector3.zero;
                        star.color = _goldColor;
                    }
                }
            }
        }

        /// <summary>
        /// Builds and plays the full DOTween celebration Sequence with id "unlock_popup".
        ///
        /// Timeline (approximate):
        ///   t=0.00  Backdrop fades in to 0.7 alpha            (0.20s)
        ///   t=0.00  Panel pops in scale 0->1 OutBack overshoot (0.35s)
        ///   t=0.20  Dish icon scales 0->1 OutElastic           (0.50s)
        ///   t=0.20  Dish icon rotates -15->0 deg OutBack       (0.35s)
        ///   t=0.20  Haptic Medium callback
        ///   t=0.35  Dish name fades in + slides up             (0.25s)
        ///   t=0.50  Stars stagger in 0->1 OutElastic + white->gold flash
        ///   t=0.70  Continue button slides up OutBack          (0.30s)
        /// </summary>
        private void BuildCelebrationSequence()
        {
            Sequence seq = DOTween.Sequence().SetId("unlock_popup");

            // --- a) Backdrop fade in ---
            if (_backdropCG != null)
            {
                seq.Insert(0f, _backdropCG.DOFade(0.7f, _backdropFadeDuration).SetEase(Ease.Linear));
            }

            // --- b) Panel pop-in ---
            if (_panelTransform != null)
            {
                seq.Insert(0f, _panelTransform
                    .DOScale(1f, _panelPopDuration)
                    .SetEase(Ease.OutBack, 2.2f));
            }

            // --- c) Dish icon scale ---
            if (_dishIconRT != null)
            {
                seq.Insert(0.2f, _dishIconRT
                    .DOScale(1f, _dishIconDuration)
                    .SetEase(Ease.OutElastic));
            }

            // --- d) Dish icon rotation ---
            if (_dishIconRT != null)
            {
                seq.Insert(0.2f, _dishIconRT
                    .DOLocalRotate(Vector3.zero, _dishIconDuration * 0.7f)
                    .SetEase(Ease.OutBack));
            }

            // --- i) Haptic at t=0.2s ---
            seq.InsertCallback(0.2f, () => HapticManager.Medium());

            // --- e) Dish name fade + slide up ---
            if (_dishNameCG != null)
            {
                seq.Insert(0.35f, _dishNameCG
                    .DOFade(1f, _dishNameFadeDuration)
                    .SetEase(Ease.Linear));
            }

            if (_dishNameText != null)
            {
                RectTransform dishNameRT = (RectTransform)_dishNameText.transform;
                seq.Insert(0.35f, dishNameRT
                    .DOAnchorPos(_dishNameAnchoredPosCache, _dishNameFadeDuration)
                    .SetEase(Ease.OutBack));
            }

            // --- f+g) Stars stagger pop with white -> gold color flash ---
            if (_celebrationStars != null)
            {
                for (int i = 0; i < _celebrationStars.Length; i++)
                {
                    Image star = _celebrationStars[i];
                    if (star == null) continue;

                    float starT = 0.5f + i * _starStaggerDelay;

                    // Scale 0 -> 1 with elastic bounce.
                    seq.Insert(starT, star.transform
                        .DOScale(1f, _starPopDuration)
                        .SetEase(Ease.OutElastic));

                    // Color flash: white on reveal, then settle to gold.
                    seq.Insert(starT, star
                        .DOColor(Color.white, 0f));                          // instant white at reveal
                    seq.Insert(starT + 0.05f, star
                        .DOColor(_goldColor, _starPopDuration * 0.6f)
                        .SetEase(Ease.OutCubic));
                }
            }

            // --- h) Continue button slides up ---
            if (_continueButtonRT != null)
            {
                seq.Insert(0.7f, _continueButtonRT
                    .DOAnchorPos(_continueButtonAnchoredPosCache, _continueButtonSlideDuration)
                    .SetEase(Ease.OutBack));
            }
        }

        #endregion
    }
}
