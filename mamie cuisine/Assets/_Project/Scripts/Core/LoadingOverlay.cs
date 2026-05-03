using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Persistent loading overlay that fades in/out during scene transitions.
    /// Lives on a DontDestroyOnLoad Canvas at sort order 9999 (always on top).
    ///
    /// Automatically listens to SceneLoader events to show/hide itself.
    /// Can also be controlled manually via Show() / Hide().
    ///
    /// IMPORTANT: The overlay guarantees it is fully opaque before signaling
    /// that the scene can activate, and waits for the new scene to render
    /// at least 2 frames before fading out. This prevents "flash" artifacts.
    /// </summary>
    public class LoadingOverlay : MonoBehaviour
    {
        private static LoadingOverlay _instance;
        public static LoadingOverlay Instance => _instance;

        [Header("Settings")]
        [SerializeField] private float _fadeDuration = 0.25f;
        [SerializeField] private int _framesBeforeHide = 2;

        private CanvasGroup _canvasGroup;
        private Canvas _canvas;
        private bool _isVisible;
        private bool _isFullyVisible;
        private Coroutine _fadeCoroutine;
        private Coroutine _delayedHideCoroutine;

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
        /// Creates the overlay if it doesn't exist yet. Called from BootSequence.
        /// </summary>
        public static void EnsureInstance()
        {
            if (_instance != null) return;

            // Check if a prefab exists in Resources
            var prefab = Resources.Load<GameObject>("Prefabs/LoadingOverlay");
            GameObject go;

            if (prefab != null)
            {
                go = Instantiate(prefab);
                go.name = "[LoadingOverlay]";
            }
            else
            {
                // Create a minimal overlay programmatically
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

            // Start hidden
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            _isVisible = false;
            _isFullyVisible = false;

            // Subscribe to SceneLoader events
            if (SceneLoader.HasInstance)
            {
                SceneLoader.Instance.OnSceneLoadStart += OnSceneLoadStart;
                SceneLoader.Instance.OnSceneLoadComplete += OnSceneLoadComplete;
            }
        }

        private void OnDestroy()
        {
            if (SceneLoader.HasInstance && SceneLoader.Instance != null)
            {
                SceneLoader.Instance.OnSceneLoadStart -= OnSceneLoadStart;
                SceneLoader.Instance.OnSceneLoadComplete -= OnSceneLoadComplete;
            }
        }

        private void OnSceneLoadStart(string sceneName)
        {
            Show();
        }

        private void OnSceneLoadComplete(string sceneName)
        {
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
            // Cancel any pending hide
            if (_delayedHideCoroutine != null)
            {
                StopCoroutine(_delayedHideCoroutine);
                _delayedHideCoroutine = null;
            }

            _isVisible = true;
            _isFullyVisible = false;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;

            // If already fully opaque, signal immediately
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
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            StartFade(0f, null);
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

            _isVisible = true;
            _isFullyVisible = true;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
        }

        private IEnumerator DelayedHideCoroutine()
        {
            // Wait N frames so the new scene renders before we reveal it
            for (int i = 0; i < _framesBeforeHide; i++)
                yield return null;

            _isVisible = false;
            _isFullyVisible = false;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
            StartFade(0f, null);
            _delayedHideCoroutine = null;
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
            onComplete?.Invoke();
        }

        private static GameObject CreateMinimalOverlay()
        {
            // Canvas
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

            // Black background
            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(go.transform, false);
            var img = bgGo.AddComponent<Image>();
            img.color = new Color(0.08f, 0.06f, 0.04f, 1f); // Dark brown

            var rect = bgGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            return go;
        }
    }
}
