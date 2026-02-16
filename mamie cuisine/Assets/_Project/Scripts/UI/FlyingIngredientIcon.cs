using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Pooled UI element that animates an ingredient icon flying from the grid to the basket.
    /// Uses a quadratic Bezier arc trajectory for visual appeal.
    /// </summary>
    [RequireComponent(typeof(Image), typeof(CanvasGroup))]
    public class FlyingIngredientIcon : MonoBehaviour
    {
        private Image _image;
        private CanvasGroup _canvasGroup;
        private RectTransform _rectTransform;
        private bool _initialized;

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _image = GetComponent<Image>();
            _canvasGroup = GetComponent<CanvasGroup>();
            _rectTransform = GetComponent<RectTransform>();
            _initialized = true;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        /// <summary>
        /// Configures the icon before animation. Sets sprite or fallback color.
        /// </summary>
        public void Setup(Sprite sprite, Color fallbackColor)
        {
            // MUST activate first so Awake runs, then ensure refs are ready
            gameObject.SetActive(true);
            EnsureInitialized();

            if (sprite != null)
            {
                _image.sprite = sprite;
                _image.color = Color.white;
            }
            else
            {
                _image.sprite = null;
                _image.color = fallbackColor;
            }

            _canvasGroup.alpha = 1f;
            _rectTransform.localScale = Vector3.one;
        }

        /// <summary>
        /// Animates the icon from startPos to endPos using a Bezier arc.
        /// </summary>
        public IEnumerator AnimateFlyTo(Vector2 startPos, Vector2 endPos, float duration, float arcHeight)
        {
            EnsureInitialized();
            _rectTransform.anchoredPosition = startPos;

            // Control point for the arc (midpoint raised upward)
            Vector2 midPoint = (startPos + endPos) * 0.5f;
            midPoint.y += arcHeight;

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Ease-out quadratic
                float easedT = 1f - (1f - t) * (1f - t);

                // Quadratic Bezier: B(t) = (1-t)^2 * P0 + 2(1-t)t * P1 + t^2 * P2
                float u = 1f - easedT;
                Vector2 pos = (u * u * startPos) + (2f * u * easedT * midPoint) + (easedT * easedT * endPos);
                _rectTransform.anchoredPosition = pos;

                // Scale down progressively (1.0 -> 0.7)
                _rectTransform.localScale = Vector3.one * (1f - easedT * 0.3f);

                // Fade out in the last 20%
                if (t > 0.8f)
                    _canvasGroup.alpha = 1f - ((t - 0.8f) / 0.2f);

                yield return null;
            }

            _rectTransform.anchoredPosition = endPos;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Resets state when returned to pool.
        /// </summary>
        public void OnReturnToPool()
        {
            gameObject.SetActive(false);
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            if (_rectTransform != null) _rectTransform.localScale = Vector3.one;
        }
    }
}
