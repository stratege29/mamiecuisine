using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Persistent combo multiplier display ("x2", "x3", ...) that stays visible
    /// during cascades and pulses on each new combo level.
    ///
    /// Uses a Screen Space - Overlay Canvas (sortingOrder 200) so the text
    /// always renders in front of the HUD header and grid.
    ///
    /// Subscribes to CascadeComboEvent and ComboEvent.
    /// </summary>
    public class ComboMultiplierDisplay : MonoBehaviour
    {
        [Header("Display")]
        [Tooltip("Screen-space Y anchor for the combo text (0 = bottom, 0.5 = center). " +
                 "Placed at screen center by default.")]
        [SerializeField] private float _screenAnchorY = 0.55f;

        [Header("Timing")]
        [Tooltip("Seconds after last combo before the display fades out.")]
        [SerializeField] private float _hideDelay = 1.5f;

        [Header("Font")]
        [SerializeField] private float _baseFontSize = 72f;

        // Colors driven by GameUIColors (centralized palette)

        private TextMeshProUGUI _comboText;
        private Canvas _overlayCanvas;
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
            CreateOverlayUI();
            _comboText.gameObject.SetActive(false);
        }

        private void Update()
        {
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

            _comboText.text = $"x{_currentCombo}";
            _comboText.color = ComboToColor(_currentCombo);

            float targetScale = 1f + (_currentCombo - 2) * 0.15f;
            targetScale = Mathf.Clamp(targetScale, 1f, 2f);

            if (!_isVisible)
            {
                _comboText.gameObject.SetActive(true);
                _comboText.rectTransform.localScale = Vector3.zero;
                _isVisible = true;

                KillTweens();
                _comboText.rectTransform
                    .DOScale(Vector3.one * targetScale, 0.2f)
                    .SetEase(Ease.OutBack);
            }
            else
            {
                KillTweens();
                _pulseTween = _comboText.rectTransform
                    .DOPunchScale(Vector3.one * 0.3f, 0.25f, 1, 0.5f)
                    .OnComplete(() =>
                    {
                        if (_comboText != null)
                            _comboText.rectTransform.localScale = Vector3.one * targetScale;
                    });
            }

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
            ).SetTarget(_comboText.rectTransform).OnComplete(() =>
            {
                if (_comboText != null)
                    _comboText.gameObject.SetActive(false);
            });
        }

        private Color ComboToColor(int combo)
        {
            if (combo >= 5) return GameUIColors.ComboX5Plus;
            if (combo >= 4) return GameUIColors.ComboX4;
            if (combo >= 3) return GameUIColors.ComboX3;
            return GameUIColors.ComboX2;
        }

        private void KillTweens()
        {
            _pulseTween?.Kill();
            _fadeTween?.Kill();
            _pulseTween = null;
            _fadeTween = null;
        }

        private void CreateOverlayUI()
        {
            // Create a dedicated overlay canvas above the HUD (sortingOrder 200)
            var canvasGO = new GameObject("ComboMultiplier_Canvas");
            canvasGO.transform.SetParent(transform);

            _overlayCanvas = canvasGO.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 200;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            // Create the text element
            var textGO = new GameObject("ComboText");
            textGO.transform.SetParent(canvasGO.transform, false);

            _comboText = textGO.AddComponent<TextMeshProUGUI>();
            TextStyleHelper.SetupOverlayText(_comboText, _baseFontSize, FontManager.Get(FontManager.Bangers));
            TextStyleHelper.SetOutline(_comboText, 0.3f, GameUIColors.OutlineComboMultiplier);

            // Position at center-ish of screen
            var rt = _comboText.rectTransform;
            rt.anchorMin = new Vector2(0.5f, _screenAnchorY);
            rt.anchorMax = new Vector2(0.5f, _screenAnchorY);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(400f, 100f);
        }

        private void OnDestroy()
        {
            KillTweens();
            if (_overlayCanvas != null)
                Destroy(_overlayCanvas.gameObject);
        }
    }
}
