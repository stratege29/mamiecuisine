using UnityEngine;
using DG.Tweening;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// World-space sprite ring that expands and fades from a match center.
    /// Royal-Match-style impact halo: small bright start scale → 2.5× → invisible
    /// over MATCH_BURST_DURATION. Pooled by MatchBurstFX; never instantiated at runtime.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ShockwaveRing : MonoBehaviour
    {
        private const float START_SCALE = 0.3f;
        private const float END_SCALE   = 2.6f;

        private SpriteRenderer _sr;
        private Tween _tween;
        private Tween _watchdog;
        private System.Action<ShockwaveRing> _onComplete;
        private bool _pooled = true;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Sets the ring sprite (typically a soft white annulus). Called once at pool warm-up.
        /// </summary>
        public void Configure(Sprite ringSprite, int sortingOrder)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            _sr.sprite = ringSprite;
            _sr.sortingOrder = sortingOrder;
        }

        /// <summary>
        /// Spawns the ring at <paramref name="worldPos"/> in <paramref name="tint"/>, scales it
        /// up and fades it out over <paramref name="duration"/>. Calls <paramref name="onComplete"/>
        /// when the ring is ready to return to the pool.
        /// </summary>
        public void Play(Vector3 worldPos, Color tint, float duration, System.Action<ShockwaveRing> onComplete)
        {
            _onComplete = onComplete;
            _pooled = false;

            transform.position = worldPos;
            transform.localScale = Vector3.one * START_SCALE;
            transform.rotation = Quaternion.identity;

            // Bright tint, full alpha at start
            _sr.color = new Color(tint.r, tint.g, tint.b, 0.85f);
            _sr.enabled = true;

            _tween?.Kill();
            _watchdog?.Kill();

            Sequence seq = DOTween.Sequence();
            seq.Append(transform.DOScale(Vector3.one * END_SCALE, duration).SetEase(Ease.OutQuad));
            seq.Join(DOTween.To(() => _sr.color, c => _sr.color = c,
                                new Color(tint.r, tint.g, tint.b, 0f), duration)
                            .SetEase(Ease.OutQuad));
            seq.OnComplete(ReturnToPool);
            seq.SetAutoKill(true);
            seq.SetUpdate(true);
            seq.SetTarget(this);
            _tween = seq;

            // Backup watchdog: always cleans up after duration + buffer, even if
            // the main sequence is killed externally or its OnComplete is dropped.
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
            _tween?.Kill();
            _tween = null;
            _watchdog?.Kill();
            _watchdog = null;
            if (_sr != null) _sr.enabled = false;
            _pooled = true;
            _onComplete = null;
        }
    }
}
