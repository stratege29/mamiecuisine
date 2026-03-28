using UnityEngine;
using UnityEngine.UI;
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
    /// to create a "near-miss" tension effect without adding a DOTween dependency.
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

        // Cached base alpha for near pulse (avoids repeated field access in Update)
        private float _nearColorBaseAlpha;

        // Flags set in UpdateVisuals so Update() doesn't have to re-evaluate thresholds
        private bool _star2IsNear;
        private bool _star3IsNear;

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
        }

        private void Update()
        {
            // Pulse animation for stars that are close to their threshold
            if (_star2IsNear && _star2 != null)
            {
                _star2.color = BuildPulseColor(_nearColor, _pulseSpeed);
            }

            if (_star3IsNear && _star3 != null)
            {
                // Slightly different speed so the two pulses feel independent
                _star3.color = BuildPulseColor(_nearColor, _pulseSpeed * 1.3f);
            }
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
                _star2.color = _activeColor;
            else if (_star2IsNear)
                _star2.color = _nearColor; // Update() will animate it
            else
                _star2.color = _inactiveColor;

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
                _star3.color = _activeColor;
            else if (_star3IsNear)
                _star3.color = _nearColor; // Update() will animate it
            else
                _star3.color = _inactiveColor;
        }

        /// <summary>
        /// Returns a pulse-modulated version of <paramref name="baseColor"/>.
        /// Alpha oscillates between baseColor.a * _pulseMin and baseColor.a.
        /// </summary>
        private Color BuildPulseColor(Color baseColor, float speed)
        {
            float t     = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;   // 0 -> 1 -> 0
            float alpha = Mathf.Lerp(_nearColorBaseAlpha * _pulseMin, _nearColorBaseAlpha, t);
            return new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        }

        #endregion
    }
}
