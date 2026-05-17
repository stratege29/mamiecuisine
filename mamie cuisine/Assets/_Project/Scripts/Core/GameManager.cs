using UnityEngine;
using DG.Tweening;

namespace MamieCuisine.Core
{
    /// <summary>
    /// Central game manager and state machine. Orchestrates high-level game flow
    /// by managing state transitions and coordinating other managers through events.
    ///
    /// This is the single source of truth for the current game state.
    /// All state changes are published via GameEvents.GameStateChangedEvent.
    ///
    /// Initialization order: 1 (runs before all other managers).
    /// </summary>
    public class GameManager : Singleton<GameManager>
    {
        #region Fields

        [Header("Debug")]
        [SerializeField] private bool _enableDebugLogs = false;

        private GameState _currentState = GameState.Boot;
        private GameState _previousState = GameState.Boot;
        private GameState _stateBeforePause = GameState.Boot;

        #endregion

        #region Properties

        /// <summary>
        /// The current game state.
        /// </summary>
        public GameState CurrentState => _currentState;

        /// <summary>
        /// The previous game state (before the last transition).
        /// </summary>
        public GameState PreviousState => _previousState;

        /// <summary>
        /// True if the game is currently in the Paused state.
        /// </summary>
        public bool IsPaused => _currentState == GameState.Paused;

        /// <summary>
        /// True if the game is in an active gameplay state (Market or Kitchen).
        /// </summary>
        public bool IsPlaying =>
            _currentState == GameState.Market ||
            _currentState == GameState.Kitchen;

        #endregion

        #region Unity Lifecycle

        protected override void OnSingletonInitialized()
        {
            Application.targetFrameRate = 60;
            _currentState = GameState.Boot;

            // DOTween — pre-allocate capacity for budget phones (no GC spikes)
            DOTween.Init(recycleAllByDefault: true, useSafeMode: true, logBehaviour: LogBehaviour.ErrorsOnly)
                   .SetCapacity(200, 50);

            LogDebug("GameManager initialized. State: Boot");
        }

        private bool _eventsSubscribed;

        private void OnEnable()
        {
            // Only the canonical singleton instance subscribes — a duplicate scheduled
            // for destruction must not route events that the real instance will also
            // receive, otherwise state callbacks fire twice.
            if (!HasInstance || Instance != this) return;
            if (_eventsSubscribed) return;
            GameEvents.Subscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Subscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            _eventsSubscribed = true;
        }

        private void OnDisable()
        {
            if (!_eventsSubscribed) return;
            GameEvents.Unsubscribe<GameEvents.PauseStateChangedEvent>(OnPauseStateChanged);
            GameEvents.Unsubscribe<GameEvents.SceneLoadedEvent>(OnSceneLoaded);
            _eventsSubscribed = false;
        }

        #endregion

        #region State Machine

        /// <summary>
        /// Transitions the game to a new state. Validates the transition,
        /// updates the state, and publishes a GameStateChangedEvent.
        ///
        /// Invalid transitions are logged as warnings and ignored.
        /// </summary>
        /// <param name="newState">The target state to transition to.</param>
        /// <returns>True if the transition was successful, false if invalid.</returns>
        public bool ChangeState(GameState newState)
        {
            if (_currentState == newState)
            {
                LogDebug($"ChangeState ignored: already in {newState}");
                return false;
            }

            if (!IsValidTransition(_currentState, newState))
            {
                Debug.LogWarning(
                    $"[GameManager] Invalid state transition: {_currentState} -> {newState}. Transition blocked.");
                return false;
            }

            _previousState = _currentState;
            _currentState = newState;

            LogDebug($"State transition: {_previousState} -> {_currentState}");

            OnStateExit(_previousState);
            OnStateEnter(_currentState);

            GameEvents.Publish(new GameEvents.GameStateChangedEvent
            {
                PreviousState = _previousState,
                NewState = _currentState
            });

            return true;
        }

        /// <summary>
        /// Returns the current game state.
        /// </summary>
        public GameState GetCurrentState()
        {
            return _currentState;
        }

        /// <summary>
        /// Pauses the game. Stores the current state for resume.
        /// </summary>
        public void PauseGame()
        {
            if (_currentState == GameState.Paused)
            {
                LogDebug("PauseGame ignored: already paused.");
                return;
            }

            if (!IsPlaying)
            {
                LogDebug($"PauseGame ignored: cannot pause in state {_currentState}.");
                return;
            }

            _stateBeforePause = _currentState;
            ChangeState(GameState.Paused);
        }

        /// <summary>
        /// Resumes the game from pause. Restores the state that was active before pausing.
        /// </summary>
        public void ResumeGame()
        {
            if (_currentState != GameState.Paused)
            {
                LogDebug("ResumeGame ignored: not currently paused.");
                return;
            }

            ChangeState(_stateBeforePause);

            // Notify listeners (MarketGameManager, KitchenGameManager, etc.)
            // so they unlock input. The HUDs publish IsPaused=true on pause,
            // but nobody was publishing IsPaused=false on resume.
            GameEvents.Publish(new GameEvents.PauseStateChangedEvent { IsPaused = false });
        }

        /// <summary>
        /// Resets the game state to MainMenu. Used when returning from gameplay or results.
        /// </summary>
        public void ReturnToMainMenu()
        {
            ChangeState(GameState.Loading);

            void DoLoad()
            {
                SceneLoader.Instance.LoadScene("MainMenu", () =>
                {
                    ChangeState(GameState.MainMenu);
                });
            }

            // Ensure overlay is fully opaque before switching scene
            if (LoadingOverlay.Instance != null && !LoadingOverlay.Instance.IsFullyVisible)
                LoadingOverlay.Instance.Show(DoLoad);
            else
                DoLoad();
        }

        /// <summary>
        /// Restarts the current level. Unpauses if needed, then reloads via Loading state.
        /// LevelManager.SelectedLevelNumber is preserved so the same level is reloaded.
        /// </summary>
        public void RestartCurrentLevel()
        {
            if (_currentState == GameState.Paused)
                ResumeGame();

            LogDebug("Restarting current level");
            ChangeState(GameState.Loading);
        }

        /// <summary>
        /// Returns to the world map. Unpauses if needed.
        /// </summary>
        public void ReturnToMap()
        {
            if (_currentState == GameState.Paused)
                ResumeGame();

            LogDebug("Returning to map");
            ChangeState(GameState.Loading);

            void DoLoad()
            {
                SceneLoader.Instance.LoadScene("Map", () =>
                {
                    ChangeState(GameState.Map);
                });
            }

            // Ensure overlay is fully opaque before switching scene
            if (LoadingOverlay.Instance != null && !LoadingOverlay.Instance.IsFullyVisible)
                LoadingOverlay.Instance.Show(DoLoad);
            else
                DoLoad();
        }

        /// <summary>
        /// Called when boot initialization is complete. Transitions to MainMenu.
        /// Should be called by AppInitializer after all systems are ready.
        /// </summary>
        public void OnBootComplete()
        {
            if (_currentState == GameState.Boot)
            {
                ChangeState(GameState.MainMenu);
            }
        }

        #endregion

        #region State Transition Validation

        /// <summary>
        /// Validates whether a state transition is allowed.
        /// Returns true for valid transitions, false for invalid ones.
        /// </summary>
        private bool IsValidTransition(GameState from, GameState to)
        {
            // Pausing: allowed from any gameplay state
            if (to == GameState.Paused)
            {
                return from == GameState.Market ||
                       from == GameState.Kitchen;
            }

            // Resuming: only from Paused back to a gameplay state
            if (from == GameState.Paused)
            {
                return to == GameState.Market ||
                       to == GameState.Kitchen;
            }

            switch (from)
            {
                case GameState.Boot:
                    return to == GameState.MainMenu;

                case GameState.MainMenu:
                    return to == GameState.Loading ||
                           to == GameState.Map ||
                           to == GameState.Market;

                case GameState.Loading:
                    return to == GameState.MainMenu ||
                           to == GameState.Map ||
                           to == GameState.Market ||
                           to == GameState.Kitchen ||
                           to == GameState.Results;

                case GameState.Market:
                    return to == GameState.Loading ||
                           to == GameState.Kitchen ||
                           to == GameState.Results ||
                           to == GameState.Map ||
                           to == GameState.Map;

                case GameState.Kitchen:
                    return to == GameState.Loading ||
                           to == GameState.Results ||
                           to == GameState.Map;

                case GameState.Map:
                    return to == GameState.Loading ||
                           to == GameState.MainMenu;

                case GameState.Results:
                    return to == GameState.Loading ||
                           to == GameState.MainMenu ||
                           to == GameState.Map ||
                           to == GameState.Market ||
                           to == GameState.Kitchen;

                default:
                    return false;
            }
        }

        #endregion

        #region State Enter/Exit Hooks

        /// <summary>
        /// Called when entering a new state. Override-friendly hook for state-specific setup.
        /// </summary>
        private void OnStateEnter(GameState state)
        {
            switch (state)
            {
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;

                case GameState.Boot:
                case GameState.MainMenu:
                case GameState.Loading:
                case GameState.Market:
                case GameState.Kitchen:
                case GameState.Results:
                    Time.timeScale = 1f;
                    break;
            }
        }

        /// <summary>
        /// Called when exiting a state. Override-friendly hook for state-specific cleanup.
        /// </summary>
        private void OnStateExit(GameState state)
        {
            switch (state)
            {
                case GameState.Paused:
                    Time.timeScale = 1f;
                    break;
            }
        }

        #endregion

        #region Event Handlers

        private void OnPauseStateChanged(GameEvents.PauseStateChangedEvent evt)
        {
            if (evt.IsPaused)
            {
                PauseGame();
            }
            else
            {
                ResumeGame();
            }
        }

        private void OnSceneLoaded(GameEvents.SceneLoadedEvent evt)
        {
            LogDebug($"Scene loaded: {evt.SceneName} (Additive: {evt.IsAdditive})");
        }

        #endregion

        #region Debug

        private void LogDebug(string message)
        {
            if (_enableDebugLogs)
            {
                Debug.Log($"[GameManager] {message}");
            }
        }

        #endregion
    }
}
