using System.Collections.Generic;
using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Royal-Match-style match destruction VFX. Single source of truth for the
    /// per-tile JuiceBurst (shockwave ring + spark particles) spawned when tiles
    /// are destroyed, and the per-match center burst spawned when a MatchDetectedEvent
    /// is published.
    ///
    /// Replaces the old MatchBurstVFX (ParticleSystem-based, required Inspector
    /// prefab assignment). Uses procedural sprites + pooled SpriteRenderers so it
    /// works without any Inspector setup — auto-bootstraps via RuntimeInitializeOnLoadMethod.
    ///
    /// Adaptive quality: spark count is reduced on budget phones (&lt; 3 GB RAM) and
    /// further reduced when AdaptiveQualityManager publishes a low-tier event.
    /// </summary>
    public class MatchBurstFX : MonoBehaviour
    {
        private static MatchBurstFX _instance;
        public static MatchBurstFX Instance => _instance;
        public static bool HasInstance => _instance != null;

        // ── Pools ─────────────────────────────────────────────────────────────
        private readonly Queue<ShockwaveRing> _ringPool = new Queue<ShockwaveRing>();
        private readonly Queue<SparkParticle> _sparkPool = new Queue<SparkParticle>();

        // ── Active tracking (needed so we can kill mid-flight tweens on scene/stage
        //    transitions — otherwise rings and sparks bleed across Market→Kitchen
        //    or Kitchen→Map and stay visible in the next phase).
        private readonly HashSet<ShockwaveRing> _activeRings = new HashSet<ShockwaveRing>();
        private readonly HashSet<SparkParticle> _activeSparks = new HashSet<SparkParticle>();

        // ── Procedural sprites (cached statically — created once) ─────────────
        private static Sprite _ringSprite;
        private static Sprite _sparkSprite;

        // ── Adaptive quality ──────────────────────────────────────────────────
        private float _particleMultiplier = 1f;
        private bool _isBudgetPhone;

        // ── Sorting ───────────────────────────────────────────────────────────
        // Render bursts above tiles but under UI. TileView sprites use default
        // sorting order 0, so we use a high positive offset.
        private const int RING_SORTING_ORDER = 50;
        private const int SPARK_SORTING_ORDER = 51;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[MatchBurstFX]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MatchBurstFX>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            _isBudgetPhone = SystemInfo.systemMemorySize < 3072;
            if (_isBudgetPhone) _particleMultiplier = 0.6f;

            BuildSprites();
            PrewarmPools();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.TileBurstEvent>(OnTileBurst);
            GameEvents.Subscribe<GameEvents.AdaptiveQualityChangedEvent>(OnQualityChanged);

            // Clear active VFX on any transition that changes the current grid —
            // otherwise a ring still mid-expand at the moment of a stage cut will
            // remain visible in the next phase. Subscribe broadly to be defensive.
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.TransitionRequestedEvent>(OnTransitionRequested);
            GameEvents.Subscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            GameEvents.Subscribe<GameEvents.LevelQuitRequestedEvent>(OnLevelQuit);
            GameEvents.Subscribe<GameEvents.LevelRetryRequestedEvent>(OnLevelRetry);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.TileBurstEvent>(OnTileBurst);
            GameEvents.Unsubscribe<GameEvents.AdaptiveQualityChangedEvent>(OnQualityChanged);

            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.TransitionRequestedEvent>(OnTransitionRequested);
            GameEvents.Unsubscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            GameEvents.Unsubscribe<GameEvents.LevelQuitRequestedEvent>(OnLevelQuit);
            GameEvents.Unsubscribe<GameEvents.LevelRetryRequestedEvent>(OnLevelRetry);
        }

        private void OnTileBurst(GameEvents.TileBurstEvent evt)
        {
            PlayTileBurst(evt.WorldPosition, evt.TileColor);
        }

        private void OnStageEnded(GameEvents.StageEndedEvent evt) => ClearAllActive();
        private void OnStageStarted(GameEvents.StageStartedEvent evt) => ClearAllActive();
        private void OnTransitionRequested(GameEvents.TransitionRequestedEvent evt) => ClearAllActive();
        private void OnSceneLoaded(GameEvents.SceneLoadedEvent evt) => ClearAllActive();
        private void OnLevelQuit(GameEvents.LevelQuitRequestedEvent evt) => ClearAllActive();
        private void OnLevelRetry(GameEvents.LevelRetryRequestedEvent evt) => ClearAllActive();

        private void OnQualityChanged(GameEvents.AdaptiveQualityChangedEvent evt)
        {
            _particleMultiplier = evt.ParticleMultiplier;
        }

        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            // Match-center burst — bigger ring + extra sparks proportional to match size
            if (evt.WorldCenter == Vector3.zero && (evt.MatchedPositions == null || evt.MatchedPositions.Length == 0))
                return;

            PlayMatchCenterBurst(evt.WorldCenter, evt.TileCount, evt.IsRecipeMatch);
        }

        // -----------------------------------------------------------------
        // Public API — called by TileView.AnimateMatchBurst per destroyed tile
        // -----------------------------------------------------------------

        /// <summary>
        /// Plays a per-tile burst at the tile's world position: small shockwave
        /// in the tile's tint + a fan of sparks. Cheap enough to call on every
        /// destroyed tile in a cascade.
        /// </summary>
        public void PlayTileBurst(Vector3 worldPos, Color tileColor)
        {
            // Brighten the tint so the burst pops on dark backgrounds.
            Color burstTint = BrightenForBurst(tileColor);

            // Per-tile ring — small and quick
            SpawnRing(worldPos, burstTint, GameConstants.MATCH_BURST_DURATION);

            // Sparks: fan around the tile center
            int sparkCount = Mathf.Max(2, Mathf.RoundToInt(GameConstants.BURST_SPARKS_PER_TILE * _particleMultiplier));
            SpawnSparkFan(worldPos, burstTint, sparkCount, baseSpeed: 2.5f, spread: 360f);
        }

        /// <summary>
        /// Plays a bigger burst at the centroid of an entire match. Called from
        /// MatchDetectedEvent. Ring is larger and sparks are denser for big matches.
        /// </summary>
        public void PlayMatchCenterBurst(Vector3 worldCenter, int matchSize, bool isRecipeMatch)
        {
            // Gold tint for recipe matches (satisfying!), white for regular matches.
            Color tint = isRecipeMatch
                ? new Color(1f, 0.92f, 0.55f, 1f)
                : new Color(1f, 1f, 1f, 1f);

            // Bigger ring (longer duration scales it up further) for high tile counts.
            float ringDuration = GameConstants.MATCH_BURST_DURATION * (1f + (matchSize - 3) * 0.15f);
            SpawnRing(worldCenter, tint, Mathf.Min(ringDuration, 0.45f));

            // Extra burst of sparks
            int extra = Mathf.RoundToInt((matchSize - 2) * 4 * _particleMultiplier);
            extra = Mathf.Clamp(extra, 4, 32);
            SpawnSparkFan(worldCenter, tint, extra, baseSpeed: 3.5f, spread: 360f);
        }

        // -----------------------------------------------------------------
        // Internals
        // -----------------------------------------------------------------

        private static Color BrightenForBurst(Color c)
        {
            // Push toward white for visibility, keep some hue.
            float lift = 0.35f;
            return new Color(
                Mathf.Min(1f, c.r + lift),
                Mathf.Min(1f, c.g + lift),
                Mathf.Min(1f, c.b + lift),
                1f);
        }

        private void SpawnRing(Vector3 worldPos, Color tint, float duration)
        {
            ShockwaveRing ring = GetRing();
            if (ring == null) return;
            _activeRings.Add(ring);
            ring.Play(worldPos, tint, duration, ReleaseRing);
        }

        private void SpawnSparkFan(Vector3 origin, Color tint, int count, float baseSpeed, float spread)
        {
            if (count <= 0) return;

            float angleStep = spread / count;
            float startAngle = Random.Range(0f, 360f);
            const float gravity = 6f;
            float duration = GameConstants.MATCH_BURST_DURATION + 0.18f; // sparks linger a bit beyond the tile

            for (int i = 0; i < count; i++)
            {
                SparkParticle spark = GetSpark();
                if (spark == null) return;

                float angle = (startAngle + i * angleStep) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float speed = baseSpeed * Random.Range(0.7f, 1.2f);

                _activeSparks.Add(spark);
                spark.Play(origin, dir, speed, gravity, tint, duration, ReleaseSpark);
            }
        }

        /// <summary>
        /// Kills every active ring + spark and returns them to their pool.
        /// Called automatically on stage/scene transitions so VFX never bleed
        /// from Market into Kitchen (or back into the Map).
        /// </summary>
        public void ClearAllActive()
        {
            if (_activeRings.Count > 0)
            {
                foreach (var ring in _activeRings)
                {
                    if (ring == null) continue;
                    ring.Kill();
                    _ringPool.Enqueue(ring);
                }
                _activeRings.Clear();
            }

            if (_activeSparks.Count > 0)
            {
                foreach (var spark in _activeSparks)
                {
                    if (spark == null) continue;
                    spark.Kill();
                    _sparkPool.Enqueue(spark);
                }
                _activeSparks.Clear();
            }
        }

        // ── Pool management ───────────────────────────────────────────────────

        private ShockwaveRing GetRing()
        {
            if (_ringPool.Count > 0) return _ringPool.Dequeue();
            return CreateRing();
        }

        private void ReleaseRing(ShockwaveRing ring)
        {
            if (ring == null) return;
            _activeRings.Remove(ring);
            _ringPool.Enqueue(ring);
        }

        private SparkParticle GetSpark()
        {
            if (_sparkPool.Count > 0) return _sparkPool.Dequeue();
            return CreateSpark();
        }

        private void ReleaseSpark(SparkParticle spark)
        {
            if (spark == null) return;
            _activeSparks.Remove(spark);
            _sparkPool.Enqueue(spark);
        }

        private void PrewarmPools()
        {
            for (int i = 0; i < GameConstants.BURST_RING_POOL_SIZE; i++)
                _ringPool.Enqueue(CreateRing());

            int sparkCount = Mathf.RoundToInt(GameConstants.BURST_SPARK_POOL_SIZE * _particleMultiplier);
            for (int i = 0; i < sparkCount; i++)
                _sparkPool.Enqueue(CreateSpark());
        }

        private ShockwaveRing CreateRing()
        {
            var go = new GameObject("ShockwaveRing");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            sr.sprite = _ringSprite;
            sr.sortingOrder = RING_SORTING_ORDER;
            var ring = go.AddComponent<ShockwaveRing>();
            ring.Configure(_ringSprite, RING_SORTING_ORDER);
            return ring;
        }

        private SparkParticle CreateSpark()
        {
            var go = new GameObject("Spark");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            sr.sprite = _sparkSprite;
            sr.sortingOrder = SPARK_SORTING_ORDER;
            var spark = go.AddComponent<SparkParticle>();
            spark.Configure(_sparkSprite, SPARK_SORTING_ORDER);
            return spark;
        }

        // ── Procedural sprites ────────────────────────────────────────────────

        private static void BuildSprites()
        {
            if (_ringSprite == null) _ringSprite = BuildRingSprite();
            if (_sparkSprite == null) _sparkSprite = BuildSparkSprite();
        }

        /// <summary>
        /// Builds a soft, anti-aliased white ring sprite (annulus): bright peak at
        /// radius 0.42 of the texture, falling off linearly to zero by radius 0.5.
        /// </summary>
        private static Sprite BuildRingSprite()
        {
            const int size = 128;
            const float center = (size - 1) * 0.5f;
            const float outerR = 0.49f * size;
            const float peakR  = 0.42f * size;
            const float innerR = 0.30f * size;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    float a;
                    if (d >= outerR || d <= innerR)
                    {
                        a = 0f;
                    }
                    else if (d <= peakR)
                    {
                        a = Mathf.InverseLerp(innerR, peakR, d);
                    }
                    else
                    {
                        a = 1f - Mathf.InverseLerp(peakR, outerR, d);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            sprite.name = "Procedural_ShockwaveRing";
            return sprite;
        }

        /// <summary>
        /// Builds a small soft-edged circular spark (filled radial gradient).
        /// </summary>
        private static Sprite BuildSparkSprite()
        {
            const int size = 32;
            const float center = (size - 1) * 0.5f;
            const float outerR = 0.48f * size;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d / outerR);
                    a = a * a; // sharper falloff
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            sprite.name = "Procedural_Spark";
            return sprite;
        }
    }
}
