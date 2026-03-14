using UnityEngine;
using DG.Tweening;
using TMPro;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Singleton that manages a pool of world-space TextMeshPro objects for
    /// floating feedback text (match quality, combo callouts, contextual messages).
    ///
    /// A dedicated world-space Canvas (sort order 50) is created at startup and
    /// VFX_FLOATING_TEXT_POOL_SIZE (8) TMP children are pre-instantiated.
    /// The pool uses a round-robin index so the oldest active text is always reused.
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
        [SerializeField] private int _canvasSortOrder = 50;

        [Header("Animation")]
        [SerializeField] private float _scaleInDuration = 0.15f;
        [SerializeField] private float _floatDuration = GameConstants.VFX_FLOATING_TEXT_DURATION;
        [SerializeField] private float _floatDistance = GameConstants.VFX_FLOATING_TEXT_DISTANCE;
        [SerializeField] private float _fadStartTime = 0.6f;   // absolute time into sequence when fade begins

        [Header("Text Defaults")]
        [SerializeField] private float _defaultFontSize = 4f;

        // -----------------------------------------------------------------
        // Private state
        // -----------------------------------------------------------------

        private Canvas _worldCanvas;
        private TextMeshPro[] _pool;
        private int _nextIndex;

        // -----------------------------------------------------------------
        // Singleton initialization
        // -----------------------------------------------------------------

        protected override void OnSingletonInitialized()
        {
            base.OnSingletonInitialized();
            BuildCanvas();
            BuildPool();
        }

        // -----------------------------------------------------------------
        // Public API
        // -----------------------------------------------------------------

        /// <summary>
        /// Displays floating text at a world-space position with the given color and scale.
        /// Reuses the oldest pooled TextMeshPro instance via round-robin.
        /// </summary>
        /// <param name="text">The string to display.</param>
        /// <param name="worldPos">World-space spawn position.</param>
        /// <param name="color">Text color (alpha will be animated from 1 to 0).</param>
        /// <param name="scale">Uniform end scale. Text punches from 0 to this value.</param>
        public void ShowText(string text, Vector3 worldPos, Color color, float scale = 1f)
        {
            if (_pool == null)
            {
                Debug.LogWarning("[FloatingTextManager] Pool not yet initialized.");
                return;
            }

            TextMeshPro tmp = _pool[_nextIndex];
            _nextIndex = (_nextIndex + 1) % _pool.Length;

            // Kill any running tween targeting this TMP before reassigning
            DOTween.Kill(tmp);

            // Configure text appearance
            tmp.text = text;
            color.a = 1f;
            tmp.color = color;
            tmp.transform.position = worldPos;
            tmp.transform.localScale = Vector3.zero;
            tmp.gameObject.SetActive(true);

            // Build DOTween sequence
            Sequence seq = DOTween.Sequence().SetTarget(tmp);

            // 1. Scale from 0 to target with bouncy ease
            seq.Append(
                tmp.transform.DOScale(Vector3.one * scale, _scaleInDuration)
                   .SetEase(Ease.OutBack)
            );

            // 2. Float upward from its current position over the full float duration
            Vector3 endPos = worldPos + Vector3.up * _floatDistance;
            seq.Join(
                tmp.transform.DOMove(endPos, _floatDuration)
                   .SetEase(Ease.OutQuad)
            );

            // 3. Delay fade until _fadStartTime has elapsed, then fade the remaining window
            float fadeDuration = (_scaleInDuration + _floatDuration) - _fadStartTime;
            if (fadeDuration > 0f)
            {
                seq.InsertCallback(_fadStartTime, () =>
                {
                    DOTween.ToAlpha(() => tmp.color, c => tmp.color = c, 0f, fadeDuration).SetTarget(tmp);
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
            var canvasGO = new GameObject("FloatingTextCanvas");
            canvasGO.transform.SetParent(transform);

            _worldCanvas = canvasGO.AddComponent<Canvas>();
            _worldCanvas.renderMode = RenderMode.WorldSpace;
            _worldCanvas.sortingOrder = _canvasSortOrder;

            // Size the canvas to cover a typical match-3 play area; individual
            // TMP objects are positioned in world space so this is mostly cosmetic.
            var rt = canvasGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(20f, 30f);
            rt.localScale = Vector3.one * 0.01f;
        }

        private void BuildPool()
        {
            _pool = new TextMeshPro[_poolSize];

            for (int i = 0; i < _poolSize; i++)
            {
                var go = new GameObject($"FloatingText_{i:00}");
                go.transform.SetParent(_worldCanvas.transform, false);

                TextMeshPro tmp = go.AddComponent<TextMeshPro>();
                tmp.fontSize = _defaultFontSize;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;

                // Disable the renderer component so it doesn't pick up raycast
                // queries; the TMP component itself already has raycastTarget off.
                go.SetActive(false);

                _pool[i] = tmp;
            }

            _nextIndex = 0;
        }
    }
}
