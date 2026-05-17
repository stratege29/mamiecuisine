using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Persistent loading overlay shown during scene transitions.
    /// Lives on a DontDestroyOnLoad Canvas at sort order 9999 (always on top).
    ///
    /// Automatically listens to SceneLoader events to show/hide itself.
    /// Can also be controlled manually via Show() / Hide().
    ///
    /// The overlay supports an animated content prefab (Mamie portrait, progress bar,
    /// rotating tips, animated dots). All visual references are optional — when missing
    /// the overlay falls back to a plain colored screen.
    ///
    /// IMPORTANT: The overlay guarantees it is fully opaque before signaling
    /// that the scene can activate, and waits for the new scene to render
    /// at least one frame before fading out. This prevents "flash" artifacts.
    /// </summary>
    public class LoadingOverlay : MonoBehaviour
    {
        private static LoadingOverlay _instance;
        public static LoadingOverlay Instance => _instance;

        [Header("Timing")]
        [SerializeField] private float _fadeDuration = 0.15f;
        [SerializeField] private float _wipeDuration = 0.35f;
        [SerializeField] private int _framesBeforeHide = 1;

        [Header("Transition Style")]
        [SerializeField] [Tooltip("If true, slides the wipe panel across the screen instead of a flat alpha fade.")]
        private bool _useWipeTransition = true;
        [SerializeField] [Tooltip("The panel that slides across — must contain all overlay content (background + Mamie + tip + bar). Required when _useWipeTransition is true.")]
        private RectTransform _wipePanel;

        [Header("Animated Content (optional)")]
        [SerializeField] [Tooltip("Image with type=Filled — driven by SceneLoader progress.")]
        private Image _progressFillImage;
        [SerializeField] [Tooltip("Mamie portrait — bobs up & down while loading.")]
        private RectTransform _mamieRect;
        [SerializeField] [Tooltip("Tip label — shows a random tip when overlay appears.")]
        private TMP_Text _tipLabel;
        [SerializeField] [Tooltip("3 small dot Images — pulse sequentially to indicate activity.")]
        private Image[] _activityDots;
        [SerializeField] [Tooltip("Root GameObjects (e.g. Center + IngredientDeco) that hold the 'loading-screen' visuals. Hidden when SuppressContent is true (used during Boot so the splash logo isn't preceded by a loading-screen look).")]
        private GameObject[] _contentRoots;

        [Header("Animation Tuning")]
        [SerializeField] private float _mamieBobAmount = 14f;
        [SerializeField] private float _mamieBobDuration = 0.55f;
        [SerializeField] private float _dotPulseDuration = 0.35f;
        [SerializeField] private float _progressLerpSpeed = 6f;

        [Header("Tips")]
        [SerializeField] [TextArea(2, 4)] private string[] _tips =
        {
            "Le saviez-vous ? L'attiéké est fait à base de manioc fermenté.",
            "Astuce : combine 3 ingrédients différents pour valider une recette.",
            "Le placali se mange traditionnellement avec une sauce graine.",
            "Mamie dit : la patience est l'ingrédient secret du bon foutou.",
            "Un piment bien mûr ajoute du caractère à n'importe quel plat.",
            "Le maggi cube est l'allié indispensable des cuisines ivoiriennes.",
        };

        private CanvasGroup _canvasGroup;
        private Canvas _canvas;
        private bool _isVisible;
        private bool _isFullyVisible;
        private Coroutine _fadeCoroutine;
        private Coroutine _wipeCoroutine;
        private Coroutine _delayedHideCoroutine;
        private Coroutine _animationLoopCoroutine;
        private float _displayedProgress;
        private float _targetProgress;

        private const string TWEEN_ID_MAMIE = "loading_mamie_bob";
        private const string TWEEN_ID_DOTS = "loading_dot_pulse";

        /// <summary>
        /// True when the overlay is fully opaque (fade-in complete).
        /// SceneLoader checks this before activating a loaded scene.
        /// </summary>
        public bool IsFullyVisible => _isFullyVisible;

        /// <summary>
        /// When true, the next OnSceneLoadComplete will NOT auto-hide the overlay.
        /// Used by BootSequence so the splash screen can control visibility instead.
        /// Automatically resets to false after being consumed.
        /// </summary>
        public bool SuppressAutoHide { get; set; }

        /// <summary>
        /// When true, the loading-screen visuals (Mamie, ingredients, tip,
        /// progress bar, dots) are hidden — only the dark wipe panel + edge
        /// accents are shown. Used by BootSequence so the very first
        /// transition (before the studio splash takes over) doesn't look
        /// like a fully-fledged loading screen.
        ///
        /// Automatically resets to false after the overlay finishes its
        /// next wipe-out / fade-out, so subsequent scene transitions get
        /// the full content treatment.
        /// </summary>
        public bool SuppressContent { get; set; }

        /// <summary>
        /// Creates the overlay if it doesn't exist yet. Called from BootSequence.
        /// </summary>
        public static void EnsureInstance()
        {
            if (_instance != null) return;

            var prefab = Resources.Load<GameObject>("Prefabs/LoadingOverlay");
            GameObject go;

            if (prefab != null)
            {
                go = Instantiate(prefab);
                go.name = "[LoadingOverlay]";
            }
            else
            {
                Debug.LogWarning("[LoadingOverlay] No prefab at Resources/Prefabs/LoadingOverlay. " +
                                 "Falling back to plain overlay. Run 'Mamie Cuisine/UI/Build LoadingOverlay Prefab' " +
                                 "to generate the animated prefab.");
                go = CreateMinimalOverlay();
            }

            DontDestroyOnLoad(go);
            _instance = go.GetComponent<LoadingOverlay>();
            if (_instance == null)
                _instance = go.AddComponent<LoadingOverlay>();

            _instance.Initialize();
        }

        private void Initialize()
        {
            _canvas = GetComponent<Canvas>();
            _canvasGroup = GetComponent<CanvasGroup>();

            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _isVisible = false;
            _isFullyVisible = false;

            if (IsWipeMode)
            {
                // Wipe mode keeps the canvas group fully opaque at all times —
                // visibility is driven by the wipe panel's position. Park the
                // panel off-screen to the right so the first Show() slides in
                // cleanly from the left.
                _canvasGroup.alpha = 1f;
                ParkWipePanelOffscreenRight();
            }
            else
            {
                _canvasGroup.alpha = 0f;
            }

            if (SceneLoader.HasInstance)
            {
                SceneLoader.Instance.OnSceneLoadStart += OnSceneLoadStart;
                SceneLoader.Instance.OnSceneLoadProgress += OnSceneLoadProgress;
                SceneLoader.Instance.OnSceneLoadComplete += OnSceneLoadComplete;
            }
        }

        private bool IsWipeMode => _useWipeTransition && _wipePanel != null;

        private void OnDestroy()
        {
            if (SceneLoader.HasInstance && SceneLoader.Instance != null)
            {
                SceneLoader.Instance.OnSceneLoadStart -= OnSceneLoadStart;
                SceneLoader.Instance.OnSceneLoadProgress -= OnSceneLoadProgress;
                SceneLoader.Instance.OnSceneLoadComplete -= OnSceneLoadComplete;
            }

            StopContentAnimations();
            KillContentTweens();
        }

        private void OnSceneLoadStart(string sceneName)
        {
            Show();
        }

        private void OnSceneLoadProgress(float progress)
        {
            _targetProgress = Mathf.Clamp01(progress);
        }

        private void OnSceneLoadComplete(string sceneName)
        {
            _targetProgress = 1f;

            if (SuppressAutoHide)
            {
                SuppressAutoHide = false;
                return;
            }
            HideAfterFrames();
        }

        /// <summary>
        /// Fades in the overlay (blocks input). Callback fires when fully opaque.
        /// </summary>
        public void Show(Action onFullyVisible = null)
        {
            if (_delayedHideCoroutine != null)
            {
                StopCoroutine(_delayedHideCoroutine);
                _delayedHideCoroutine = null;
            }

            _isVisible = true;
            _isFullyVisible = false;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            ApplyContentVisibility();

            if (!SuppressContent)
            {
                ResetProgress();
                PickRandomTip();
                StartContentAnimations();
            }

            if (IsWipeMode)
            {
                _canvasGroup.alpha = 1f;

                // Already covering the screen — signal immediately.
                if (Mathf.Approximately(_wipePanel.anchoredPosition.x, 0f))
                {
                    _isFullyVisible = true;
                    onFullyVisible?.Invoke();
                    return;
                }

                StartWipe(slidingIn: true, () =>
                {
                    _isFullyVisible = true;
                    onFullyVisible?.Invoke();
                });
                return;
            }

            // Legacy fade
            if (Mathf.Approximately(_canvasGroup.alpha, 1f))
            {
                _isFullyVisible = true;
                onFullyVisible?.Invoke();
                return;
            }

            StartFade(1f, () =>
            {
                _isFullyVisible = true;
                onFullyVisible?.Invoke();
            });
        }

        /// <summary>
        /// Waits a few rendered frames, then fades out the overlay.
        /// The frame delay ensures the new scene has rendered at least once
        /// so the player never sees uninitialized content.
        /// </summary>
        public void HideAfterFrames()
        {
            if (_delayedHideCoroutine != null)
                StopCoroutine(_delayedHideCoroutine);
            _delayedHideCoroutine = StartCoroutine(DelayedHideCoroutine());
        }

        /// <summary>
        /// Fades out the overlay immediately (no frame delay).
        /// </summary>
        public void Hide()
        {
            if (_delayedHideCoroutine != null)
            {
                StopCoroutine(_delayedHideCoroutine);
                _delayedHideCoroutine = null;
            }

            _isVisible = false;
            _isFullyVisible = false;

            if (IsWipeMode)
            {
                // Block input until the panel is fully off-screen so the
                // player can't tap through a still-visible wipe mid-slide.
                StartWipe(slidingIn: false, () =>
                {
                    _canvasGroup.blocksRaycasts = false;
                    _canvasGroup.interactable = false;
                    StopContentAnimations();
                });
                return;
            }

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            StartFade(0f, StopContentAnimations);
        }

        /// <summary>
        /// Instantly shows overlay without animation (useful before first scene load).
        /// </summary>
        public void ShowImmediate()
        {
            if (_delayedHideCoroutine != null)
            {
                StopCoroutine(_delayedHideCoroutine);
                _delayedHideCoroutine = null;
            }

            if (_wipeCoroutine != null)
            {
                StopCoroutine(_wipeCoroutine);
                _wipeCoroutine = null;
            }

            _isVisible = true;
            _isFullyVisible = true;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;

            if (IsWipeMode)
            {
                var pos = _wipePanel.anchoredPosition;
                _wipePanel.anchoredPosition = new Vector2(0f, pos.y);
            }

            ApplyContentVisibility();

            if (!SuppressContent)
            {
                ResetProgress();
                PickRandomTip();
                StartContentAnimations();
            }
        }

        private IEnumerator DelayedHideCoroutine()
        {
            for (int i = 0; i < _framesBeforeHide; i++)
                yield return null;

            _isVisible = false;
            _isFullyVisible = false;
            _delayedHideCoroutine = null;

            // During boot (SuppressContent set) we want a clean alpha fade —
            // not the wipe slide — so the user sees a seamless crossfade
            // with the splash logo instead of a dark panel sliding off.
            bool useFadeInsteadOfWipe = SuppressContent || !IsWipeMode;

            if (!useFadeInsteadOfWipe)
            {
                StartWipe(slidingIn: false, () =>
                {
                    _canvasGroup.blocksRaycasts = false;
                    _canvasGroup.interactable = false;
                    StopContentAnimations();
                });
                yield break;
            }

            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            StartFade(0f, StopContentAnimations);
        }

        private void StartFade(float targetAlpha, Action onComplete)
        {
            if (_fadeCoroutine != null)
                StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = StartCoroutine(FadeCoroutine(targetAlpha, onComplete));
        }

        private IEnumerator FadeCoroutine(float targetAlpha, Action onComplete)
        {
            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < _fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / _fadeDuration);
                yield return null;
            }

            _canvasGroup.alpha = targetAlpha;
            _fadeCoroutine = null;

            // After a successful fade-out, allow content to reappear on the
            // next Show — boot "curtain" mode is over once we've hidden once.
            if (Mathf.Approximately(targetAlpha, 0f) && SuppressContent)
            {
                SuppressContent = false;

                // Restore wipe mode for subsequent transitions: park the
                // panel off-right and reset alpha to 1. From the user's
                // perspective nothing changes (panel off-screen = invisible)
                // but the next Show() will trigger a proper wipe-in.
                if (IsWipeMode)
                {
                    ParkWipePanelOffscreenRight();
                    _canvasGroup.alpha = 1f;
                }
            }

            onComplete?.Invoke();
        }

        #region Wipe transition

        private void ParkWipePanelOffscreenRight()
        {
            if (_wipePanel == null) return;
            float w = GetWipePanelWidth();
            var pos = _wipePanel.anchoredPosition;
            _wipePanel.anchoredPosition = new Vector2(w, pos.y);
        }

        private float GetWipePanelWidth()
        {
            if (_wipePanel == null) return Screen.width;
            float w = _wipePanel.rect.width;
            // If the panel hasn't been laid out yet (first frame), fall back
            // to the canvas width so we still get a sensible off-screen offset.
            if (w <= 1f && _canvas != null)
            {
                var canvasRT = _canvas.transform as RectTransform;
                if (canvasRT != null) w = canvasRT.rect.width;
            }
            return w > 1f ? w : Screen.width;
        }

        private void StartWipe(bool slidingIn, Action onComplete)
        {
            if (_wipeCoroutine != null)
                StopCoroutine(_wipeCoroutine);
            _wipeCoroutine = StartCoroutine(WipeCoroutine(slidingIn, onComplete));
        }

        // slidingIn:  true  → off-left → center (covering the screen)
        //             false → center  → off-right (revealing the new scene)
        private IEnumerator WipeCoroutine(bool slidingIn, Action onComplete)
        {
            float w = GetWipePanelWidth();
            float startX = slidingIn ? -w : 0f;
            float endX   = slidingIn ?  0f :  w;

            Vector2 pos = _wipePanel.anchoredPosition;
            _wipePanel.anchoredPosition = new Vector2(startX, pos.y);

            float elapsed = 0f;
            while (elapsed < _wipeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / _wipeDuration);
                // OutCubic on entry (decelerates as it covers), InCubic on exit
                // (accelerates as it leaves) — makes the cover feel impactful
                // and the reveal feel like a clean sweep-off.
                t = slidingIn ? 1f - Mathf.Pow(1f - t, 3f) : t * t * t;
                float x = Mathf.Lerp(startX, endX, t);
                _wipePanel.anchoredPosition = new Vector2(x, pos.y);
                yield return null;
            }

            _wipePanel.anchoredPosition = new Vector2(endX, pos.y);
            _wipeCoroutine = null;

            // After a successful wipe-out, allow content to reappear on the
            // next Show — the boot "curtain" mode is over once we've hidden once.
            if (!slidingIn && SuppressContent)
                SuppressContent = false;

            onComplete?.Invoke();
        }

        #endregion

        #region Content animations

        private void ApplyContentVisibility()
        {
            if (_contentRoots == null) return;
            bool visible = !SuppressContent;
            for (int i = 0; i < _contentRoots.Length; i++)
            {
                var obj = _contentRoots[i];
                if (obj != null && obj.activeSelf != visible)
                    obj.SetActive(visible);
            }
        }

        private void ResetProgress()
        {
            _displayedProgress = 0f;
            _targetProgress = 0f;
            if (_progressFillImage != null)
                _progressFillImage.fillAmount = 0f;
        }

        private void PickRandomTip()
        {
            if (_tipLabel == null || _tips == null || _tips.Length == 0) return;
            _tipLabel.text = _tips[UnityEngine.Random.Range(0, _tips.Length)];
        }

        private void StartContentAnimations()
        {
            KillContentTweens();

            // Mamie bobs up & down with a soft sine
            if (_mamieRect != null)
            {
                Vector2 rest = _mamieRect.anchoredPosition;
                _mamieRect.anchoredPosition = rest;
                _mamieRect
                    .DOAnchorPosY(rest.y + _mamieBobAmount, _mamieBobDuration)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetId(TWEEN_ID_MAMIE)
                    .SetUpdate(true)
                    .SetAutoKill(false);
            }

            // Dots pulse one after the other
            if (_activityDots != null && _activityDots.Length > 0)
            {
                for (int i = 0; i < _activityDots.Length; i++)
                {
                    var dot = _activityDots[i];
                    if (dot == null) continue;
                    float delay = i * (_dotPulseDuration * 0.5f);
                    dot.transform.localScale = Vector3.one * 0.7f;
                    dot.transform
                        .DOScale(1.15f, _dotPulseDuration)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetId(TWEEN_ID_DOTS)
                        .SetDelay(delay)
                        .SetUpdate(true)
                        .SetAutoKill(false);
                }
            }

            if (_animationLoopCoroutine != null) StopCoroutine(_animationLoopCoroutine);
            _animationLoopCoroutine = StartCoroutine(ProgressLerpCoroutine());
        }

        private void StopContentAnimations()
        {
            KillContentTweens();
            if (_animationLoopCoroutine != null)
            {
                StopCoroutine(_animationLoopCoroutine);
                _animationLoopCoroutine = null;
            }
        }

        private void KillContentTweens()
        {
            DOTween.Kill(TWEEN_ID_MAMIE);
            DOTween.Kill(TWEEN_ID_DOTS);
            if (_mamieRect != null) _mamieRect.DOKill();
            if (_activityDots != null)
            {
                foreach (var d in _activityDots)
                    if (d != null) d.transform.DOKill();
            }
        }

        // Lerps the displayed progress toward the target so the bar fills smoothly
        // even though async loading reports progress in jumps.
        private IEnumerator ProgressLerpCoroutine()
        {
            while (this != null && gameObject != null)
            {
                if (_progressFillImage != null)
                {
                    _displayedProgress = Mathf.MoveTowards(
                        _displayedProgress,
                        _targetProgress,
                        _progressLerpSpeed * Time.unscaledDeltaTime);
                    _progressFillImage.fillAmount = _displayedProgress;
                }
                yield return null;
            }
            _animationLoopCoroutine = null;
        }

        #endregion

        private static GameObject CreateMinimalOverlay()
        {
            var go = new GameObject("[LoadingOverlay]");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 9999;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<CanvasGroup>();

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(go.transform, false);
            var img = bgGo.AddComponent<Image>();
            img.color = new Color(0.08f, 0.06f, 0.04f, 1f);

            var rect = bgGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            return go;
        }
    }
}
