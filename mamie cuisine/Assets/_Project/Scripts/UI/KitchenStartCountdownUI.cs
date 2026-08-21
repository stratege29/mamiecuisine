using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;
using MamieCuisine.Utils;

namespace MamieCuisine.UI
{
    /// <summary>
    /// Full-screen "3 - 2 - 1 - PRÉPARE!" intro played at the start of every
    /// kitchen stage. Listens to <see cref="GameEvents.KitchenStartCountdownEvent"/>
    /// and punches the current beat onto the screen with a quick fade + scale.
    ///
    /// Auto-bootstraps under the FireGaugeUI's parent canvas (same pattern as
    /// <see cref="DishRevealTransition"/>) so no scene wiring is required.
    /// An empty <c>Step</c> payload tells the overlay to fade out.
    /// </summary>
    public class KitchenStartCountdownUI : MonoBehaviour
    {
        // ── Auto-bootstrap ───────────────────────────────────────────────────
        private static System.Action<GameEvents.KitchenStartCountdownEvent> _bootstrapHandler;
        private static KitchenStartCountdownUI _currentInstance;

        // With domain reload disabled, statics survive play sessions while
        // GameEvents wipes its own table — a stale non-null handler then
        // blocked re-subscription and the countdown silently never appeared.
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
            GameEvents.Subscribe<GameEvents.KitchenStartCountdownEvent>(_bootstrapHandler);
        }

        private static void TryBootstrap(GameEvents.KitchenStartCountdownEvent evt)
        {
            if (_currentInstance != null) return;

            var fg = FindAnyObjectByType<FireGaugeUI>(FindObjectsInactive.Include);
            if (fg == null) { Debug.LogWarning("[KitchenStartCountdownUI] No FireGaugeUI; cannot bootstrap."); return; }
            var canvas = fg.GetComponentInParent<Canvas>();
            if (canvas == null) { Debug.LogWarning("[KitchenStartCountdownUI] No parent Canvas; cannot bootstrap."); return; }

            var go = new GameObject("[KitchenStartCountdownUI]", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling(); // render above HUD

            _currentInstance = go.AddComponent<KitchenStartCountdownUI>();

            // Re-publish so the freshly-subscribed instance handles this beat.
            GameEvents.Publish(evt);
        }

        // ── Visual config ────────────────────────────────────────────────────
        private const float DIM_ALPHA      = 0.45f;
        private const float NUMBER_SIZE    = 280f;
        private const float FINAL_SIZE     = 180f;
        private const float PUNCH_DURATION = 0.35f;
        private const float FADE_DURATION  = 0.22f;
        private static readonly Color NUMBER_COLOR = new Color(1f, 0.92f, 0.35f, 1f);  // warm gold
        private static readonly Color FINAL_COLOR  = new Color(1f, 1f, 1f, 1f);

        // ── State ────────────────────────────────────────────────────────────
        private CanvasGroup _group;
        private Image _dim;
        private TextMeshProUGUI _label;
        private Tween _activeTween;

        private void Awake()
        {
            BuildHierarchy();
            GameEvents.Subscribe<GameEvents.KitchenStartCountdownEvent>(OnBeat);
        }

        private void OnDestroy()
        {
            GameEvents.Unsubscribe<GameEvents.KitchenStartCountdownEvent>(OnBeat);
            _activeTween?.Kill();
            if (_currentInstance == this) _currentInstance = null;
        }

        private void BuildHierarchy()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;

            // Soft dim behind the number so it pops against busy grids.
            var dimGO = new GameObject("Dim", typeof(RectTransform));
            dimGO.transform.SetParent(transform, false);
            var dimRT = (RectTransform)dimGO.transform;
            dimRT.anchorMin = Vector2.zero;
            dimRT.anchorMax = Vector2.one;
            dimRT.offsetMin = Vector2.zero;
            dimRT.offsetMax = Vector2.zero;
            _dim = dimGO.AddComponent<Image>();
            _dim.color = new Color(0f, 0f, 0f, DIM_ALPHA);
            _dim.raycastTarget = false;

            // Centered text.
            var labelGO = new GameObject("CountdownLabel", typeof(RectTransform));
            labelGO.transform.SetParent(transform, false);
            var labelRT = (RectTransform)labelGO.transform;
            labelRT.anchorMin = new Vector2(0.5f, 0.5f);
            labelRT.anchorMax = new Vector2(0.5f, 0.5f);
            labelRT.pivot     = new Vector2(0.5f, 0.5f);
            labelRT.anchoredPosition = Vector2.zero;
            labelRT.sizeDelta = new Vector2(900f, 360f);

            _label = labelGO.AddComponent<TextMeshProUGUI>();
            _label.alignment = TextAlignmentOptions.Center;
            _label.enableWordWrapping = false;
            _label.raycastTarget = false;
            UITypography.ApplyImpact(_label, NUMBER_SIZE);
            _label.color = NUMBER_COLOR;
        }

        private void OnBeat(GameEvents.KitchenStartCountdownEvent evt)
        {
            if (string.IsNullOrEmpty(evt.Step))
            {
                FadeOut();
                return;
            }

            ShowBeat(evt.Step, evt.IsFinal);
        }

        private void ShowBeat(string text, bool isFinal)
        {
            _activeTween?.Kill();

            _label.text = text;
            _label.fontSize = isFinal ? FINAL_SIZE : NUMBER_SIZE;
            _label.color = isFinal ? FINAL_COLOR : NUMBER_COLOR;
            _label.transform.localScale = Vector3.one * 1.4f;

            _group.alpha = 1f;

            var seq = DOTween.Sequence().SetUpdate(true); // realtime: ignore timeScale
            seq.Append(_label.transform
                .DOScale(1f, PUNCH_DURATION)
                .SetEase(Ease.OutBack));
            _activeTween = seq;
        }

        private void FadeOut()
        {
            _activeTween?.Kill();
            _activeTween = _group
                .DOFade(0f, FADE_DURATION)
                .SetUpdate(true)
                .OnComplete(() =>
                {
                    // Destroy instead of idling at alpha 0: UGUI does not cull
                    // transparent graphics, so the full-screen dim + text mesh
                    // kept costing draw time for the whole level. The bootstrap
                    // recreates the overlay on the next countdown.
                    Destroy(gameObject);
                });
        }
    }
}
