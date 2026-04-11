using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays remaining moves for "Commande Speciale" Mamie constraint.
    /// Shows "X moves restants" with color change at low moves (red when &lt; 3).
    ///
    /// Subscribes to <see cref="GameEvents.MoveCountChangedEvent"/> for reactive updates.
    ///
    /// Usage:
    ///   Show(totalMoves); // Initialize and show panel
    ///   Hide();           // Hide panel when not in move-limited mode
    /// </summary>
    public class MoveCounterUI : MonoBehaviour
    {
        #region Serialized Fields

        [Header("UI References")]
        [SerializeField] [Tooltip("Move count text (e.g. '15')")]
        private TextMeshProUGUI _moveCountText;

        [SerializeField] [Tooltip("Move label text (e.g. 'moves restants')")]
        private TextMeshProUGUI _moveLabelText;

        [SerializeField] [Tooltip("Root panel for move counter display")]
        private GameObject _moveCounterPanel;

        [Header("Colors")]
        [SerializeField] [Tooltip("Normal color for move count (default white)")]
        private Color _normalColor = Color.white;

        [SerializeField] [Tooltip("Warning color when moves are low (default yellow)")]
        private Color _warningColor = Color.yellow;

        [SerializeField] [Tooltip("Critical color when moves are very low (default red)")]
        private Color _criticalColor = Color.red;

        [Header("Thresholds")]
        [SerializeField] [Tooltip("Moves remaining to trigger warning color")]
        private int _warningThreshold = 5;

        [SerializeField] [Tooltip("Moves remaining to trigger critical color")]
        private int _criticalThreshold = 3;

        [Header("Phase 1 UI/UX: DOTween Enhancements")]
        [SerializeField] private float _pulsePeriod   = 0.5f;
        [SerializeField] private float _pulseAmount   = 0.12f;
        [SerializeField] private float _shakeStrength = 12f;

        [Header("Debug")]
        [SerializeField] [Tooltip("Enable debug logging")]
        private bool _enableDebugLogs;

        #endregion

        #region Private State

        private int   _totalMoves;
        private Tween _pulseTween;
        private int   _lastRemaining = -1;
        private RectTransform _panelRect;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Hide by default
            if (_moveCounterPanel != null)
            {
                _moveCounterPanel.SetActive(false);
                _panelRect = _moveCounterPanel.GetComponent<RectTransform>();
            }
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MoveCountChangedEvent>(OnMoveCountChanged);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MoveCountChangedEvent>(OnMoveCountChanged);
            StopPulse();
        }

        private void OnDestroy()
        {
            StopPulse();
            if (_panelRect != null) _panelRect.DOKill();
        }

        #endregion

        #region Public API

        /// <summary>
        /// Show the move counter panel and initialize with total moves.
        /// </summary>
        /// <param name="totalMoves">Total moves allowed for this challenge</param>
        public void Show(int totalMoves)
        {
            _totalMoves = totalMoves;

            // Show panel
            if (_moveCounterPanel != null)
            {
                _moveCounterPanel.SetActive(true);
            }

            // Set initial display
            UpdateDisplay(totalMoves, totalMoves);

            if (_enableDebugLogs)
            {
                Debug.Log($"[MoveCounterUI] Shown with {totalMoves} moves.");
            }
        }

        /// <summary>
        /// Hide the move counter panel.
        /// </summary>
        public void Hide()
        {
            if (_moveCounterPanel != null)
            {
                _moveCounterPanel.SetActive(false);
            }

            if (_enableDebugLogs)
            {
                Debug.Log("[MoveCounterUI] Hidden.");
            }
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles MoveCountChangedEvent: update display with current remaining moves.
        /// </summary>
        private void OnMoveCountChanged(GameEvents.MoveCountChangedEvent evt)
        {
            UpdateDisplay(evt.RemainingMoves, evt.TotalMoves);

            if (_enableDebugLogs)
            {
                Debug.Log($"[MoveCounterUI] Move count changed: {evt.RemainingMoves}/{evt.TotalMoves}");
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Update the move counter display with current remaining moves.
        /// Changes color based on remaining moves thresholds.
        /// </summary>
        private void UpdateDisplay(int remainingMoves, int totalMoves)
        {
            // Update count text
            if (_moveCountText != null)
            {
                _moveCountText.text = remainingMoves.ToString();

                // Set color based on remaining moves
                Color targetColor = _normalColor;
                if (remainingMoves <= _criticalThreshold)
                    targetColor = _criticalColor;
                else if (remainingMoves <= _warningThreshold)
                    targetColor = _warningColor;

                _moveCountText.color = targetColor;
            }

            // Update label text
            if (_moveLabelText != null)
            {
                string label = remainingMoves <= 1 ? "move restant" : "moves restants";
                _moveLabelText.text = label;
            }

            // Phase 1 DOTween effects
            if (remainingMoves <= _criticalThreshold && _lastRemaining > _criticalThreshold)
            {
                // Transition into critical: stop pulse, shake
                StopPulse();
                if (_panelRect != null)
                    _panelRect.DOShakePosition(0.4f, _shakeStrength, 20, 90f, false, true)
                              .SetAutoKill(true);
            }
            else if (remainingMoves <= _warningThreshold && _lastRemaining > _warningThreshold)
            {
                // Transition into warning: start pulse
                StartPulse();
            }
            else if (remainingMoves > _warningThreshold && _lastRemaining <= _warningThreshold)
            {
                // Left warning zone (shouldn't happen in normal play, but handle it)
                StopPulse();
            }

            _lastRemaining = remainingMoves;
        }

        private void StartPulse()
        {
            StopPulse();
            if (_moveCounterPanel == null) return;
            Transform t = _moveCounterPanel.transform;
            _pulseTween = t.DOScale(Vector3.one * (1f + _pulseAmount), _pulsePeriod)
                           .SetEase(Ease.InOutSine)
                           .SetLoops(-1, LoopType.Yoyo)
                           .SetAutoKill(false);
        }

        private void StopPulse()
        {
            _pulseTween?.Kill();
            _pulseTween = null;
            if (_moveCounterPanel != null)
                _moveCounterPanel.transform.localScale = Vector3.one;
        }

        #endregion
    }
}
