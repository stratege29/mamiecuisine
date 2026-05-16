using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Boot scene entry point. Ensures all persistent singletons are initialized,
    /// then loads the MainMenu scene via SceneLoader.
    ///
    /// Attach to a single GameObject in Boot.unity.
    /// This GameObject is NOT marked DontDestroyOnLoad — it lives only in Boot.
    /// </summary>
    public class BootSequence : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField]
        [Tooltip("Scene to load after boot completes.")]
        private string _firstScene = "MainMenu";

        [SerializeField]
        [Tooltip("Minimum boot time (seconds) to avoid a flash on fast devices.")]
        private float _minimumBootTime = 0.5f;

        private static EventSystem _persistentEventSystem;

        private void Start()
        {
            StartCoroutine(RunBoot());
        }

        private IEnumerator RunBoot()
        {
            float startTime = Time.realtimeSinceStartup;

            // Touch singletons to force their creation + DontDestroyOnLoad.
            // Order matters: GameManager first (initializes DOTween, sets target FPS).
            _ = GameManager.Instance;
            _ = SceneLoader.Instance;
            _ = LevelManager.Instance;

            // Create overlay IMMEDIATELY — before any yield — so the very first
            // rendered frame is covered. Previously the yield below let one frame
            // through, showing the Boot scene camera (orange flash).
            //
            // SuppressContent hides the "loading-screen" visuals (Mamie, tip,
            // ingredient deco, progress bar) for this initial curtain — we just
            // want a flat dark cover until the studio splash takes over. The
            // flag auto-resets when the overlay wipes out (splash calls
            // HideAfterFrames in Phase 1).
            LoadingOverlay.EnsureInstance();
            if (LoadingOverlay.Instance != null)
            {
                LoadingOverlay.Instance.SuppressContent = true;
                LoadingOverlay.Instance.ShowImmediate();
            }

            // Wait one frame so all Awake/OnEnable run.
            yield return null;

            // Ensure a persistent EventSystem exists (required for all UI input).
            EnsurePersistentEventSystem();

            // Enforce minimum boot time (prevents flash on fast loads).
            float elapsed = Time.realtimeSinceStartup - startTime;
            if (elapsed < _minimumBootTime)
            {
                yield return new WaitForSecondsRealtime(_minimumBootTime - elapsed);
            }

            Debug.Log("[BootSequence] Boot complete. Loading first scene...");

            // Tell overlay to stay visible when MainMenu loads — the splash
            // screen will take over and hide it when Phase 1 is ready.
            if (LoadingOverlay.Instance != null)
                LoadingOverlay.Instance.SuppressAutoHide = true;

            // Transition state and load.
            SceneLoader.Instance.LoadScene(_firstScene, () =>
            {
                GameManager.Instance.OnBootComplete();
            });
        }

        private void EnsurePersistentEventSystem()
        {
            if (_persistentEventSystem != null) return;

            var existing = FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                // Use the existing one, make it persistent
                _persistentEventSystem = existing;
                DontDestroyOnLoad(existing.gameObject);
            }
            else
            {
                var esGo = new GameObject("[EventSystem]");
                _persistentEventSystem = esGo.AddComponent<EventSystem>();

                var inputModuleType = System.Type.GetType(
                    "UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
                if (inputModuleType != null)
                    esGo.AddComponent(inputModuleType);
                else
                    esGo.AddComponent<StandaloneInputModule>();

                DontDestroyOnLoad(esGo);
            }

            // Destroy duplicate EventSystems when new scenes load
            SceneManager.sceneLoaded += OnSceneLoaded;
            Debug.Log("[BootSequence] Persistent EventSystem ready.");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Destroy any EventSystem that isn't our persistent one
            var allES = FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
            foreach (var es in allES)
            {
                if (es != _persistentEventSystem)
                {
                    Debug.Log($"[BootSequence] Destroying duplicate EventSystem in '{scene.name}'");
                    Destroy(es.gameObject);
                }
            }
        }
    }
}
