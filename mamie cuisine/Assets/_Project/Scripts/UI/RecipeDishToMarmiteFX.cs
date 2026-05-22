using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Gameplay;

namespace MamieCuisine.UI
{
    /// <summary>
    /// "Plongeon Royal" — the single source of truth for the recipe-dish-produced
    /// animation in the kitchen. Replaces the old DishFlyToMarmiteAnimator (UI flying
    /// icons) + DishCompleteVFX (world ParticleSystem + screen flash) two-system flow.
    ///
    /// Pipeline (recipe match detected ⇒ dish produced):
    ///   T+0ms     Halo pulse on each of the 3 matched tiles (sprite + golden glow)
    ///   T+120ms   Snapshot real ingredient sprites + take off in 3 ballistic arcs
    ///   T+400ms   Sequential plunge into the marmite (50ms stagger): scale → 0
    ///   T+450ms   Marmite punch + 5 steam puffs spawn and rise in spiral
    ///   T+500ms   Score-pop popup originates from the marmite
    ///
    /// Snappy mode (chosen by user): no slow-mo, no global Time.timeScale change.
    /// Total duration: ~500ms before marmite returns to rest.
    ///
    /// Cleanup: subscribes to stage/scene transitions and kills every active tween
    /// so puffs and icons never bleed across Market ↔ Kitchen ↔ Map.
    /// </summary>
    public class RecipeDishToMarmiteFX : MonoBehaviour
    {
        // ─── Inspector (optional — all auto-wired at runtime if left empty) ──
        [Header("References (optional auto-wire)")]
        [SerializeField] private GameObject _flyingIconPrefab;
        [SerializeField] private RectTransform _container;
        [SerializeField] private RectTransform _marmiteTarget;

        [Header("Timings (slower for visibility)")]
        [SerializeField] private float _haloDuration   = 0.12f;          // shorter delay before takeoff
        [SerializeField] private float _anticipationDuration = 0.10f;    // snappy wind-up
        [SerializeField] private float _flyDuration    = 0.75f;
        [SerializeField] private float _arcHeight      = 240f;
        [SerializeField] private float _plungeStagger  = 0.12f;
        [SerializeField] private float _iconBaseScale  = 1.6f;
        [SerializeField] private float _spinDegrees    = 360f;           // rotation during flight

        [Header("Marmite — grows during plunge, wobbles + returns to rest after")]
        [SerializeField] private float _marmiteRestScale  = 1.5f;
        [SerializeField] private float _marmiteGrowScale  = 2.6f;        // bigger peak during dish prep
        [SerializeField] private float _marmiteGrowTime   = 0.40f;
        [SerializeField] private float _marmiteHoldTime   = 0.25f;
        [SerializeField] private float _marmiteReturnTime = 0.55f;
        [SerializeField] private float _marmitePunchScale = 0.45f;       // a bit harder so the bigger pot still 'pops'
        [SerializeField] private float _marmiteWobbleStrength = 0.22f;
        [SerializeField] private float _marmiteWobbleDuration = 0.35f;

        [Header("Trail sparkles (during flight)")]
        [SerializeField] private float _trailSpawnInterval = 0.07f;    // seconds between sparkles
        [SerializeField] private float _trailSparkleDuration = 0.45f;
        [SerializeField] private float _trailSparkleScale  = 0.55f;

        [Header("Impact bursts")]
        [SerializeField] private int   _splashCountPerIngredient = 5;  // mini burst per landing
        [SerializeField] private int   _finalCelebrationCount    = 10; // big burst at final impact
        [SerializeField] private float _impactScreenShake        = 0.06f;
        [SerializeField] private float _impactScreenFlashAlpha   = 0.12f;

        [Header("Steam")]
        [SerializeField] private int _steamPuffCount = 6;
        [SerializeField] private float _steamRiseHeight = 240f;
        [SerializeField] private float _steamDuration = 1.10f;

        [Header("Debug")]
        [SerializeField] private bool _verboseLogs = true;

        // ─── Pools ────────────────────────────────────────────────────────────
        private readonly Queue<FlyingIngredientIcon> _iconPool = new();
        private readonly List<FlyingIngredientIcon> _allIcons = new();
        private readonly HashSet<FlyingIngredientIcon> _activeIcons = new();
        private readonly Queue<Image> _steamPool = new();
        private readonly List<Image> _allSteam = new();
        private readonly HashSet<Image> _activeSteam = new();

        // ─── Cached refs ──────────────────────────────────────────────────────
        private Camera _mainCamera;
        private GridView _gridView;
        private bool _initialized;

        // Procedural sprites
        private static Sprite _steamSprite;
        private static Sprite _haloSprite;

        // Active marmite tween (so we can kill if a new dish is produced mid-bounce)
        private Tween _marmiteTween;

        private const int ICON_POOL_SIZE = 12;
        // Steam pool size raised because the puff prefab is also reused for halos,
        // trail sparkles (~10 per ingredient × 3 ingredients) and splash bursts.
        private const int STEAM_POOL_SIZE = 48;

        // ─── Auto-bootstrap ──────────────────────────────────────────────────
        // Lazy-attaches an instance to the kitchen HUD canvas on the first
        // recipe match. Requires no scene wiring — the FireGaugeUI's parent
        // canvas is used as the host so UI Images render correctly.
        private static System.Action<GameEvents.MatchDetectedEvent> _bootstrapHandler;
        private static RecipeDishToMarmiteFX _currentInstance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            // Subscribe only once; survives scene reloads (the handler is static).
            if (_bootstrapHandler != null) return;
            _bootstrapHandler = TryBootstrap;
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(_bootstrapHandler);
        }

        private static void TryBootstrap(GameEvents.MatchDetectedEvent evt)
        {
            if (!evt.IsRecipeMatch) return;
            if (_currentInstance != null) return; // instance still alive

            var fg = FindAnyObjectByType<FireGaugeUI>(FindObjectsInactive.Include);
            if (fg == null)
            {
                Debug.LogWarning("[RecipeDishToMarmiteFX] Bootstrap skipped: no FireGaugeUI in scene.");
                return;
            }

            var canvas = fg.GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[RecipeDishToMarmiteFX] Bootstrap skipped: FireGaugeUI has no parent Canvas.");
                return;
            }

            var go = new GameObject("[RecipeDishToMarmiteFX]", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();
            _currentInstance = go.AddComponent<RecipeDishToMarmiteFX>();

            Debug.Log($"[RecipeDishToMarmiteFX] Bootstrap OK — parented under canvas '{canvas.name}' " +
                      $"(renderMode={canvas.renderMode}), marmite={fg.MarmiteTarget?.name ?? "null"}");

            // Re-publish so the freshly-subscribed instance handles this match.
            // The static handler short-circuits on the second pass (instance set).
            GameEvents.Publish(evt);
        }

        // ─── Unity lifecycle ──────────────────────────────────────────────────
        private void Awake()
        {
            GameEvents.Subscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Subscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Subscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            GameEvents.Subscribe<GameEvents.TransitionRequestedEvent>(OnTransitionRequested);
            GameEvents.Subscribe<GameEvents.LevelQuitRequestedEvent>(OnLevelQuit);
            GameEvents.Subscribe<GameEvents.LevelRetryRequestedEvent>(OnLevelRetry);
        }

        private void Start()
        {
            _mainCamera = Camera.main;
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            _marmiteTween?.Kill();
            ClearAllActive();
            if (_currentInstance == this) _currentInstance = null;
            GameEvents.Unsubscribe<GameEvents.MatchDetectedEvent>(OnMatchDetected);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Unsubscribe<GameEvents.StageStartedEvent>(OnStageStarted);
            GameEvents.Unsubscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            GameEvents.Unsubscribe<GameEvents.TransitionRequestedEvent>(OnTransitionRequested);
            GameEvents.Unsubscribe<GameEvents.LevelQuitRequestedEvent>(OnLevelQuit);
            GameEvents.Unsubscribe<GameEvents.LevelRetryRequestedEvent>(OnLevelRetry);
        }

        // ─── Initialization (lazy + idempotent) ──────────────────────────────
        private void EnsureInitialized()
        {
            if (_initialized) return;

            // Auto-wire container = this RectTransform
            if (_container == null) _container = transform as RectTransform;
            if (_container == null) return; // can't initialize without a canvas-rooted rect

            // Auto-find marmite from FireGaugeUI
            if (_marmiteTarget == null)
            {
                var fg = FindAnyObjectByType<FireGaugeUI>(FindObjectsInactive.Include);
                if (fg != null) _marmiteTarget = fg.MarmiteTarget;
            }

            // Auto-find FlyingIngredientIcon prefab if not wired
            if (_flyingIconPrefab == null)
            {
                var existing = FindAnyObjectByType<FlyingIngredientIcon>(FindObjectsInactive.Include);
                if (existing != null) _flyingIconPrefab = existing.gameObject;
            }

            BuildProceduralSprites();
            PrewarmIconPool();
            PrewarmSteamPool();

            _initialized = true;
        }

        private void EnsureGridView()
        {
            if (_gridView == null)
                _gridView = FindAnyObjectByType<GridView>(FindObjectsInactive.Exclude);
        }

        // ─── Event handler ───────────────────────────────────────────────────
        private void OnMatchDetected(GameEvents.MatchDetectedEvent evt)
        {
            // Recipe matches only — filler/regular matches don't go in the pot.
            if (!evt.IsRecipeMatch) return;
            if (evt.MatchedPositions == null || evt.MatchedPositions.Length == 0)
            {
                Debug.LogWarning("[RecipeDishToMarmiteFX] OnMatchDetected: no MatchedPositions in event.");
                return;
            }

            EnsureInitialized();
            EnsureGridView();
            if (_mainCamera == null) _mainCamera = Camera.main;

            if (_marmiteTarget == null)
            {
                Debug.LogWarning("[RecipeDishToMarmiteFX] OnMatchDetected: marmite target not found. Re-querying FireGaugeUI.");
                var fg = FindAnyObjectByType<FireGaugeUI>(FindObjectsInactive.Include);
                if (fg != null) _marmiteTarget = fg.MarmiteTarget;
                if (_marmiteTarget == null) return;
            }
            if (_mainCamera == null)
            {
                Debug.LogWarning("[RecipeDishToMarmiteFX] OnMatchDetected: no Camera.main found.");
                return;
            }
            if (!isActiveAndEnabled)
            {
                Debug.LogWarning("[RecipeDishToMarmiteFX] OnMatchDetected: component inactive, skipping.");
                return;
            }

            // Snapshot the real ingredient sprites + world positions BEFORE the
            // CascadeController destroys the tiles. Without this snapshot the
            // tile views would be released to the pool by the time our fly
            // animation queries them.
            int n = evt.MatchedPositions.Length;
            var snapshots = new IngredientSnapshot[n];
            int validCount = 0;
            for (int i = 0; i < n; i++)
            {
                var pos = evt.MatchedPositions[i];
                TileView view = _gridView != null ? _gridView.GetTileViewAt(pos) : null;
                Vector3 worldPos = _gridView != null
                    ? _gridView.GridToWorldPosition(pos)  // fallback even if view is null
                    : evt.WorldCenter;

                snapshots[validCount++] = new IngredientSnapshot
                {
                    Sprite = view != null ? view.CurrentSprite : null,
                    TintColor = view != null ? view.CurrentColor : new Color(1f, 0.85f, 0.3f, 1f),
                    WorldPosition = worldPos
                };
            }

            if (_verboseLogs)
            {
                Debug.Log($"[RecipeDishToMarmiteFX] Plongeon Royal launched: {validCount} ingredients, " +
                          $"worldCenter={evt.WorldCenter}, marmite={_marmiteTarget.name} at {_marmiteTarget.position}");
            }

            StartCoroutine(PlongeonRoyal(snapshots, validCount));
        }

        // ─── Pipeline coroutine ─────────────────────────────────────────────
        private IEnumerator PlongeonRoyal(IngredientSnapshot[] snapshots, int count)
        {
            // Phase 1 — Halo pulse on each tile (in place, before take-off).
            // Spawned as separate steam-pool images using the halo sprite, then
            // returned. They're independent from the icons so the icons can move.
            for (int i = 0; i < count; i++)
            {
                SpawnHalo(snapshots[i].WorldPosition);
            }
            yield return new WaitForSeconds(_haloDuration);

            // Phase 2 — Marmite STARTS growing as ingredients take off.
            // This creates the feeling that the pot is "opening up" to receive
            // them, and it stays visibly bigger throughout the flight.
            StartMarmiteGrow();

            // Take off in ballistic arcs. Stagger so they don't all arrive at
            // the same frame; each plunges into the marmite individually.
            // IMPORTANT: marmite position is sampled per-frame inside the fly
            // coroutine so the icons track the growing pot (its anchored position
            // shifts slightly as the scale changes).
            for (int i = 0; i < count; i++)
            {
                Vector2 startLocal = WorldToContainerLocal(snapshots[i].WorldPosition);
                StartCoroutine(FlySingleIngredient(snapshots[i], startLocal,
                                                    plungeOrder: i, totalCount: count));
            }

            // Phase 3 — wait for all ingredients to arrive (last one defines the
            // moment the marmite reacts and steam puffs out).
            float totalFlightTime = _flyDuration + _plungeStagger * (count - 1);
            yield return new WaitForSeconds(totalFlightTime);

            // Phase 4 — Marmite impact reaction + steam burst
            ImpactMarmite();
            SpawnSteamBurst();
        }

        private IEnumerator FlySingleIngredient(IngredientSnapshot snap, Vector2 startLocal,
                                                 int plungeOrder, int totalCount)
        {
            // Stagger so plunges feel like "TCHIK TCHIK TCHIK".
            if (plungeOrder > 0)
                yield return new WaitForSeconds(_plungeStagger * plungeOrder);

            var icon = GetIcon();
            if (icon == null) yield break;

            _activeIcons.Add(icon);
            icon.Setup(snap.Sprite, snap.TintColor);

            // If snap.Sprite is null, force a visible fallback color (gold) so the
            // animation is still visible (instead of a transparent / invisible icon).
            if (snap.Sprite == null)
            {
                var img = icon.GetComponent<Image>();
                if (img != null) img.color = new Color(1f, 0.85f, 0.3f, 1f);
            }

            var rt = icon.GetComponent<RectTransform>();
            rt.anchoredPosition = startLocal;
            rt.localScale = Vector3.one * _iconBaseScale;
            rt.localRotation = Quaternion.identity;

            var canvasGroup = icon.GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            // ── Phase A: Anticipation squash + pull-back ─────────────────────
            // Tiny "wind-up" before takeoff: ingredient squashes wider then
            // narrower while pulling slightly down. Sells the launch.
            float halfAnt = _anticipationDuration * 0.5f;
            Vector2 pullBack = startLocal + new Vector2(0f, -18f);
            Sequence ant = DOTween.Sequence();
            ant.Append(rt.DOScale(new Vector3(_iconBaseScale * 1.25f, _iconBaseScale * 0.75f, 1f), halfAnt)
                         .SetEase(Ease.OutQuad));
            ant.Join(rt.DOAnchorPos(pullBack, halfAnt).SetEase(Ease.OutQuad));
            ant.Append(rt.DOScale(new Vector3(_iconBaseScale * 0.85f, _iconBaseScale * 1.15f, 1f), halfAnt)
                         .SetEase(Ease.InQuad));
            ant.SetAutoKill(true);
            yield return ant.WaitForCompletion();

            // ── Phase B: Bezier arc with spin + per-frame marmite tracking ───
            float spinDir = Random.value < 0.5f ? -1f : 1f;
            float spinTotal = _spinDegrees * spinDir;
            Vector2 takeoffLocal = pullBack; // launch from the wound-up position
            Vector2 midOffsetUp = Vector2.up * _arcHeight;
            float elapsed = 0f;
            float lastTrailTime = 0f;

            while (elapsed < _flyDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _flyDuration);
                // Ease-in: slow start, fast finish — feels like "drawn into the pot".
                float easedT = t * t;

                Vector2 currentEnd = UIToContainerLocal(_marmiteTarget);
                Vector2 mid = (takeoffLocal + currentEnd) * 0.5f + midOffsetUp;

                float u = 1f - easedT;
                Vector2 pos = (u * u * takeoffLocal)
                            + (2f * u * easedT * mid)
                            + (easedT * easedT * currentEnd);
                rt.anchoredPosition = pos;

                // Continuous spin throughout the flight.
                rt.localRotation = Quaternion.Euler(0f, 0f, spinTotal * easedT);

                // Shrink as it falls in (1.0 → 0.45).
                float scale = _iconBaseScale - easedT * (_iconBaseScale - 0.45f);
                rt.localScale = Vector3.one * scale;

                // Trail sparkles — drop a fading gold dot at the icon's current
                // position every _trailSpawnInterval seconds.
                if (elapsed - lastTrailTime >= _trailSpawnInterval)
                {
                    SpawnTrailSparkle(pos);
                    lastTrailTime = elapsed;
                }

                // Fade out only in the last 12% so the icon is visible through impact.
                if (canvasGroup != null && t > 0.88f)
                    canvasGroup.alpha = 1f - ((t - 0.88f) / 0.12f);

                yield return null;
            }

            // ── Phase C: Splash burst at impact position ─────────────────────
            Vector2 finalPos = rt.anchoredPosition;
            SpawnSplashBurst(finalPos);

            ReleaseIcon(icon);

            // The LAST ingredient triggers the celebration burst on the marmite.
            // (PlongeonRoyal also calls ImpactMarmite + SpawnSteamBurst at the
            // same moment — they run in parallel for max satisfaction.)
            if (plungeOrder == totalCount - 1)
            {
                SpawnFinalCelebration(UIToContainerLocal(_marmiteTarget));
            }
        }

        // ─── Halo (uses steam pool with the halo sprite) ─────────────────────
        private void SpawnHalo(Vector3 worldPos)
        {
            Image puff = GetSteamPuff();
            if (puff == null) return;
            _activeSteam.Add(puff);

            puff.sprite = _haloSprite;
            puff.color = new Color(1f, 0.92f, 0.55f, 0.85f);
            var rt = puff.rectTransform;
            rt.anchoredPosition = WorldToContainerLocal(worldPos);
            rt.localScale = Vector3.one * 0.4f;
            rt.SetAsLastSibling();

            // Pulse out: expand + fade quickly.
            Sequence seq = DOTween.Sequence().SetTarget(puff);
            seq.Append(rt.DOScale(Vector3.one * 1.4f, _haloDuration).SetEase(Ease.OutQuad));
            seq.Join(puff.DOFade(0f, _haloDuration).SetEase(Ease.OutQuad));
            seq.OnComplete(() => ReleaseSteam(puff));
            seq.SetAutoKill(true);
        }

        // ─── Marmite reactions ───────────────────────────────────────────────

        /// <summary>
        /// Phase 2 — Marmite GROWS visibly as ingredients take off, signalling
        /// "the pot is ready to receive the dish". Stays at the grown scale
        /// throughout the flight thanks to a sustained "hold" tween that runs
        /// until <see cref="ImpactMarmite"/> kills it.
        ///
        /// Why the hold tween? FireGaugeUI's Update loop snaps the marmite back
        /// to 1.5× rest scale whenever <c>DOTween.IsTweening(marmite)</c> returns
        /// false. Without a hold tween, the marmite would shrink back during the
        /// 700+ ms flight window between grow-complete and impact.
        /// </summary>
        private void StartMarmiteGrow()
        {
            if (_marmiteTarget == null) return;
            _marmiteTween?.Kill();
            // Snap to rest scale first so chained dishes don't accumulate.
            _marmiteTarget.localScale = Vector3.one * _marmiteRestScale;

            Sequence seq = DOTween.Sequence();
            // 1. Grow with OutBack overshoot to the peak scale.
            seq.Append(_marmiteTarget
                .DOScale(Vector3.one * _marmiteGrowScale, _marmiteGrowTime)
                .SetEase(Ease.OutBack, 1.7f));
            // 2. Hold at peak scale — long enough to cover any flight duration.
            //    ImpactMarmite() will kill this sequence before it ever completes.
            //    Using a DOScale (not AppendInterval) guarantees DOTween.IsTweening
            //    returns true for the marmite target the whole time, preventing
            //    FireGaugeUI from snapping it back to 1.5×.
            seq.Append(_marmiteTarget
                .DOScale(Vector3.one * _marmiteGrowScale, 10f)
                .SetEase(Ease.Linear));
            seq.SetAutoKill(true);
            _marmiteTween = seq;
        }

        /// <summary>
        /// Phase 4 — At impact: a strong punch on top of the grown scale, a
        /// "bouillonnant" wobble, then a hold + ease back to rest scale. Also
        /// publishes a mild screen shake and a brief gold screen flash so the
        /// impact is felt across the whole screen, not just on the marmite.
        /// </summary>
        private void ImpactMarmite()
        {
            if (_marmiteTarget == null) return;
            _marmiteTween?.Kill();
            // Ensure we're at the grown scale before punching (in case grow
            // tween was interrupted by a cascade).
            _marmiteTarget.localScale = Vector3.one * _marmiteGrowScale;

            Sequence seq = DOTween.Sequence();
            // 1. Big punch on top of the grown scale
            seq.Append(_marmiteTarget.DOPunchScale(
                Vector3.one * _marmitePunchScale,
                duration: 0.35f,
                vibrato: 8,
                elasticity: 0.55f));
            // 2. Bouillonnant wobble — quick organic shake
            seq.Append(_marmiteTarget.DOShakeScale(
                _marmiteWobbleDuration,
                strength: _marmiteWobbleStrength,
                vibrato: 12,
                randomness: 80f,
                fadeOut: true));
            // 3. Hold the heat
            seq.AppendInterval(_marmiteHoldTime);
            // 4. Ease back to rest
            seq.Append(_marmiteTarget.DOScale(Vector3.one * _marmiteRestScale, _marmiteReturnTime)
                                     .SetEase(Ease.InOutSine));
            seq.SetAutoKill(true);
            _marmiteTween = seq;

            // Screen-wide impact feedback — uses existing CameraShake + ScreenFlash
            // subscribers. Subtle (low alpha, low intensity) so it complements
            // rather than competes with the marmite reaction.
            GameEvents.Publish(new GameEvents.ScreenShakeEvent
            {
                Intensity = _impactScreenShake,
                Duration  = 0.22f
            });
            GameEvents.Publish(new GameEvents.ScreenFlashEvent
            {
                FlashColor = new Color(1f, 0.88f, 0.45f, 1f),
                Alpha      = _impactScreenFlashAlpha,
                Duration   = 0.20f
            });
        }

        // ─── Juice helpers (trail / splash / final burst) ────────────────────

        /// <summary>
        /// Drops a small fading gold dot at the ingredient's current position.
        /// Called periodically during the flight to leave a trail.
        /// </summary>
        private void SpawnTrailSparkle(Vector2 anchoredPos)
        {
            Image puff = GetSteamPuff();
            if (puff == null) return;
            _activeSteam.Add(puff);

            puff.sprite = _haloSprite;
            puff.color = new Color(1f, 0.92f, 0.55f, 0.9f);
            var rt = puff.rectTransform;
            rt.anchoredPosition = anchoredPos + new Vector2(Random.Range(-6f, 6f), Random.Range(-6f, 6f));
            rt.localScale = Vector3.one * _trailSparkleScale;
            rt.SetAsLastSibling();

            Sequence seq = DOTween.Sequence().SetTarget(puff);
            seq.Append(rt.DOScale(Vector3.one * (_trailSparkleScale * 0.2f), _trailSparkleDuration)
                         .SetEase(Ease.InQuad));
            seq.Join(puff.DOFade(0f, _trailSparkleDuration).SetEase(Ease.InQuad));
            seq.OnComplete(() => ReleaseSteam(puff));
            seq.SetAutoKill(true);
        }

        /// <summary>
        /// Mini outward burst (4-6 small sparkles) when an ingredient lands on
        /// the marmite. Sells the "PLOP" of each ingredient hitting the liquid.
        /// </summary>
        private void SpawnSplashBurst(Vector2 origin)
        {
            int n = _splashCountPerIngredient;
            for (int i = 0; i < n; i++)
            {
                float angle = (i / (float)n) * 360f * Mathf.Deg2Rad
                            + Random.Range(-0.2f, 0.2f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float speed = Random.Range(70f, 120f);
                SpawnFlyingSparkle(origin, dir, speed, scaleStart: 0.5f,
                                   duration: 0.45f, gravity: 220f);
            }
        }

        /// <summary>
        /// Big radial sparkle burst spawned at the marmite when the last
        /// ingredient impacts. Bigger sparkles, slower, more dramatic.
        /// </summary>
        private void SpawnFinalCelebration(Vector2 origin)
        {
            int n = _finalCelebrationCount;
            for (int i = 0; i < n; i++)
            {
                float angle = (i / (float)n) * 360f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float speed = Random.Range(160f, 240f);
                SpawnFlyingSparkle(origin, dir, speed, scaleStart: 0.85f,
                                   duration: 0.7f, gravity: 180f);
            }
        }

        /// <summary>
        /// Spawns a single ballistic sparkle from <paramref name="origin"/> with
        /// initial velocity <paramref name="dir"/> × <paramref name="speed"/> and
        /// gravity pulling it down. Shrinks and fades over <paramref name="duration"/>.
        /// </summary>
        private void SpawnFlyingSparkle(Vector2 origin, Vector2 dir, float speed,
                                         float scaleStart, float duration, float gravity)
        {
            Image puff = GetSteamPuff();
            if (puff == null) return;
            _activeSteam.Add(puff);

            puff.sprite = _haloSprite;
            puff.color = new Color(1f, 0.9f, 0.55f, 1f);
            var rt = puff.rectTransform;
            rt.anchoredPosition = origin;
            rt.localScale = Vector3.one * scaleStart;
            rt.SetAsLastSibling();

            Vector2 v0 = dir * speed;
            Vector2 startPos = origin;

            Sequence seq = DOTween.Sequence().SetTarget(puff);
            seq.Append(DOVirtual.Float(0f, 1f, duration, t =>
            {
                if (puff == null) return;
                // Ballistic: x = x0 + vx*t, y = y0 + vy*t - 0.5*g*t^2
                float tSec = t * duration;
                float x = startPos.x + v0.x * tSec;
                float y = startPos.y + v0.y * tSec - 0.5f * gravity * tSec * tSec;
                puff.rectTransform.anchoredPosition = new Vector2(x, y);
            }).SetEase(Ease.Linear));
            seq.Join(rt.DOScale(Vector3.zero, duration).SetEase(Ease.InQuad));
            seq.Join(puff.DOFade(0f, duration).SetEase(Ease.InQuad));
            seq.OnComplete(() => ReleaseSteam(puff));
            seq.SetAutoKill(true);
        }

        // ─── Steam ───────────────────────────────────────────────────────────
        private void SpawnSteamBurst()
        {
            if (_marmiteTarget == null) return;

            Vector2 baseLocal = UIToContainerLocal(_marmiteTarget);
            // Marmite is anchored at the bottom of the screen — steam rises above
            // the visual top of the marmite icon (≈ half its height).
            float marmiteHalfHeight = _marmiteTarget.rect.height * 0.5f;
            baseLocal.y += marmiteHalfHeight * 1.5f;

            for (int i = 0; i < _steamPuffCount; i++)
            {
                StartCoroutine(SpawnSteamPuffDelayed(baseLocal, i * 0.06f, i));
            }
        }

        private IEnumerator SpawnSteamPuffDelayed(Vector2 baseLocal, float delay, int index)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            Image puff = GetSteamPuff();
            if (puff == null) yield break;
            _activeSteam.Add(puff);

            puff.sprite = _steamSprite;
            puff.color = new Color(1f, 1f, 1f, 0.85f);

            // Slight horizontal spread + alternating direction for "spiral" feel.
            float xOffset = (index - _steamPuffCount * 0.5f) * 14f
                          + Random.Range(-8f, 8f);

            var rt = puff.rectTransform;
            rt.anchoredPosition = baseLocal + new Vector2(xOffset, 0f);
            float startScale = Random.Range(0.5f, 0.75f);
            rt.localScale = Vector3.one * startScale;
            rt.SetAsLastSibling();

            // Sinusoidal horizontal sway as the puff rises.
            Vector2 startPos = rt.anchoredPosition;
            float swayAmp = Random.Range(12f, 22f) * (index % 2 == 0 ? 1f : -1f);
            float swayFreq = Random.Range(2.2f, 3.0f);

            Sequence seq = DOTween.Sequence().SetTarget(puff);

            // Drive vertical rise + horizontal sway via virtual tween for cheap pooling.
            seq.Append(DOVirtual.Float(0f, 1f, _steamDuration, t =>
            {
                if (puff == null) return;
                float y = startPos.y + t * _steamRiseHeight;
                float x = startPos.x + Mathf.Sin(t * swayFreq * Mathf.PI) * swayAmp;
                puff.rectTransform.anchoredPosition = new Vector2(x, y);
            }).SetEase(Ease.OutQuad));

            // Scale up as it rises (steam spreads out)
            seq.Join(rt.DOScale(Vector3.one * (startScale + 1.0f), _steamDuration)
                       .SetEase(Ease.OutQuad));

            // Fade out (start fading after the first 30% so it's visible long enough)
            seq.Join(DOTween.Sequence()
                            .AppendInterval(_steamDuration * 0.3f)
                            .Append(puff.DOFade(0f, _steamDuration * 0.7f).SetEase(Ease.InQuad)));

            seq.OnComplete(() => ReleaseSteam(puff));
            seq.SetAutoKill(true);
        }

        // ─── Cleanup handlers ────────────────────────────────────────────────
        // Specific (non-generic) signatures so Subscribe/Unsubscribe see the
        // same delegate identity (method group conversions of generics can
        // produce different delegate instances, breaking Unsubscribe).
        private void OnStageEnded(GameEvents.StageEndedEvent _)            => ClearAllActive();
        private void OnStageStarted(GameEvents.StageStartedEvent _)        => ClearAllActive();
        private void OnSceneLoaded(GameEvents.SceneLoadedEvent _)          => ClearAllActive();
        private void OnTransitionRequested(GameEvents.TransitionRequestedEvent _) => ClearAllActive();
        private void OnLevelQuit(GameEvents.LevelQuitRequestedEvent _)     => ClearAllActive();
        private void OnLevelRetry(GameEvents.LevelRetryRequestedEvent _)   => ClearAllActive();

        private void ClearAllActive()
        {
            _marmiteTween?.Kill();
            _marmiteTween = null;
            if (_marmiteTarget != null) _marmiteTarget.localScale = Vector3.one * 1.5f;

            StopAllCoroutines();

            foreach (var icon in _activeIcons)
            {
                if (icon == null) continue;
                DOTween.Kill(icon.GetComponent<RectTransform>());
                icon.OnReturnToPool();
                _iconPool.Enqueue(icon);
            }
            _activeIcons.Clear();

            foreach (var puff in _activeSteam)
            {
                if (puff == null) continue;
                DOTween.Kill(puff);
                DOTween.Kill(puff.rectTransform);
                ResetSteamPuff(puff);
                _steamPool.Enqueue(puff);
            }
            _activeSteam.Clear();
        }

        // ─── Pool helpers ────────────────────────────────────────────────────
        private FlyingIngredientIcon GetIcon()
        {
            if (_iconPool.Count > 0) return _iconPool.Dequeue();
            return CreateIcon();
        }

        private void ReleaseIcon(FlyingIngredientIcon icon)
        {
            if (icon == null) return;
            _activeIcons.Remove(icon);
            icon.OnReturnToPool();
            _iconPool.Enqueue(icon);
        }

        private Image GetSteamPuff()
        {
            Image p;
            if (_steamPool.Count > 0)
            {
                p = _steamPool.Dequeue();
                if (p != null) ResetSteamPuff(p);
            }
            else
            {
                p = CreateSteamPuff();
            }
            // Must re-activate: CreateSteamPuff and ResetSteamPuff both leave the
            // GameObject inactive. Without this, the puff exists in the hierarchy
            // but never renders, and the entire trail/splash/halo system stays
            // silently invisible.
            if (p != null) p.gameObject.SetActive(true);
            return p;
        }

        private void ReleaseSteam(Image puff)
        {
            if (puff == null) return;
            _activeSteam.Remove(puff);
            ResetSteamPuff(puff);
            _steamPool.Enqueue(puff);
        }

        private void ResetSteamPuff(Image puff)
        {
            puff.gameObject.SetActive(false);
            puff.color = Color.white;
            puff.rectTransform.localScale = Vector3.one;
        }

        // ─── Pool creation ───────────────────────────────────────────────────
        private void PrewarmIconPool()
        {
            for (int i = 0; i < ICON_POOL_SIZE; i++)
                _iconPool.Enqueue(CreateIcon());
        }

        private void PrewarmSteamPool()
        {
            for (int i = 0; i < STEAM_POOL_SIZE; i++)
                _steamPool.Enqueue(CreateSteamPuff());
        }

        private FlyingIngredientIcon CreateIcon()
        {
            GameObject obj;
            if (_flyingIconPrefab != null)
            {
                obj = Instantiate(_flyingIconPrefab, _container);
            }
            else
            {
                // Fallback: minimal Image+CanvasGroup setup. Same pattern as
                // DishFlyToMarmiteAnimator used; keeps the system self-contained
                // when the FlyingIngredientIcon prefab isn't wired in scene.
                obj = new GameObject($"PlongeonIcon_{_allIcons.Count}",
                    typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                obj.transform.SetParent(_container, false);
                var rt = obj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(70f, 70f);
                obj.AddComponent<FlyingIngredientIcon>();
            }
            obj.name = $"PlongeonIcon_{_allIcons.Count}";
            obj.SetActive(false);

            var icon = obj.GetComponent<FlyingIngredientIcon>();
            if (icon != null) _allIcons.Add(icon);
            return icon;
        }

        private Image CreateSteamPuff()
        {
            var go = new GameObject($"SteamPuff_{_allSteam.Count}",
                typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(_container, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(90f, 90f);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.sprite = _steamSprite;
            go.SetActive(false);
            _allSteam.Add(img);
            return img;
        }

        // ─── Position conversion ─────────────────────────────────────────────
        // World-space (gameplay grid) and UI-space (marmite RectTransform) need
        // different cameras for ScreenPoint conversion. RectTransform.position
        // returns screen coordinates for Overlay canvases and world coordinates
        // for Camera canvases, so we route through the proper camera each time.

        private Canvas RootCanvas =>
            _container != null ? _container.GetComponentInParent<Canvas>() : null;

        private Camera CanvasCamera
        {
            get
            {
                var rc = RootCanvas;
                if (rc == null) return null;
                return rc.renderMode == RenderMode.ScreenSpaceOverlay ? null : rc.worldCamera;
            }
        }

        /// <summary>Converts a gameplay world position (TileView / GridView output)
        /// into the FX container's local space.</summary>
        private Vector2 WorldToContainerLocal(Vector3 worldPos)
        {
            if (_container == null || _mainCamera == null) return Vector2.zero;
            Vector2 screenPos = _mainCamera.WorldToScreenPoint(worldPos);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _container, screenPos, CanvasCamera, out Vector2 local);
            return local;
        }

        /// <summary>Converts a UI RectTransform's position (e.g. the marmite)
        /// into the FX container's local space.</summary>
        private Vector2 UIToContainerLocal(RectTransform uiRect)
        {
            if (_container == null || uiRect == null) return Vector2.zero;
            // RectTransformUtility.WorldToScreenPoint with a null camera handles
            // overlay canvases correctly (returns screen-space coords directly).
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(CanvasCamera, uiRect.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _container, screenPos, CanvasCamera, out Vector2 local);
            return local;
        }

        // ─── Procedural sprites ──────────────────────────────────────────────
        private static void BuildProceduralSprites()
        {
            if (_steamSprite == null) _steamSprite = BuildSoftCircleSprite(96, hardness: 1.6f);
            if (_haloSprite == null)  _haloSprite  = BuildSoftCircleSprite(128, hardness: 1.0f);
        }

        /// <summary>
        /// Builds a radial-gradient white sprite (anti-aliased, alpha falls off
        /// from 1 at center to 0 at the edge). Hardness controls the falloff shape
        /// (higher = softer edge with more "halo" feel; lower = sharper disc).
        /// </summary>
        private static Sprite BuildSoftCircleSprite(int size, float hardness)
        {
            float center = (size - 1) * 0.5f;
            float outerR = 0.49f * size;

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
                    a = Mathf.Pow(a, hardness);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            sprite.name = $"Procedural_SoftCircle_{size}_{hardness:F1}";
            return sprite;
        }

        // ─── Snapshot struct ─────────────────────────────────────────────────
        private struct IngredientSnapshot
        {
            public Sprite Sprite;
            public Color TintColor;
            public Vector3 WorldPosition;
        }
    }
}
