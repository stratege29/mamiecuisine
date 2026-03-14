using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Creates a fullscreen vignette/tint overlay whose color and alpha reflect the
    /// current cascade depth. Reacts to BorderGlowEvent from the GameEvents bus.
    ///
    /// Color and alpha table (per spec):
    ///   Depth 2  → Blue   (0.3, 0.5, 1.0) / alpha 0.10
    ///   Depth 3  → Purple (0.6, 0.3, 1.0) / alpha 0.15
    ///   Depth 4+ → Gold   (1.0, 0.85, 0.2) / alpha 0.25
    ///   Ended    → fade to transparent over 0.5 s
    ///
    /// The overlay uses a solid-color Image. A true vignette (dark at edges, clear
    /// in the center) would require a custom sprite/shader; for now a uniform tint
    /// gives a clear, performant depth signal without obscuring gameplay.
    ///
    /// Canvas sort order is 99 – just below ScreenFlash (100) so flashes always
    /// appear on top of the glow.
    ///
    /// Attach to any persistent GameObject. No prefab wiring required.
    /// </summary>
    public class ScreenBorderGlow : MonoBehaviour
    {
        // ─── Inspector ────────────────────────────────────────────────────────────

        [Header("Overlay Canvas")]
        [Tooltip("Sort order of the generated glow canvas. Keep below ScreenFlash (100).")]
        [SerializeField] private int _canvasSortOrder = 99;

        [Header("Transition Durations")]
        [Tooltip("Time (s) to crossfade to a new cascade color.")]
        [SerializeField] private float _colorTransitionDuration = 0.2f;

        [Tooltip("Time (s) to fade out when the cascade ends.")]
        [SerializeField] private float _fadeOutDuration = 0.5f;

        // ─── Color + alpha table ──────────────────────────────────────────────────

        private static readonly Color ColorDepth2  = new Color(0.3f, 0.5f,  1.0f);
        private static readonly Color ColorDepth3  = new Color(0.6f, 0.3f,  1.0f);
        private static readonly Color ColorDepth4  = new Color(1.0f, 0.85f, 0.2f);

        private const float AlphaDepth2 = 0.10f;
        private const float AlphaDepth3 = 0.15f;
        private const float AlphaDepth4 = 0.25f;

        // ─── Private state ────────────────────────────────────────────────────────

        private Image   _glowImage;
        private Tweener _colorTween;
        private Tweener _alphaTween;

        // ─── Unity lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            BuildOverlay();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.BorderGlowEvent>(OnBorderGlow);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.BorderGlowEvent>(OnBorderGlow);
            KillTweens();
        }

        private void OnDestroy()
        {
            KillTweens();
        }

        // ─── Overlay construction ─────────────────────────────────────────────────

        private void BuildOverlay()
        {
            var canvasGO = new GameObject("[ScreenBorderGlow] Overlay");
            DontDestroyOnLoad(canvasGO);

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = _canvasSortOrder;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode         = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Fullscreen Image child.
            var imageGO = new GameObject("GlowImage");
            imageGO.transform.SetParent(canvasGO.transform, false);

            _glowImage = imageGO.AddComponent<Image>();
            _glowImage.raycastTarget = false;

            var rect = _glowImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Start fully transparent.
            _glowImage.color = new Color(ColorDepth2.r, ColorDepth2.g, ColorDepth2.b, 0f);
        }

        // ─── Event handler ────────────────────────────────────────────────────────

        private void OnBorderGlow(GameEvents.BorderGlowEvent evt)
        {
            if (evt.IsEnded)
            {
                FadeOut();
                return;
            }

            Color  targetColor = GetColorForDepth(evt.CascadeDepth);
            float  targetAlpha = GetAlphaForDepth(evt.CascadeDepth);

            ApplyGlow(targetColor, targetAlpha);
        }

        // ─── Glow application ─────────────────────────────────────────────────────

        private void ApplyGlow(Color targetColor, float targetAlpha)
        {
            KillTweens();

            // Transition to the new RGB color while keeping current alpha unchanged
            // so the DOFade tween below has a clean starting point.
            Color currentWithNewAlpha = new Color(
                _glowImage.color.r,
                _glowImage.color.g,
                _glowImage.color.b,
                _glowImage.color.a
            );

            Color targetWithAlpha = new Color(targetColor.r, targetColor.g, targetColor.b, targetAlpha);

            _colorTween = _glowImage
                .DOColor(targetWithAlpha, _colorTransitionDuration)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true);
        }

        private void FadeOut()
        {
            KillTweens();

            _alphaTween = _glowImage
                .DOFade(0f, _fadeOutDuration)
                .SetEase(Ease.Linear)
                .SetUpdate(true);
        }

        // ─── Lookup tables ────────────────────────────────────────────────────────

        private static Color GetColorForDepth(int depth)
        {
            if (depth >= 4) return ColorDepth4;
            if (depth == 3) return ColorDepth3;
            return ColorDepth2;
        }

        private static float GetAlphaForDepth(int depth)
        {
            if (depth >= 4) return AlphaDepth4;
            if (depth == 3) return AlphaDepth3;
            return AlphaDepth2;
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private void KillTweens()
        {
            _colorTween?.Kill();
            _alphaTween?.Kill();
        }
    }
}
