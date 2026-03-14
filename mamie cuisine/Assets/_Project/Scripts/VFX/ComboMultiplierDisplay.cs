using UnityEngine;
using DG.Tweening;
using TMPro;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Persistent combo multiplier display ("x2", "x3", ...) that stays visible
    /// during cascades and pulses on each new combo level.
    ///
    /// Subscribes to CascadeComboEvent and ComboEvent:
    ///   - Shows/updates the multiplier text on each combo increment
    ///   - Pulses scale on each new level
    ///   - Grows text size and changes color with higher combos
    ///   - Hides after a timeout when no new combo arrives
    ///
    /// Requires a world-space or screen-space TextMeshPro assigned in Inspector,
    /// or auto-creates one via FloatingTextManager's canvas.
    ///
    /// Attach to a persistent gameplay GameObject.
    /// </summary>
    public class ComboMultiplierDisplay : MonoBehaviour
    {
        [Header("Display")]
        [Tooltip("Assign a dedicated TMP for the combo counter. If null, creates one at runtime.")]
        [SerializeField] private TextMeshPro _comboText;

        [Tooltip("World position for the combo display (above grid center).")]
        [SerializeField] private Vector3 _displayPosition = new Vector3(0f, 5f, 0f);

        [Header("Timing")]
        [Tooltip("Seconds after last combo before the display fades out.")]
        [SerializeField] private float _hideDelay = 1.5f;

        [Header("Colors")]
        [SerializeField] private Color _colorX2 = new Color(0.5f, 0.8f, 1f);
        [SerializeField] private Color _colorX3 = new Color(0.8f, 0.3f, 1f);
        [SerializeField] private Color _colorX4 = new Color(1f, 0.6f, 0.1f);
        [SerializeField] private Color _colorX5Plus = new Color(1f, 0.15f, 0.1f);

        private int _currentCombo;
        private float _lastComboTime;
        private bool _isVisible;
        private Tweener _pulseTween;
        private Tweener _fadeTween;

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Subscribe<GameEvents.ComboEvent>(OnCombo);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.CascadeComboEvent>(OnCascadeCombo);
            GameEvents.Unsubscribe<GameEvents.ComboEvent>(OnCombo);
            KillTweens();
        }

        private void Start()
        {
            if (_comboText == null)
                CreateComboText();

            _comboText.gameObject.SetActive(false);
        }

        private void Update()
        {
            // Auto-hide after timeout
            if (_isVisible && Time.time - _lastComboTime > _hideDelay)
            {
                HideCombo();
            }
        }

        private void OnCascadeCombo(GameEvents.CascadeComboEvent evt)
        {
            ShowCombo(evt.CascadeDepth);
        }

        private void OnCombo(GameEvents.ComboEvent evt)
        {
            if (evt.ComboCount >= 2)
                ShowCombo(evt.ComboCount);
        }

        private void ShowCombo(int comboLevel)
        {
            if (_comboText == null) return;

            _currentCombo = comboLevel;
            _lastComboTime = Time.time;

            // Update text and color
            _comboText.text = $"x{_currentCombo}";
            _comboText.color = ComboToColor(_currentCombo);

            // Scale grows with combo level
            float targetScale = 1f + (_currentCombo - 2) * 0.15f;
            targetScale = Mathf.Clamp(targetScale, 1f, 2f);

            if (!_isVisible)
            {
                // First appearance: scale from 0
                _comboText.gameObject.SetActive(true);
                _comboText.transform.localScale = Vector3.zero;
                _isVisible = true;

                KillTweens();
                _comboText.transform
                    .DOScale(Vector3.one * targetScale, 0.2f)
                    .SetEase(Ease.OutBack);
            }
            else
            {
                // Pulse on combo increment
                KillTweens();
                _pulseTween = _comboText.transform
                    .DOPunchScale(Vector3.one * 0.3f, 0.25f, 1, 0.5f)
                    .OnComplete(() =>
                    {
                        if (_comboText != null)
                            _comboText.transform.localScale = Vector3.one * targetScale;
                    });
            }

            // Reset alpha in case we were fading
            Color c = _comboText.color;
            c.a = 1f;
            _comboText.color = c;
        }

        private void HideCombo()
        {
            if (!_isVisible || _comboText == null) return;
            _isVisible = false;

            KillTweens();
            _fadeTween = DOTween.ToAlpha(
                () => _comboText.color,
                c => _comboText.color = c,
                0f, 0.4f
            ).SetTarget(_comboText).OnComplete(() =>
            {
                if (_comboText != null)
                    _comboText.gameObject.SetActive(false);
            });
        }

        private Color ComboToColor(int combo)
        {
            if (combo >= 5) return _colorX5Plus;
            if (combo >= 4) return _colorX4;
            if (combo >= 3) return _colorX3;
            return _colorX2;
        }

        private void KillTweens()
        {
            _pulseTween?.Kill();
            _fadeTween?.Kill();
            _pulseTween = null;
            _fadeTween = null;
        }

        private void CreateComboText()
        {
            var go = new GameObject("ComboMultiplierText");
            go.transform.SetParent(transform);
            go.transform.position = _displayPosition;

            _comboText = go.AddComponent<TextMeshPro>();
            _comboText.fontSize = 6f;
            _comboText.alignment = TextAlignmentOptions.Center;
            _comboText.raycastTarget = false;
            _comboText.fontStyle = FontStyles.Bold;
        }
    }
}
