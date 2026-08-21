using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Utils;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Visual representation of the fire gauge as a vertical bar on the left side of the screen.
    /// 5 colored zones from bottom to top:
    ///   - Cold  (0-20%):   Dark Blue  - DANGER, score multiplier x0
    ///   - Tepid (20-33%):  Light Blue  - x0.5
    ///   - Ok    (33-50%):  Yellow      - x1
    ///   - Good  (50-66%):  Orange      - x2
    ///   - Hot   (66-100%): Red/Fire    - x3, BONUS
    ///
    /// The bar fills from bottom to top based on FireGaugeManager's current value.
    /// Displays a flashing danger overlay when in the Cold zone.
    /// Shows the current score multiplier and percentage next to the bar.
    ///
    /// Sprint 10: Zone transition labels ("CHAUD!", "TIEDE...", "DANGER!") appear
    /// briefly when the fire moves between zones.
    ///
    /// Subscribes to <see cref="GameEvents.FireGaugeChangedEvent"/> and
    /// <see cref="GameEvents.FireZoneLabelEvent"/> for reactive updates.
    /// </summary>
    public class FireGaugeUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Bar Components")]
        [SerializeField] private Image _fillImage;
        [SerializeField] private Image _backgroundImage;
        [SerializeField] private Image _dangerOverlay;

        [Header("Drain Trail")]
        [SerializeField] [Tooltip("Secondary fill image behind the main bar that shows where the fire was (drain ghost)")]
        private Image _drainTrailImage;
        [SerializeField] private Color _drainTrailColor = new Color(1f, 0.4f, 0.1f, 0.6f);
        [SerializeField] [Tooltip("How fast the trail catches up to the actual fill (lower = slower trail)")]
        private float _drainTrailSpeed = 0.6f;
        [SerializeField] [Tooltip("Delay before trail starts catching up (seconds)")]
        private float _drainTrailDelay = 0.6f;

        [Header("Zone Markers")]
        [SerializeField] private RectTransform _coldMarker;
        [SerializeField] private RectTransform _tepidMarker;
        [SerializeField] private RectTransform _okMarker;
        [SerializeField] private RectTransform _goodMarker;

        [Header("Labels")]
        [SerializeField] private TextMeshProUGUI _multiplierText;
        [SerializeField] private TextMeshProUGUI _percentText;

        [Header("Sprint 10: Zone Transition Label")]
        [SerializeField] private TextMeshProUGUI _zoneLabelText;
        [SerializeField] private float _zoneLabelDuration = 1.5f;
        [SerializeField] private Color _zoneLabelDangerColor = new Color(1f, 0.2f, 0.1f);
        [SerializeField] private Color _zoneLabelNormalColor = new Color(1f, 0.85f, 0.2f);

        [Header("Colors")]
        [SerializeField] private Color _coldColor = new Color(0.2f, 0.3f, 0.8f);
        [SerializeField] private Color _tepidColor = new Color(0.4f, 0.7f, 0.9f);
        [SerializeField] private Color _okColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] private Color _goodColor = new Color(1f, 0.5f, 0.1f);
        [SerializeField] private Color _hotColor = new Color(0.9f, 0.2f, 0.1f);

        [Header("Animation")]
        [SerializeField] private float _fillSpeed = 2f;
        [SerializeField] private float _dangerFlashSpeed = 3f;

        [Header("Drain Pulse")]
        [SerializeField] [Tooltip("Pulse the bar width when fire is actively draining")]
        private float _drainPulseStrength = 0.06f;
        [SerializeField] private float _drainPulseSpeed = 3f;

        [Header("Flame & Marmite")]
        [SerializeField] [Tooltip("Flame sprite that sits at the top of the fill bar")]
        private Image _flameSprite;

        [SerializeField] [Tooltip("Marmite image that rides above the flames")]
        private Image _marmiteImage;

        [SerializeField] [Tooltip("Parent RectTransform containing flames + marmite, moves with fill")]
        private RectTransform _marmiteGroup;

        [SerializeField] [Tooltip("The bar area RectTransform used to calculate marmite Y range")]
        private RectTransform _barAreaRect;

        [SerializeField] [Tooltip("Speed of flame sway oscillation")]
        private float _flameSwaySpeed = 3f;

        [SerializeField] [Tooltip("Amount of Y-axis sway in pixels")]
        private float _flameSwayAmount = 3f;

        [Header("Sprint 14: Ember Particles")]
        [SerializeField] [Tooltip("Optional particle system for ember/spark effect")]
        private ParticleSystem _emberParticles;

        [Header("Phase 1 UI/UX: DOTween Enhancements")]
        [SerializeField] [Tooltip("Image overlay for hot-zone glow pulse")]
        private Image _glowOverlay;
        [SerializeField] private float _glowPulsePeriod = 0.7f;
        [SerializeField] private float _glowMaxAlpha    = 0.5f;
        [SerializeField] private float _hotThreshold    = 0.80f;
        [SerializeField] private float _dangerThreshold = 0.20f;
        [SerializeField] private float _shakeInterval   = 2.5f;
        [SerializeField] private float _shakeStrength   = 8f;

        #endregion

        #region Private State

        private float _targetFillAmount;
        private float _currentFillAmount;
        private Color _targetBarColor;
        private bool _isDangerFlashing;
        private RectTransform _fillRect;

        // Drain trail state
        private float _drainTrailFillAmount;
        private float _drainTrailDelayTimer;
        private float _previousTargetFill;

        // Drain pulse state
        private bool _isDraining;
        private Vector3 _fillImageBaseScale = Vector3.one;

        // Sprint 10: Zone label animation
        private float _zoneLabelTimer;

        // Sprint 11: Flame animation
        private Vector3 _flameBasePos;

        // Marmite reparenting: cached bottom Y of BarArea relative to panel root
        private float _barAreaBottomOffset;

        // Phase 1 UI/UX: DOTween state
        private Tween _glowTween;
        private bool _isHotGlowing;
        private bool _isDangerShaking;
        private float _nextShakeTime;
        private RectTransform _rectTransform;

        #endregion

        #region Public Properties

        /// <summary>
        /// Exposes the marmite RectTransform so other systems (e.g. RecipeDishToMarmiteFX)
        /// can target it for fly-in animations.
        /// </summary>
        public RectTransform MarmiteTarget => _marmiteImage != null ? _marmiteImage.rectTransform : null;

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            _rectTransform = GetComponent<RectTransform>();

            GameEvents.Subscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Subscribe<GameEvents.FireZoneLabelEvent>(OnFireZoneLabel);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);

            if (_dangerOverlay != null)
                _dangerOverlay.gameObject.SetActive(false);

            if (_glowOverlay != null)
            {
                Color c = _glowOverlay.color; c.a = 0f;
                _glowOverlay.color = c;
            }

            if (_zoneLabelText != null)
                _zoneLabelText.gameObject.SetActive(false);

            // Fix marmite visibility: reparent MarmiteGroup from BarArea to the
            // panel root (FireGaugeUI transform) so it renders ABOVE the Frame,
            // FillBar, DrainTrail, and all overlays. Position is recalculated in
            // Update() using _barAreaRect as reference.
            if (_marmiteGroup != null)
            {
                // Cache bar area bottom offset before reparenting
                if (_barAreaRect != null)
                    _barAreaBottomOffset = _barAreaRect.anchoredPosition.y
                        + _barAreaRect.rect.yMin;

                _marmiteGroup.SetParent(transform, false);
                _marmiteGroup.anchorMin = new Vector2(0.5f, 0f);
                _marmiteGroup.anchorMax = new Vector2(0.5f, 0f);
                _marmiteGroup.SetAsLastSibling();

                // Clean up any stale Canvas override from previous version
                var staleCanvas = _marmiteGroup.GetComponent<Canvas>();
                if (staleCanvas != null) Destroy(staleCanvas);
                var staleRaycaster = _marmiteGroup.GetComponent<UnityEngine.UI.GraphicRaycaster>();
                if (staleRaycaster != null) Destroy(staleRaycaster);
            }

            // Cache flame base position
            if (_flameSprite != null)
            {
                _flameBasePos = _flameSprite.rectTransform.localPosition;
            }

            // Initialize drain trail
            if (_drainTrailImage != null)
            {
                _drainTrailImage.color = _drainTrailColor;
                _drainTrailFillAmount = 0f;
                // Anchor-based resizing: start collapsed
                RectTransform trailRect = _drainTrailImage.rectTransform;
                Vector2 tMax = trailRect.anchorMax;
                tMax.y = 0f;
                trailRect.anchorMax = tMax;
            }

            // Cache fill RectTransform for anchor-based resizing
            if (_fillImage != null)
            {
                _fillRect = _fillImage.rectTransform;
                _fillImageBaseScale = _fillRect.localScale;
            }

            // Set initial display
            if (_multiplierText != null)
                _multiplierText.text = "x1";
            if (_percentText != null)
                _percentText.text = "0%";
            if (_fillImage != null)
            {
                _targetBarColor = _okColor;
                _fillImage.color = _okColor;
            }
        }

        private void Update()
        {
            // Smooth bar fill animation — use MoveTowards for linear, visible drain
            float maxDelta = Time.deltaTime * _fillSpeed * 0.15f;
            _currentFillAmount = Mathf.MoveTowards(_currentFillAmount, _targetFillAmount, maxDelta);

            // Resize bar via anchorMax.y so the bar physically shrinks (bottom-up)
            if (_fillRect != null)
            {
                Vector2 aMax = _fillRect.anchorMax;
                aMax.y = Mathf.Clamp01(_currentFillAmount);
                _fillRect.anchorMax = aMax;
            }

            if (_fillImage != null)
            {
                _fillImage.color = Color.Lerp(_fillImage.color, _targetBarColor, Time.deltaTime * _fillSpeed);
            }

            // Drain trail: ghost bar that lags behind when fire drops
            if (_drainTrailImage != null)
            {
                RectTransform trailRect = _drainTrailImage.rectTransform;
                if (_drainTrailFillAmount > _currentFillAmount + 0.005f)
                {
                    // Trail is ahead of actual fill — show the drain
                    _drainTrailDelayTimer -= Time.deltaTime;
                    if (_drainTrailDelayTimer <= 0f)
                    {
                        _drainTrailFillAmount = Mathf.Lerp(_drainTrailFillAmount, _currentFillAmount, Time.deltaTime * _drainTrailSpeed);
                    }
                    Vector2 tMax = trailRect.anchorMax;
                    tMax.y = Mathf.Clamp01(_drainTrailFillAmount);
                    trailRect.anchorMax = tMax;

                    // Fade trail color based on gap size for emphasis
                    float gap = _drainTrailFillAmount - _currentFillAmount;
                    Color trailCol = _drainTrailColor;
                    trailCol.a = Mathf.Lerp(0.3f, 0.7f, Mathf.Clamp01(gap * 5f));
                    _drainTrailImage.color = trailCol;
                }
                else
                {
                    // Trail caught up — snap to current and hide
                    _drainTrailFillAmount = _currentFillAmount;
                    Vector2 tMax = trailRect.anchorMax;
                    tMax.y = Mathf.Clamp01(_currentFillAmount);
                    trailRect.anchorMax = tMax;
                    Color trailCol = _drainTrailColor;
                    trailCol.a = 0f;
                    _drainTrailImage.color = trailCol;
                }
            }

            // Drain pulse: throb the bar when fire is actively decreasing
            _isDraining = _targetFillAmount < _currentFillAmount - 0.01f;
            if (_isDraining && _fillRect != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * _drainPulseSpeed) * _drainPulseStrength;
                _fillRect.localScale = _fillImageBaseScale * pulse;
            }
            else if (_fillRect != null)
            {
                _fillRect.localScale = _fillImageBaseScale;
            }

            // Danger flash animation
            if (_isDangerFlashing && _dangerOverlay != null)
            {
                float alpha = Mathf.PingPong(Time.time * _dangerFlashSpeed, 1f);
                var color = _dangerOverlay.color;
                color.a = alpha * 0.5f;
                _dangerOverlay.color = color;
            }

            // Phase 1: periodic shake in danger zone
            if (_isDangerShaking && _rectTransform != null && Time.time >= _nextShakeTime)
            {
                _rectTransform.DOShakePosition(0.3f, _shakeStrength, 20, 90f, false, true)
                              .SetAutoKill(true);
                _nextShakeTime = Time.time + _shakeInterval;
            }

            // Sprint 10: Zone label fade out
            if (_zoneLabelTimer > 0f)
            {
                _zoneLabelTimer -= Time.deltaTime;

                if (_zoneLabelText != null)
                {
                    float t = _zoneLabelTimer / _zoneLabelDuration;
                    // Fade out in last 40%
                    float alpha = t < 0.4f ? t / 0.4f : 1f;
                    var color = _zoneLabelText.color;
                    color.a = alpha;
                    _zoneLabelText.color = color;

                    // Scale punch at start
                    float elapsed = _zoneLabelDuration - _zoneLabelTimer;
                    float scale = elapsed < 0.15f ? 1f + (1f - elapsed / 0.15f) * 0.4f : 1f;
                    _zoneLabelText.rectTransform.localScale = Vector3.one * scale;

                    if (_zoneLabelTimer <= 0f)
                        _zoneLabelText.gameObject.SetActive(false);
                }
            }

            // Marmite + flames: move group vertically with fill level.
            // MarmiteGroup is reparented to the panel root for visibility,
            // so we offset by the BarArea's position within the panel.
            if (_marmiteGroup != null && _barAreaRect != null)
            {
                // Convert BarArea-local Y to panel-local Y
                Vector3 barBottom = _barAreaRect.TransformPoint(Vector3.zero);
                Vector3 barTop = _barAreaRect.TransformPoint(new Vector3(0, _barAreaRect.rect.height, 0));
                Vector3 localBottom = transform.InverseTransformPoint(barBottom);
                Vector3 localTop = transform.InverseTransformPoint(barTop);
                float targetY = Mathf.Lerp(localBottom.y, localTop.y, _currentFillAmount);
                Vector2 pos = _marmiteGroup.anchoredPosition;
                pos.y = targetY;
                _marmiteGroup.anchoredPosition = pos;
            }

            // Flame sway + scale based on fire level
            if (_flameSprite != null)
            {
                float swayOffset = Mathf.Sin(Time.time * _flameSwaySpeed) * _flameSwayAmount;
                _flameSprite.rectTransform.localPosition = _flameBasePos + Vector3.up * swayOffset;

                float flameScale = Mathf.Lerp(0.3f, 1f, _currentFillAmount);
                _flameSprite.rectTransform.localScale = Vector3.one * flameScale;

                Color flameCol = _flameSprite.color;
                flameCol.a = Mathf.Lerp(0.4f, 1f, _currentFillAmount);
                _flameSprite.color = flameCol;
            }

            // Marmite: always fully visible, 50% larger than original base size
            if (_marmiteImage != null)
            {
                // Only update base scale when no DOTween punch is active
                if (!DOTween.IsTweening(_marmiteImage.rectTransform))
                {
                    // 1.5x base size (50% larger), no fire-level scaling
                    _marmiteImage.rectTransform.localScale = Vector3.one * 1.5f;
                }

                // Always fully opaque
                Color mc = _marmiteImage.color;
                mc.a = 1f;
                _marmiteImage.color = mc;
            }
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.FireGaugeChangedEvent>(OnFireGaugeChanged);
            GameEvents.Unsubscribe<GameEvents.FireZoneLabelEvent>(OnFireZoneLabel);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            _glowTween?.Kill();
            if (_rectTransform != null) _rectTransform.DOKill();
        }

        /// <summary>
        /// Stops every looping/periodic effect when the stage ends. The flags
        /// were only ever written by OnFireGaugeChanged, so whatever state the
        /// gauge died in persisted forever: a fire-out defeat left
        /// _isDangerShaking=true, spawning a DOShakePosition on the invisible
        /// HUD every 2.5s for the rest of the app session.
        /// </summary>
        private void OnStageEnded(GameEvents.StageEndedEvent _)
        {
            _isDangerShaking = false;
            _isDangerFlashing = false;
            StopHotGlowPulse();
            if (_dangerOverlay != null)
                _dangerOverlay.gameObject.SetActive(false);
            if (_rectTransform != null) _rectTransform.DOKill();
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles fire gauge value changes. Updates the bar fill, color, labels, and danger state.
        /// </summary>
        private void OnFireGaugeChanged(GameEvents.FireGaugeChangedEvent evt)
        {
            float newTarget = evt.NormalizedValue;

            // Drain trail: when fire drops, keep the trail at the old level
            if (newTarget < _previousTargetFill - 0.005f && _drainTrailImage != null)
            {
                // Only reset trail position if trail already caught up
                if (_drainTrailFillAmount <= _currentFillAmount + 0.01f)
                {
                    _drainTrailFillAmount = _currentFillAmount;
                }
                _drainTrailDelayTimer = _drainTrailDelay;
            }
            _previousTargetFill = newTarget;
            _targetFillAmount = newTarget;

            // Determine bar color from zone
            _targetBarColor = GetColorForZone(evt.FireZone);

            // Update multiplier label
            if (_multiplierText != null)
            {
                string multiplierStr = evt.ScoreMultiplier == Mathf.Floor(evt.ScoreMultiplier)
                    ? $"x{evt.ScoreMultiplier:F0}"
                    : $"x{evt.ScoreMultiplier:F1}";
                _multiplierText.text = multiplierStr;
            }

            // Update percent label
            if (_percentText != null)
                _percentText.text = $"{Mathf.RoundToInt(evt.NormalizedValue * 100f)}%";

            // Toggle danger flash
            bool inDanger = evt.FireZone == "Cold";
            if (inDanger != _isDangerFlashing)
            {
                _isDangerFlashing = inDanger;
                if (_dangerOverlay != null)
                    _dangerOverlay.gameObject.SetActive(inDanger);
            }

            // Phase 1: hot-zone glow pulse (> 80%)
            bool nowHot = evt.NormalizedValue > _hotThreshold;
            if (nowHot && !_isHotGlowing)
                StartHotGlowPulse();
            else if (!nowHot && _isHotGlowing)
                StopHotGlowPulse();

            // Phase 1: danger zone periodic shake (< 20%)
            bool nowDangerShake = evt.NormalizedValue < _dangerThreshold;
            if (nowDangerShake && !_isDangerShaking)
            {
                _isDangerShaking = true;
                _nextShakeTime   = Time.time + 0.5f;
            }
            else if (!nowDangerShake)
            {
                _isDangerShaking = false;
            }

            // Sprint 14: Scale ember particle emission by fire zone
            if (_emberParticles != null)
            {
                var emission = _emberParticles.emission;
                float rate = evt.FireZone switch
                {
                    "Cold" => 0f,
                    "Tepid" => 2f,
                    "Ok" => 5f,
                    "Good" => 10f,
                    "Hot" => 20f,
                    _ => 5f
                };
                emission.rateOverTime = rate;
            }
        }

        /// <summary>
        /// Sprint 10: Handles fire zone transition labels.
        /// Shows "CHAUD!", "TIEDE...", "DANGER!" etc. briefly on zone change.
        /// </summary>
        private void OnFireZoneLabel(GameEvents.FireZoneLabelEvent evt)
        {
            if (_zoneLabelText == null) return;
            if (string.IsNullOrEmpty(evt.DisplayLabel)) return;

            _zoneLabelText.text = evt.DisplayLabel;
            _zoneLabelText.color = evt.IsDanger ? _zoneLabelDangerColor : _zoneLabelNormalColor;
            _zoneLabelText.gameObject.SetActive(true);
            _zoneLabelText.rectTransform.localScale = Vector3.one;
            _zoneLabelTimer = _zoneLabelDuration;
        }

        #endregion

        #region Helpers

        private void StartHotGlowPulse()
        {
            if (_glowOverlay == null) return;
            _glowTween?.Kill();
            Color c = _glowOverlay.color; c.a = 0f; _glowOverlay.color = c;
            Image overlay = _glowOverlay;
            _glowTween = DOTween.To(() => overlay.color.a,
                                    a => { Color col = overlay.color; col.a = a; overlay.color = col; },
                                    _glowMaxAlpha, _glowPulsePeriod)
                                .SetEase(Ease.InOutSine)
                                .SetLoops(-1, LoopType.Yoyo)
                                .SetAutoKill(false);
            _isHotGlowing = true;
        }

        private void StopHotGlowPulse()
        {
            _glowTween?.Kill();
            _glowTween = null;
            _isHotGlowing = false;
            if (_glowOverlay != null)
            {
                Color c = _glowOverlay.color; c.a = 0f; _glowOverlay.color = c;
            }
        }

        /// <summary>
        /// Maps a fire zone name to its display color.
        /// </summary>
        private Color GetColorForZone(string zone)
        {
            return zone switch
            {
                "Cold" => _coldColor,
                "Tepid" => _tepidColor,
                "Ok" => _okColor,
                "Good" => _goodColor,
                "Hot" => _hotColor,
                _ => _okColor
            };
        }

        #endregion
    }
}
