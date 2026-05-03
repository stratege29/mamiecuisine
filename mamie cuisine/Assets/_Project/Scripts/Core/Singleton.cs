using UnityEngine;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Generic thread-safe Singleton base class for MonoBehaviour managers.
    /// Survives scene reloads via DontDestroyOnLoad.
    /// Auto-creates an instance if none exists in the scene.
    ///
    /// Usage: public class GameManager : Singleton&lt;GameManager&gt; { }
    /// </summary>
    /// <typeparam name="T">The MonoBehaviour subclass type.</typeparam>
    public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        #region Fields

        private static T _instance;
        private static readonly object _lock = new object();
        private static bool _isApplicationQuitting;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the singleton instance. Creates one automatically if none exists.
        /// Returns null if the application is quitting to prevent ghost objects.
        /// </summary>
        public static T Instance
        {
            get
            {
                if (_isApplicationQuitting)
                {
                    Debug.LogWarning(
                        $"[Singleton] Instance of {typeof(T)} requested after application quit. " +
                        "Returning null to prevent ghost object creation.");
                    return null;
                }

                lock (_lock)
                {
                    if (_instance == null)
                    {
                        // Search for an existing instance in the scene
                        _instance = FindAnyObjectByType<T>();

                        if (_instance == null)
                        {
                            // Auto-create if none found
                            var singletonObject = new GameObject($"[{typeof(T).Name}]");
                            _instance = singletonObject.AddComponent<T>();

                            Debug.Log(
                                $"[Singleton] Auto-created {typeof(T).Name} instance. " +
                                "Consider adding it to the scene manually for better control.");
                        }
                    }

                    return _instance;
                }
            }
        }

        /// <summary>
        /// Returns true if an instance currently exists (without creating one).
        /// Useful for checking singleton availability without triggering auto-creation.
        /// </summary>
        public static bool HasInstance => _instance != null;

        #endregion

        #region Unity Lifecycle

        /// <summary>
        /// Called when the singleton awakens. Override in subclasses to add initialization logic.
        /// Always call base.Awake() first in overrides.
        /// </summary>
        protected virtual void Awake()
        {
            if (_instance == null)
            {
                _instance = this as T;
                // DontDestroyOnLoad requires a root GameObject — reparent if nested
                if (transform.parent != null)
                    transform.SetParent(null);
                DontDestroyOnLoad(gameObject);
                OnSingletonInitialized();
            }
            else if (_instance != this)
            {
                Debug.LogWarning(
                    $"[Singleton] Duplicate {typeof(T).Name} detected on '{gameObject.name}'. " +
                    "Destroying duplicate. Only the original instance persists.");
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Called when the application is quitting. Prevents ghost singleton creation.
        /// </summary>
        protected virtual void OnApplicationQuit()
        {
            _isApplicationQuitting = true;
        }

        /// <summary>
        /// Resets the quit flag on destroy to support domain reload in the editor.
        /// </summary>
        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Called once when the singleton is first initialized (not on duplicate).
        /// Override this in subclasses instead of Awake() when possible.
        /// </summary>
        protected virtual void OnSingletonInitialized()
        {
            // Override in subclasses for initialization logic
        }

        #endregion

        #region Editor Support

        /// <summary>
        /// Resets the static state. Called by SingletonResetHelper on domain reload.
        /// </summary>
        public static void ResetStaticState()
        {
            _instance = null;
            _isApplicationQuitting = false;
        }

        #endregion
    }
}
