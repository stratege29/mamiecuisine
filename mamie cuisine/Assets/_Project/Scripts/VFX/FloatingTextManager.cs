using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Singleton that manages a pool of screen-space TextMeshProUGUI objects for
    /// floating feedback text (match quality, combo callouts, contextual messages).
    ///
    /// Uses a Screen Space - Overlay Canvas so text always renders in front of
    /// all world-space content AND other overlay canvases with lower sortingOrder.
    ///
    /// Usage:
    ///   FloatingTextManager.Instance.ShowText("Super!", new Vector3(0, 1, 0), Color.yellow, 1.2f);
    /// </summary>
    public class FloatingTextManager : Singleton<FloatingTextManager>
    {
        // -----------------------------------------------------------------
        // Inspector fields
        // -----------------------------------------------------------------

        [Header("Pool Settings")]
        [SerializeField] private int _poolSize = GameConstants.VFX_FLOATING_TEXT_POOL_SIZE;
        [SerializeField] private int _canvasSortOrder = 200;

        [Header("Animation")]
        [SerializeField] private float _scaleInDuration = 0.15f;
        [SerializeField] private float _floatDuration = GameConstants.VFX_FLOATING_TEXT_DURATION;
        [SerializeField] private float _floatDistance = 120f;
        [SerializeField] private float _fadStartTime = 0.6f;

        [Header("Text Defaults")]
        [SerializeField] private float _defaultFontSize = 36f;

        // -----------------------------------------------------------------
        // Private state
        // -----------------------------------------------------------------

        private Canvas _overlayCanvas;
        private RectTransform _canvasRect;
        private TextMeshProUGUI[] _pool;
        private int _nextIndex;
        private Camera _mainCamera;

        // -----------------------------------------------------------------
        // Singleton initialization
        // -----------------------------------------------------------------

        protected override void OnSingletonInitialized()
        {
            base.OnSingletonInitialized();
            _mainCamera = Camera.main;
            BuildCanvas();
            BuildPool();
        }

        // -----------------------------------------------------------------
        // Public API
        // -----------------------------------------------------------------

        /// <summary>
        /// Displays floating text at a world-space position with the given color and scale.
        /// World position is converted to screen-space overlay coordinates.
        /// </summary>
        public void ShowText(string text, Vector3 worldPos, Color color, float scale = 1f)
        {
            if (_pool == null)
            {
                Debug.LogWarning("[FloatingTextManager] Pool not yet initialized.");
                return;
            }

            if (_mainCamera == null)
                _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            TextMeshProUGUI tmp = _pool[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _pool.Length;

            // Kill any running tween targeting this RectTransform before reassigning
            DOTween.Kill(tmp.rectTransform);

            // Convert world position to canvas-local position
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect, screenPos, null, out Vector2 localPos);

            // Configure text appearance
            tmp.text = text;
            color.a = 1f;
            tmp.color = color;

            // Bold outline for readability — darker version of the text color
            TextStyleHelper.SetOutlineDarkened(tmp, 0.25f, color);

            tmp.rectTransform.anchoredPosition = localPos;
            tmp.rectTransform.localScale = Vector3.zero;
            tmp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-6f, 6f));
            tmp.gameObject.SetActive(true);

            // Build DOTween sequence
            Sequence seq = DOTween.Sequence().SetTarget(tmp.rectTransform);

            // 1. Scale overshoot then settle (juicier than simple OutBack)
            float overshoot = scale * 1.3f;
            seq.Append(
                tmp.rectTransform.DOScale(Vector3.one * overshoot, _scaleInDuration * 0.6f)
                   .SetEase(Ease.OutQuad)
            );
            seq.Append(
                tmp.rectTransform.DOScale(Vector3.one * scale, _scaleInDuration * 0.4f)
                   .SetEase(Ease.OutBack)
            );

            // 2. Float upward with slight wave
            Vector2 endPos = localPos + Vector2.up * _floatDistance;
            seq.Join(
                tmp.rectTransform.DOAnchorPos(endPos, _floatDuration)
                   .SetEase(Ease.OutQuad)
            );

            // 3. Fade out
            float fadeDuration = (_scaleInDuration + _floatDuration) - _fadStartTime;
            if (fadeDuration > 0f)
            {
                seq.InsertCallback(_fadStartTime, () =>
                {
                    DOTween.ToAlpha(() => tmp.color, c => tmp.color = c, 0f, fadeDuration)
                           .SetTarget(tmp.rectTransform);
                });
            }

            // 4. Deactivate on completion
            seq.OnComplete(() =>
            {
                tmp.gameObject.SetActive(false);
            });
        }

        // -----------------------------------------------------------------
        // Private helpers
        // -----------------------------------------------------------------

        private void BuildCanvas()
        {
            var canvasGO = new GameObject("FloatingTextCanvas_Overlay");
            canvasGO.transform.SetParent(transform);

            _overlayCanvas = canvasGO.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = _canvasSortOrder;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasRect = canvasGO.GetComponent<RectTransform>();
        }

        private void BuildPool()
        {
            _pool = new TextMeshProUGUI[_poolSize];

            for (int i = 0; i < _poolSize; i++)
            {
                var go = new GameObject($"FloatingText_{i:00}");
                go.transform.SetParent(_canvasRect, false);

                TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
                TextStyleHelper.SetupOverlayText(tmp, _defaultFontSize, FontManager.Get(FontManager.Fredoka));

                go.SetActive(false);

                _pool[i] = tmp;
            }

            _nextIndex = 0;
        }
    }
}
