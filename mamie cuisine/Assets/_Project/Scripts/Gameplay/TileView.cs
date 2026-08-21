using UnityEngine;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.Gameplay
{
    /// <summary>
    /// Visual representation of a tile. Owns a SpriteRenderer and handles position animation.
    /// Pooled by TilePoolManager -- never Instantiate/Destroy during gameplay.
    ///
    /// All animations are DOTween-based (no coroutines).
    /// _moveTween owns position tweens; _scaleTween owns scale tweens.
    /// They can run simultaneously without conflict.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class TileView : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _backgroundRenderer;
        private Tile _tileData;
        private static Sprite _defaultSprite;
        private static Sprite _tileBgSprite;
        private static Sprite _customTileBgSprite;
        private static Color _customTileBgColor = Color.clear;
        private Vector3 _baseScale = Vector3.one;

        // Separate tween handles to avoid cross-killing position vs scale.
        private Tween _moveTween;
        private Tween _scaleTween;
        private Tween _selectionPulseTween;

        // Dissolve shader support (Task 4)
        private static readonly int DissolveAmountID = Shader.PropertyToID("_DissolveAmount");
        private MaterialPropertyBlock _mpb;

        // OutlinePulse material support (Task 5)
        [SerializeField] private Material _outlinePulseMaterial;
        private Material _originalMaterial;
        private bool _isSpecialTile;

        /// <summary>The data model backing this view.</summary>
        public Tile TileData => _tileData;

        /// <summary>Shortcut to the enum type.</summary>
        public TileType TileType => _tileData?.Type ?? TileType.None;

        /// <summary>Current sprite assigned to the tile (read-only). Used by FX layers
        /// that need to fly a copy of the actual ingredient sprite (e.g. recipe dish
        /// production → marmite plunge animation).</summary>
        public Sprite CurrentSprite => _spriteRenderer != null ? _spriteRenderer.sprite : null;

        /// <summary>Current sprite tint (read-only).</summary>
        public Color CurrentColor => _spriteRenderer != null ? _spriteRenderer.color : Color.white;

        /// <summary>Grid position delegated to the data model.</summary>
        public Vector2Int GridPosition
        {
            get => _tileData?.GridPosition ?? Vector2Int.zero;
            set { if (_tileData != null) _tileData.GridPosition = value; }
        }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _mpb = new MaterialPropertyBlock();
            EnsureBackground();
        }

        /// <summary>
        /// Sets a custom sprite and color for all tile backgrounds (called by MarketThemeInstaller).
        /// Pass null sprite to revert to the procedural rounded square.
        /// </summary>
        public static void SetCustomTileBackground(Sprite sprite, Color color)
        {
            _customTileBgSprite = sprite;
            _customTileBgColor = color;
        }

        private void EnsureBackground()
        {
            if (_backgroundRenderer != null) return;

            var bgObj = new GameObject("TileBG");
            bgObj.transform.SetParent(transform, false);
            bgObj.transform.localPosition = new Vector3(0f, 0f, 0.01f); // slightly behind
            _backgroundRenderer = bgObj.AddComponent<SpriteRenderer>();
            _backgroundRenderer.sprite = _customTileBgSprite != null ? _customTileBgSprite : GetTileBgSprite();
            _backgroundRenderer.color = _customTileBgColor.a > 0.01f
                ? _customTileBgColor
                : new Color(0.05f, 0.05f, 0.05f, 1f); // Black default
            _backgroundRenderer.sortingOrder = _spriteRenderer.sortingOrder - 1;
        }

        /// <summary>
        /// Initializes the view with tile data. Sets color and scale.
        /// Kills any stale DOTween animations first to prevent leftover
        /// destroy-fade tweens from overwriting the new visual state.
        /// </summary>
        public void Initialize(Tile tileData, Color color, float cellSize)
        {
            // Kill any surviving tweens from a previous lifecycle.
            // Critical: AnimateMatchBurst's color fade lambda captures _spriteRenderer
            // and can fire after re-init if not explicitly killed here.
            KillAllTweens();
            DOTween.Kill(transform, false);
            // Reset rotation in case a previous burst left the transform spinning mid-anim.
            transform.rotation = Quaternion.identity;

            _tileData = tileData;
            EnsureSprite();
            EnsureBackground();

            _spriteRenderer.color = color;
            _spriteRenderer.enabled = true;

            // Scale sprite to fit cell (default sprite is 1x1 unit)
            float spriteSize = _spriteRenderer.sprite.bounds.size.x;
            float scale = (cellSize * GameConstants.TILE_SPRITE_FILL_FACTOR) / spriteSize;
            _baseScale = Vector3.one * scale;
            transform.localScale = _baseScale;

            // Show and scale background — always reset to default cream first
            if (_backgroundRenderer != null)
            {
                _backgroundRenderer.enabled = true;
                if (_customTileBgSprite != null)
                    _backgroundRenderer.sprite = _customTileBgSprite;
                // Always reset to default color (cream). ApplyBackgroundColor
                // will override for specific types (caisse, special, etc.) after.
                _backgroundRenderer.color = _customTileBgColor.a > 0.01f
                    ? _customTileBgColor
                    : new Color(0.05f, 0.05f, 0.05f, 1f);
                UpdateBackgroundScale(scale);
            }
        }

        /// <summary>Sets the SpriteRenderer color.</summary>
        public void SetColor(Color color)
        {
            if (_spriteRenderer != null)
                _spriteRenderer.color = color;
        }

        /// <summary>Sets the background tile color (behind the sprite).</summary>
        public void SetBackgroundColor(Color color)
        {
            if (_backgroundRenderer != null)
                _backgroundRenderer.color = color;
        }

        /// <summary>Sets the SpriteRenderer sprite. Falls back to default if null.</summary>
        public void SetSprite(Sprite sprite)
        {
            if (_spriteRenderer != null)
                _spriteRenderer.sprite = sprite != null ? sprite : GetDefaultSprite();
        }

        /// <summary>Instantly sets world position.</summary>
        public void SetWorldPosition(Vector3 pos)
        {
            transform.position = pos;
        }

        /// <summary>
        /// Updates the base scale AND sets localScale immediately.
        /// Call this whenever the sprite changes (e.g. after AssignSprite)
        /// so that all juice methods use the correct reference scale.
        /// </summary>
        public void SetScale(float scale)
        {
            _baseScale = Vector3.one * scale;
            transform.localScale = _baseScale;
            UpdateBackgroundScale(scale);
        }

        /// <summary>
        /// Recalculates background child scale so it covers the full cell
        /// regardless of the parent tile scale.
        /// </summary>
        private void UpdateBackgroundScale(float parentScale)
        {
            if (_backgroundRenderer == null || parentScale < 0.001f) return;
            float bgSpriteSize = _backgroundRenderer.sprite.bounds.size.x;
            // We want the bg to be ~cellSize in world units.
            // World size of bg = parentScale * bgLocalScale * bgSpriteSize
            // So bgLocalScale = cellSize / (parentScale * bgSpriteSize)
            float cellSize = GameConstants.GRID_CELL_SIZE;
            float bgScale = cellSize / (parentScale * bgSpriteSize);
            _backgroundRenderer.transform.localScale = Vector3.one * bgScale;
        }

        // -----------------------------------------------------------------------
        // DOTween animations — return Tween so callers can yield WaitForCompletion()
        // or just fire-and-forget. Position and scale tweens are tracked separately.
        // -----------------------------------------------------------------------

        /// <summary>
        /// Smoothly moves to target position (gravity fall refill).
        /// Returns the Tween; callers may yield it or ignore.
        /// </summary>
        public Tween AnimateMoveTo(Vector3 target, float duration)
        {
            _moveTween?.Kill();
            _moveTween = transform.DOMove(target, duration)
                                  .SetEase(Ease.OutQuad)
                                  .SetAutoKill(true);
            return _moveTween;
        }

        /// <summary>
        /// Animates a tile swap with a slight elastic overshoot.
        /// Returns the Tween.
        /// </summary>
        public Tween AnimateSwap(Vector3 target, float duration)
        {
            _moveTween?.Kill();
            _moveTween = transform.DOMove(target, duration)
                                  .SetEase(Ease.OutQuad)
                                  .SetAutoKill(true);
            return _moveTween;
        }

        /// <summary>
        /// JuiceBurst — the single Royal-Match-style match destruction animation.
        ///
        /// Pipeline (over <paramref name="duration"/>, default 180ms):
        ///   0-17%  Chromatic flash: sprite snaps to pure white (additive feel) +
        ///          aggressive squash to MATCH_BURST_PEAK_SCALE (1.4×). Triggers
        ///          MatchBurstFX shockwave ring + spark fan at this position.
        ///   17-100% Shrink-to-zero with a subtle spin (MATCH_BURST_SPIN_DEGREES)
        ///          while fading and (if present) dissolving the sprite.
        ///   The tile background fades on a slightly faster curve so it disappears
        ///   without leaving a flat square behind.
        ///
        /// Replaces the old AnimateMatchHighlight + AnimateDestroy two-phase pipeline.
        /// Returns the Tween so callers may yield WaitForCompletion() — or simply
        /// `yield return new WaitForSeconds(duration)` since the burst is
        /// fire-and-forget and self-cleans.
        /// </summary>
        public Tween AnimateMatchBurst(float duration)
        {
            KillAllTweens();
            transform.localScale = _baseScale;
            transform.rotation = Quaternion.identity;

            SpriteRenderer sr = _spriteRenderer;
            Color tileColor = sr != null ? sr.color : Color.white;
            Color flashColor = Color.white;

            // Per-tile shockwave + sparks — spawned at the start of the burst so
            // the ring expands as the tile shrinks (peak overlap = max satisfaction).
            // Published as an event so the VFX layer (Assembly-CSharp) can subscribe
            // without creating an asmdef circular reference.
            GameEvents.Publish(new GameEvents.TileBurstEvent
            {
                WorldPosition = transform.position,
                TileColor = tileColor
            });

            float flashTime  = duration * 0.17f;
            float squashTime = duration * 0.18f;
            // The sequence is squash (appended) THEN shrink (appended): their sum
            // must equal `duration`, because callers wait exactly `duration` before
            // releasing the view to the pool. The old `duration - flashTime` made
            // the sequence 1% longer than the wait — the tween was killed right
            // before its end and the tile could pop back to full scale for a frame.
            float shrinkTime = duration - squashTime;
            float spinAngle  = (Random.value < 0.5f ? -1f : 1f) * GameConstants.MATCH_BURST_SPIN_DEGREES;
            Vector3 peakScale = _baseScale * GameConstants.MATCH_BURST_PEAK_SCALE;

            Sequence seq = DOTween.Sequence();

            // ── Phase A: chromatic flash + squash (fast, telegraphs the break) ──
            seq.Append(transform.DOScale(peakScale, squashTime).SetEase(Ease.OutQuad));
            if (sr != null)
            {
                seq.Join(DOTween.To(() => sr.color, c => sr.color = c, flashColor, flashTime)
                                .SetEase(Ease.OutQuad));
            }

            // ── Phase B: shrink + spin + fade (the satisfying "break") ──
            seq.Append(transform.DOScale(Vector3.zero, shrinkTime).SetEase(Ease.InBack, 1.4f));
            seq.Join(transform.DORotate(new Vector3(0f, 0f, spinAngle), shrinkTime, RotateMode.FastBeyond360)
                              .SetEase(Ease.InQuad));

            if (sr != null)
            {
                Color transparent = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
                seq.Join(DOTween.To(() => sr.color, c => sr.color = c, transparent, shrinkTime)
                                .SetEase(Ease.InQuad));

                if (sr.sharedMaterial != null && sr.sharedMaterial.HasProperty(DissolveAmountID))
                {
                    seq.Join(DOTween.To(
                        () => 0f,
                        val =>
                        {
                            _mpb.SetFloat(DissolveAmountID, val);
                            sr.SetPropertyBlock(_mpb);
                        },
                        1f, shrinkTime).SetEase(Ease.InQuad));
                }
            }

            // Background fades on a tighter curve so it doesn't outlive the sprite.
            if (_backgroundRenderer != null)
            {
                Color bgStart = _backgroundRenderer.color;
                Color bgEnd = new Color(bgStart.r, bgStart.g, bgStart.b, 0f);
                seq.Join(DOTween.To(() => _backgroundRenderer.color,
                                    c => _backgroundRenderer.color = c,
                                    bgEnd, shrinkTime * 0.85f)
                                .SetEase(Ease.InQuad));
            }

            seq.SetAutoKill(true);
            _scaleTween = seq;
            return seq;
        }

        /// <summary>
        /// DOTween gravity fall: accelerating drop (EaseInQuad) + squash on landing.
        /// Returns the Tween. PlayLandBounce() is called by GravitySystem after the fall.
        /// </summary>
        public Tween AnimateGravityFall(Vector3 target, float fallDuration)
        {
            _moveTween?.Kill();
            _moveTween = transform.DOMove(target, fallDuration)
                                  .SetEase(Ease.InQuad)
                                  .SetAutoKill(true);
            return _moveTween;
        }

        /// <summary>
        /// Pulsing highlight animation for the given duration (Oeil de Mamie).
        /// Returns the Tween; fire-and-forget.
        /// </summary>
        public Tween AnimateHighlight(float duration, Color highlightColor)
        {
            _scaleTween?.Kill();
            if (_spriteRenderer == null) return null;

            Color originalColor = _spriteRenderer.color;
            transform.localScale = _baseScale;
            SpriteRenderer sr = _spriteRenderer;

            float halfPulse = 0.35f;
            int loops = Mathf.Max(1, Mathf.RoundToInt(duration / (halfPulse * 2f)));

            Sequence seq = DOTween.Sequence();
            seq.Append(transform.DOScale(_baseScale * 1.05f, halfPulse).SetEase(Ease.InOutSine));
            seq.Append(transform.DOScale(_baseScale,          halfPulse).SetEase(Ease.InOutSine));
            seq.Join(DOTween.To(() => sr.color, c => sr.color = c, highlightColor, halfPulse).SetEase(Ease.InOutSine));
            seq.SetLoops(loops, LoopType.Restart);
            seq.OnComplete(() =>
            {
                transform.localScale = _baseScale;
                if (sr != null) sr.color = originalColor;
            });
            seq.SetAutoKill(true);
            _scaleTween = seq;
            return seq;
        }

        /// <summary>
        /// Resets state when returned to pool.
        /// </summary>
        public void OnReturnToPool()
        {
            KillAllTweens();
            // Also kill any DOTween tweens targeting this transform directly
            // (catches orphaned tweens not tracked by _moveTween/_scaleTween)
            DOTween.Kill(transform, false);
            _tileData = null;
            transform.localScale = Vector3.zero; // hidden until re-initialized
            if (_backgroundRenderer != null)
            {
                _backgroundRenderer.enabled = false;
                // Reset background color to default cream so recycled tiles
                // don't keep the previous tile's category color (e.g. caisse brown)
                _backgroundRenderer.color = _customTileBgColor.a > 0.01f
                    ? _customTileBgColor
                    : new Color(0.05f, 0.05f, 0.05f, 1f);
            }
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = Color.white;
                _spriteRenderer.sprite = GetDefaultSprite();
                _spriteRenderer.enabled = true;

                // Reset dissolve shader property so the tile is fully visible on reuse.
                if (_spriteRenderer.sharedMaterial != null
                    && _spriteRenderer.sharedMaterial.HasProperty(DissolveAmountID))
                {
                    _mpb.SetFloat(DissolveAmountID, 0f);
                    _spriteRenderer.SetPropertyBlock(_mpb);
                }
            }

            // Revert OutlinePulse material to avoid leaking instanced materials.
            if (_originalMaterial != null)
            {
                _spriteRenderer.material = _originalMaterial;
                _originalMaterial = null;
            }
            _isSpecialTile = false;
        }

        // -----------------------------------------------------------------------
        // Juice animations — only kill their own tween type to avoid cancelling
        // a concurrent position or scale tween from a different system.
        // -----------------------------------------------------------------------

        /// <summary>
        /// Squash and stretch on swap start (X wide/Y flat → X thin/Y tall → settle).
        /// Only kills the scale tween — safe to call while a position tween is active.
        /// </summary>
        public void PlaySwapSquashStretch()
        {
            _scaleTween?.Kill();
            transform.localScale = _baseScale;
            float b = _baseScale.x;
            Sequence sq = DOTween.Sequence();
            sq.Append(transform.DOScale(new Vector3(b * 1.25f, b * 0.75f, 1f), 0.06f).SetEase(Ease.OutQuad));
            sq.Append(transform.DOScale(new Vector3(b * 0.75f, b * 1.25f, 1f), 0.11f).SetEase(Ease.OutBack));
            sq.Append(transform.DOScale(_baseScale,                            0.08f).SetEase(Ease.OutQuad));
            sq.SetAutoKill(true);
            _scaleTween = sq;
        }

        /// <summary>
        /// Punch scale bounce when a tile lands after a gravity fall.
        /// Only kills the scale tween.
        /// </summary>
        public void PlayLandBounce()
        {
            _scaleTween?.Kill();
            transform.localScale = _baseScale;
            var seq = DOTween.Sequence();
            seq.Append(transform.DOScale(_baseScale * 1.15f, 0.15f).SetEase(Ease.OutQuad));
            seq.Append(transform.DOScale(_baseScale, 0.15f).SetEase(Ease.OutBounce));
            seq.OnKill(() => transform.localScale = _baseScale);
            seq.SetAutoKill(true);
            _scaleTween = seq;
        }

        /// <summary>
        /// DOShakePosition feedback on an invalid swap (position only, scale untouched).
        /// </summary>
        public void PlayInvalidSwapShake()
        {
            _moveTween?.Kill();
            // Strength 0.08 = ~10% of cell size (0.85) — subtle feedback, won't displace tiles
            _moveTween = transform.DOShakePosition(0.25f, 0.08f, 12, 90f, false, true).SetAutoKill(true);
        }

        /// <summary>
        /// Blocker reject feedback: quick shake + red flash to signal the tile cannot be swapped.
        /// </summary>
        public void PlayBlockerReject()
        {
            _moveTween?.Kill();
            _scaleTween?.Kill();

            // Shake position
            _moveTween = transform.DOShakePosition(0.3f, 0.1f, 14, 90f, false, true).SetAutoKill(true);

            // Red flash on sprite
            if (_spriteRenderer != null)
            {
                SpriteRenderer sr = _spriteRenderer;
                Color original = sr.color;
                Color reject = new Color(1f, 0.3f, 0.3f, 1f);

                Sequence seq = DOTween.Sequence();
                seq.Append(DOTween.To(() => sr.color, c => sr.color = c, reject, 0.08f).SetEase(Ease.OutQuad));
                seq.Append(DOTween.To(() => sr.color, c => sr.color = c, original, 0.22f).SetEase(Ease.InQuad));
                seq.SetAutoKill(true);
                _scaleTween = seq;
            }
        }

        /// <summary>
        /// Starts a ping-pong scale pulse for selection state.
        /// Call StopSelectionPulse() to end it.
        /// </summary>
        public void PlaySelectionPulse()
        {
            _selectionPulseTween?.Kill();
            transform.localScale = _baseScale;
            _selectionPulseTween = transform.DOScale(_baseScale * 1.08f, 0.5f)
                                            .SetEase(Ease.InOutSine)
                                            .SetLoops(-1, LoopType.Yoyo)
                                            .SetAutoKill(false);
        }

        /// <summary>Stops the selection pulse and resets scale.</summary>
        public void StopSelectionPulse()
        {
            _selectionPulseTween?.Kill();
            _selectionPulseTween = null;
            transform.localScale = _baseScale;
        }

        /// <summary>
        /// Switches the tile to the OutlinePulse material for idle special-tile animation.
        /// Pass false to revert to the original material (e.g. when the tile becomes a filler).
        /// Assign _outlinePulseMaterial in the prefab inspector.
        /// </summary>
        public void SetAsSpecialTile(bool isSpecial)
        {
            _isSpecialTile = isSpecial;
            if (_spriteRenderer == null) return;

            if (isSpecial && _outlinePulseMaterial != null)
            {
                _originalMaterial = _spriteRenderer.sharedMaterial;
                _spriteRenderer.material = _outlinePulseMaterial;
            }
            else if (!isSpecial && _originalMaterial != null)
            {
                _spriteRenderer.material = _originalMaterial;
                _originalMaterial = null;
            }
        }

        /// <summary>
        /// Slight nudge in the swipe direction as anticipation before a swap begins.
        /// </summary>
        public void PlayAnticipation(Vector2 swipeDirection, float amount = 0.06f)
        {
            _moveTween?.Kill();
            Vector3 nudge = new Vector3(swipeDirection.x, swipeDirection.y, 0f) * amount;
            Sequence seq = DOTween.Sequence();
            seq.Append(transform.DOBlendableLocalMoveBy(nudge,  0.08f).SetEase(Ease.OutQuad));
            seq.Append(transform.DOBlendableLocalMoveBy(-nudge, 0.05f).SetEase(Ease.InQuad));
            seq.SetAutoKill(true);
            _moveTween = seq;
        }

        /// <summary>
        /// Staggered spawn: starts invisible then scales in with a row-based delay.
        /// Use on grid initialization (top → bottom cascade).
        /// </summary>
        public void PlayStaggeredSpawn(int row)
        {
            _scaleTween?.Kill();
            transform.localScale = Vector3.zero;
            _scaleTween = transform.DOScale(_baseScale, 0.25f)
                                   .SetEase(Ease.OutBack)
                                   .SetDelay(row * 0.02f)
                                   .SetAutoKill(true);
        }

        /// <summary>
        /// Kills all active tweens on this tile. Always call before returning to pool.
        /// </summary>
        public void KillAllTweens()
        {
            _moveTween?.Kill();
            _moveTween = null;
            _scaleTween?.Kill();
            _scaleTween = null;
            _selectionPulseTween?.Kill();
            _selectionPulseTween = null;
            DOTween.Kill(_spriteRenderer);
            // Reset scale to base after killing scale tweens.
            // Without this, killing mid-squash/stretch leaves the tile
            // at an intermediate scale (e.g., 0.75x wide, 1.25x tall).
            transform.localScale = _baseScale;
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

        /// <summary>
        /// Creates a rounded square sprite for tile backgrounds.
        /// Cached statically so it's only created once.
        /// </summary>
        private static Sprite GetTileBgSprite()
        {
            if (_tileBgSprite != null) return _tileBgSprite;

            const int size = 128;
            const int radius = 20;
            var tex = new Texture2D(size, size);
            var pixels = new Color[size * size];

            const int borderWidth = 3;
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    float dist = RoundedRectSDF(x, y, size, size, radius);
                    if (dist > 0f)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (dist > -borderWidth)
                    {
                        // Subtle border (slightly darker)
                        float t = Mathf.InverseLerp(-borderWidth, 0f, dist);
                        float alpha = 1f - t * 0.5f;
                        float brightness = 0.85f + t * 0.15f;
                        pixels[y * size + x] = new Color(brightness, brightness, brightness, alpha);
                    }
                    else
                    {
                        // Inner fill — slight vertical gradient (brighter at top)
                        float gradientT = (float)y / size;
                        float bright = Mathf.Lerp(1f, 0.95f, gradientT);
                        pixels[y * size + x] = new Color(bright, bright, bright, 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();

            _tileBgSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            _tileBgSprite.name = "TileBgRoundedSquare";
            return _tileBgSprite;
        }
        /// <summary>
        /// Signed distance field for a rounded rectangle.
        /// Returns negative inside, zero on the edge, positive outside.
        /// </summary>
        private static float RoundedRectSDF(int px, int py, int w, int h, int r)
        {
            float cx = Mathf.Clamp(px, r, w - 1 - r);
            float cy = Mathf.Clamp(py, r, h - 1 - r);
            float dx = px - cx;
            float dy = py - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }
    }
}
