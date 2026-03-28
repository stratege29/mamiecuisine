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
    /// Tap feedback:
    /// - Equipped (active, has uses): punch scale + fly-out burst + invoke callback
    /// - Passive (auto-applied): gentle bounce + flash "Actif!" text
    /// - Depleted (0 uses left): sad shake (horizontal wiggle)
    /// - Empty: no reaction (button disabled)
    /// </summary>
    public class PowerUpSlotView : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private GameObject _badgeRoot;
        [SerializeField] private Text _badgeText;
        [SerializeField] private GameObject _highlightBorder;
        [SerializeField] private Button _button;
        [SerializeField] private GameObject _emptyOverlay;

        // State
        private System.Action _onTap;
        private System.Action<int> _onEmptySlotTap;
        private int _slotIndex;
        private SlotState _currentState = SlotState.Empty;
        private string _powerUpName;
        private string _effectDescription;

        private enum SlotState
        {
            Empty,
            PurchasableEmpty,
            Equipped,
            Passive,
            Depleted
        }

        private bool _initialized;
        private Tween _glowPulse;
        private Tween _activeTween; // any one-shot feedback tween

        private void Awake()
        {
            Initialize();
        }

        public void Initialize()
        {
            if (_initialized) return;
            if (_button == null && _iconImage == null) return;
            _initialized = true;

            if (_button != null)
                _button.onClick.AddListener(OnSlotTapped);

            SetEmpty();
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OnSlotTapped);
            KillTweens();
        }

        public void Configure(SlotData data, int slotIndex = -1)
        {
            _slotIndex = slotIndex;

            if (data == null)
            {
                SetEmpty();
                return;
            }

            _onTap = data.OnTap;
            _onEmptySlotTap = data.OnEmptySlotTap;
            _powerUpName = data.Name;
            _effectDescription = data.EffectDescription;

            // If no icon but has an empty-tap callback → purchasable empty slot
            if (data.Icon == null && _onEmptySlotTap != null)
            {
                SetPurchasableEmpty();
                return;
            }

            if (_iconImage != null && data.Icon != null)
                _iconImage.sprite = data.Icon;

            if (data.IsActive && data.MaxUses > 0)
                SetEquipped(data.MaxUses);
            else if (data.IsActive && data.MaxUses <= 0)
                SetDepleted();
            else
                SetPassive();
        }

        public void UpdateUses(int remaining)
        {
            if (remaining > 0)
                SetBadge(remaining.ToString());
            else
                SetDepleted();
        }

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
            _onEmptySlotTap = null;
            _powerUpName = null;
            KillTweens();

            if (_iconImage != null) _iconImage.gameObject.SetActive(false);
            if (_emptyOverlay != null) _emptyOverlay.SetActive(true);
            if (_badgeRoot != null) _badgeRoot.SetActive(false);
            if (_highlightBorder != null) _highlightBorder.SetActive(false);
            if (_button != null) _button.interactable = false;
        }

        /// <summary>
        /// Empty slot that can be tapped to purchase a power-up mid-game.
        /// Shows a "+" icon and green tint to indicate purchasability.
        /// </summary>
        private void SetPurchasableEmpty()
        {
            _currentState = SlotState.PurchasableEmpty;
            KillTweens();

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(true);
                // Use a "+" placeholder: white with green tint
                _iconImage.color = new Color(0.3f, 0.85f, 0.4f, 0.8f);
            }
            if (_emptyOverlay != null) _emptyOverlay.SetActive(true);
            if (_badgeRoot != null)
            {
                _badgeRoot.SetActive(true);
                if (_badgeText != null) _badgeText.text = "+";
            }
            if (_highlightBorder != null) _highlightBorder.SetActive(false);
            if (_button != null) _button.interactable = true;
        }

        private void SetEquipped(int uses)
        {
            _currentState = SlotState.Equipped;

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(true);
                _iconImage.color = Color.white;
            }
            if (_emptyOverlay != null) _emptyOverlay.SetActive(false);
            SetBadge(uses.ToString());
            if (_button != null) _button.interactable = true;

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
            if (_emptyOverlay != null) _emptyOverlay.SetActive(false);
            SetBadge("\u2713");

            // Passive slots are tappable (for feedback) but not "active"
            if (_button != null) _button.interactable = true;
        }

        private void SetDepleted()
        {
            _currentState = SlotState.Depleted;
            KillTweens();

            if (_iconImage != null)
            {
                _iconImage.gameObject.SetActive(true);
                _iconImage.color = new Color(1f, 1f, 1f, 0.4f);
            }
            if (_emptyOverlay != null) _emptyOverlay.SetActive(false);
            SetBadge("0");

            // Depleted slots are tappable (for shake feedback)
            if (_button != null) _button.interactable = true;
        }

        private void SetBadge(string text)
        {
            if (_badgeRoot != null) _badgeRoot.SetActive(true);
            if (_badgeText != null) _badgeText.text = text;
        }

        #endregion

        #region Glow Pulse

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

        private void KillTweens()
        {
            StopGlowPulse();
            _activeTween?.Kill();
            _activeTween = null;
            transform.localScale = Vector3.one;
            transform.localPosition = new Vector3(
                Mathf.Round(transform.localPosition.x),
                Mathf.Round(transform.localPosition.y),
                transform.localPosition.z);
        }

        #endregion

        #region Tap Feedback

        private void OnSlotTapped()
        {
            switch (_currentState)
            {
                case SlotState.Equipped:
                    PlayEquippedFeedback();
                    break;
                case SlotState.Passive:
                    PlayPassiveFeedback();
                    break;
                case SlotState.Depleted:
                    PlayDepletedFeedback();
                    break;
                case SlotState.PurchasableEmpty:
                    PlayPurchasableEmptyFeedback();
                    break;
                case SlotState.Empty:
                default:
                    break;
            }
        }

        /// <summary>
        /// Equipped + has uses: punch scale burst + invoke the power-up action.
        /// </summary>
        private void PlayEquippedFeedback()
        {
            _activeTween?.Kill();
            StopGlowPulse();

            // Punch scale (pop out then back)
            var seq = DOTween.Sequence();
            seq.Append(transform.DOScale(Vector3.one * 1.25f, 0.1f).SetEase(Ease.OutBack));
            seq.Append(transform.DOScale(Vector3.one, 0.15f).SetEase(Ease.InOutSine));
            seq.OnComplete(() =>
            {
                // Resume glow pulse if still equipped
                if (_currentState == SlotState.Equipped)
                    StartGlowPulse();
            });
            _activeTween = seq;

            // Flash the highlight border briefly
            if (_highlightBorder != null)
            {
                _highlightBorder.SetActive(true);
                DOVirtual.DelayedCall(0.3f, () =>
                {
                    if (_highlightBorder != null) _highlightBorder.SetActive(false);
                });
            }

            // Flash badge
            if (_badgeRoot != null)
            {
                _badgeRoot.transform.DOPunchScale(Vector3.one * 0.3f, 0.2f, 1, 0.5f)
                    .SetAutoKill(true);
            }

            _onTap?.Invoke();
        }

        /// <summary>
        /// Passive (auto-applied): gentle bounce + floating toast showing what the effect did.
        /// </summary>
        private void PlayPassiveFeedback()
        {
            _activeTween?.Kill();

            // Gentle bounce
            var seq = DOTween.Sequence();
            seq.Append(transform.DOScale(Vector3.one * 1.12f, 0.12f).SetEase(Ease.OutBack));
            seq.Append(transform.DOScale(Vector3.one, 0.15f).SetEase(Ease.InOutSine));
            _activeTween = seq;

            // Show floating toast with effect description
            string toastText = !string.IsNullOrEmpty(_effectDescription)
                ? _effectDescription
                : $"{_powerUpName ?? "?"} actif!";
            SpawnFloatingToast(toastText, new Color(0.3f, 1f, 0.5f));

            Debug.Log($"[PowerUpSlotView] Passive tapped: {_powerUpName} — {toastText}");
        }

        /// <summary>
        /// Depleted (0 uses): horizontal shake to indicate "can't use".
        /// </summary>
        private void PlayDepletedFeedback()
        {
            _activeTween?.Kill();

            // Horizontal wiggle (shake X)
            var startPos = transform.localPosition;
            _activeTween = transform.DOShakePosition(0.35f,
                strength: new Vector3(12f, 0f, 0f),
                vibrato: 12,
                randomness: 0,
                fadeOut: true)
                .SetAutoKill(true)
                .OnComplete(() => transform.localPosition = startPos);

            // Flash icon red briefly
            if (_iconImage != null)
            {
                var origColor = _iconImage.color;
                _iconImage.DOColor(new Color(1f, 0.3f, 0.3f, 0.6f), 0.1f)
                    .SetLoops(2, LoopType.Yoyo)
                    .SetAutoKill(true)
                    .OnComplete(() => _iconImage.color = origColor);
            }

            // Show "epuise" toast
            SpawnFloatingToast("Epuise!", new Color(1f, 0.4f, 0.3f));

            Debug.Log($"[PowerUpSlotView] Depleted power-up tapped: {_powerUpName ?? "?"} (no uses left)");
        }

        /// <summary>
        /// Purchasable empty slot: punch scale + invoke the mid-game purchase callback.
        /// </summary>
        private void PlayPurchasableEmptyFeedback()
        {
            _activeTween?.Kill();

            // Punch scale
            var seq = DOTween.Sequence();
            seq.Append(transform.DOScale(Vector3.one * 1.2f, 0.1f).SetEase(Ease.OutBack));
            seq.Append(transform.DOScale(Vector3.one, 0.12f).SetEase(Ease.InOutSine));
            _activeTween = seq;

            _onEmptySlotTap?.Invoke(_slotIndex);
        }

        /// <summary>
        /// Creates a temporary text that floats upward and fades out above the slot.
        /// </summary>
        private void SpawnFloatingToast(string text, Color color)
        {
            // Find the top-level canvas for proper rendering
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var toastGO = new GameObject("Toast");
            toastGO.transform.SetParent(canvas.transform, false);

            var toastText = toastGO.AddComponent<Text>();
            toastText.text = text;
            toastText.fontSize = 22;
            toastText.fontStyle = FontStyle.Bold;
            toastText.color = color;
            toastText.alignment = TextAnchor.MiddleCenter;
            toastText.raycastTarget = false;
            toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            toastText.verticalOverflow = VerticalWrapMode.Overflow;
            toastText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var rect = toastGO.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(250, 40);

            // Position above the slot
            rect.position = transform.position + Vector3.up * 50f;

            // Animate: float up + fade out
            var startPos = rect.position;
            var endPos = startPos + Vector3.up * 80f;

            DOTween.Sequence()
                .Append(rect.DOMove(endPos, 1.0f).SetEase(Ease.OutQuad))
                .Join(toastText.DOFade(0f, 1.0f).SetEase(Ease.InQuad).SetDelay(0.4f))
                .OnComplete(() => Destroy(toastGO));
        }

        #endregion
    }
}
