using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using MamieCuisine.Gameplay;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Visual component for a single power-up slot in the bottom HUD.
    /// Supports 4 states: Empty, PurchasableEmpty, Equipped, Passive.
    /// When a powerup is depleted, the slot reverts to PurchasableEmpty.
    ///
    /// Tap feedback:
    /// - Equipped (active, has uses): punch scale + fly-out burst + invoke callback
    /// - Passive (auto-applied): gentle bounce + flash "Actif!" text
    /// - PurchasableEmpty: punch + open mid-game purchase
    /// - Empty: no reaction (button disabled)
    /// </summary>
    public class PowerUpSlotView : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Image _iconImage;
        [SerializeField] private GameObject _badgeRoot;
        [SerializeField] private TextMeshProUGUI _badgeText;
        [SerializeField] private GameObject _highlightBorder;
        [SerializeField] private Button _button;
        [SerializeField] private GameObject _emptyOverlay;

        /// <summary>Default background color for empty/purchasable slots.</summary>
        private static readonly Color EmptySlotColor = new Color(0.25f, 0.22f, 0.20f, 0.75f);

        // State
        private System.Action _onTap;
        private System.Action<int> _onEmptySlotTap;
        private int _slotIndex;
        private SlotState _currentState = SlotState.Empty;
        private string _powerUpName;
        private string _effectDescription;
        private Color _equippedBgColor = EmptySlotColor;
        private Image _bgImage;

        private enum SlotState
        {
            Empty,
            PurchasableEmpty,
            Equipped,
            Passive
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

            // Cache the background Image (on this same GameObject, used by Button.targetGraphic)
            _bgImage = GetComponent<Image>();

            // Ensure circular shape — generate circle sprite if none assigned
            if (_bgImage != null && _bgImage.sprite == null)
                _bgImage.sprite = GenerateCircleSprite();

            if (_button != null)
                _button.onClick.AddListener(OnSlotTapped);

            SetEmpty();
        }

        private static Sprite _circleSprite;
        private static Sprite GenerateCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 128;
            float center = (size - 1) / 2f;
            float radius = center;
            const float outlineWidth = 3.5f;
            float innerRadius = radius - outlineWidth;
            var tex = new Texture2D(size, size);
            var pixels = new Color[size * size];
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= innerRadius - 1f)
                        pixels[y * size + x] = Color.white;
                    else if (dist <= innerRadius)
                        pixels[y * size + x] = Color.Lerp(new Color(1f, 1f, 1f, 1f), Color.white, innerRadius - dist);
                    else if (dist <= radius - 1f)
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 1f); // outline ring
                    else if (dist <= radius)
                        pixels[y * size + x] = new Color(1f, 1f, 1f, radius - dist);
                    else
                        pixels[y * size + x] = Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            _circleSprite.name = "SlotCircle";
            return _circleSprite;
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
            _equippedBgColor = data.BackgroundColor.a > 0f ? data.BackgroundColor : EmptySlotColor;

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
                SetPurchasableEmpty(); // Depleted → show as empty purchasable slot
            else
                SetPassive();
        }

        public void UpdateUses(int remaining)
        {
            if (remaining > 0)
                SetBadge(remaining.ToString());
            else
                SetPurchasableEmpty(); // No uses left → clean empty slot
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

            ApplyBackground(EmptySlotColor);
            if (_iconImage != null) _iconImage.gameObject.SetActive(false);
            if (_emptyOverlay != null) _emptyOverlay.SetActive(true);
            if (_badgeRoot != null) _badgeRoot.SetActive(false);
            if (_highlightBorder != null) _highlightBorder.SetActive(false);
            if (_button != null) _button.interactable = false;
        }

        /// <summary>
        /// Empty slot that can be tapped to purchase a power-up mid-game.
        /// Shows a "+" overlay with neutral dark background.
        /// </summary>
        private void SetPurchasableEmpty()
        {
            _currentState = SlotState.PurchasableEmpty;
            KillTweens();

            ApplyBackground(EmptySlotColor);
            if (_iconImage != null) _iconImage.gameObject.SetActive(false);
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

            ApplyBackground(_equippedBgColor);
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

            ApplyBackground(_equippedBgColor);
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

        private void ApplyBackground(Color color)
        {
            if (_bgImage != null)
                _bgImage.color = color;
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

            var toastText = toastGO.AddComponent<TextMeshProUGUI>();
            toastText.text = text;
            UITypography.ApplyImpact(toastText, UITypography.Size.Caption);
            toastText.fontStyle = FontStyles.Bold;
            toastText.color = color;
            toastText.alignment = TextAlignmentOptions.Center;
            toastText.raycastTarget = false;
            toastText.enableWordWrapping = false;
            toastText.overflowMode = TextOverflowModes.Overflow;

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
