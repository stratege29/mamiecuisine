using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using MamieCuisine.Core;

namespace MamieCuisine.VFX
{
    /// <summary>
    /// Creates a fullscreen UI overlay at runtime and drives a flash-then-fade
    /// effect using DOTween whenever a ScreenFlashEvent is published.
    ///
    /// The Canvas and Image child are built entirely in code during Awake, so no
    /// prefab wiring is needed. The Canvas uses Screen Space - Overlay with a high
    /// sort order (100) so the flash always renders on top of every other canvas.
    ///
    /// Attach this component to any persistent GameObject in the scene
    /// (e.g. a "VFX Controllers" GameObject) or to the Camera itself.
    /// </summary>
    public class ScreenFlash : MonoBehaviour
    {
        // ─── Inspector ────────────────────────────────────────────────────────────

        [Header("Overlay Canvas")]
        [Tooltip("Sort order of the generated overlay canvas. Must be above all other canvases.")]
        [SerializeField] private int _canvasSortOrder = 100;

        // ─── Private state ────────────────────────────────────────────────────────

        private Canvas  _canvas;
        private Image   _flashImage;
        private Tweener _activeTween;

        // ─── Unity lifecycle ──────────────────────────────────────────────────────

        private void Awake()
        {
            BuildOverlay();
        }

        private void OnEnable()
        {
            GameEvents.Subscribe<GameEvents.ScreenFlashEvent>(OnScreenFlash);
        }

        private void OnDisable()
        {
            GameEvents.Unsubscribe<GameEvents.ScreenFlashEvent>(OnScreenFlash);
            _activeTween?.Kill();
        }

        private void OnDestroy()
        {
            _activeTween?.Kill();
        }

        // ─── Overlay construction ─────────────────────────────────────────────────

        /// <summary>
        /// Builds the Canvas → CanvasScaler → GraphicRaycaster → Image hierarchy
        /// entirely at runtime so the component is self-contained.
        /// </summary>
        private void BuildOverlay()
        {
            // Canvas
            var canvasGO = new GameObject("[ScreenFlash] Overlay");
            DontDestroyOnLoad(canvasGO);

            _canvas = canvasGO.AddComponent<Canvas>();
            _canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = _canvasSortOrder;

            // CanvasScaler – keeps the overlay pixel-perfect on all resolutions.
            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);

            // GraphicRaycaster must be present for UI events, but we disable
            // raycasting on the image itself to ensure touches pass through.
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Image child that fills the entire screen.
            var imageGO = new GameObject("FlashImage");
            imageGO.transform.SetParent(canvasGO.transform, false);

            _flashImage = imageGO.AddComponent<Image>();
            _flashImage.raycastTarget = false;  // Never block input

            var rect = _flashImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Start fully transparent.
            _flashImage.color = new Color(1f, 1f, 1f, 0f);
        }

        // ─── Event handler ────────────────────────────────────────────────────────

        private void OnScreenFlash(GameEvents.ScreenFlashEvent evt)
        {
            // Kill any in-progress fade so the new flash starts cleanly.
            _activeTween?.Kill();

            // Set the peak color immediately.
            _flashImage.color = new Color(evt.FlashColor.r, evt.FlashColor.g, evt.FlashColor.b, evt.Alpha);

            // Fade alpha back to zero over the requested duration.
            _activeTween = _flashImage
                .DOFade(0f, evt.Duration)
                .SetEase(Ease.Linear)
                .SetUpdate(true);   // Continue during Time.timeScale == 0 (pause screen)
        }
    }
}
