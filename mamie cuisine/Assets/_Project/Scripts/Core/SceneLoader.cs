using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Manages async scene loading with progress reporting and transition callbacks.
    /// Handles both single and additive scene loading, with optional loading screen support.
    ///
    /// Publishes SceneLoadedEvent when a scene finishes loading.
    ///
    /// Initialization order: 2 (after GameManager).
    /// </summary>
    public class SceneLoader : Singleton<SceneLoader>
    {
        #region Fields

        [Header("Loading Settings")]
        [SerializeField]
        [Tooltip("Minimum time (seconds) to show the loading screen, even if loading is instant.")]
        private float _minimumLoadingTime = 0.15f;

        [SerializeField]
        [Tooltip("Whether to activate the scene immediately or wait for the overlay to be fully visible first.")]
        private bool _autoActivateScene = false;

        private bool _isLoading;
        private string _currentLoadingScene;
        private Action _pendingCompletionCallbacks;
        private float _currentProgress;
        private AsyncOperation _currentOperation;

        // Background preload state. Lets the Map preload Gameplay while the
        // player is browsing, so the actual transition is near-instant.
        private AsyncOperation _preloadOperation;
        private string _preloadedSceneName;
        private Coroutine _preloadCoroutine;

        #endregion

        #region Properties

        /// <summary>
        /// True if a scene is currently being loaded.
        /// </summary>
        public bool IsLoading => _isLoading;

        /// <summary>
        /// Name of the scene currently being loaded, or null if no load is in flight.
        /// UI can compare against this to detect duplicate-tap requests.
        /// </summary>
        public string CurrentLoadingScene => _currentLoadingScene;

        /// <summary>
        /// Current loading progress (0.0 to 1.0).
        /// </summary>
        public float CurrentProgress => _currentProgress;

        #endregion

        #region Events

        /// <summary>
        /// Invoked when scene loading begins. Receives the scene name.
        /// </summary>
        public event Action<string> OnSceneLoadStart;

        /// <summary>
        /// Invoked during loading with progress value (0.0 to 1.0).
        /// </summary>
        public event Action<float> OnSceneLoadProgress;

        /// <summary>
        /// Invoked when scene loading completes. Receives the scene name.
        /// </summary>
        public event Action<string> OnSceneLoadComplete;

        #endregion

        #region Public Methods

        /// <summary>
        /// Loads a scene asynchronously, replacing the current scene.
        /// Returns true if the request was accepted, false if rejected (because a
        /// different scene is already loading). When the SAME scene is re-requested
        /// mid-load (e.g. a UI button tapped twice), the new callback is chained
        /// onto the in-flight load and true is returned.
        /// </summary>
        /// <param name="sceneName">Name of the scene to load (must be in Build Settings).</param>
        /// <param name="onComplete">Optional callback when loading finishes.</param>
        public bool LoadScene(string sceneName, Action onComplete = null)
        {
            if (_isLoading)
            {
                // Same scene already loading — chain the callback so the second
                // tap still gets notified instead of being silently dropped.
                if (_currentLoadingScene == sceneName)
                {
                    if (onComplete != null) _pendingCompletionCallbacks += onComplete;
                    Debug.Log($"[SceneLoader] Already loading '{sceneName}'; chained additional onComplete callback.");
                    return true;
                }

                Debug.LogWarning($"[SceneLoader] Cannot load '{sceneName}': '{_currentLoadingScene}' is already loading.");
                return false;
            }

            _currentLoadingScene = sceneName;

            // Fast-path: if this scene was preloaded, activate it instead of
            // restarting the load from scratch.
            if (_preloadedSceneName == sceneName && _preloadOperation != null)
            {
                StartCoroutine(ActivatePreloadedSceneCoroutine(sceneName, onComplete));
                return true;
            }

            // Different scene requested while a preload is pending — flush
            // the preload's activation flag so Unity doesn't keep the
            // pending op queued ahead of our new load. The caller is
            // expected to have the loading overlay opaque before reaching
            // this code path, so the brief activation is not visible.
            if (_preloadOperation != null)
            {
                Debug.Log($"[SceneLoader] Discarding preload of '{_preloadedSceneName}' — loading '{sceneName}' instead.");
                _preloadOperation.allowSceneActivation = true;
                ClearPreloadState();
            }

            StartCoroutine(LoadSceneCoroutine(sceneName, LoadSceneMode.Single, onComplete));
            return true;
        }

        /// <summary>
        /// Starts loading a scene in the background with activation held. Use
        /// this from a controller (e.g. the Map) to warm a scene while the
        /// player browses. Call <see cref="LoadScene(string, Action)"/> with
        /// the same name to consume the preload near-instantly.
        ///
        /// Only one preload may be active at a time. Calling again with a
        /// different scene discards the previous preload.
        /// </summary>
        public void PreloadScene(string sceneName)
        {
            if (_isLoading)
            {
                Debug.LogWarning($"[SceneLoader] Cannot preload '{sceneName}': a scene is currently loading.");
                return;
            }

            if (_preloadedSceneName == sceneName)
                return; // Already preloading/preloaded this scene.

            if (_preloadOperation != null)
                CancelPreload();

            _preloadCoroutine = StartCoroutine(PreloadSceneCoroutine(sceneName));
        }

        /// <summary>
        /// True when a preload for the given scene has finished loading and
        /// is ready to be activated immediately.
        /// </summary>
        public bool IsPreloaded(string sceneName)
        {
            return _preloadOperation != null
                && _preloadedSceneName == sceneName
                && _preloadOperation.progress >= 0.9f;
        }

        /// <summary>
        /// Flushes the current preload's activation flag so Unity doesn't
        /// keep it queued, and drops our tracking. Safe to call when no
        /// preload is active. Caller should normally have the loading
        /// overlay opaque before calling this if it might be followed by
        /// another LoadScene to a different scene.
        /// </summary>
        public void CancelPreload()
        {
            if (_preloadCoroutine != null)
            {
                StopCoroutine(_preloadCoroutine);
                _preloadCoroutine = null;
            }
            if (_preloadOperation != null)
                _preloadOperation.allowSceneActivation = true;
            ClearPreloadState();
        }

        private void ClearPreloadState()
        {
            _preloadOperation = null;
            _preloadedSceneName = null;
            Application.backgroundLoadingPriority = ThreadPriority.Normal;
        }

        /// <summary>
        /// Loads a scene additively (on top of the current scene).
        /// Useful for UI overlays, HUD scenes, or layered level design.
        /// </summary>
        /// <param name="sceneName">Name of the scene to load additively.</param>
        /// <param name="onComplete">Optional callback when loading finishes.</param>
        public void LoadSceneAdditive(string sceneName, Action onComplete = null)
        {
            if (_isLoading)
            {
                Debug.LogWarning($"[SceneLoader] Cannot load '{sceneName}' additively: another scene is already loading.");
                return;
            }

            StartCoroutine(LoadSceneCoroutine(sceneName, LoadSceneMode.Additive, onComplete));
        }

        /// <summary>
        /// Unloads an additively loaded scene.
        /// </summary>
        /// <param name="sceneName">Name of the scene to unload.</param>
        /// <param name="onComplete">Optional callback when unloading finishes.</param>
        public void UnloadScene(string sceneName, Action onComplete = null)
        {
            StartCoroutine(UnloadSceneCoroutine(sceneName, onComplete));
        }

        /// <summary>
        /// Reloads the currently active scene.
        /// </summary>
        /// <param name="onComplete">Optional callback when reloading finishes.</param>
        public void ReloadCurrentScene(Action onComplete = null)
        {
            string currentScene = SceneManager.GetActiveScene().name;
            LoadScene(currentScene, onComplete);
        }

        /// <summary>
        /// Returns the name of the currently active scene.
        /// </summary>
        public string GetActiveSceneName()
        {
            return SceneManager.GetActiveScene().name;
        }

        #endregion

        #region Coroutines

        private IEnumerator LoadSceneCoroutine(string sceneName, LoadSceneMode mode, Action onComplete)
        {
            _isLoading = true;
            _currentProgress = 0f;
            bool isAdditive = mode == LoadSceneMode.Additive;

            // Notify listeners that loading has started
            OnSceneLoadStart?.Invoke(sceneName);

            float startTime = Time.unscaledTime;

            // Begin async loading
            _currentOperation = SceneManager.LoadSceneAsync(sceneName, mode);

            if (_currentOperation == null)
            {
                Debug.LogError($"[SceneLoader] Failed to load scene '{sceneName}'. Is it added to Build Settings?");
                _isLoading = false;
                _currentLoadingScene = null;
                _pendingCompletionCallbacks = null;
                yield break;
            }

            // Prevent auto-activation if configured to wait
            if (!_autoActivateScene)
            {
                _currentOperation.allowSceneActivation = false;
            }

            // Report progress while loading
            while (!_currentOperation.isDone)
            {
                // AsyncOperation.progress goes from 0 to 0.9 while loading,
                // then jumps to 1.0 when allowSceneActivation is true.
                _currentProgress = Mathf.Clamp01(_currentOperation.progress / 0.9f);
                OnSceneLoadProgress?.Invoke(_currentProgress);

                // If we are holding activation, check if loading reached 0.9
                if (!_autoActivateScene && _currentOperation.progress >= 0.9f)
                {
                    // Enforce minimum loading time
                    float elapsed = Time.unscaledTime - startTime;
                    if (elapsed < _minimumLoadingTime)
                    {
                        yield return new WaitForSecondsRealtime(_minimumLoadingTime - elapsed);
                    }

                    // Wait for the LoadingOverlay to be fully opaque before activating.
                    // This prevents the "flash" where the new scene is briefly visible
                    // behind a still-fading overlay.
                    // Re-check Instance on every iteration — it can be destroyed mid-fade.
                    float overlayWaitDeadline = Time.unscaledTime + 2f;
                    while (LoadingOverlay.Instance != null
                           && !LoadingOverlay.Instance.IsFullyVisible
                           && Time.unscaledTime < overlayWaitDeadline)
                    {
                        yield return null;
                    }

                    // Now activate the scene
                    _currentOperation.allowSceneActivation = true;
                }

                yield return null;
            }

            // Minimum loading time is already enforced above before activation when
            // _autoActivateScene is false. When _autoActivateScene is true, enforce it here.
            if (_autoActivateScene)
            {
                float totalElapsed = Time.unscaledTime - startTime;
                if (totalElapsed < _minimumLoadingTime)
                {
                    yield return new WaitForSecondsRealtime(_minimumLoadingTime - totalElapsed);
                }
            }

            _currentProgress = 1f;
            OnSceneLoadProgress?.Invoke(1f);

            // Publish event bus notification
            GameEvents.Publish(new GameEvents.SceneLoadedEvent
            {
                SceneName = sceneName,
                IsAdditive = isAdditive
            });

            // Notify local listeners
            OnSceneLoadComplete?.Invoke(sceneName);

            _isLoading = false;
            _currentLoadingScene = null;
            _currentOperation = null;

            // Invoke completion callback
            onComplete?.Invoke();

            // Fire any callbacks that piggy-backed onto this in-flight load
            // (e.g. a duplicate LoadScene call for the same scene). Snapshot
            // and clear first so a callback can safely enqueue another load.
            var chained = _pendingCompletionCallbacks;
            _pendingCompletionCallbacks = null;
            chained?.Invoke();
        }

        private IEnumerator PreloadSceneCoroutine(string sceneName)
        {
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                Debug.LogError($"[SceneLoader] Failed to preload '{sceneName}'. Is it in Build Settings?");
                _preloadCoroutine = null;
                yield break;
            }

            op.allowSceneActivation = false;
            _preloadOperation = op;
            _preloadedSceneName = sceneName;

            // Reduce I/O thread priority so the preload doesn't hitch the
            // currently visible scene (the Map's idle animations).
            Application.backgroundLoadingPriority = ThreadPriority.Low;

            while (op.progress < 0.9f)
                yield return null;

            Application.backgroundLoadingPriority = ThreadPriority.Normal;
            _preloadCoroutine = null;
        }

        private IEnumerator ActivatePreloadedSceneCoroutine(string sceneName, Action onComplete)
        {
            _isLoading = true;
            _currentProgress = _preloadOperation.progress;
            _currentOperation = _preloadOperation;

            // Hand-off: clear preload pointers so a new preload could start
            // for a subsequent scene if needed.
            _preloadOperation = null;
            _preloadedSceneName = null;

            OnSceneLoadStart?.Invoke(sceneName);

            // Wait for the overlay to be fully opaque before activating, same
            // contract as a normal load — INCLUDING the 2s deadline and the
            // per-iteration Instance re-check. Without them, an overlay whose
            // fade was killed (DOTween.KillAll on scene transitions) or that
            // was destroyed mid-wait looped forever with _isLoading=true,
            // permanently rejecting every subsequent LoadScene call.
            float overlayWaitDeadline = Time.unscaledTime + 2f;
            while (LoadingOverlay.Instance != null
                   && !LoadingOverlay.Instance.IsFullyVisible
                   && Time.unscaledTime < overlayWaitDeadline)
            {
                yield return null;
            }

            float startTime = Time.unscaledTime;
            _currentOperation.allowSceneActivation = true;

            while (!_currentOperation.isDone)
            {
                _currentProgress = Mathf.Clamp01(_currentOperation.progress);
                OnSceneLoadProgress?.Invoke(_currentProgress);
                yield return null;
            }

            float elapsed = Time.unscaledTime - startTime;
            if (elapsed < _minimumLoadingTime)
                yield return new WaitForSecondsRealtime(_minimumLoadingTime - elapsed);

            _currentProgress = 1f;
            OnSceneLoadProgress?.Invoke(1f);

            GameEvents.Publish(new GameEvents.SceneLoadedEvent
            {
                SceneName = sceneName,
                IsAdditive = false
            });

            OnSceneLoadComplete?.Invoke(sceneName);

            _isLoading = false;
            _currentLoadingScene = null;
            _currentOperation = null;

            onComplete?.Invoke();

            var chained = _pendingCompletionCallbacks;
            _pendingCompletionCallbacks = null;
            chained?.Invoke();
        }

        private IEnumerator UnloadSceneCoroutine(string sceneName, Action onComplete)
        {
            var unloadOperation = SceneManager.UnloadSceneAsync(sceneName);

            if (unloadOperation == null)
            {
                Debug.LogError($"[SceneLoader] Failed to unload scene '{sceneName}'. Is it loaded?");
                yield break;
            }

            while (!unloadOperation.isDone)
            {
                yield return null;
            }

            // Clean up unused assets after unloading
            yield return Resources.UnloadUnusedAssets();

            onComplete?.Invoke();
        }

        #endregion
    }
}
