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
        private float _minimumLoadingTime = 0.5f;

        [SerializeField]
        [Tooltip("Whether to activate the scene immediately or wait for the overlay to be fully visible first.")]
        private bool _autoActivateScene = false;

        private bool _isLoading;
        private float _currentProgress;
        private AsyncOperation _currentOperation;

        #endregion

        #region Properties

        /// <summary>
        /// True if a scene is currently being loaded.
        /// </summary>
        public bool IsLoading => _isLoading;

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
        /// </summary>
        /// <param name="sceneName">Name of the scene to load (must be in Build Settings).</param>
        /// <param name="onComplete">Optional callback when loading finishes.</param>
        public void LoadScene(string sceneName, Action onComplete = null)
        {
            if (_isLoading)
            {
                Debug.LogWarning($"[SceneLoader] Cannot load '{sceneName}': another scene is already loading.");
                return;
            }

            StartCoroutine(LoadSceneCoroutine(sceneName, LoadSceneMode.Single, onComplete));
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
                    if (LoadingOverlay.Instance != null)
                    {
                        while (!LoadingOverlay.Instance.IsFullyVisible)
                            yield return null;
                    }

                    // Now activate the scene
                    _currentOperation.allowSceneActivation = true;
                }

                yield return null;
            }

            // Enforce minimum loading time even with auto-activation
            float totalElapsed = Time.unscaledTime - startTime;
            if (totalElapsed < _minimumLoadingTime)
            {
                yield return new WaitForSecondsRealtime(_minimumLoadingTime - totalElapsed);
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
            _currentOperation = null;

            // Invoke completion callback
            onComplete?.Invoke();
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
