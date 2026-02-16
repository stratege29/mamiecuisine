using System.Collections;
using UnityEngine;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Visual representation of a tile. Owns a SpriteRenderer and handles position animation.
    /// Pooled by TilePoolManager -- never Instantiate/Destroy during gameplay.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class TileView : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;
        private Tile _tileData;
        private static Sprite _defaultSprite;

        /// <summary>The data model backing this view.</summary>
        public Tile TileData => _tileData;

        /// <summary>Shortcut to the enum type.</summary>
        public TileType TileType => _tileData?.Type ?? TileType.None;

        /// <summary>Grid position delegated to the data model.</summary>
        public Vector2Int GridPosition
        {
            get => _tileData?.GridPosition ?? Vector2Int.zero;
            set { if (_tileData != null) _tileData.GridPosition = value; }
        }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// Initializes the view with tile data. Sets color and scale.
        /// </summary>
        public void Initialize(Tile tileData, Color color, float cellSize)
        {
            _tileData = tileData;
            EnsureSprite();

            _spriteRenderer.color = color;

            // Scale sprite to fit cell (default sprite is 1x1 unit)
            float spriteSize = _spriteRenderer.sprite.bounds.size.x;
            float scale = (cellSize * 0.85f) / spriteSize;
            transform.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Sets the SpriteRenderer color.
        /// </summary>
        public void SetColor(Color color)
        {
            if (_spriteRenderer != null)
                _spriteRenderer.color = color;
        }

        /// <summary>
        /// Sets the SpriteRenderer sprite. Falls back to default if null.
        /// </summary>
        public void SetSprite(Sprite sprite)
        {
            if (_spriteRenderer != null)
                _spriteRenderer.sprite = sprite != null ? sprite : GetDefaultSprite();
        }

        /// <summary>
        /// Instantly sets world position.
        /// </summary>
        public void SetWorldPosition(Vector3 pos)
        {
            transform.position = pos;
        }

        /// <summary>
        /// Smoothly animates to a target position over the given duration.
        /// </summary>
        public IEnumerator AnimateMoveTo(Vector3 target, float duration)
        {
            Vector3 start = transform.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease out quad for natural feel
                t = 1f - (1f - t) * (1f - t);
                transform.position = Vector3.Lerp(start, target, t);
                yield return null;
            }

            transform.position = target;
        }

        /// <summary>
        /// Animates swap with elastic overshoot for juicy feel.
        /// </summary>
        public IEnumerator AnimateSwap(Vector3 target, float duration)
        {
            Vector3 start = transform.position;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-out with elastic overshoot
                float eased = 1f - Mathf.Cos(t * Mathf.PI * 0.5f);
                Vector3 basePos = Vector3.Lerp(start, target, eased);

                // Add overshoot in middle of animation
                if (t > 0.4f && t < 0.85f)
                {
                    float overshootT = (t - 0.4f) / 0.45f;
                    float overshoot = Mathf.Sin(overshootT * Mathf.PI) * GameConstants.SWAP_ELASTIC_OVERSHOOT;
                    Vector3 direction = (target - start).normalized;
                    basePos += direction * overshoot;
                }

                transform.position = basePos;
                yield return null;
            }
            transform.position = target;
        }

        /// <summary>
        /// Animates tile destruction with pop-then-shrink and fade out.
        /// Returns a coroutine (but doesn't need to be yielded - animation is fire-and-forget).
        /// </summary>
        public IEnumerator AnimateDestroy(float duration)
        {
            Vector3 startScale = transform.localScale;
            Color startColor = _spriteRenderer.color;
            float elapsed = 0f;
            float popPhase = duration * 0.2f;

            // Phase 1: Quick pop (scale up 20%)
            while (elapsed < popPhase)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / popPhase);
                float pop = 1f + 0.2f * Mathf.Sin(t * Mathf.PI);
                transform.localScale = startScale * pop;
                yield return null;
            }

            // Phase 2: Shrink and fade
            float shrinkDuration = duration - popPhase;
            float shrinkElapsed = 0f;
            while (shrinkElapsed < shrinkDuration)
            {
                shrinkElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(shrinkElapsed / shrinkDuration);
                float scaleT = (1f - t) * (1f - t); // Quadratic ease-in
                transform.localScale = startScale * scaleT;

                Color c = startColor;
                c.a = 1f - t;
                _spriteRenderer.color = c;
                yield return null;
            }

            transform.localScale = Vector3.zero;
            Color finalColor = startColor;
            finalColor.a = 0f;
            _spriteRenderer.color = finalColor;
        }

        /// <summary>
        /// Animates gravity fall with accelerating drop and bounce at landing.
        /// </summary>
        public IEnumerator AnimateGravityFall(Vector3 target, float fallDuration)
        {
            Vector3 start = transform.position;
            float elapsed = 0f;

            // Phase 1: Accelerating fall (ease-in)
            while (elapsed < fallDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fallDuration);
                t = t * t; // Ease-in (acceleration)
                transform.position = Vector3.Lerp(start, target, t);
                yield return null;
            }
            transform.position = target;

            // Phase 2: Bounce
            float bounceHeight = GameConstants.GRAVITY_BOUNCE_HEIGHT;
            float bounceDuration = GameConstants.GRAVITY_BOUNCE_DURATION;
            elapsed = 0f;

            while (elapsed < bounceDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / bounceDuration);
                float y = Mathf.Sin(t * Mathf.PI) * bounceHeight;
                transform.position = target + Vector3.up * y;
                yield return null;
            }
            transform.position = target;
        }

        /// <summary>
        /// Resets state when returned to pool.
        /// </summary>
        public void OnReturnToPool()
        {
            _tileData = null;
            transform.localScale = Vector3.one;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
                _spriteRenderer.sprite = GetDefaultSprite();
            }
        }

        private void EnsureSprite()
        {
            if (_spriteRenderer.sprite == null)
                _spriteRenderer.sprite = GetDefaultSprite();
        }

        /// <summary>
        /// Creates a 1x1 white square sprite programmatically.
        /// Cached statically so it's only created once.
        /// </summary>
        private static Sprite GetDefaultSprite()
        {
            if (_defaultSprite != null) return _defaultSprite;

            var tex = new Texture2D(32, 32);
            var pixels = new Color[32 * 32];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();

            _defaultSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), Vector2.one * 0.5f, 32f);
            _defaultSprite.name = "DefaultTileSprite";
            return _defaultSprite;
        }
    }
}
