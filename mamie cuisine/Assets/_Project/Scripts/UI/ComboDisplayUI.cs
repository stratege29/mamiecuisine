using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Displays cascade combo text ("COMBO x3!", "COMBO x4!", "DJAKOUADJO!!")
    /// as a large centered label that appears briefly with punch animation.
    ///
    /// Sprint 10: Cascade combo feedback.
    ///
    /// Subscribes to CascadeComboEvent from ScoringManager.
    /// "DJAKOUADJO!" (x5+ cascade) gets special treatment: larger text, screen shake, longer duration.
    /// </summary>
    public class ComboDisplayUI : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private TextMeshProUGUI _comboText;
        [SerializeField] private TextMeshProUGUI _bonusPointsText;
        [SerializeField] private CanvasGroup _canvasGroup;

        [Header("Normal Combo")]
        [SerializeField] private float _comboDuration = 1.5f;
        [SerializeField] private float _comboFontSize = 48f;
        [SerializeField] private Color _comboColor = new Color(1f, 0.6f, 0.1f);

        [Header("DJAKOUADJO! (Mega Combo)")]
        [SerializeField] private float _megaDuration = 2.5f;
        [SerializeField] private float _megaFontSize = 72f;
        [SerializeField] private Color _megaColor = new Color(1f, 0.2f, 0.1f);
        [SerializeField] private float _shakeIntensity = 5f;

        private float _timer;
        private float _currentDuration;
        private bool _isShaking;
        private Vector3 _originalPosition;

        private void Start()
        {
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);

            if (_canvasGroup != null)
                _canvasGroup.alpha = 0f;

            if (_comboText != null)
                _comboText.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_timer <= 0f) return;

            _timer -= Time.deltaTime;
            float t = 1f - (_timer / _currentDuration);

            if (_canvasGroup != null)
            {
                // Fade in quickly, fade out in last 30%
                if (t < 0.1f)
                    _canvasGroup.alpha = t / 0.1f;
                else if (t > 0.7f)
                    _canvasGroup.alpha = 1f - (t - 0.7f) / 0.3f;
                else
                    _canvasGroup.alpha = 1f;
            }

            // Scale punch at start
            if (_comboText != null)
            {
                float scale = t < 0.15f ? 1f + (1f - t / 0.15f) * 0.5f : 1f;
                _comboText.rectTransform.localScale = Vector3.one * scale;
            }

            // Screen shake for DJAKOUADJO
            if (_isShaking && _comboText != null)
            {
                float shakeAmount = _shakeIntensity * (1f - t);
                Vector3 offset = new Vector3(
                    Random.Range(-shakeAmount, shakeAmount),
                    Random.Range(-shakeAmount, shakeAmount),
                    0f);
                _comboText.rectTransform.localPosition = _originalPosition + offset;
            }

            if (_timer <= 0f)
            {
                if (_comboText != null)
                {
                    _comboText.gameObject.SetActive(false);
                    if (_isShaking)
                        _comboText.rectTransform.localPosition = _originalPosition;
                }
                _isShaking = false;
            }
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (_comboText == null) return;

            _comboText.gameObject.SetActive(true);

            if (evt.IsMegaCombo)
            {
                // DJAKOUADJO! - mega combo (x5+)
                _comboText.text = "DJAKOUADJO!!";
                _comboText.fontSize = _megaFontSize;
                _comboText.color = _megaColor;
                _currentDuration = _megaDuration;
                _isShaking = true;
                _originalPosition = _comboText.rectTransform.localPosition;
            }
            else
            {
                // Normal combo (x3, x4)
                _comboText.text = $"COMBO x{evt.CascadeDepth}!";
                _comboText.fontSize = _comboFontSize;
                _comboText.color = _comboColor;
                _currentDuration = _comboDuration;
                _isShaking = false;
            }

            // Show bonus points
            if (_bonusPointsText != null)
            {
                _bonusPointsText.text = $"+{evt.BonusPoints}";
                _bonusPointsText.gameObject.SetActive(true);
            }

            _timer = _currentDuration;
        }
    }
}
