using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Real-time star progress indicator for the Kitchen HUD.
    /// Shows 3 stars that visually reflect current performance toward star thresholds.
    ///
    /// Star logic (mirrors StageStarTracker.CalculateStars):
    ///   Star 1 - always lit once the kitchen stage is active
    ///   Star 2 - lit when average fire value >= GameConstants.STAR_2_MIN_FIRE_AVERAGE (50)
    ///   Star 3 - lit when average fire >= GameConstants.STAR_3_MIN_FIRE_AVERAGE (66)
    ///            AND cascade-x3 count >= GameConstants.STAR_3_MIN_CASCADE_X3 (2)
    ///
    /// Stars that are within 80% of their threshold pulse with a semi-transparent gold
    /// to create a "near-miss" tension effect using DOTween looping tweens.
    ///
    /// Prefab hierarchy expected:
    ///   StarProgressUI (this component)
    ///     Star1  (Image)
    ///     Star2  (Image)
    ///     Star3  (Image)
    ///
    /// Wire-up:
    ///   - Assign the three Image references in the Inspector.
    ///   - The component subscribes to GameEvents.StarProgressUpdatedEvent automatically.
    ///   - No direct calls from KitchenGameManager are needed beyond the event.
    /// </summary>
    public class StarProgressUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("Star Images")]
        [SerializeField] private Image _star1;
        [SerializeField] private Image _star2;
        [SerializeField] private Image _star3;

        [Header("Colors")]
        [SerializeField] private Color _activeColor   = new Color(1.00f, 0.85f, 0.00f, 1.0f); // Gold
        [SerializeField] private Color _nearColor     = new Color(1.00f, 0.85f, 0.00f, 0.4f); // Semi-transparent gold
        [SerializeField] private Color _inactiveColor = new Color(0.40f, 0.40f, 0.40f, 0.5f); // Gray

        [Header("Pulse Animation")]
        [SerializeField] [Tooltip("Oscillations per second for the near-threshold pulse.")]
        private float _pulseSpeed = 2f;
        [SerializeField] [Tooltip("Minimum alpha multiplier at the trough of the pulse (0-1).")]
        [Range(0f, 1f)] private float _pulseMin = 0.5f;

        #endregion

        #region Private State

        private float _avgFire;
        private int   _cascadeX3;
        private bool  _objectiveActive;
        private int   _currentStarLevel;

        // Cached base alpha for near pulse
        private float _nearColorBaseAlpha;

        // Flags set in UpdateVisuals to track current near state
        private bool _star2IsNear;
        private bool _star3IsNear;

        // DOTween pulse tweens - looping alpha oscillation per near-star
        private Tweener _star2PulseTween;
        private Tweener _star3PulseTween;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            _nearColorBaseAlpha = _nearColor.a;
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.StarProgressUpdatedEvent>(OnStarProgressUpdated);

            // Reset state each time the HUD becomes active
            _avgFire        = 0f;
            _cascadeX3      = 0;
            _objectiveActive = false;
            _currentStarLevel = 0;
            _star2IsNear    = false;
            _star3IsNear    = false;
            UpdateVisuals();
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.StarProgressUpdatedEvent>(OnStarProgressUpdated);
            StopPulseTween(ref _star2PulseTween);
            StopPulseTween(ref _star3PulseTween);
        }

        #endregion

        #region Event Handler

        private void OnStarProgressUpdated(GameEvents.StarProgressUpdatedEvent evt)
        {
            _avgFire        = evt.AverageFireValue;
            _cascadeX3      = evt.CascadeX3Count;
            _objectiveActive = true; // receiving this event means the kitchen is running

            int newLevel = CalculateCurrentStarLevel();
            _currentStarLevel = newLevel;

            UpdateVisuals();
        }

        #endregion

        #region Private Helpers

        private int CalculateCurrentStarLevel()
        {
            if (_avgFire >= GameConstants.STAR_3_MIN_FIRE_AVERAGE
                && _cascadeX3 >= GameConstants.STAR_3_MIN_CASCADE_X3)
                return 3;

            if (_avgFire >= GameConstants.STAR_2_MIN_FIRE_AVERAGE)
                return 2;

            if (_objectiveActive)
                return 1;

            return 0;
        }

        private void UpdateVisuals()
        {
            if (_star1 == null || _star2 == null || _star3 == null) return;

            // --- Star 1 ---
            // Lit as soon as the kitchen phase is active.
            _star1.color = _objectiveActive ? _activeColor : _inactiveColor;

            // --- Star 2 ---
            // Active threshold: avg fire >= 50
            // Near threshold:   avg fire >= 40 (80% of 50)
            float star2NearThreshold = GameConstants.STAR_2_MIN_FIRE_AVERAGE * 0.8f;
            bool star2Active = _avgFire >= GameConstants.STAR_2_MIN_FIRE_AVERAGE;
            _star2IsNear = !star2Active && (_avgFire >= star2NearThreshold);

            if (star2Active)
            {
                StopPulseTween(ref _star2PulseTween);
                _star2.color = _activeColor;
            }
            else if (_star2IsNear)
            {
                StartPulseTween(ref _star2PulseTween, _star2, _pulseSpeed);
            }
            else
            {
                StopPulseTween(ref _star2PulseTween);
                _star2.color = _inactiveColor;
            }

            // --- Star 3 ---
            // Active threshold: avg fire >= 66 AND cascades >= 2
            // Near threshold:   either fire within 80% of 66 OR cascades met while fire is close
            bool fireMet    = _avgFire >= GameConstants.STAR_3_MIN_FIRE_AVERAGE;
            bool cascadeMet = _cascadeX3 >= GameConstants.STAR_3_MIN_CASCADE_X3;
            bool star3Active = fireMet && cascadeMet;

            float star3FireNear = GameConstants.STAR_3_MIN_FIRE_AVERAGE * 0.8f;
            bool fireNear = _avgFire >= star3FireNear && !fireMet;
            _star3IsNear = !star3Active && (fireNear || (fireMet && !cascadeMet));

            if (star3Active)
            {
                StopPulseTween(ref _star3PulseTween);
                _star3.color = _activeColor;
            }
            else if (_star3IsNear)
            {
                // Slightly different speed so star3 pulse feels independent of star2
                StartPulseTween(ref _star3PulseTween, _star3, _pulseSpeed * 1.3f);
            }
            else
            {
                StopPulseTween(ref _star3PulseTween);
                _star3.color = _inactiveColor;
            }
        }

        /// <summary>
        /// Starts a looping DOTween alpha pulse on <paramref name="star"/> if not already running.
        /// Alpha oscillates between _nearColor.a * _pulseMin and _nearColor.a at the given speed.
        /// </summary>
        private void StartPulseTween(ref Tweener tween, Image star, float speed)
        {
            if (star == null) return;

            // Only restart if not currently tweening this star
            if (tween != null && tween.IsActive() && tween.IsPlaying()) return;

            star.color = _nearColor;
            float minAlpha = _nearColorBaseAlpha * _pulseMin;
            float maxAlpha = _nearColorBaseAlpha;
            float halfCycle = 1f / (speed * 2f); // speed = oscillations per second

            tween = DOTween.To(
                    () => star.color.a,
                    a =>
                    {
                        Color c = star.color;
                        c.a = a;
                        star.color = c;
                    },
                    minAlpha,
                    halfCycle)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetAutoKill(false);

            // Ensure color channels stay at nearColor values
            Color baseC = _nearColor;
            tween.OnUpdate(() =>
            {
                Color c = star.color;
                c.r = baseC.r;
                c.g = baseC.g;
                c.b = baseC.b;
                star.color = c;
            });
        }

        /// <summary>
        /// Kills the pulse tween and nulls the reference.
        /// </summary>
        private void StopPulseTween(ref Tweener tween)
        {
            tween?.Kill();
            tween = null;
        }

        #endregion
    }
}
