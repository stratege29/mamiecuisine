using UnityEngine;
using TMPro;
using DG.Tweening;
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

        [Header("DJAKOUADJO! (Mega Combo)")]
        [SerializeField] private float _megaDuration = 2.5f;
        [SerializeField] private float _megaFontSize = 72f;
        [SerializeField] private float _shakeIntensity = 5f;

        private float _timer;
        private float _currentDuration;
        private bool _isShaking;
        private Vector3 _originalPosition;

        // Phase 1: DOTween sequence replaces manual Update loop
        private Sequence _dotweenSequence;

        private void Start()
        {
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);

            if (_canvasGroup != null)
                _canvasGroup.alpha = 0f;

            if (_comboText != null)
            {
                var bangersFont = FontManager.Get(FontManager.Bangers);
                if (bangersFont != null)
                    _comboText.font = bangersFont;

                TextStyleHelper.SetOutline(_comboText, 0.3f, GameUIColors.OutlineComboDisplay);
                _comboText.gameObject.SetActive(false);
            }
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
            _dotweenSequence?.Kill();
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            if (_comboText == null) return;

            _dotweenSequence?.Kill();
            _comboText.gameObject.SetActive(true);
            _isShaking = false;

            if (evt.IsMegaCombo)
            {
                string[] megaTexts = { "DJAKOUADJO!!", "GBAGBA!!", "C'EST GÂTÉ!!" };
                _comboText.text     = megaTexts[Random.Range(0, megaTexts.Length)];
                _comboText.fontSize = _megaFontSize;
                _comboText.color    = GameUIColors.ComboMega;
                _currentDuration    = _megaDuration;
                _isShaking          = true;
                _originalPosition   = _comboText.rectTransform.localPosition;
            }
            else
            {
                string[] comboTexts = { $"COMBO x{evt.CascadeDepth}!", "ÇA CHAFFE!", "ON GÈRE!" };
                _comboText.text     = comboTexts[Random.Range(0, comboTexts.Length)];
                _comboText.fontSize = _comboFontSize;
                _comboText.color    = GameUIColors.ComboNormal;
                _currentDuration    = _comboDuration;
            }

            // Show bonus points
            if (_bonusPointsText != null)
            {
                _bonusPointsText.text = $"+{evt.BonusPoints}";
                _bonusPointsText.gameObject.SetActive(true);
            }

            // Phase 1: DOTween entrance — scale 0 → peak → 1 then fade out
            float peak = evt.IsMegaCombo ? 1.8f : 1.5f;
            _comboText.rectTransform.localScale = Vector3.zero;
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;

            _dotweenSequence = DOTween.Sequence();
            // Punch-in
            _dotweenSequence.Append(
                _comboText.rectTransform.DOScale(Vector3.one * peak, _currentDuration * 0.12f)
                          .SetEase(Ease.OutQuad));
            _dotweenSequence.Append(
                _comboText.rectTransform.DOScale(Vector3.one, _currentDuration * 0.15f)
                          .SetEase(Ease.OutBack));
            // Mega: shake
            if (evt.IsMegaCombo && _canvasGroup != null)
            {
                _dotweenSequence.Join(
                    _comboText.rectTransform
                              .DOShakePosition(_currentDuration * 0.6f, _shakeIntensity, 20, 90f, false, true)
                              .SetAutoKill(true));
            }
            // Fade out in last 30%
            float holdTime = _currentDuration * 0.55f;
            float fadeTime = _currentDuration * 0.30f;
            _dotweenSequence.AppendInterval(holdTime);
            if (_canvasGroup != null)
                _dotweenSequence.Append(
                    DOTween.To(() => _canvasGroup.alpha, a => _canvasGroup.alpha = a, 0f, fadeTime)
                           .SetEase(Ease.Linear));
            _dotweenSequence.SetAutoKill(true)
                            .OnComplete(() =>
                            {
                                _comboText.gameObject.SetActive(false);
                                _comboText.rectTransform.localScale = Vector3.one;
                                if (_bonusPointsText != null)
                                    _bonusPointsText.gameObject.SetActive(false);
                            });

            // Keep legacy timer in sync so Update() coroutine path still works
            _timer = _currentDuration;
        }
    }
}
