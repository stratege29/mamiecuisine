namespace MamieCuisine.Core
{
    /// <summary>
    /// Defines all possible states of the game's state machine.
    /// Managed by GameManager. Transitions publish GameStateChangedEvent.
    ///
    /// State flow:
    /// Boot -> MainMenu -> Map -> Loading -> Market -> Kitchen -> Results -> Map
    ///                      ^                                                 |
    ///                      +-------------------------------------------------+
    ///
    /// Any state can transition to Paused and back.
    /// </summary>
    public enum GameState
    {
        /// <summary>
        /// Initial state on app launch. Systems are initializing.
        /// Transitions to: MainMenu (after initialization completes).
        /// </summary>
        Boot = 0,

        /// <summary>
        /// Main menu / home screen. Player sees play button and settings.
        /// Transitions to: Map (when player taps play or level select).
        /// </summary>
        MainMenu = 1,

        /// <summary>
        /// Loading screen between states. Scene loading in progress.
        /// Transitions to: Market, Kitchen, or MainMenu.
        /// </summary>
        Loading = 2,

        /// <summary>
        /// Market stage gameplay. Match-3 to collect ingredients under budget pressure.
        /// Transitions to: Loading (going to Kitchen) or Results (on failure).
        /// </summary>
        Market = 3,

        /// <summary>
        /// Kitchen stage gameplay. Recipe-match to produce dishes with fire gauge.
        /// Transitions to: Results.
        /// </summary>
        Kitchen = 4,

        /// <summary>
        /// World map screen. Player browses zones, views level nodes, and selects a level to play.
        /// Transitions to: Loading (when a level is selected), MainMenu (back button).
        /// </summary>
        Map = 5,

        /// <summary>
        /// Results screen after completing or failing a level.
        /// Shows score, stars, rewards, and Mamie dialogue.
        /// Transitions to: MainMenu or Loading (retry).
        /// </summary>
        Results = 6,

        /// <summary>
        /// Game is paused. Overlay shown. All gameplay frozen.
        /// Transitions to: any previous state (on resume).
        /// </summary>
        Paused = 7
    }
}
