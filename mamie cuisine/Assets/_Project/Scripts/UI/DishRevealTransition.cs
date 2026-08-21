using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// "Plat Révélé" — the cinematic transition that plays between the LAST recipe
    /// match in the kitchen and the victory screen. Triggered by
    /// <see cref="GameEvents.DishTargetCelebrationEvent"/>.
    ///
    /// Sequence (in perceived time — slow-mo 0.5× makes real time 2× longer):
    ///   T+0.3s  Dish sprite spawns at marmite position (scale 0, behind)
    ///   T+0.3 → T+0.8s  Rises 280px + scales 0 → 2.5× with OutBack overshoot
    ///                     + soft golden halo ring expanding under it
    ///   T+0.6s  Radial burst of 16 gold sparkles around the dish
    ///   T+0.8s  "VICTOIRE !" text punches in above the dish
    ///   T+0.8 → T+1.3s   Gentle idle: dish wobbles + text breathes
    ///   T+1.3s  Sequence complete (KitchenGameManager already cued the victory
    ///           screen via EndKitchen). The transition self-cleans on StageEnded.
    ///
    /// Auto-bootstraps under the FireGaugeUI's parent canvas (same approach as
    /// <see cref="RecipeDishToMarmiteFX"/>) so no scene wiring is needed.
    /// </summary>
    public class DishRevealTransition : MonoBehaviour
    {
        [Header("Timings (in scaled time — slow-mo 0.5× doubles real time)")]
        // KitchenGameManager grants 1.5s real time in slow-mo (= 0.75s perceived).
        // Coroutine timeline must fit within that 0.75s perceived budget:
        //   preDelay 0.05 + rise/2 0.15 + (textDelay - rise/2) 0.20 + hold 0.15 = 0.55s perceived
        // Remaining ~0.20s perceived = 0.40s real for DOTween wobble + fade to victory screen.
        [SerializeField] private float _preDelay        = 0.05f;
        [SerializeField] private float _riseDuration    = 0.30f;
        [SerializeField] private float _dishPeakScale   = 2.5f;
        [SerializeField] private float _wobbleStrength  = 0.10f;
        [SerializeField] private float _wobbleDuration  = 0.40f;
        [SerializeField] private float _textDelay       = 0.35f;
        [SerializeField] private float _holdDuration    = 0.15f;

        [Header("Layout — dish targets SCREEN CENTER, not a relative offset")]
        // Offset (in canvas-local coords) from screen center where the dish lands.
        // (0, 0) = exact center. Slight positive Y lifts it above the geometric
        // center to feel "framed" (HUD elements typically eat the top portion).
        [SerializeField] private Vector2 _peakOffsetFromCenter = new Vector2(0f, 60f);
        // Vertical offset of the VICTOIRE text relative to the dish's peak position.
        [SerializeField] private float _textOffsetAboveDish = 180f;

        [Header("Sparkles")]
        [SerializeField] private int   _sparkleCount     = 16;
        [SerializeField] private float _sparkleSpeed     = 280f;
        [SerializeField] private float _sparkleDuration  = 0.80f;

        [Header("VICTOIRE text")]
        [SerializeField] private Color _textColor = new Color(1f, 0.92f, 0.25f, 1f);
        [SerializeField] private int   _textFontSize = 96;

        // ─── Pools ────────────────────────────────────────────────────────────
        private readonly Queue<Image> _spritePool = new();
        private readonly List<Image> _allSprites = new();
        private readonly HashSet<Image> _activeSprites = new();

        // ─── Cached refs ──────────────────────────────────────────────────────
        private RectTransform _container;
        private RectTransform _marmiteTarget;
        private Sprite _haloSprite;
        private Sprite _sparkleSprite;
        private Camera _mainCamera;

        // ─── Auto-bootstrap ──────────────────────────────────────────────────
        private static System.Action<GameEvents.DishTargetCelebrationEvent> _bootstrapHandler;
        private static DishRevealTransition _currentInstance;

        // See KitchenStartCountdownUI.ResetStaticFields — required with domain
        // reload disabled so the bootstrap re-subscribes each play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticFields()
        {
            _bootstrapHandler = null;
            _currentInstance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (_bootstrapHandler != null) return;
            _bootstrapHandler = TryBootstrap;
            GameEvents.Subscribe<GameEvents.DishTargetCelebrationEvent>(_bootstrapHandler);
        }

        private static void TryBootstrap(GameEvents.DishTargetCelebrationEvent evt)
        {
            if (_currentInstance != null) return;

            var fg = FindAnyObjectByType<FireGaugeUI>(FindObjectsInactive.Include);
            if (fg == null) { Debug.LogWarning("[DishRevealTransition] No FireGaugeUI."); return; }
            var canvas = fg.GetComponentInParent<Canvas>();
            if (canvas == null) { Debug.LogWarning("[DishRevealTransition] No parent Canvas."); return; }

            var go = new GameObject("[DishRevealTransition]", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling(); // render ABOVE everything else in kitchen HUD
            _currentInstance = go.AddComponent<DishRevealTransition>();

            // Re-publish so the freshly-subscribed instance handles this event.
            GameEvents.Publish(evt);
        }

        // ─── Unity lifecycle ──────────────────────────────────────────────────
        private void Awake()
        {
            _container = transform as RectTransform;
            _mainCamera = Camera.main;
            BuildProceduralSprites();

            GameEvents.Subscribe<GameEvents.DishTargetCelebrationEvent>(OnCelebration);
            // Kill any leftover transition state on hard transitions immediately,
            // and on StageEnded after a short grace period (the reveal is still
            // playing when StageEnded fires). The victory → "Niveau Suivant" path
            // publishes NONE of the hard-transition events, so without the
            // StageEnded hook the dish sprite and VICTOIRE text leaked into the
            // next level — one more copy per victory.
            GameEvents.Subscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Subscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            GameEvents.Subscribe<GameEvents.LevelQuitRequestedEvent>(OnQuitRequested);
            GameEvents.Subscribe<GameEvents.LevelRetryRequestedEvent>(OnRetryRequested);
        }

        private void OnDestroy()
        {
            ClearAllActive();
            if (_currentInstance == this) _currentInstance = null;
            GameEvents.Unsubscribe<GameEvents.DishTargetCelebrationEvent>(OnCelebration);
            GameEvents.Unsubscribe<GameEvents.StageEndedEvent>(OnStageEnded);
            GameEvents.Unsubscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            GameEvents.Unsubscribe<GameEvents.LevelQuitRequestedEvent>(OnQuitRequested);
            GameEvents.Unsubscribe<GameEvents.LevelRetryRequestedEvent>(OnRetryRequested);

            // Procedural textures are not garbage-collected with their owner.
            if (_haloSprite != null) Destroy(_haloSprite.texture);
            if (_sparkleSprite != null) Destroy(_sparkleSprite.texture);
        }

        private void OnSceneLoaded(GameEvents.SceneLoadedEvent _) => ClearAllActive();
        private void OnQuitRequested(GameEvents.LevelQuitRequestedEvent _) => ClearAllActive();
        private void OnRetryRequested(GameEvents.LevelRetryRequestedEvent _) => ClearAllActive();

        private void OnStageEnded(GameEvents.StageEndedEvent _)
        {
            // Let the tail of the reveal play under the incoming victory screen,
            // then sweep anything left (self-releasing tweens normally beat this).
            StartCoroutine(ClearAfterGracePeriod());
        }

        private IEnumerator ClearAfterGracePeriod()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            ClearAllActive();
        }

        // ─── Event handler ───────────────────────────────────────────────────
        private void OnCelebration(GameEvents.DishTargetCelebrationEvent evt)
        {
            // Find marmite + dish sprite at the moment of the event (most reliable).
            var fg = FindAnyObjectByType<FireGaugeUI>(FindObjectsInactive.Include);
            _marmiteTarget = fg != null ? fg.MarmiteTarget : null;

            var tracker = FindAnyObjectByType<RecipeTrackerUI>(FindObjectsInactive.Include);
            Sprite dishSprite = tracker != null ? tracker.CurrentDishSprite : null;

            if (_marmiteTarget == null)
            {
                Debug.LogWarning("[DishRevealTransition] No marmite — skipping reveal.");
                return;
            }

            Debug.Log($"[DishRevealTransition] Reveal launched: dish='{evt.DishName}', " +
                      $"sprite={(dishSprite != null ? dishSprite.name : "null fallback")}");

            StartCoroutine(PlatRevele(dishSprite, evt.DishName));
        }

        // ─── Reveal sequence ────────────────────────────────────────────────
        private IEnumerator PlatRevele(Sprite dishSprite, string dishName)
        {
            // Pre-delay: let the last Plongeon Royal land in the marmite first.
            yield return new WaitForSeconds(_preDelay);

            Vector2 marmiteLocal = UIToContainerLocal(_marmiteTarget);
            // Final dish position = SCREEN CENTER (+ small upward offset).
            // The dish emerges from the marmite (wherever it is) and ends framed
            // at the center of the screen — not as a relative offset, so the
            // marmite's screen position no longer biases the final framing.
            Vector2 peakLocal = _peakOffsetFromCenter;

            // 1. Soft expanding halo BEHIND where the dish will end (at center)
            SpawnExpandingHalo(peakLocal);

            // 2. Spawn the dish sprite — small, at the marmite, then move to center
            Image dishImg = GetSpriteSlot();
            if (dishImg != null)
            {
                _activeSprites.Add(dishImg);
                ConfigureDishImage(dishImg, dishSprite, marmiteLocal);
                AnimateDishRise(dishImg, marmiteLocal, peakLocal);
            }

            // 3. Radial sparkle burst, mid-rise — burst at the midpoint of the trajectory
            yield return new WaitForSeconds(_riseDuration * 0.5f);
            Vector2 midpoint = (marmiteLocal + peakLocal) * 0.5f;
            SpawnSparkleBurst(midpoint);

            // 4. VICTOIRE text — punches in above the dish at its final position
            float waitForText = Mathf.Max(0f, _textDelay - _riseDuration * 0.5f);
            yield return new WaitForSeconds(waitForText);
            Vector2 textPos = peakLocal + Vector2.up * _textOffsetAboveDish;
            SpawnVictoireText(textPos);

            // 5. Hold — let the player savor the win
            yield return new WaitForSeconds(_holdDuration);

            // Sequence ends. EndKitchen will fire StageEnded shortly after which
            // causes RecipeDishToMarmiteFX to clear its puffs. The dish + text
            // will be killed when this transition GameObject is destroyed
            // (canvas teardown on victory screen). For safety we also kill on
            // scene change / quit / retry.
        }

        private void ConfigureDishImage(Image img, Sprite dishSprite, Vector2 startPos)
        {
            img.color = Color.white;
            if (dishSprite != null)
            {
                img.sprite = dishSprite;
                // Use Image.preserveAspect would be ideal, but we set size
                // explicitly below — preserveAspect would just shrink to fit.
                img.preserveAspect = true;
            }
            else
            {
                // Fallback: golden disc (the halo sprite tinted gold).
                img.sprite = _haloSprite;
                img.color = new Color(1f, 0.78f, 0.25f, 1f);
                img.preserveAspect = true;
            }

            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(180f, 180f);
            rt.anchoredPosition = startPos;
            rt.localScale = Vector3.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, -12f); // slight initial tilt
            rt.SetAsLastSibling();
        }

        private void AnimateDishRise(Image dishImg, Vector2 startPos, Vector2 peakPos)
        {
            var rt = dishImg.rectTransform;
            Vector3 peakScale = Vector3.one * _dishPeakScale;

            Sequence seq = DOTween.Sequence().SetTarget(dishImg);
            // Travel from marmite to screen center + scale up with OutBack overshoot
            seq.Append(rt.DOAnchorPos(peakPos, _riseDuration).SetEase(Ease.OutCubic));
            seq.Join(rt.DOScale(peakScale, _riseDuration).SetEase(Ease.OutBack, 1.6f));
            seq.Join(rt.DORotate(new Vector3(0f, 0f, 0f), _riseDuration).SetEase(Ease.OutBack));

            // Idle wobble after arriving
            seq.Append(rt.DOShakeRotation(_wobbleDuration, _wobbleStrength * 10f,
                                          vibrato: 8, randomness: 60f, fadeOut: true));
            seq.Join(rt.DOScale(peakScale * 1.06f, _wobbleDuration * 0.5f)
                       .SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo));

            // Fade out and release: the sequence had no completion handler, so
            // the dish stayed active at 2.5× scale in the middle of the screen
            // for the rest of the scene (visible over the next level's kitchen).
            seq.Append(dishImg.DOFade(0f, 0.3f).SetEase(Ease.InQuad));
            seq.OnComplete(() => ReleaseSprite(dishImg));
            seq.SetAutoKill(true);
        }

        private void SpawnExpandingHalo(Vector2 origin)
        {
            Image halo = GetSpriteSlot();
            if (halo == null) return;
            _activeSprites.Add(halo);

            halo.sprite = _haloSprite;
            halo.color = new Color(1f, 0.88f, 0.45f, 0.85f);
            halo.preserveAspect = true;
            var rt = halo.rectTransform;
            rt.sizeDelta = new Vector2(220f, 220f);
            rt.anchoredPosition = origin;
            rt.localScale = Vector3.one * 0.4f;
            rt.localRotation = Quaternion.identity;
            rt.SetAsLastSibling();

            Sequence seq = DOTween.Sequence().SetTarget(halo);
            seq.Append(rt.DOScale(Vector3.one * 4.5f, _riseDuration + _holdDuration).SetEase(Ease.OutCubic));
            seq.Join(halo.DOFade(0f, _riseDuration + _holdDuration).SetEase(Ease.InQuad));
            seq.OnComplete(() => ReleaseSprite(halo));
            seq.SetAutoKill(true);
        }

        private void SpawnSparkleBurst(Vector2 origin)
        {
            for (int i = 0; i < _sparkleCount; i++)
            {
                float angle = (i / (float)_sparkleCount) * 360f * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float speed = _sparkleSpeed * Random.Range(0.75f, 1.15f);
                SpawnBallisticSparkle(origin, dir, speed);
            }
        }

        private void SpawnBallisticSparkle(Vector2 origin, Vector2 dir, float speed)
        {
            Image spark = GetSpriteSlot();
            if (spark == null) return;
            _activeSprites.Add(spark);

            spark.sprite = _sparkleSprite;
            spark.color = new Color(1f, 0.92f, 0.55f, 1f);
            spark.preserveAspect = true;
            var rt = spark.rectTransform;
            rt.sizeDelta = new Vector2(60f, 60f);
            rt.anchoredPosition = origin;
            rt.localScale = Vector3.one * 0.9f;
            rt.localRotation = Quaternion.identity;
            rt.SetAsLastSibling();

            Vector2 v0 = dir * speed;
            const float gravity = 250f;
            Vector2 start = origin;

            Sequence seq = DOTween.Sequence().SetTarget(spark);
            seq.Append(DOVirtual.Float(0f, 1f, _sparkleDuration, t =>
            {
                if (spark == null) return;
                float tSec = t * _sparkleDuration;
                float x = start.x + v0.x * tSec;
                float y = start.y + v0.y * tSec - 0.5f * gravity * tSec * tSec;
                spark.rectTransform.anchoredPosition = new Vector2(x, y);
            }).SetEase(Ease.Linear));
            seq.Join(rt.DOScale(Vector3.zero, _sparkleDuration).SetEase(Ease.InQuad));
            seq.Join(spark.DOFade(0f, _sparkleDuration).SetEase(Ease.InQuad));
            seq.OnComplete(() => ReleaseSprite(spark));
            seq.SetAutoKill(true);
        }

        // The current VICTOIRE text instance, so ClearAllActive can sweep it.
        private GameObject _victoireTextGO;

        private void SpawnVictoireText(Vector2 position)
        {
            // Create a simple TMP_Text on the fly. We deliberately use Unity UI
            // Text-style approach via TMP since the canvas already has fonts.
            var go = new GameObject("VICTOIRE_Text", typeof(RectTransform),
                                    typeof(CanvasGroup), typeof(TMPro.TextMeshProUGUI));
            _victoireTextGO = go;
            go.transform.SetParent(_container, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = position;
            rt.sizeDelta = new Vector2(600f, 200f);
            rt.localScale = Vector3.zero;
            rt.SetAsLastSibling();

            var cg = go.GetComponent<CanvasGroup>();
            cg.alpha = 0f;

            var tmp = go.GetComponent<TMPro.TextMeshProUGUI>();
            tmp.text = "VICTOIRE !";
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.fontSize = _textFontSize;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.color = _textColor;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;

            // Punch-scale entrance + fade in
            Sequence seq = DOTween.Sequence().SetTarget(go);
            seq.Append(rt.DOScale(Vector3.one * 1.15f, 0.35f).SetEase(Ease.OutBack, 2.0f));
            seq.Join(cg.DOFade(1f, 0.3f).SetEase(Ease.OutQuad));
            // Subtle breathing while held
            seq.Append(rt.DOScale(Vector3.one * 1.05f, 0.4f)
                         .SetEase(Ease.InOutSine).SetLoops(2, LoopType.Yoyo));

            // Fade out and destroy: this GameObject lives on the persistent
            // kitchen HUD canvas (NOT torn down between levels, contrary to the
            // original assumption), so without an explicit destroy each victory
            // stacked another permanent "VICTOIRE !" over the board.
            seq.Append(cg.DOFade(0f, 0.3f).SetEase(Ease.InQuad));
            seq.OnComplete(() =>
            {
                if (_victoireTextGO == go) _victoireTextGO = null;
                Destroy(go);
            });
            seq.SetLink(go);
            seq.SetAutoKill(true);
        }

        // ─── Cleanup ─────────────────────────────────────────────────────────
        private void ClearAllActive()
        {
            StopAllCoroutines();
            foreach (var img in _activeSprites)
            {
                if (img == null) continue;
                DOTween.Kill(img);
                DOTween.Kill(img.rectTransform);
                ResetSprite(img);
                _spritePool.Enqueue(img);
            }
            _activeSprites.Clear();

            if (_victoireTextGO != null)
            {
                DOTween.Kill(_victoireTextGO);
                Destroy(_victoireTextGO);
                _victoireTextGO = null;
            }
        }

        // ─── Pool ────────────────────────────────────────────────────────────
        private Image GetSpriteSlot()
        {
            Image p = _spritePool.Count > 0 ? _spritePool.Dequeue() : CreateSpriteSlot();
            if (p != null)
            {
                ResetSprite(p);
                p.gameObject.SetActive(true);
            }
            return p;
        }

        private void ReleaseSprite(Image img)
        {
            if (img == null) return;
            _activeSprites.Remove(img);
            ResetSprite(img);
            _spritePool.Enqueue(img);
        }

        private void ResetSprite(Image img)
        {
            img.gameObject.SetActive(false);
            img.color = Color.white;
            img.rectTransform.localScale = Vector3.one;
            img.rectTransform.localRotation = Quaternion.identity;
        }

        private Image CreateSpriteSlot()
        {
            var go = new GameObject($"DishRevealSlot_{_allSprites.Count}",
                typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(_container, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            go.SetActive(false);
            _allSprites.Add(img);
            return img;
        }

        // ─── Position conversion (same routing as RecipeDishToMarmiteFX) ─────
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

        private Vector2 UIToContainerLocal(RectTransform uiRect)
        {
            if (_container == null || uiRect == null) return Vector2.zero;
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(CanvasCamera, uiRect.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _container, screenPos, CanvasCamera, out Vector2 local);
            return local;
        }

        // ─── Procedural sprites ──────────────────────────────────────────────
        private void BuildProceduralSprites()
        {
            _haloSprite    = BuildSoftCircleSprite(128, hardness: 1.0f);
            _sparkleSprite = BuildSoftCircleSprite(48,  hardness: 1.8f);
        }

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
            sprite.name = $"DishReveal_SoftCircle_{size}";
            return sprite;
        }
    }
}
