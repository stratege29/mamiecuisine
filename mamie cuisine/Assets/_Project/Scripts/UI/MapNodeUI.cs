using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Data;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Individual level node on the Cote d'Ivoire map.
    /// Shows locked/available/completed states with star display.
    ///
    /// Phase 1+2 improvements:
    ///   - TMPro for level number label
    ///   - Continuous bounce + glow pulse when current level
    ///   - Attention arrow yoyo bounce
    ///   - Tap punch feedback with color flash
    ///   - Unlock celebration sequence with staggered star pop-in
    ///   - Viewport culling via SetAnimationsActive()
    ///   - Tween ID hygiene: all loops use "map_node_{type}_{levelNumber}"
    /// </summary>
    public class MapNodeUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] private Button _nodeButton;
        [SerializeField] private TextMeshProUGUI _levelNumberText;
        [SerializeField] private Image _nodeIcon;
        [SerializeField] private Image[] _starImages = new Image[3];
        [SerializeField] private Image _lockIcon;
        [SerializeField] private GameObject _glowEffect;
        [SerializeField] private RectTransform _attentionArrow;

        [Header("Visual Settings — Cahier de Mamie")]
        [SerializeField] private Color _lockedColor = new Color(0.88f, 0.84f, 0.78f, 1f);
        [SerializeField] private Color _availableColor = new Color(1f, 0.98f, 0.94f, 1f);
        [SerializeField] private Color _completedColor = new Color(1f, 0.96f, 0.88f, 1f);
        [SerializeField] private Color _starActiveColor = new Color(0.95f, 0.75f, 0.15f, 1f);
        [SerializeField] private Color _starInactiveColor = new Color(0.78f, 0.73f, 0.65f, 1f);
        [SerializeField] private Color _tapFlashColor = new Color(0.95f, 0.75f, 0.15f, 1f);

        [Header("Current Level Scale")]
        [SerializeField] private float _currentLevelScale = 1.08f;
        [SerializeField] private float _scaleUpDuration = 0.4f;

        [Header("Animation Settings — Cahier")]
        [SerializeField] private float _bounceDuration = 0.9f;
        [SerializeField] private float _bounceScale = 1.04f;
        [SerializeField] private float _glowAlphaMin = 0.15f;
        [SerializeField] private float _glowAlphaMax = 0.55f;
        [SerializeField] private float _glowPulseDuration = 1.1f;
        [SerializeField] private float _arrowBounceDistance = 6f;
        [SerializeField] private float _arrowBounceDuration = 0.7f;
        [SerializeField] private float _tapPunchDuration = 0.25f;
        [SerializeField] private float _unlockSpinDuration = 0.5f;
        [SerializeField] private float _unlockScaleDuration = 0.35f;
        [SerializeField] private float _starPopStagger = 0.1f;

        [Header("Theme Sprites")]
        [SerializeField] private MapSpriteConfig _spriteConfig;
        [SerializeField] private Image _cardBackground;
        [SerializeField] private Image _badgeBackground;
        [SerializeField] private Image _photoFrame;
        [SerializeField] private Image _dishPhoto;
        [SerializeField] private Image _stampOverlay;
        [SerializeField] private Image _pathDotBelow;

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int _levelNumber;
        private string _dishName;
        private string _cityName;
        private bool _isUnlocked;
        private bool _isCompleted;
        private int _bestStars;
        private int _bestScore;
        private bool _isCurrentLevel;
        private Image _glowImage;

        // Tween ID constants — built at Configure() time so levelNumber is known.
        private string _tweenIdBounce;
        private string _tweenIdGlow;
        private string _tweenIdArrow;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (_nodeButton != null)
                _nodeButton.onClick.AddListener(OnNodeClicked);

            // Cache the Image on the glow GameObject so we can tween its alpha.
            if (_glowEffect != null)
                _glowImage = _glowEffect.GetComponent<Image>();

            ApplyThemeSprites();
        }

        private void OnDestroy()
        {
            if (_nodeButton != null)
                _nodeButton.onClick.RemoveListener(OnNodeClicked);

            KillAllLoopTweens();
        }

        #endregion

        #region Public API

        public void Configure(int levelNumber, string dishName, string cityName, Sprite dishSprite = null)
        {
            _levelNumber = levelNumber;
            _dishName = dishName;
            _cityName = cityName;

            // Build stable tween IDs now that levelNumber is set.
            _tweenIdBounce = $"map_node_bounce_{levelNumber}";
            _tweenIdGlow   = $"map_node_glow_{levelNumber}";
            _tweenIdArrow  = $"map_node_arrow_{levelNumber}";

            if (_levelNumberText != null)
                _levelNumberText.text = $"#{levelNumber}";

            // Set dish photo from the sprite passed by the caller
            if (_dishPhoto != null)
            {
                if (dishSprite != null)
                {
                    _dishPhoto.sprite = dishSprite;
                    _dishPhoto.color = Color.white;
                    _dishPhoto.gameObject.SetActive(true);
                }
                else
                {
                    _dishPhoto.gameObject.SetActive(false);
                }
            }

            if (_enableDebugLogs)
                Debug.Log($"[MapNodeUI] Configured node {levelNumber}: {dishName} ({cityName}), sprite={dishSprite != null}");
        }

        public void UpdateState(bool isUnlocked, int bestStars, int bestScore)
        {
            _isUnlocked = isUnlocked;
            _bestStars = bestStars;
            _bestScore = bestScore;
            _isCompleted = bestStars > 0;

            // Kill any live loops before changing visuals to avoid conflicts.
            KillAllLoopTweens();

            if (!isUnlocked)
                SetLockedVisuals();
            else if (_isCompleted)
                SetCompletedVisuals();
            else
                SetAvailableVisuals();

            UpdateStarDisplay();
            UpdatePathDot();

            // Re-apply current-level animations if we were already current.
            if (_isCurrentLevel && _isUnlocked)
                StartCurrentLevelAnimations();
        }

        public void SetAsCurrentLevel(bool isCurrent)
        {
            _isCurrentLevel = isCurrent;

            KillAllLoopTweens();
            DOTween.Kill($"map_node_scale_{_levelNumber}");

            if (_glowEffect != null)
                _glowEffect.SetActive(isCurrent && _isUnlocked);

            if (isCurrent && _isUnlocked)
            {
                // Scale up the entire node to stand out from previous levels
                transform.DOScale(Vector3.one * _currentLevelScale, _scaleUpDuration)
                    .SetEase(Ease.OutBack)
                    .SetId($"map_node_scale_{_levelNumber}");

                StartCurrentLevelAnimations();
            }
            else
            {
                transform.localScale = Vector3.one;
                ResetAnimatedTransforms();
            }
        }

        /// <summary>
        /// Plays a celebration sequence when this node transitions from locked to unlocked.
        /// stars is the star count just earned (0-3).
        /// </summary>
        public void PlayUnlockAnimation(int stars)
        {
            if (_nodeIcon == null) return;

            // Kill loops first — they will interfere with the sequence.
            KillAllLoopTweens();

            stars = Mathf.Clamp(stars, 0, 3);

            Sequence seq = DOTween.Sequence()
                                  .SetId($"map_node_unlock_{_levelNumber}");

            // 1. Full 360 spin on the icon.
            seq.Append(_nodeIcon.transform
                                .DORotate(new Vector3(0f, 0f, 360f), _unlockSpinDuration,
                                          RotateMode.FastBeyond360)
                                .SetEase(Ease.OutCubic));

            // 2. Scale up overshoot then settle back to 1.
            seq.Append(_nodeIcon.transform
                                .DOScale(Vector3.one * 1.3f, _unlockScaleDuration * 0.5f)
                                .SetEase(Ease.OutQuad));
            seq.Append(_nodeIcon.transform
                                .DOScale(Vector3.one, _unlockScaleDuration * 0.5f)
                                .SetEase(Ease.OutBack));

            // 3. Color flash to gold then back to normal node color.
            Color targetNodeColor = _isCompleted ? _completedColor : _availableColor;
            seq.Append(_nodeIcon.DOColor(new Color(1f, 0.84f, 0f, 1f), 0.12f));
            seq.Append(_nodeIcon.DOColor(targetNodeColor, 0.18f));

            // 4. Staggered star pop-in for earned stars only.
            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] == null) continue;
                if (i >= stars) break;

                Image star = _starImages[i];
                float delay = i * _starPopStagger;
                seq.InsertCallback(seq.Duration() + delay, () =>
                {
                    star.gameObject.SetActive(true);
                    if (_spriteConfig != null && _spriteConfig.starFilled != null)
                    {
                        star.sprite = _spriteConfig.starFilled;
                        star.color = Color.white;
                    }
                    else
                    {
                        star.color = _starActiveColor;
                    }
                    star.transform.localScale = Vector3.zero;
                    star.transform
                        .DOScale(Vector3.one, TweenPresets.DURATION_ELASTIC_OUT)
                        .SetEase(Ease.OutElastic)
                        .SetAutoKill(true);
                });
            }

            seq.SetAutoKill(true);

            if (_enableDebugLogs)
                Debug.Log($"[MapNodeUI] PlayUnlockAnimation on node {_levelNumber} with {stars} stars");
        }

        /// <summary>
        /// Pauses or resumes looping animations for viewport culling.
        /// Call with false when the node scrolls off-screen, true when it enters view.
        /// </summary>
        public void SetAnimationsActive(bool active)
        {
            if (!_isCurrentLevel) return;

            if (active)
            {
                // Resume by restarting the loops (DOTween loops cannot be un-paused
                // reliably after a targeted pause, so we restart them cleanly).
                KillAllLoopTweens();
                if (_isUnlocked)
                    StartCurrentLevelAnimations();
            }
            else
            {
                DOTween.Pause(_tweenIdBounce);
                DOTween.Pause(_tweenIdGlow);
                DOTween.Pause(_tweenIdArrow);
            }
        }

        #endregion

        #region Theme

        private void ApplyThemeSprites()
        {
            if (_spriteConfig == null) return;

            if (_cardBackground != null && _spriteConfig.nodeCardUnlocked != null)
                _cardBackground.sprite = _spriteConfig.nodeCardUnlocked;

            if (_badgeBackground != null && _spriteConfig.badgeLevelNumber != null)
                _badgeBackground.sprite = _spriteConfig.badgeLevelNumber;

            if (_photoFrame != null && _spriteConfig.nodePhotoMask != null)
                _photoFrame.sprite = _spriteConfig.nodePhotoMask;

            if (_glowImage != null && _spriteConfig.nodeCardCurrentGlow != null)
                _glowImage.sprite = _spriteConfig.nodeCardCurrentGlow;

            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] != null && _spriteConfig.starEmpty != null)
                    _starImages[i].sprite = _spriteConfig.starEmpty;
            }
        }

        #endregion

        #region Visual Updates

        private void SetLockedVisuals()
        {
            if (_lockIcon != null)       _lockIcon.gameObject.SetActive(true);
            if (_levelNumberText != null) _levelNumberText.gameObject.SetActive(false);
            if (_nodeIcon != null)        _nodeIcon.color = _lockedColor;
            if (_nodeButton != null)      _nodeButton.interactable = false;
            if (_glowEffect != null)      _glowEffect.SetActive(false);
            if (_stampOverlay != null)    _stampOverlay.gameObject.SetActive(false);
            if (_dishPhoto != null)       _dishPhoto.gameObject.SetActive(false);

            if (_cardBackground != null && _spriteConfig != null && _spriteConfig.nodeCardLocked != null)
                _cardBackground.sprite = _spriteConfig.nodeCardLocked;

            // Slight desaturation via reduced alpha on the card
            var cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0.65f;
        }

        private void SetAvailableVisuals()
        {
            if (_lockIcon != null)       _lockIcon.gameObject.SetActive(false);
            if (_levelNumberText != null) _levelNumberText.gameObject.SetActive(true);
            if (_nodeIcon != null)        _nodeIcon.color = _availableColor;
            if (_nodeButton != null)      _nodeButton.interactable = true;
            if (_stampOverlay != null)    _stampOverlay.gameObject.SetActive(false);
            if (_dishPhoto != null)
            {
                _dishPhoto.gameObject.SetActive(_dishPhoto.sprite != null);
                if (_dishPhoto.sprite != null) _dishPhoto.color = Color.white;
            }

            if (_cardBackground != null && _spriteConfig != null && _spriteConfig.nodeCardUnlocked != null)
                _cardBackground.sprite = _spriteConfig.nodeCardUnlocked;

            var cg = GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
        }

        private void SetCompletedVisuals()
        {
            if (_lockIcon != null)       _lockIcon.gameObject.SetActive(false);
            if (_levelNumberText != null) _levelNumberText.gameObject.SetActive(true);
            if (_nodeIcon != null)        _nodeIcon.color = _completedColor;
            if (_nodeButton != null)      _nodeButton.interactable = true;
            if (_dishPhoto != null)
            {
                _dishPhoto.gameObject.SetActive(_dishPhoto.sprite != null);
                if (_dishPhoto.sprite != null) _dishPhoto.color = Color.white;
            }

            if (_cardBackground != null && _spriteConfig != null && _spriteConfig.nodeCardUnlocked != null)
                _cardBackground.sprite = _spriteConfig.nodeCardUnlocked;

            // Show stamp overlay: gold for 3 stars, green check otherwise
            if (_stampOverlay != null && _spriteConfig != null)
            {
                _stampOverlay.gameObject.SetActive(true);
                _stampOverlay.sprite = (_bestStars >= 3 && _spriteConfig.stampGold != null)
                    ? _spriteConfig.stampGold
                    : _spriteConfig.stampCheck;
            }

            var cg = GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
        }

        private void UpdateStarDisplay()
        {
            if (_starImages == null) return;

            bool hasSprites = _spriteConfig != null
                && _spriteConfig.starFilled != null
                && _spriteConfig.starEmpty != null;

            for (int i = 0; i < _starImages.Length; i++)
            {
                if (_starImages[i] == null) continue;

                if (!_isUnlocked || !_isCompleted)
                {
                    _starImages[i].gameObject.SetActive(false);
                }
                else
                {
                    _starImages[i].gameObject.SetActive(true);
                    bool earned = i < _bestStars;

                    if (hasSprites)
                    {
                        _starImages[i].sprite = earned ? _spriteConfig.starFilled : _spriteConfig.starEmpty;
                        _starImages[i].color = Color.white;
                    }
                    else
                    {
                        _starImages[i].color = earned ? _starActiveColor : _starInactiveColor;
                    }
                }
            }
        }

        private void UpdatePathDot()
        {
            if (_pathDotBelow == null || _spriteConfig == null) return;

            if (_isCompleted && _spriteConfig.pathDotDone != null)
            {
                _pathDotBelow.sprite = _spriteConfig.pathDotDone;
                _pathDotBelow.color = Color.white;
            }
            else if (_spriteConfig.pathDot != null)
            {
                _pathDotBelow.sprite = _spriteConfig.pathDot;
                _pathDotBelow.color = Color.white;
            }
        }

        #endregion

        #region Animations

        private void StartCurrentLevelAnimations()
        {
            StartBouncePulse();
            StartGlowPulse();
            StartArrowBounce();
        }

        private void StartBouncePulse()
        {
            if (_nodeIcon == null) return;

            _nodeIcon.transform.DOKill();
            _nodeIcon.transform.localScale = Vector3.one;
            _nodeIcon.transform
                     .DOScale(Vector3.one * _bounceScale, _bounceDuration)
                     .SetEase(Ease.InOutSine)
                     .SetLoops(-1, LoopType.Yoyo)
                     .SetAutoKill(false)
                     .SetId(_tweenIdBounce);
        }

        private void StartGlowPulse()
        {
            if (_glowImage == null) return;

            DOTween.Kill(_tweenIdGlow);
            Color c = _glowImage.color;
            _glowImage.color = new Color(c.r, c.g, c.b, _glowAlphaMin);
            DOTween.To(() => _glowImage.color.a,
                       a =>
                       {
                           Color col = _glowImage.color;
                           _glowImage.color = new Color(col.r, col.g, col.b, a);
                       },
                       _glowAlphaMax, _glowPulseDuration)
                   .SetEase(Ease.InOutSine)
                   .SetLoops(-1, LoopType.Yoyo)
                   .SetAutoKill(false)
                   .SetId(_tweenIdGlow);
        }

        private void StartArrowBounce()
        {
            if (_attentionArrow == null) return;

            DOTween.Kill(_tweenIdArrow);
            Vector2 origin = _attentionArrow.anchoredPosition;
            _attentionArrow
                .DOAnchorPosY(origin.y + _arrowBounceDistance, _arrowBounceDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetAutoKill(false)
                .SetId(_tweenIdArrow);
        }

        private void KillAllLoopTweens()
        {
            if (_tweenIdBounce != null) DOTween.Kill(_tweenIdBounce);
            if (_tweenIdGlow   != null) DOTween.Kill(_tweenIdGlow);
            if (_tweenIdArrow  != null) DOTween.Kill(_tweenIdArrow);
            DOTween.Kill($"map_node_scale_{_levelNumber}");
        }

        private void ResetAnimatedTransforms()
        {
            if (_nodeIcon != null)
                _nodeIcon.transform.localScale = Vector3.one;

            if (_attentionArrow != null)
            {
                // Reset Y only — preserve X position set in the prefab.
                Vector2 pos = _attentionArrow.anchoredPosition;
                _attentionArrow.anchoredPosition = new Vector2(pos.x, pos.y);
            }

            if (_glowImage != null)
            {
                Color c = _glowImage.color;
                _glowImage.color = new Color(c.r, c.g, c.b, 1f);
            }
        }

        #endregion

        #region Event Handlers

        private void OnNodeClicked()
        {
            if (!_isUnlocked) return;

            // Punch scale on icon.
            if (_nodeIcon != null)
            {
                _nodeIcon.transform.DOKill();
                _nodeIcon.transform
                         .DOPunchScale(Vector3.one * 0.18f, _tapPunchDuration, 2, 0.5f)
                         .SetAutoKill(true)
                         .OnComplete(() =>
                         {
                             // Restart bounce loop if this is still the current node.
                             if (_isCurrentLevel)
                                 StartBouncePulse();
                         });

                // Color flash: tap flash color then back to current node color.
                Color restoreColor = _isCompleted ? _completedColor : _availableColor;
                _nodeIcon.DOKill();
                _nodeIcon.DOColor(_tapFlashColor, _tapPunchDuration * 0.25f)
                         .SetAutoKill(true)
                         .OnComplete(() =>
                             _nodeIcon.DOColor(restoreColor, _tapPunchDuration * 0.25f)
                                      .SetAutoKill(true));
            }

            if (_enableDebugLogs)
                Debug.Log($"[MapNodeUI] Level {_levelNumber} clicked: {_dishName} ({_cityName})");

            GameEvents.Publish(new GameEvents.MapLevelSelectedEvent
            {
                LevelNumber = _levelNumber,
                DishName    = _dishName,
                CityName    = _cityName,
                BestStars   = _bestStars,
                BestScore   = _bestScore
            });
        }

        #endregion
    }
}
