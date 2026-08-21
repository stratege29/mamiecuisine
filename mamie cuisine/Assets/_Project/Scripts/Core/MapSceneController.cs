using System.Collections;
using UnityEngine;
using DG.Tweening;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Entry point for the Map scene. Sets GameState to Map on load
    /// and provides navigation methods for launching levels or returning to MainMenu.
    ///
    /// Attach to a root GameObject in Map.unity.
    /// </summary>
    public class MapSceneController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField]
        [Tooltip("Scene name for gameplay (Market + Kitchen + Results).")]
        private string _gameplaySceneName = "Gameplay";

        [SerializeField]
        [Tooltip("Scene name for the main menu.")]
        private string _mainMenuSceneName = "MainMenu";

        private void Start()
        {
            if (GameManager.Instance == null)
            {
                Debug.LogError("[MapSceneController] GameManager not found! Was Boot scene loaded first?");
                return;
            }

            // Delay state change to next frame so all OnEnable() subscriptions run first
            StartCoroutine(InitializeMapState());
        }

        private IEnumerator InitializeMapState()
        {
            // Wait one frame for all components' OnEnable to subscribe to events
            yield return null;

            var gm = GameManager.Instance;

            // When opened directly in Editor (state is Boot), force valid transitions
            if (gm.CurrentState == GameState.Boot)
            {
                gm.OnBootComplete();  // Boot → MainMenu
            }

            if (gm.CurrentState != GameState.Map)
            {
                gm.ChangeState(GameState.Map);  // MainMenu → Map
            }
            else
            {
                // State is already Map (set by MainMenuSceneController.NavigateToMap).
                // Re-publish the event so CoteIvoireMapUI.OnGameStateChanged triggers
                // ShowAsHub. PreviousState must be truthful (it used to claim
                // "Loading", contradicting GameManager's single-source-of-truth
                // contract): the state genuinely did not change, so both fields
                // carry the current state.
                GameEvents.Publish(new GameEvents.GameStateChangedEvent
                {
                    PreviousState = gm.CurrentState,
                    NewState = GameState.Map
                });
            }

            Debug.Log($"[MapSceneController] Ready. State: {gm.CurrentState}. LevelManager levels: {(LevelManager.HasInstance ? LevelManager.Instance.TotalLevels : -1)}");

            // Wait a few extra frames so the Map's first paint + idle animations
            // settle, then warm the Gameplay scene in the background.
            yield return new WaitForSeconds(0.5f);

            if (SceneLoader.HasInstance && !string.IsNullOrEmpty(_gameplaySceneName))
            {
                SceneLoader.Instance.PreloadScene(_gameplaySceneName);
            }
        }

        /// <summary>
        /// Called when a level is selected and the player taps "Play".
        /// Loads the Gameplay scene. LevelFlowManager.Start() will detect
        /// SelectedLevelNumber > 0 and start the level flow automatically.
        /// </summary>
        public void NavigateToGameplay()
        {
            GameManager.Instance.ChangeState(GameState.Loading);

            // Show overlay first, THEN kill tweens and load scene.
            // DOTween.KillAll() must not run until the overlay is fully opaque,
            // otherwise it kills the overlay's own fade-in coroutine... wait,
            // the overlay uses coroutines not DOTween, so KillAll is safe.
            // But we still want overlay fully visible before scene switch to avoid flash.
            if (LoadingOverlay.Instance != null)
            {
                LoadingOverlay.Instance.Show(() =>
                {
                    DOTween.KillAll();
                    SceneLoader.Instance.LoadScene(_gameplaySceneName);
                });
            }
            else
            {
                DOTween.KillAll();
                SceneLoader.Instance.LoadScene(_gameplaySceneName);
            }
        }

        /// <summary>
        /// Called when back button is pressed on the map.
        /// Returns to the MainMenu scene.
        /// </summary>
        public void NavigateToMainMenu()
        {
            GameManager.Instance.ChangeState(GameState.Loading);

            void DoLoad()
            {
                // Drop the Gameplay preload now that the overlay covers the
                // screen — flushing its activation flag here won't be visible.
                if (SceneLoader.HasInstance)
                    SceneLoader.Instance.CancelPreload();

                SceneLoader.Instance.LoadScene(_mainMenuSceneName, () =>
                {
                    GameManager.Instance.ChangeState(GameState.MainMenu);
                });
            }

            if (LoadingOverlay.Instance != null && !LoadingOverlay.Instance.IsFullyVisible)
                LoadingOverlay.Instance.Show(DoLoad);
            else
                DoLoad();
        }
    }
}
