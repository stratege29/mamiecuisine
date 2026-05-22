using UnityEngine;
using DG.Tweening;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// World-space sprite spark used by MatchBurstFX. Travels along a ballistic arc
    /// (initial velocity + gravity) while shrinking and fading. Pooled.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SparkParticle : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private Tween _moveTween;
        private Tween _scaleTween;
        private Tween _fadeTween;
        private Tween _watchdog;
        private System.Action<SparkParticle> _onComplete;
        private bool _pooled = true;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Configure(Sprite sparkSprite, int sortingOrder)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _sr.sprite = sparkSprite;
            _sr.sortingOrder = sortingOrder;
        }

        /// <summary>
        /// Launches a spark from <paramref name="origin"/> in <paramref name="direction"/> at <paramref name="speed"/>.
        /// Gravity pulls it down over <paramref name="duration"/>. Spark fades and shrinks while travelling.
        /// </summary>
        public void Play(Vector3 origin, Vector2 direction, float speed, float gravity,
                         Color tint, float duration, System.Action<SparkParticle> onComplete)
        {
            _onComplete = onComplete;
            _pooled = false;

            transform.position = origin;
            transform.localScale = Vector3.one * 0.35f;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            _sr.color = tint;
            _sr.enabled = true;

            KillTweens();

            // Ballistic motion: sample target via simple physics integration so we can
            // use a single DOTween virtual tween over `duration` for cheap pooling.
            Vector3 startPos = origin;
            Vector2 v0 = direction * speed;
            _moveTween = DOVirtual.Float(0f, duration, duration, t =>
            {
                if (this == null) return;
                float x = startPos.x + v0.x * t;
                float y = startPos.y + v0.y * t - 0.5f * gravity * t * t;
                transform.position = new Vector3(x, y, startPos.z);
            }).SetEase(Ease.Linear).SetUpdate(true).SetTarget(this);

            _scaleTween = transform.DOScale(Vector3.zero, duration)
                                   .SetEase(Ease.InQuad)
                                   .SetUpdate(true)
                                   .SetTarget(this);

            _fadeTween = DOTween.To(() => _sr.color, c => _sr.color = c,
                                    new Color(tint.r, tint.g, tint.b, 0f), duration)
                                .SetEase(Ease.InQuad)
                                .SetUpdate(true)
                                .SetTarget(this);

            // Use the move tween as the completion driver.
            _moveTween.OnComplete(ReturnToPool);
            _moveTween.SetAutoKill(true);

            // Backup watchdog: always cleans up after duration + buffer, even if
            // the main tween is killed externally or its OnComplete is dropped.
            _watchdog = DOVirtual.DelayedCall(duration + 0.05f, ReturnToPool, true)
                                 .SetUpdate(true)
                                 .SetTarget(this);
        }

        private void ReturnToPool()
        {
            if (_pooled) return;
            _pooled = true;

            if (_sr != null) _sr.enabled = false;
            _watchdog?.Kill();
            _watchdog = null;

            _onComplete?.Invoke(this);
            _onComplete = null;
        }

        public void Kill()
        {
            KillTweens();
            if (_sr != null) _sr.enabled = false;
            _pooled = true;
            _onComplete = null;
        }

        private void KillTweens()
        {
            _moveTween?.Kill();
            _scaleTween?.Kill();
            _fadeTween?.Kill();
            _watchdog?.Kill();
            _moveTween = _scaleTween = _fadeTween = _watchdog = null;
        }
    }
}
