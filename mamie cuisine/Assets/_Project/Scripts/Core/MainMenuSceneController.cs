using UnityEngine;
using MamieCuisine.Core;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Entry point for the MainMenu scene. Coordinates splash → main menu flow.
    /// Attach to a root GameObject in MainMenu.unity.
    ///
    /// When the scene loads:
    ///   1. If GameState is Boot → show splash, then transition to MainMenu state.
    ///   2. If GameState is already MainMenu → show menu directly (returning from Map).
    /// </summary>
    public class MainMenuSceneController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        [Tooltip("The splash screen root GameObject (Canvas_Splash). Null = skip splash.")]
        private GameObject _splashScreenObject;

        [SerializeField]
        [Tooltip("Scene name to load when player taps Play (the map scene).")]
        private string _mapSceneName = "Map";

        private void Start()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("[MainMenuSceneController] GameManager not found! Was Boot scene loaded first?");
                return;
            }

            var state = GameManager.Instance.CurrentState;

            if (state == GameState.Boot || state == GameState.Loading)
            {
                // First launch — show splash then transition to MainMenu
                if (_splashScreenObject != null)
                {
                    _splashScreenObject.SetActive(true);
                    _splashScreenObject.SendMessage("Show", SendMessageOptions.DontRequireReceiver);
                }
                else
                {
                    // No splash, go directly to MainMenu
                    GameManager.Instance.OnBootComplete();
                }
            }
            else if (state == GameState.MainMenu)
            {
                // Returning from Map — splash already shown, just display menu
                if (_splashScreenObject != null)
                    _splashScreenObject.SetActive(false);
            }
        }

        /// <summary>
        /// Called by SplashScreenUI when splash finishes (via SendMessage callback).
        /// </summary>
        public void OnSplashComplete()
        {
            Debug.Log("[MainMenuSceneController] OnSplashComplete → navigating to Map");

            if (GameManager.Instance == null)
            {
                Debug.LogError("[MainMenuSceneController] GameManager is null!");
                return;
            }

            // Don't deactivate the splash or show the overlay manually.
            // NavigateToMap → LoadingOverlay.Show() fades in over the still-visible
            // splash. SceneLoader waits for overlay to be fully opaque, then activates
            // the Map scene (Single mode), which unloads MainMenu + splash naturally.
            // Result: splash → overlay fades in → Map appears. No flash.
            NavigateToMap();
        }

        /// <summary>
        /// Called by MainMenuUI or Map button to navigate to the Map scene.
        /// </summary>
        public void NavigateToMap()
        {
            // Ensure we go through valid transitions: Boot→MainMenu→Map
            var gm = GameManager.Instance;
            if (gm.CurrentState == GameState.Boot)
                gm.OnBootComplete(); // Boot → MainMenu

            gm.ChangeState(GameState.Map); // MainMenu → Map

            // Show overlay fully before loading the scene to prevent flash
            if (LoadingOverlay.Instance != null)
            {
                LoadingOverlay.Instance.Show(() =>
                {
                    SceneLoader.Instance.LoadScene(_mapSceneName);
                });
            }
            else
            {
                SceneLoader.Instance.LoadScene(_mapSceneName);
            }
        }
    }
}
