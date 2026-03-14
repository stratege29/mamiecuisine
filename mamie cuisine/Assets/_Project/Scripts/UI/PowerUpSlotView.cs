using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Visual component for a single power-up slot in the bottom HUD.
    /// Supports 4 states: Empty, Equipped (active), Passive, Depleted.
    ///
    /// Setup in scene:
    /// - 64x64 RectTransform
    /// - Icon Image (centered, fills slot)
    /// - Badge (24x24 circle, anchored top-right) with Text child
    /// - Highlight border (hidden by default)
    /// - Empty overlay ("+" icon, shown when no power-up assigned)
    /// - Button component for tap detection
    /// </summary>
    public class PowerUpSlotView : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] [Tooltip("Power-up icon image")]
        private Image _iconImage;

        [SerializeField] [Tooltip("Badge background circle (top-right)")]
        private GameObject _badgeRoot;

        [SerializeField] [Tooltip("Badge text showing remaining uses")]
        private Text _badgeText;

        [SerializeField] [Tooltip("Highlight border when slot is selected/active")]
        private GameObject _highlightBorder;

        [SerializeField] [Tooltip("Button for tap detection")]
        private Button _button;

        [SerializeField] [Tooltip("Overlay shown when slot is empty ('+' icon)")]
        private GameObject _emptyOverlay;

        // State
        private System.Action _onTap;
        private SlotState _currentState = SlotState.Empty;

        private enum SlotState
        {
            Empty,
            Equipped,
            Passive,
            Depleted
        }

        private bool _initialized;
        private Tween _glowPulse;  // looping scale pulse when slot is available

        private void Awake()
        {
            Initialize();
        }

        /// <summary>
        /// Initializes button listener and sets empty state.
        /// Safe to call multiple times (idempotent). Called by Awake and by factory after field wiring.
        /// </summary>
        public void Initialize()
        {
            if (_initialized) return;
            if (_button == null && _iconImage == null) return; // Fields not wired yet
            _initialized = true;

            if (_button != null)
                _button.onClick.AddListener(OnSlotTapped);

            SetEmpty();
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnSlotTapped);
            StopGlowPulse();
        }

        /// <summary>
        /// Configures this slot with power-up data.
        /// </summary>
        /// <param name="data">Slot data. Null = empty slot.</param>
        public void Configure(SlotData data)
        {
            if (data == null)
            {
                SetEmpty();
                return;
            }

            _onTap = data.OnTap;

            // Set icon sprite if provided
            if (_iconImage != null && data.Icon != null)
            {
                _iconImage.sprite = data.Icon;
            }

            if (data.IsActive && data.MaxUses > 0)
            {
                SetEquipped(data.MaxUses);
            }
            else if (data.IsActive && data.MaxUses <= 0)
            {
                SetDepleted();
            }
            else
            {
                // Passive power-up or legendary
                SetPassive();
            }
        }

        /// <summary>
        /// Updates the remaining uses badge.
        /// </summary>
        public void UpdateUses(int remaining)
        {
            if (remaining > 0)
            {
                SetBadge(remaining.ToString());
            }
            else
            {
                SetDepleted();
            }
        }

        /// <summary>
        /// Shows or hides the highlight border (e.g. during targeting mode).
        /// </summary>
        public void SetHighlight(bool highlighted)
        {
            if (_highlightBorder != null)
                _highlightBorder.SetActive(highlighted);
        }

        #region Visual States

        private void SetEmpty()
        {
            _currentState = SlotState.Empty;
            _onTap = null;
            StopGlowPulse();

            if (_iconImage != null)
                _iconImage.gameObject.SetActive(false);

            if (_emptyOverlay != null)
                _emptyOverlay.SetActive(true);

            if (_badgeRoot != null)
                _badgeRoot.SetActive(false);

            if (_highlightBorder != null)
                _highlightBorder.SetActive(false);

            if (_button != null)
                _button.interactable = false;
        }

        private void SetEquipped(int uses)
        {
            _currentState = SlotState.Equipped;

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(true);
                _iconImage.color = Color.white;
            }

            if (_emptyOverlay != null)
                _emptyOverlay.SetActive(false);

            SetBadge(uses.ToString());

            if (_button != null)
                _button.interactable = true;

            StartGlowPulse();
        }

        private void SetPassive()
        {
            _currentState = SlotState.Passive;

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(true);
                _iconImage.color = Color.white;
            }

            if (_emptyOverlay != null)
                _emptyOverlay.SetActive(false);

            // Show "Actif" badge for passive power-ups so players know it's active
            SetBadge("\u2713"); // Checkmark character

            if (_button != null)
                _button.interactable = false;
        }

        private void SetDepleted()
        {
            _currentState = SlotState.Depleted;
            StopGlowPulse();

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(true);
                _iconImage.color = new Color(1f, 1f, 1f, 0.4f); // Semi-transparent
            }

            if (_emptyOverlay != null)
                _emptyOverlay.SetActive(false);

            SetBadge("0");

            if (_button != null)
                _button.interactable = false;
        }

        private void SetBadge(string text)
        {
            if (_badgeRoot != null)
                _badgeRoot.SetActive(true);

            if (_badgeText != null)
                _badgeText.text = text;
        }

        #endregion

        // -----------------------------------------------------------------------
        // Glow pulse — looping scale yoyo when slot is available (Equipped)
        // -----------------------------------------------------------------------

        private void StartGlowPulse()
        {
            StopGlowPulse();
            transform.localScale = Vector3.one;
            _glowPulse = transform.DOScale(Vector3.one * 1.06f, 0.6f)
                                  .SetEase(Ease.InOutSine)
                                  .SetLoops(-1, LoopType.Yoyo)
                                  .SetAutoKill(false);
        }

        private void StopGlowPulse()
        {
            _glowPulse?.Kill();
            _glowPulse = null;
            transform.localScale = Vector3.one;
        }

        // -----------------------------------------------------------------------

        private void OnSlotTapped()
        {
            if (_currentState == SlotState.Equipped)
            {
                // Punch on tap
                StopGlowPulse();
                transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 1, 0.5f)
                         .SetAutoKill(true)
                         .OnComplete(StartGlowPulse);

                _onTap?.Invoke();
            }
        }
    }
}
